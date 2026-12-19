using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Combat.Ai;
using Crpg.Game.Movement;
using Crpg.Rules.Dice;
using Crpg.Game.Party;
using Crpg.Unity.Characters;
using Crpg.Unity.Content;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Crpg.Unity.Combat
{
    /// <summary>
    /// Connects the plain C# <see cref="Encounter"/> to the scene: starts fights, walks creatures where the rules
    /// moved them, reads the player's clicks on their turn, and runs enemy turns through the AI. The HUD (Crpg.UI)
    /// reads its state and calls its public methods.
    /// </summary>
    public sealed class CombatController : MonoBehaviour
    {
        [Header("Scene")]
        [SerializeField] private PartyController partyController;
        [SerializeField] private IsometricCameraRig cameraRig;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private CombatantView[] combatants = new CombatantView[0];

        [Header("Previews")]
        [SerializeField] private LineRenderer pathLine;
        [SerializeField] private LineRenderer rangeRing;

        [Header("Tuning")]
        [SerializeField, Tooltip("How far enemies notice the party, in feet.")]
        private float sightRangeFeet = CombatTrigger.DefaultSightRangeFeet;

        /// <summary>Whether an enemy notices a party member it can see toward (set by the exploration controller: Perception against Stealth).</summary>
        public System.Func<Combatant, Combatant, bool> Notices { get; set; }

        public float SightRangeFeet => sightRangeFeet;

        [SerializeField, Tooltip("Pause between enemy actions, in seconds, so the player can follow them.")]
        private float aiStepDelay = 0.6f;

        [SerializeField, Tooltip("Longest a move may take before the creature is just placed at its spot.")]
        private float moveTimeout = 6f;

        private UnityCombatTerrain _terrain;
        private readonly Dictionary<Combatant, CombatantView> _views = new Dictionary<Combatant, CombatantView>();
        private int _movesInFlight;
        private float _nextAiStep;
        private int _aiStepsThisTurn;
        private float _nextTriggerCheck;
        private LineRenderer _areaLine;
        private readonly List<CombatantView> _areaHighlighted = new List<CombatantView>();
        private static readonly Color FoeInArea = new Color(1f, 0.25f, 0.2f);
        private static readonly Color AllyInArea = new Color(0.3f, 0.6f, 1f);

        /// <summary>The current or last fight; null before the first.</summary>
        public Encounter Encounter { get; private set; }

        public bool InCombat => Encounter != null && Encounter.IsActive;

        /// <summary>Something is still walking, or a hero point question is waiting; turns wait for it.</summary>
        public bool IsBusy => _movesInFlight > 0 || HeroPointQuestion != null;

        /// <summary>Runs engine steps so they can pause for hero point questions (see <see cref="EngineStepper"/>).</summary>
        public EngineStepper Stepper => _stepper ??= new EngineStepper();

        private EngineStepper _stepper;

        /// <summary>What to do once the paused step finishes (walk the mover, show floating text...).</summary>
        private System.Action _afterStep;

        /// <summary>The hero point question waiting for the player, or null (the HUD shows it).</summary>
        public HeroPointPrompt HeroPointQuestion => _stepper?.Pending as HeroPointPrompt;

        /// <summary>The player's answer to <see cref="HeroPointQuestion"/>; the paused action carries on.</summary>
        public void AnswerHeroPoint(bool spend)
        {
            if (_stepper == null || _stepper.Pending == null)
            {
                return;
            }

            var finished = _stepper.Answer(spend);
            _stepper.DrainMainThreadWork();
            if (finished)
            {
                var then = _afterStep;
                _afterStep = null;
                then?.Invoke();
            }

            FlushFloatingText();
            RefreshVisuals();
        }

        /// <summary>Swaps the running fight's dice (tests and screenshots), keeping hero points in play.</summary>
        public void UseDiceInThisFight(IDiceRoller dice)
        {
            Crpg.Game.Combat.HeroPointDice.Detach(Encounter);
            Encounter.Roller = dice;
            Crpg.Game.Combat.HeroPointDice.Attach(Encounter, new PromptedHeroPointChoices(Stepper));
        }

        /// <summary>Runs an engine step; <paramref name="then"/> runs when it's done (now, or after a hero point question).</summary>
        private bool RunStep(System.Action step, System.Action then)
        {
            var finished = Stepper.Run(step);
            Stepper.DrainMainThreadWork();
            if (finished)
            {
                then?.Invoke();
            }
            else
            {
                _afterStep = then;
                FlushFloatingText();
                RefreshVisuals();
            }

            return finished;
        }

        /// <summary>Dice for the next fight (tests use scripted or loaded dice); random if not set.</summary>
        public IDiceRoller DiceRoller { get; set; }

        public IEnemyBrain Brain { get; set; } = new SimpleEnemyBrain();

        /// <summary>Pause between enemy actions, in seconds (tests shorten it).</summary>
        public float AiStepDelay
        {
            get => aiStepDelay;
            set => aiStepDelay = Mathf.Max(0f, value);
        }

        /// <summary>The pause between enemy steps with the player's combat speed option applied.</summary>
        private float PacedStepDelay => aiStepDelay * Crpg.Game.Settings.GameplayOptions.EnemyTurnPace;

        /// <summary>The action the player picked on the bar, waiting for a target. Null = smart click (move or attack).</summary>
        public ICombatAction PendingAction { get; private set; }

        /// <summary>Hover hint near the mouse ("Stride: 2 actions, 35 ft").</summary>
        public string HoverText { get; private set; }

        /// <summary>The creature under the pointer (its content ID), for the More key; null when none.</summary>
        public string HoverContentId { get; private set; }

        /// <summary>Set by the HUD: true when the mouse is over a panel, so clicks don't fall through to the map.</summary>
        public Func<Vector2, bool> IsPointerOverUi { get; set; }

        public FeetConversion Feet => partyController != null ? partyController.Feet : new FeetConversion();

        public IReadOnlyList<CombatantView> Views => combatants;

        /// <summary>The session's party, whose members the party figures in this scene stand for (slot order).</summary>
        public PartyState Party { get; private set; }

        /// <summary>
        /// M5: after companions join, leave or swap at camp, each party figure takes on the member in its slot; figures
        /// without a member are put away. Out of combat only.
        /// </summary>
        public void RefreshPartyFigures()
        {
            if (InCombat || Party == null)
            {
                return;
            }

            foreach (var view in combatants.Where(v => v.Side == CombatSide.Party))
            {
                view.gameObject.SetActive(MemberOf(view) != null);
            }

            BuildPartyCombatants();
            IndexViews();
            if (partyController != null)
            {
                partyController.RefreshSelection();
            }
        }

        /// <summary>The party member a view shows, or null for enemies.</summary>
        public Crpg.Game.Party.PartyMember MemberOf(CombatantView view)
        {
            if (Party == null || view == null || view.Side != CombatSide.Party)
            {
                return null;
            }

            var index = combatants.Where(v => v.Side == CombatSide.Party).ToList().IndexOf(view);
            return index >= 0 && index < Party.Members.Count ? Party.Members[index] : null;
        }

        public UnityCombatTerrain Terrain => _terrain ??= new UnityCombatTerrain(Feet);

        public Camera ViewCamera => viewCamera;

        public Combatant ActiveCombatant => Encounter?.Active;

        public bool IsPlayerTurn => InCombat && ActiveCombatant?.Side == CombatSide.Party && !IsBusy;

        public event Action<FloatingText, Vector3> FloatingTextShown;

        /// <summary>U-5: a visual beat to play (a hit, a miss, a spell); <see cref="CombatFeedback"/> listens.</summary>
        public event Action<CombatFx> FxShown;

        private readonly HashSet<CombatantView> _looted = new HashSet<CombatantView>();

        public event Action CombatStarted;

        /// <summary>Z-2 (R5-15): an action got under way (the HUD closes its spell list after a cast).</summary>
        public event Action<ICombatAction> ActionPerformed;

        /// <summary>
        /// Z-2 (R5-10): how long world clicks are ignored after a fight starts, in real seconds, so a walking click made
        /// as the fight began doesn't spend an action.
        /// </summary>
        public const float DefaultStartClickHoldSeconds = 1f;

        /// <summary>See <see cref="DefaultStartClickHoldSeconds"/> (tests that click at once set it to 0).</summary>
        public float StartClickHoldSeconds { get; set; } = DefaultStartClickHoldSeconds;

        private float _combatStartedAt = float.NegativeInfinity;

        /// <summary>Z-2 (R5-10): true for the first moment of a fight, while clicks on the world are ignored.</summary>
        public bool IgnoringWorldClicks => InCombat && Time.unscaledTime - _combatStartedAt < StartClickHoldSeconds;

        /// <summary>
        /// Z-2 (R5-15): set by the HUD: true while one of its menus (the spell list, the More row) is open, so Esc
        /// closes that first instead of opening the game menu.
        /// </summary>
        public Func<bool> HudMenuOpen { get; set; }

        public bool HasOpenHudMenu => HudMenuOpen != null && HudMenuOpen();

        public event Action<EncounterState> CombatEnded;

        public CombatantView ViewOf(Combatant combatant) => combatant != null && _views.TryGetValue(combatant, out var view) ? view : null;

        private void Awake()
        {
            Party = GameSession.PartyForScene();
            foreach (var member in Party.Members)
            {
                member.Changed += OnMemberChanged;
            }

            BuildCombatants();
            if (GetComponent<CombatFeedback>() == null)
            {
                gameObject.AddComponent<CombatFeedback>();
            }
        }

        private void OnDestroy()
        {
            _stepper?.Dispose();
            if (Party == null)
            {
                return;
            }

            foreach (var member in Party.Members)
            {
                member.Changed -= OnMemberChanged;
            }
        }

        /// <summary>A level-up, respec or equipment change made a new engine character: swap it in (only out of combat).</summary>
        private void OnMemberChanged(Crpg.Game.Party.PartyMember member)
        {
            if (InCombat)
            {
                return;
            }

            if (Encounter == null)
            {
                // A level-up before the first fight: the encounters are planned again for the new level.
                BuildCombatants();
                return;
            }

            BuildPartyCombatants();
            IndexViews();
        }

        private void OnEnable()
        {
            if (partyController != null)
            {
                partyController.EnemyClicked += OnEnemyClickedOutOfCombat;
            }

            Crpg.Game.Combat.Actions.RecallKnowledgeAction.Recalled += OnRecalled;
        }

        private void OnDisable()
        {
            if (partyController != null)
            {
                partyController.EnemyClicked -= OnEnemyClickedOutOfCombat;
            }

            Crpg.Game.Combat.Actions.RecallKnowledgeAction.Recalled -= OnRecalled;
        }

        /// <summary>GG-E: what the party recalls goes into the creature's Encyclopedia page.</summary>
        private void OnRecalled(Crpg.Game.Combat.Combatant foe, IReadOnlyList<string> facts)
        {
            if (foe?.StatBlock != null)
            {
                Party?.Lore.Recalled(foe.StatBlock.Id, facts);
            }
        }

        private void Update()
        {
            if (!InCombat)
            {
                SyncPositions();
                if (Time.time >= _nextTriggerCheck)
                {
                    _nextTriggerCheck = Time.time + 0.2f;
                    CheckForSighting();
                }

                return;
            }

            if (IsBusy)
            {
                HidePreviews();
                return;
            }

            var active = ActiveCombatant;
            if (active == null)
            {
                return;
            }

            if (!active.IsPlayerControlled)
            {
                // Enemies and B-1 allies both take AI turns.
                HidePreviews();
                RunEnemyStep(active);
            }
            else
            {
                HandlePlayerInput(active);
            }
        }

        // ---- Starting and ending ----

        /// <summary>Starts a fight where everyone stands (every enemy in the scene joins).</summary>
        public void StartCombat(string reason) => StartCombat(reason, null);

        /// <summary>
        /// M8a: starts a fight with one encounter's creatures (plus any enemy that belongs to no encounter). Scenes
        /// with several encounters fight them one at a time; null means every enemy in the scene.
        /// </summary>
        public void StartCombat(string reason, EncounterMarker encounter)
        {
            if (InCombat)
            {
                return;
            }

            _fighting = encounter;
            if (encounter != null)
            {
                encounter.Parley = false;
            }

            if (Encounter != null)
            {
                // A second fight in the same session: same creatures (HP and conditions carry over), fresh per-fight state.
                foreach (var view in combatants)
                {
                    view.Combatant.PrepareForNewFight();
                }
            }

            foreach (var view in combatants)
            {
                view.Stop();
            }

            SyncPositions();
            if (partyController != null)
            {
                partyController.enabled = false;
            }

            var fighters = combatants
                .Where(v => v.gameObject.activeInHierarchy && !v.Combatant.IsRemoved && Joins(v, encounter))
                .Select(v => v.Combatant);
            Encounter = new Encounter(fighters, new MainThreadTerrain(Terrain, Stepper), DiceRoller ?? new RandomDiceRoller());
            // A step running on the stepper's worker raises these off the main thread: hand them back.
            Encounter.TurnStarted += active => Stepper.OnMainThread(() => OnTurnStarted(active));
            Encounter.Ended += state => Stepper.OnMainThread(() => OnEnded(state));
            Encounter.Registry = ContentSource.Registry;
            AnimalCompanions.JoinAll(Encounter); // HH-1 (G3)
            // Z-5: books read give the party's Recall Knowledge a bonus about the creatures they describe.
            Encounter.RecallKnowledgeBonus = (actor, foe) => actor.Side == CombatSide.Party ? Party?.Library.RecallKnowledgeModifier(foe.StatBlock) : null;
            Encounter.TerrainAreas.AddRange(DifficultTerrainZone.AllIn(Feet));
            // FF-16: the barrels, lamps, stalls and sluices here, and something to show their fire and water.
            var combatWorld = Crpg.Game.World.CombatWorld.Settings(ContentSource.Registry);
            Encounter.Props.AddRange(CombatPropView.AllIn(Feet, combatWorld));
            Encounter.Weather = new CombatWeather { Settings = combatWorld };
            if (CombatZoneVisuals.Instance == null)
            {
                new GameObject("Combat Zone Visuals (FF-16)").AddComponent<CombatZoneVisuals>();
            }
            Encounter.CombatantJoined += joined => Stepper.OnMainThreadNow(() =>
            {
                OnCombatantJoined(joined);
                return true;
            });
            Crpg.Game.Combat.HeroPointDice.Attach(Encounter, new PromptedHeroPointChoices(Stepper));
            // 4c-2: the Mark's Cold Surge, from the Breach on and in the M5 hideout.
            var surgeParty = GameSession.Party;
            var forbidden = surgeParty != null && new Crpg.Game.Dialogue.DialogueApi(surgeParty).MarkForbidden();
            var fightLog = Encounter.Log;
            Crpg.Game.Story.MarkInCombat.Attach(Encounter, surgeParty, encounter?.EncounterId,
                (who, target) => Stepper.Ask(HeroPointPrompt.ForColdSurge(who, target, forbidden)),
                line => fightLog.Add(line));
            var clock = GameSession.Party?.Clock;
            if (clock != null)
            {
                // Each round is 6 seconds on the party clock, so elixirs drunk in the fight run out on time.
                Encounter.Now = () => clock.Seconds;
                Encounter.RoundStarted += _ => Stepper.OnMainThreadNow(() =>
                {
                    clock.AdvanceSeconds(Rules.Actions.TurnState.SecondsPerRound);
                    return true;
                });
            }
            PendingAction = null;
            _armedStride = null;
            _combatStartedAt = Time.unscaledTime;
            CombatStarted?.Invoke();
            Crpg.Game.Story.HintEvents.Raise(HintData.CombatStarted);
            // GG-E: the foes' Encyclopedia pages open once faced.
            foreach (var foe in combatants.Where(v => v.Side != CombatSide.Party && v.Combatant?.StatBlock != null))
            {
                Party?.Lore.Faced(foe.Combatant.StatBlock.Id);
            }

            // P-2 fix 13: a new game's first fight is the tutorial, so the player acts first (not for the test party).
            Encounter.PartyActsFirst = surgeParty != null && !GameSession.IsTestParty && !surgeParty.Flags.GetBool(FirstFightDoneFlag);
            Encounter.Start(reason);
            if (EncounterWarning != null)
            {
                Encounter.Log.Add(EncounterWarning);
            }
            FlushFloatingText();
            if (Encounter.Active != null)
            {
                OnTurnStarted(Encounter.Active);
            }
        }

        /// <summary>Puts the whole test scene back the way it started: positions, HP, conditions.</summary>
        public void Restart()
        {
            _stepper?.Abandon();
            _afterStep = null;
            StopAllCoroutines();
            _movesInFlight = 0;
            Encounter = null;
            PendingAction = null;
            foreach (var view in combatants)
            {
                view.ResetToStart();
            }

            // A fresh start for the party too: rebuilt characters at full HP, no conditions.
            foreach (var member in Party.Members)
            {
                member.StartFresh();
            }

            GameSession.ClearLoot();
            BuildCombatants();
            HidePreviews();
            if (partyController != null)
            {
                partyController.enabled = true;
                partyController.RefreshSelection();
                if (cameraRig != null && partyController.Leader != null)
                {
                    cameraRig.LookAt(partyController.Leader.transform.position);
                }
            }
        }

        // ---- Player turn ----

        /// <summary>Picks an action from the bar. Actions without a target happen at once.</summary>
        public void ChooseAction(ICombatAction action)
        {
            if (!IsPlayerTurn)
            {
                return;
            }

            if (action.TargetKind == ActionTargetKind.None)
            {
                ClearAreaPreview();
                TryPerform(action, ActionTarget.None, out _);
                PendingAction = null;
                return;
            }

            PendingAction = PendingAction == action ? null : action;
        }

        public void CancelPendingAction() => PendingAction = null;

        public void EndPlayerTurn()
        {
            if (IsPlayerTurn)
            {
                PendingAction = null;
                RunStep(Encounter.EndTurn, FlushFloatingText);
            }
        }

        /// <summary>A-3: why the active party member can't Delay now, or null.</summary>
        public string WhyCantDelay => !IsPlayerTurn ? "Only on your own turn." : Encounter.WhyCantDelay(Encounter.Active);

        /// <summary>A-3: the Delay button: the active party member steps out of the order until the player brings them back.</summary>
        public void DelayPlayerTurn()
        {
            if (WhyCantDelay == null)
            {
                PendingAction = null;
                RunStep(() => Encounter.Delay(out _), FlushFloatingText);
            }
        }

        /// <summary>A-3: a Delaying party member comes back after the current turn (clicking again cancels).</summary>
        public void ToggleReturnFromDelay(Combatant combatant)
        {
            if (Encounter != null && combatant != null && combatant.IsDelaying && combatant.IsPlayerControlled)
            {
                Encounter.ReturnAfterThisTurn(combatant, !Encounter.ReturningAfterThisTurn.Contains(combatant));
            }
        }

        /// <summary>Uses an action for whoever's turn it is, then walks them if it moved them.</summary>
        public bool TryPerform(ICombatAction action, ActionTarget target, out string whyNot)
        {
            if (Encounter == null)
            {
                whyNot = "No fight.";
                return false;
            }

            var actor = ActiveCombatant;
            ActionOutcome outcome = null;
            string why = null;
            var encounter = Encounter;
            var finished = RunStep(() => outcome = encounter.Perform(action, target, out why), () => AfterPerform(actor, target, outcome));
            whyNot = why;

            // Paused on a hero point question: the action is under way (its actions are spent).
            var underWay = !finished || outcome != null;
            if (underWay)
            {
                ActionPerformed?.Invoke(action);
            }

            return underWay;
        }

        /// <summary>Walks whoever the action moved, keeps the target in view, shows the floating text.</summary>
        private void AfterPerform(Combatant actor, ActionTarget target, ActionOutcome outcome)
        {
            if (outcome == null)
            {
                return;
            }

            if (outcome.MovedTo.HasValue)
            {
                StartCoroutine(WalkTo(ViewOf(actor), Terrain.ToWorld(outcome.MovedTo.Value)));
            }

            if (outcome.Pushed != null && outcome.PushedTo.HasValue)
            {
                StartCoroutine(WalkTo(ViewOf(outcome.Pushed), Terrain.ToWorld(outcome.PushedTo.Value)));
            }
            else if (target.Creature != null && ViewOf(target.Creature) != null)
            {
                KeepInView(ViewOf(target.Creature).transform.position);
            }

            FollowMinions();
            FlushFloatingText();
            RefreshVisuals();
        }

        /// <summary>B-5: a summoned creature gets a copy of its summoner's figure, set to the creature's content.</summary>
        private void OnCombatantJoined(Combatant joined)
        {
            var template = joined.SummonedBy != null ? ViewOf(joined.SummonedBy) : null;
            if (template == null)
            {
                return;
            }

            var copy = Instantiate(template, Terrain.ToWorld(joined.Position), template.transform.rotation, template.transform.parent);
            copy.name = $"{joined.Name} (summoned)";
            copy.SetContentId(joined.StatBlock?.Id ?? template.ContentId);
            copy.SetSide(joined.Side);
            copy.Combatant = joined;
            copy.transform.localScale = template.transform.localScale * 0.8f;
            // MQ-13: an animal companion with its own model wears that instead of a smaller copy of its master.
            var animal = AnimalCompanionFigure.ModelFor(joined, ContentSource.Registry);
            if (animal != null)
            {
                AnimalCompanionFigure.Dress(copy, animal);
            }

            combatants = combatants.Append(copy).ToArray();
        }

        /// <summary>Summoned creatures act inside their summoner's action: walk their figures to where they ended up, hide banished ones.</summary>
        private void FollowMinions()
        {
            foreach (var view in combatants.Where(v => v != null && v.Combatant?.SummonedBy != null))
            {
                if (view.Combatant.IsBanished)
                {
                    view.gameObject.SetActive(false);
                    continue;
                }

                var spot = Terrain.ToWorld(view.Combatant.Position);
                if ((view.transform.position - spot).sqrMagnitude > 0.01f)
                {
                    StartCoroutine(WalkTo(view, spot));
                }
            }
        }

        /// <summary>The Strike a plain click on an enemy uses: melee if it's in reach, otherwise a ranged weapon.</summary>
        public StrikeAction DefaultStrike(Combatant actor, Combatant target)
        {
            var strikes = CombatActions.StrikesFor(actor);
            return strikes.FirstOrDefault(s => !s.Weapon.IsRanged && s.WhyNot(Encounter, actor, ActionTarget.For(target)) == null)
                ?? strikes.FirstOrDefault(s => s.Weapon.IsRanged && s.WhyNot(Encounter, actor, ActionTarget.For(target)) == null)
                ?? strikes.FirstOrDefault();
        }

        private void HandlePlayerInput(Combatant actor)
        {
            if (Crpg.Unity.Interface.UiPointer.IsMenuOpen())
            {
                return;
            }

            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            if (keyboard != null && Crpg.Unity.Settings.GameInput.Pressed(Crpg.Unity.Settings.GameInput.EndTurn))
            {
                EndPlayerTurn();
                return;
            }

            if (keyboard != null && Crpg.Unity.Settings.GameInput.Pressed(Crpg.Unity.Settings.GameInput.Menu))
            {
                PendingAction = null;
            }

            ShowRangeRing(actor);
            HoverText = null;
            HoverContentId = null;
            ClearAreaPreview();
            if (mouse == null || viewCamera == null)
            {
                return;
            }

            var screen = mouse.position.ReadValue();
            if ((IsPointerOverUi != null && IsPointerOverUi(screen)) || Crpg.Unity.Interface.UiPointer.IsOver(screen))
            {
                HidePath();
                return;
            }

            if (mouse.rightButton.wasPressedThisFrame)
            {
                PendingAction = null;
            }

            if (!Crpg.Unity.World.WorldPick.Raycast(viewCamera.ScreenPointToRay(screen), out var hit))
            {
                HidePath();
                return;
            }

            var clickedView = hit.collider.GetComponentInParent<CombatantView>();

            // Z-2 (R5-10): for the first second of a fight the world shows previews but takes no clicks.
            var clicked = mouse.leftButton.wasPressedThisFrame && !IgnoringWorldClicks;
            if (PendingAction is CastSpellAction aimed && aimed.TargetKind == ActionTargetKind.Ground)
            {
                // Area spells aim at the ground; a creature under the mouse just marks the spot.
                HidePath();
                AimArea(actor, aimed, clickedView != null && clickedView.Combatant != null ? clickedView.transform.position : hit.point, clicked);
                return;
            }

            // FF-16: a barrel, a lamp, a stall under the mouse.
            var propView = clickedView == null ? hit.collider.GetComponentInParent<CombatPropView>() : null;
            if (propView != null && propView.Prop != null && !propView.Prop.Used && !(PendingAction is UsePropAction))
            {
                HidePath();
                HoverProp(actor, propView.Prop, clicked);
                return;
            }

            var targetsSelf = PendingAction != null && PendingAction.TargetKind == ActionTargetKind.Ally;
            if (clickedView != null && clickedView.Combatant != null && (clickedView.Combatant != actor || targetsSelf))
            {
                HidePath();
                HoverCreature(actor, clickedView.Combatant, clicked);
            }
            else
            {
                HoverGround(actor, hit.point, clicked);
            }
        }

        /// <summary>FF-16: what using the thing would do; a click uses it (or, for a push, picks it to aim at a foe).</summary>
        private void HoverProp(Combatant actor, CombatProp prop, bool clicked)
        {
            var action = prop.Action;
            var cost = action.Cost(Encounter, actor, ActionTarget.None);
            if (action.TargetKind == ActionTargetKind.Enemy)
            {
                var near = action.WhyNot(Encounter, actor, ActionTarget.None);
                HoverText = $"{action.Name} ({Pips(cost)})\n" + (near != null && !near.StartsWith("Pick") ? near : "Then pick an enemy in its way.");
                if (clicked && (near == null || near.StartsWith("Pick")))
                {
                    PendingAction = action;
                }

                return;
            }

            var whyNot = action.WhyNot(Encounter, actor, ActionTarget.None) ?? (cost > actor.Creature.Turn.ActionsRemaining ? "Not enough actions left." : null);
            HoverText = $"{action.Name} ({Pips(cost)})\n" + (whyNot ?? action.Preview(Encounter, actor, null));
            if (clicked && whyNot == null)
            {
                TryPerform(action, ActionTarget.None, out _);
            }
            else if (clicked)
            {
                Encounter.Log.Add($"{actor.Name} can't use the {prop.Name}: {whyNot}");
                FlushFloatingText();
            }
        }

        private void HoverCreature(Combatant actor, Combatant target, bool clicked)
        {
            HoverContentId = target.StatBlock?.Id;
            ICombatAction action;
            if (PendingAction is CastSpellAction spell)
            {
                action = spell;
            }
            else if (actor.IsFoeOf(target))
            {
                // P-1 (playtest fix 9): any chosen action aimed at enemies (Demoralize, Feint, Grapple...) is the one used;
                // only with nothing chosen does a click on an enemy mean a Strike. It used to keep only a chosen Strike.
                action = PendingAction != null && PendingAction.TargetKind == ActionTargetKind.Enemy ? PendingAction : DefaultStrike(actor, target);
            }
            else
            {
                action = PendingAction ?? (target.IsDying && actor.HasHealersToolkit ? CombatActions.FirstAid : null);
            }

            if (action == null || (action.TargetKind != ActionTargetKind.Enemy && action.TargetKind != ActionTargetKind.Ally))
            {
                HoverText = target.Name;
                return;
            }

            var targetRef = ActionTarget.For(target);
            var whyNot = action.WhyNot(Encounter, actor, targetRef);
            var cost = action.Cost(Encounter, actor, targetRef);
            if (whyNot == null && cost > actor.Creature.Turn.ActionsRemaining)
            {
                whyNot = "Not enough actions left.";
            }

            if (whyNot != null)
            {
                HoverText = $"{action.Name}: {whyNot}";
                if (clicked)
                {
                    // P-1 (fix 9): a click that can't be carried out says why in the log, not only in the hover text.
                    Encounter.Log.Add($"{actor.Name} can't use {action.Name} on {target.Name}: {whyNot}");
                    FlushFloatingText();
                }

                return;
            }

            HoverText = $"{action.Name} ({Pips(cost)})";
            if (action is UsePropAction use)
            {
                HoverText += "\n" + use.Preview(Encounter, actor, target);
            }

            if (action is StrikeAction strike)
            {
                var preview = strike.Preview(Encounter, actor, target);
                HoverText += $"\n{Mathf.RoundToInt(preview.HitChance * 100)}% to hit: {preview.Attack.Modifier:+0;-0;+0} vs AC {preview.ArmorClass.Dc}";
                if (preview.Flanked)
                {
                    HoverText += " (flanked)";
                }

                if (preview.Cover != CoverLevel.None)
                {
                    HoverText += $" ({preview.Cover.ToString().ToLowerInvariant()} cover)";
                }
            }

            if (clicked)
            {
                TryPerform(action, targetRef, out _);
                PendingAction = null;
            }
        }

        /// <summary>Strides shorter than this are ignored (the enemy AI keeps to the same rule).</summary>
        public const float MinimumStrideFeet = StrideAction.MinimumFeet;

        private static readonly Color BlockedPathColor = new Color(0.9f, 0.25f, 0.2f);

        /// <summary>Z-2 (R5-14): the part of an out-of-reach path the hero can still walk this turn.</summary>
        private LineRenderer _reachLine;

        /// <summary>How near the first click the second one must land to confirm a Stride.</summary>
        private const float StrideConfirmMeters = 0.6f;

        /// <summary>Where the first click of a two-click Stride chose to go (P-2 fix 8), or null.</summary>
        private Vector3? _armedStride;

        private void HoverGround(Combatant actor, Vector3 point, bool clicked)
        {
            var action = PendingAction ?? CombatActions.Stride;
            if (action.TargetKind != ActionTargetKind.Ground)
            {
                HoverText = $"{action.Name}: pick a target";
                HidePath();
                return;
            }

            var from = ViewOf(actor).transform.position;
            var corners = Terrain.Corners(from, point);
            if (corners == null)
            {
                HoverText = "No path";
                HidePath();
                return;
            }

            var target = ActionTarget.At(Terrain.ToFeet(corners[corners.Count - 1]));

            // A-3: difficult terrain costs 5 extra feet per 5 feet, greater difficult terrain 10 (the level's areas and spell zones).
            var extra = DifficultTerrain.ExtraFeet(Encounter, actor, actor.Position, target.Point.Value);
            var feet = Feet.ToFeet(UnityCombatTerrain.GroundLength(corners)) + extra;
            var blocked = Encounter.ConditionBlock(action, actor);
            var whyNot = action.WhyNot(Encounter, actor, target) ?? blocked;
            var cost = action is StrideAction ? StrideAction.StridesFor(feet, actor.Creature.MoveSpeed) : action.Cost(Encounter, actor, target);
            var terrain = extra > 0.5f ? $"  (difficult terrain +{Mathf.RoundToInt(extra)} ft)" : string.Empty;
            ShowPath(corners, whyNot == null ? CostColor(cost) : BlockedPathColor);
            HoverText = whyNot == null ? $"{action.Name}: {Pips(cost)}  {Feet.Describe(feet)}{terrain}" : $"{action.Name}: {whyNot} ({Feet.Describe(feet)}{terrain})";
            if (action is StrideAction && whyNot == StrideAction.TooFar && blocked == null)
            {
                // Z-2 (R5-14): too far for the actions left: offer the part of the way the hero can still go.
                HoverPartWay(actor, action, from, target, clicked);
                return;
            }

            if (action is StrideAction && whyNot == null)
            {
                // Moves under 5 feet are ignored (a click on your own feet, a nudge).
                if (feet < MinimumStrideFeet)
                {
                    HoverText = $"{action.Name}: too short to move (under {MinimumStrideFeet} ft)";
                    return;
                }

                if (!ConfirmStride(corners[corners.Count - 1], clicked))
                {
                    return;
                }
            }

            if (clicked && whyNot == null)
            {
                TryPerform(action, target, out _);
                PendingAction = null;
            }
        }

        /// <summary>
        /// The Stride's click rule, adding its hint to the hover text. With "Confirm moves with a second click" on (P-2
        /// fix 8; an option since Z-2, D8) the first click chooses the spot and a second one near it moves; with it off
        /// one click moves. Returns true when this click should move.
        /// </summary>
        private bool ConfirmStride(Vector3 end, bool clicked)
        {
            if (!Crpg.Game.Settings.GameplayOptions.ConfirmMoves)
            {
                _armedStride = null;
                HoverText += "\nClick to move";
                return clicked;
            }

            var armed = _armedStride.HasValue && Vector3.Distance(_armedStride.Value, end) <= StrideConfirmMeters;
            if (clicked && !armed)
            {
                _armedStride = end;
                HoverText += "\nClick again to move";
                return false;
            }

            HoverText += armed ? "\nClick again to move" : "\nClick to choose, click again to move";
            if (clicked)
            {
                _armedStride = null;
            }

            return clicked;
        }

        /// <summary>
        /// Z-2 (R5-14): the spot is too far for the actions left. The whole path stays red; the stretch the hero can
        /// still walk is drawn over it in the usual colors, the hover text says how far that is, and a click (two with
        /// the confirm option) Strides to the end of that stretch.
        /// </summary>
        private void HoverPartWay(Combatant actor, ICombatAction action, Vector3 from, ActionTarget wanted, bool clicked)
        {
            var spot = StrideAction.FarthestReachable(Encounter, actor, wanted.Point.Value);
            var corners = spot.HasValue ? Terrain.Corners(from, Terrain.ToWorld(spot.Value)) : null;
            if (corners == null)
            {
                return;
            }

            var partWay = ActionTarget.At(Terrain.ToFeet(corners[corners.Count - 1]));
            var feet = StrideAction.PathFeet(Encounter, actor, partWay.Point.Value);
            if (action.WhyNot(Encounter, actor, partWay) != null || StrideAction.IsTooShort(feet))
            {
                return;
            }

            var cost = StrideAction.StridesFor(feet, actor.Creature.MoveSpeed);
            ShowReach(corners, CostColor(cost));
            HoverText += $"\nYou can get {Feet.Describe(feet)} of the way: {Pips(cost)}";
            if (ConfirmStride(corners[corners.Count - 1], clicked))
            {
                TryPerform(action, partWay, out _);
                PendingAction = null;
            }
        }

        /// <summary>Shows an area spell's shape where the mouse is, tints who it would catch, and casts it on a click.</summary>
        private void AimArea(Combatant actor, CastSpellAction spell, Vector3 point, bool clicked)
        {
            var aim = ActionTarget.At(Terrain.ToFeet(point));
            var whyNot = spell.WhyNot(Encounter, actor, aim);
            var cost = spell.Cost(Encounter, actor, aim);
            if (whyNot == null && cost > actor.Creature.Turn.ActionsRemaining)
            {
                whyNot = "Not enough actions left.";
            }

            var affected = spell.Preview(Encounter, actor, aim);
            ShowArea(actor, spell, point, whyNot == null ? new Color(1f, 0.8f, 0.3f) : new Color(0.9f, 0.25f, 0.2f));
            foreach (var creature in affected)
            {
                var view = ViewOf(creature);
                if (view != null)
                {
                    view.SetAreaHighlight(actor.IsFoeOf(creature) ? FoeInArea : AllyInArea);
                    _areaHighlighted.Add(view);
                }
            }

            var foes = affected.Count(actor.IsFoeOf);
            var allies = affected.Count - foes;
            HoverText = whyNot != null
                ? $"{spell.Name}: {whyNot}"
                : $"{spell.Name} ({Pips(cost)}): {foes} {(foes == 1 ? "enemy" : "enemies")}, {allies} {(allies == 1 ? "ally" : "allies")}{SpellDefenseNote(spell)}";
            if (clicked && whyNot == null)
            {
                ClearAreaPreview();
                TryPerform(spell, aim, out _);
                PendingAction = null;
            }
        }

        private static string SpellDefenseNote(CastSpellAction spell)
        {
            var defense = spell.Numbers.Defense;
            return string.IsNullOrEmpty(defense) ? string.Empty : $"\n{(defense == "ac" ? "spell attack vs AC" : defense + " save")}";
        }

        private void ShowArea(Combatant actor, CastSpellAction spell, Vector3 point, Color color)
        {
            var area = spell.Numbers.Area;
            if (area == null || !SpellArea.TryParseShape(area.Shape, out var shape))
            {
                return;
            }

            if (_areaLine == null && pathLine != null)
            {
                _areaLine = Instantiate(pathLine, pathLine.transform.parent);
                _areaLine.name = "Spell Area";
                _areaLine.loop = true;
            }

            if (_areaLine == null)
            {
                return;
            }

            var caster = ViewOf(actor).transform.position;
            var size = Feet.ToUnits(area.SizeFeet);
            var direction = point - caster;
            direction.y = 0f;
            direction = direction.sqrMagnitude < 1e-4f ? Vector3.forward : direction.normalized;
            var points = new List<Vector3>();
            switch (shape)
            {
                case AreaShape.Burst:
                case AreaShape.Emanation:
                    var centre = shape == AreaShape.Burst ? point : caster;
                    for (var i = 0; i < 64; i++)
                    {
                        var angle = i * Mathf.PI * 2f / 64;
                        points.Add(centre + new Vector3(Mathf.Cos(angle) * size, 0f, Mathf.Sin(angle) * size));
                    }

                    break;
                case AreaShape.Cone:
                    points.Add(caster);
                    for (var i = 0; i <= 24; i++)
                    {
                        var angle = Mathf.Lerp(-SpellArea.ConeHalfAngleDegrees, SpellArea.ConeHalfAngleDegrees, i / 24f);
                        points.Add(caster + (Quaternion.Euler(0f, angle, 0f) * direction * size));
                    }

                    break;
                default:
                    var side = Vector3.Cross(Vector3.up, direction) * Feet.ToUnits(SpellArea.LineWidthFeet / 2f);
                    points.Add(caster + side);
                    points.Add(caster + side + (direction * size));
                    points.Add(caster - side + (direction * size));
                    points.Add(caster - side);
                    break;
            }

            _areaLine.enabled = true;
            _areaLine.positionCount = points.Count;
            for (var i = 0; i < points.Count; i++)
            {
                _areaLine.SetPosition(i, new Vector3(points[i].x, caster.y + 0.1f, points[i].z));
            }

            _areaLine.startColor = color;
            _areaLine.endColor = color;
        }

        private void ClearAreaPreview()
        {
            if (_areaLine != null)
            {
                _areaLine.enabled = false;
            }

            foreach (var view in _areaHighlighted.Where(v => v != null))
            {
                view.SetAreaHighlight(null);
            }

            _areaHighlighted.Clear();
        }

        // ---- Enemy turn ----

        /// <summary>
        /// X-5 (V-4): true while something the player should read holds the enemies' turns (a tutorial hint on screen).
        /// The UI sets it; the turn picks up again a step's delay after it clears.
        /// </summary>
        public static System.Func<bool> HoldEnemyTurns { get; set; }

        private void RunEnemyStep(Combatant enemy)
        {
            if (HoldEnemyTurns != null && HoldEnemyTurns())
            {
                _nextAiStep = Time.time + PacedStepDelay;
                return;
            }

            if (Time.time < _nextAiStep)
            {
                return;
            }

            _nextAiStep = Time.time + PacedStepDelay;
            var decision = _aiStepsThisTurn++ > 8 ? AiDecision.EndTurn("step limit") : Brain.Decide(Encounter, enemy);
            if (decision.EndsTurn || !TryPerform(decision.Action, decision.Target, out _))
            {
                RunStep(Encounter.EndTurn, () =>
                {
                    FlushFloatingText();
                    RefreshVisuals();
                });
            }
        }

        // ---- Events ----

        private void OnTurnStarted(Combatant active)
        {
            _armedStride = null;
            _aiStepsThisTurn = 0;
            _nextAiStep = Time.time + PacedStepDelay;
            PendingAction = null;
            foreach (var view in combatants)
            {
                view.SetTurnHighlight(view.Combatant == active);
            }

            var activeView = ViewOf(active);
            if (cameraRig != null && activeView != null)
            {
                cameraRig.LookAt(activeView.transform.position);
            }

            FlushFloatingText();
            RefreshVisuals();
        }

        /// <summary>Set when a new game's first fight ends (until then the party acts first).</summary>
        public const string FirstFightDoneFlag = "flag.first-fight-done";

        private void OnEnded(EncounterState state)
        {
            if (GameSession.Party != null && !GameSession.IsTestParty)
            {
                GameSession.Party.Flags.Set(FirstFightDoneFlag, true);
            }

            Crpg.Game.Combat.HeroPointDice.Detach(Encounter);
            foreach (var view in combatants.Where(v => v.Side == CombatSide.Party && v.Combatant != null))
            {
                MemberOf(view)?.LeaveFight(view.Combatant, GameSession.Party?.Clock);
            }

            HidePreviews();
            FlushFloatingText();
            RefreshVisuals();
            foreach (var view in combatants)
            {
                view.SetTurnHighlight(false);
            }

            if (state == EncounterState.Victory)
            {
                AwardExperience();
                DropLoot();
                MarkVictory();
                Crpg.Game.Story.HintEvents.Raise(HintData.FightWon);
            }

            if (state == EncounterState.Victory && partyController != null)
            {
                partyController.enabled = true;
                partyController.RefreshSelection();
            }

            CombatEnded?.Invoke(state);
        }

        private EncounterMarker _fighting;

        /// <summary>U-6: the encounter being fought (for the music's threat), or null.</summary>
        public string FightingEncounterId => _fighting?.EncounterId;

        /// <summary>FF-12: the day of the last fight won.</summary>
        public const string FoughtDayFlag = "flag.fought-day";

        /// <summary>T-5: a won encounter with a victoryFlag sets it, so the story can follow the fight.</summary>
        private void MarkVictory()
        {
            var party = GameSession.PartyForScene();
            if (party != null && party.Flags.IsDeclared(FoughtDayFlag))
            {
                party.Flags.Set(FoughtDayFlag, (int)party.Clock.Day); // FF-12: the camp talks of a day with a fight in it
            }

            if (_fighting == null || party == null)
            {
                return;
            }

            // Z-1 (R5-3): marked as won before CombatEnded fires, so the after-fight autosave already knows. Test
            // parties replay their fights, so they are left alone.
            if (!GameSession.IsTestParty && !string.IsNullOrEmpty(_fighting.EncounterId))
            {
                party.BeatenEncounters.Add(_fighting.EncounterId);
            }

            if (!ContentSource.Registry.TryGet<Crpg.Data.EncounterData>(_fighting.EncounterId, out var data) || string.IsNullOrEmpty(data.VictoryFlag))
            {
                return;
            }

            party.Flags.Set(data.VictoryFlag, true);
        }

        private static bool Joins(CombatantView view, EncounterMarker encounter)
        {
            if (view.Side == CombatSide.Neutral)
            {
                return false;
            }

            if (encounter == null || view.Side == CombatSide.Party)
            {
                return true;
            }

            var own = view.GetComponentInParent<EncounterMarker>();
            return own == null || own == encounter;
        }

        private void OnEnemyClickedOutOfCombat(CombatantView enemy)
        {
            if (!InCombat && enemy.Combatant != null && enemy.Combatant.CanFight)
            {
                StartCombat($"The party attacks {enemy.Combatant.Name}.", enemy.GetComponentInParent<EncounterMarker>());
            }
        }

        private void CheckForSighting()
        {
            var live = combatants.Where(v => v.gameObject.activeInHierarchy && v.Combatant != null).Select(v => v.Combatant).ToList();
            // T-5: enemies waiting to talk (a parley) don't start the fight by spotting the party.
            bool Talking(Crpg.Game.Combat.Combatant c) => _views.TryGetValue(c, out var v) && (v.GetComponentInParent<EncounterMarker>()?.Parley ?? false);
            var sighting = CombatTrigger.FindSighting(live.Where(c => c.Side == CombatSide.Enemies && !Talking(c) && (!InTutorial || OnScreen(c))), live.Where(c => c.Side == CombatSide.Party), Terrain, sightRangeFeet, Notices);
            if (sighting.HasValue)
            {
                var marker = _views.TryGetValue(sighting.Value.enemy, out var seen) ? seen.GetComponentInParent<EncounterMarker>() : null;
                StartCombat($"{sighting.Value.enemy.Name} spots {sighting.Value.spotted.Name}!", marker);
            }
        }

        /// <summary>A new game's first fight hasn't happened yet (the tutorial).</summary>
        private static bool InTutorial => GameSession.Party != null && !GameSession.IsTestParty && !GameSession.Party.Flags.GetBool(FirstFightDoneFlag);

        /// <summary>P-2 fix 13: in the tutorial a creature only starts the fight once the player can see it on screen.</summary>
        private bool OnScreen(Crpg.Game.Combat.Combatant c)
        {
            var cam = Camera.main;
            if (cam == null || !_views.TryGetValue(c, out var view))
            {
                return true;
            }

            var p = cam.WorldToViewportPoint(view.transform.position + (Vector3.up * 0.4f));
            return p.z > 0f && p.x > 0.05f && p.x < 0.95f && p.y > 0.08f && p.y < 0.92f;
        }

        // ---- Helpers ----

        private void BuildCombatants()
        {
            var registry = ContentSource.Registry;
            var enemyOrder = 0;
            _looted.Clear();
            var planned = PlanEncounters(registry);
            foreach (var view in combatants.Where(v => v.Side != CombatSide.Party))
            {
                var hasPlan = planned.TryGetValue(view, out var plan);
                var data = hasPlan ? plan.data : registry.Get<CreatureData>(view.ContentId);
                view.Combatant = CombatantFactory.FromCreature(data, $"{view.ContentId}#{enemyOrder}", enemyOrder++, view.Side, registry);
                view.Combatant.ExperienceLevel = hasPlan ? plan.experienceLevel : (int?)null;
                view.Combatant.AdjustmentTag = hasPlan ? plan.tag : null;
                view.Combatant.TakesCover = TakesCover(view, registry); // H-9
                view.Combatant.Position = Terrain.ToFeet(view.transform.position);
            }

            BuildPartyCombatants();
            NameEnemies();
            IndexViews();
        }

        /// <summary>
        /// Party figures stand for the session's party members, in slot order: their engine characters (so damage
        /// carries over), names and appearance. A figure with no member falls back to its own test build.
        /// </summary>
        private void BuildPartyCombatants()
        {
            var registry = ContentSource.Registry;
            var partyOrder = 0;
            foreach (var view in combatants.Where(v => v.Side == CombatSide.Party))
            {
                var member = MemberOf(view);
                var built = member != null ? member.Built : CharacterFactory.Create(registry.Get<BuildData>(view.ContentId), registry);
                view.Combatant = CombatantFactory.FromBuild(built, registry, partyOrder++);
                view.Combatant.Position = Terrain.ToFeet(view.transform.position);
                if (member == null)
                {
                    continue;
                }

                member.JoinFight(view.Combatant, GameSession.Party?.Clock);
                var figure = view.GetComponent<Crpg.Unity.Movement.PartyMember>();
                if (figure != null)
                {
                    figure.SetDisplayName(member.IsCompanion ? member.Name : $"{member.Name} (main character)");
                }

                // AA-1: a companion with a model of their own wears it; everyone else keeps the creation figure.
                if (!Crpg.Unity.Art.PartyFigures.Dress(view, member.Build))
                {
                    ShowAppearance(view, member.Build);
                }
            }
        }

        private static void ShowAppearance(CombatantView view, BuildData build)
        {
            var appearance = build.Appearance;
            if (appearance == null || view.Body == null)
            {
                return;
            }

            var figure = view.GetComponent<AppearanceView>();
            if (figure == null)
            {
                figure = view.gameObject.AddComponent<AppearanceView>();
            }

            figure.Body = view.Body;
            figure.BodyRenderer = view.BodyRenderer;
            figure.Apply(appearance, AppearanceView.HeightFor(ContentSource.Registry.Get<AncestryData>(build.AncestryId)));
            view.SetColor(AppearanceView.Parse(appearance.ClothingColor, view.Color));
        }

        /// <summary>Everyone still standing at the end of a win earns the fight's XP (the level-up itself waits for the player).</summary>
        private void AwardExperience()
        {
            foreach (var earner in Encounter.ExperienceEarners)
            {
                var view = ViewOf(earner);
                MemberOf(view)?.AddExperience(Encounter.ExperienceAwarded);
            }
        }

        /// <summary>
        /// DD-3: each defeated enemy leaves a body where it fell, carrying its own gear (searched one by one; there is
        /// no pooled loot window any more). Once each.
        /// </summary>
        private void DropLoot()
        {
            var registry = ContentSource.Registry;
            foreach (var view in combatants.Where(v => v.Side == CombatSide.Enemies && v.Combatant != null && !v.Combatant.CanFight && !v.Combatant.HasFled))
            {
                if (_looted.Add(view) && registry.TryGet<CreatureData>(view.ContentId, out var creature))
                {
                    var at = view.transform.position;
                    var body = Crpg.Game.Inventory.Body.Of(creature, registry, GameSession.Bodies.NewId(creature.Id), at.x, at.y, at.z);
                    GameSession.Bodies.Add(body);
                    Crpg.Unity.Exploration.Searchable.ForBody(body, view);
                }
            }
        }

        /// <summary>
        /// 4-8: plans each encounter in the scene for the party and fits the figures to it: reuses figures of the same
        /// creature, copies one for each extra, hides the rest. Returns the stat block (elite/weak applied) for each figure.
        /// </summary>
        private Dictionary<CombatantView, (CreatureData data, int experienceLevel, string tag)> PlanEncounters(ContentRegistry registry)
        {
            var result = new Dictionary<CombatantView, (CreatureData, int, string)>();
            var party = Party;
            foreach (var marker in FindObjectsByType<EncounterMarker>(FindObjectsInactive.Exclude))
            {
                var figures = combatants.Where(v => v.Side != CombatSide.Party && v.transform.IsChildOf(marker.transform)).ToList();
                if (figures.Count == 0 || !registry.TryGet<EncounterData>(marker.EncounterId, out var encounter) || party == null || party.Members.Count == 0)
                {
                    continue;
                }

                if (!EncounterPlanner.IsAvailable(encounter, party.Flags, party.BeatenEncounters))
                {
                    marker.Plan = null;
                    figures.ForEach(f => f.gameObject.SetActive(false));
                    continue;
                }

                var level = Mathf.Max(1, Mathf.RoundToInt((float)party.Members.Average(m => m.Level)));
                var plan = EncounterPlanner.Plan(encounter, registry, level, party.Members.Count, party.Difficulty);
                marker.Plan = plan;
                var used = new List<CombatantView>();
                foreach (var creature in plan.Creatures)
                {
                    var figure = figures.FirstOrDefault(f => !used.Contains(f) && f.ContentId == creature.CreatureId) ?? CopyFigure(figures[0], creature.CreatureId, used.Count);
                    used.Add(figure);
                    figure.gameObject.SetActive(true);
                    figure.SetSide(SideOf(creature));
                    var data = CreatureAdjuster.Adjusted(registry.Get<CreatureData>(creature.CreatureId), creature.Final);
                    result[figure] = (data, plan.ExperienceLevel(creature, registry), CreatureAdjuster.Tag(creature.Final));
                }

                foreach (var spare in figures.Except(used))
                {
                    spare.gameObject.SetActive(false);
                }

                marker.PlannedFigures = used;
                if (marker.Dormant)
                {
                    used.ForEach(f => f.gameObject.SetActive(false));
                }
            }

            return result;
        }

        /// <summary>H-9: whether the enemy brain may Take Cover for a figure (its encounter's data can say no).</summary>
        private static bool TakesCover(CombatantView view, ContentRegistry registry)
        {
            var marker = view.GetComponentInParent<EncounterMarker>();
            return marker == null || !registry.TryGet<EncounterData>(marker.EncounterId, out var encounter) || encounter.TakesCover;
        }

        /// <summary>B-1: the fight side for an encounter creature's side.</summary>
        private static CombatSide SideOf(PlannedCreature creature)
        {
            switch (creature.Side)
            {
                case EncounterSides.Ally: return CombatSide.Allies;
                case EncounterSides.Neutral: return CombatSide.Neutral;
                default: return CombatSide.Enemies;
            }
        }

        /// <summary>A copy of an encounter figure for an extra creature, set down on the NavMesh near the original.</summary>
        private CombatantView CopyFigure(CombatantView template, string creatureId, int index)
        {
            var angle = index * 2.4f;
            var spot = template.transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (1.5f + (0.4f * index));
            if (UnityEngine.AI.NavMesh.SamplePosition(spot, out var hit, 4f, UnityEngine.AI.NavMesh.AllAreas))
            {
                spot = hit.position;
            }

            var copy = Instantiate(template, spot, template.transform.rotation, template.transform.parent);
            copy.name = $"{template.name} (extra {index})";
            if (template.ContentId != creatureId)
            {
                copy.Undress(); // U-4: another creature's figure would be wrong; its plain marker is honest
            }

            copy.SetContentId(creatureId);
            copy.gameObject.SetActive(true);
            combatants = combatants.Append(copy).ToArray();
            return copy;
        }

        /// <summary>The danger warning of an encounter in the scene the party is below the level of, if any.</summary>
        public string EncounterWarning => FindObjectsByType<EncounterMarker>(FindObjectsInactive.Exclude)
            .Where(m => EncounterPlanner.WarnsNow(m.Plan, m.Dormant, m.PlannedFigures.Any(f => f != null && f.gameObject.activeInHierarchy)))
            .Select(m => m.Plan.Warning).FirstOrDefault();

        /// <summary>The Options screen changed the difficulty: refit untouched encounters (before the first fight only).</summary>
        public void OnDifficultyChanged()
        {
            if (Encounter == null && !InCombat)
            {
                BuildCombatants();
            }
        }

        /// <summary>
        /// Z-2 (R5-12): every stat-block creature gets its one short display name (<see cref="TurnOrderNames.Display"/>),
        /// used on its turn-order tile, in the log and in tooltips. Several of the same creature on a side get numbers
        /// so they can be told apart. Weak and elite never show in the name (see <see cref="Combatant.AdjustmentTag"/>).
        /// </summary>
        private void NameEnemies()
        {
            foreach (var group in combatants.Where(v => v.Side != CombatSide.Party && v.Combatant != null && v.gameObject.activeSelf).GroupBy(v => (v.Side, v.ContentId)))
            {
                var several = group.Count() > 1;
                var number = 1;
                foreach (var view in group)
                {
                    view.Combatant.DisplayName = TurnOrderNames.Display(view.Combatant.Creature.Name, several ? number++ : 0);
                }
            }
        }

        private void IndexViews()
        {
            _views.Clear();
            foreach (var view in combatants)
            {
                _views[view.Combatant] = view;
            }
        }

        private void SyncPositions()
        {
            foreach (var view in combatants)
            {
                if (view.Combatant != null && view.gameObject.activeInHierarchy)
                {
                    view.Combatant.Position = Terrain.ToFeet(view.transform.position);
                }
            }
        }

        private IEnumerator WalkTo(CombatantView view, Vector3 destination)
        {
            if (view == null)
            {
                yield break;
            }

            _movesInFlight++;
            try
            {
                var started = Time.time;
                view.Agent.SetDestination(destination);
                yield return null;
                while (view.IsMoving && Time.time - started < moveTimeout)
                {
                    yield return null;
                }

                if (view.IsMoving)
                {
                    view.Agent.Warp(destination);
                }

                view.Stop();
                view.Combatant.Position = Terrain.ToFeet(view.transform.position);
                view.ShowState();
                KeepInView(view.transform.position);
            }
            finally
            {
                _movesInFlight--;
            }
        }

        /// <summary>Re-centres the camera when a creature ends its move near the edge of the screen or off it.</summary>
        private void KeepInView(Vector3 position)
        {
            if (cameraRig == null || viewCamera == null)
            {
                return;
            }

            var viewport = viewCamera.WorldToViewportPoint(position);
            // Margins leave room for the turn order (top), action bar (bottom) and log (right).
            if (viewport.z < 0f || viewport.x < 0.15f || viewport.x > 0.72f || viewport.y < 0.25f || viewport.y > 0.75f)
            {
                cameraRig.LookAt(position);
            }
        }

        private void RefreshVisuals()
        {
            foreach (var view in combatants)
            {
                view.ShowState();
            }
        }

        private void FlushFloatingText()
        {
            if (Encounter == null)
            {
                return;
            }

            foreach (var text in Encounter.Log.DrainFloating())
            {
                var view = ViewOf(text.Target);
                var at = view != null ? view.transform.position + (Vector3.up * 2.2f) : Vector3.zero;
                FloatingTextShown?.Invoke(text, at);
            }

            foreach (var fx in Encounter.Log.DrainFx())
            {
                FxShown?.Invoke(fx);
            }
        }

        private void ShowRangeRing(Combatant actor)
        {
            if (rangeRing == null)
            {
                return;
            }

            var view = ViewOf(actor);
            var radius = Feet.ToUnits(actor.Creature.MoveSpeed);
            if (PendingAction is CastSpellAction spell)
            {
                // While a spell is chosen the ring shows its range instead of the Stride distance.
                radius = Feet.ToUnits(Mathf.Max(SpellResolver.RangeFeet(spell.Spell, spell.Numbers), 1f));
            }
            const int segments = 64;
            rangeRing.enabled = actor.Creature.Turn.ActionsRemaining > 0;
            rangeRing.positionCount = segments + 1;
            for (var i = 0; i <= segments; i++)
            {
                var angle = i * Mathf.PI * 2f / segments;
                rangeRing.SetPosition(i, view.transform.position + new Vector3(Mathf.Cos(angle) * radius, 0.06f, Mathf.Sin(angle) * radius));
            }
        }

        private void ShowPath(IReadOnlyList<Vector3> corners, Color color)
        {
            // Each new path starts without a part-way stretch; HoverPartWay draws one after this when it applies.
            HideReach();
            DrawLine(pathLine, corners, color, 0.08f);
        }

        /// <summary>Z-2 (R5-14): draws the reachable stretch just above the (red) full path, on a copy of the path line.</summary>
        private void ShowReach(IReadOnlyList<Vector3> corners, Color color)
        {
            if (_reachLine == null && pathLine != null)
            {
                _reachLine = Instantiate(pathLine, pathLine.transform.parent);
                _reachLine.name = "Reachable Path";
            }

            DrawLine(_reachLine, corners, color, 0.11f);
        }

        private static void DrawLine(LineRenderer line, IReadOnlyList<Vector3> corners, Color color, float lift)
        {
            if (line == null)
            {
                return;
            }

            line.enabled = true;
            line.positionCount = corners.Count;
            for (var i = 0; i < corners.Count; i++)
            {
                line.SetPosition(i, corners[i] + (Vector3.up * lift));
            }

            line.startColor = color;
            line.endColor = color;
        }

        private void HideReach()
        {
            if (_reachLine != null)
            {
                _reachLine.enabled = false;
            }
        }

        private void HidePath()
        {
            HideReach();
            if (pathLine != null)
            {
                pathLine.enabled = false;
            }
        }

        private void HidePreviews()
        {
            HidePath();
            ClearAreaPreview();
            HoverText = null;
            HoverContentId = null;
            if (rangeRing != null)
            {
                rangeRing.enabled = false;
            }
        }

        private static Color CostColor(int actions)
        {
            switch (actions)
            {
                case 0:
                case 1: return new Color(0.35f, 0.9f, 0.4f);
                case 2: return new Color(0.95f, 0.85f, 0.25f);
                default: return new Color(0.95f, 0.55f, 0.2f);
            }
        }

        public static string Pips(int actions) => actions <= 0 ? "free" : new string('◆', Mathf.Min(actions, 3)) + (actions > 3 ? "+" : string.Empty);
    }
}
