using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Reactions;
using Crpg.Rules.Actions;
using Crpg.Rules.Checks;
using Crpg.Rules.Creatures;
using Crpg.Rules.Dice;
using Crpg.Rules.Progression;

namespace Crpg.Game.Combat
{
    public enum EncounterState
    {
        NotStarted,
        Active,
        Victory,
        Defeat,
    }

    /// <summary>
    /// One fight: initiative, whose turn it is, using actions, and when it ends. Plain C#: the Unity side asks it what
    /// to show and tells it what the player chose.
    /// </summary>
    public sealed class Encounter
    {
        private readonly List<Combatant> _order = new List<Combatant>();
        private int _turnIndex = -1;

        // A-3 Delay: whether the active creature has done anything yet this turn, who has asked to come back, and who
        // already took their persistent damage when they Delayed.
        private bool _actedThisTurn;
        private readonly List<Combatant> _returning = new List<Combatant>();
        private readonly HashSet<Combatant> _delayedTurn = new HashSet<Combatant>();

        public Encounter(IEnumerable<Combatant> combatants, ICombatTerrain terrain, IDiceRoller roller)
        {
            Combatants = combatants?.ToList() ?? throw new ArgumentNullException(nameof(combatants));
            Terrain = terrain ?? throw new ArgumentNullException(nameof(terrain));
            Roller = roller ?? throw new ArgumentNullException(nameof(roller));
        }

        public IReadOnlyList<Combatant> Combatants { get; }

        /// <summary>The loaded content, for things that need it mid-fight (what a summoning spell calls). May be null in tests.</summary>
        public Crpg.Data.ContentRegistry Registry { get; set; }

        /// <summary>A creature joined the fight after it began (a summoned minion): the scene gives it a figure.</summary>
        public event Action<Combatant> CombatantJoined;

        /// <summary>A minion acting during its summoner's turn: it counts as the active creature while it does.</summary>
        private Combatant _actingMinion;

        /// <summary>Adds a creature mid-fight without a turn of its own (summoned minions act when their summoner says so).</summary>
        public void Join(Combatant combatant)
        {
            ((List<Combatant>)Combatants).Add(combatant);
            CombatantJoined?.Invoke(combatant);
        }

        /// <summary>Runs a minion's actions as if it were the active creature, then hands the turn back.</summary>
        public void ActAs(Combatant minion, Action act)
        {
            var before = _actingMinion;
            _actingMinion = minion;
            try
            {
                act();
            }
            finally
            {
                _actingMinion = before;
            }
        }

        public ICombatTerrain Terrain { get; }

        public IDiceRoller Roller { get; set; }

        /// <summary>
        /// Z-5: a bonus to Recall Knowledge about a creature from what the party has read (the actor, then the creature
        /// asked about), or null. Set by whoever knows the party; the rules here don't.
        /// </summary>
        public Func<Combatant, Combatant, Crpg.Rules.Modifiers.Modifier> RecallKnowledgeBonus { get; set; }

        /// <summary>4c-2: the Mark's Cold Surge, when the story offers it in this fight (null otherwise).</summary>
        public ColdSurge ColdSurge { get; set; }

        public CombatLog Log { get; } = new CombatLog();

        public EncounterState State { get; private set; } = EncounterState.NotStarted;

        public bool IsActive => State == EncounterState.Active;

        public int Round { get; private set; }

        /// <summary>Initiative order, highest first. Dead and fled creatures stay in the list but are skipped.</summary>
        public IReadOnlyList<Combatant> Order => _order;

        /// <summary>Turn-order panel: the order without dead or fled creatures.</summary>
        public IEnumerable<Combatant> OrderForDisplay => _order.Where(c => !c.IsRemoved);

        public Combatant Active => !IsActive ? null : _actingMinion ?? (_turnIndex >= 0 ? _order[_turnIndex] : null);

        public IEnumerable<Combatant> Party => Combatants.Where(c => c.Side == CombatSide.Party);

        public IEnumerable<Combatant> Enemies => Combatants.Where(c => c.Side == CombatSide.Enemies);

        /// <summary>XP each party member earned, once the fight is won.</summary>
        public int ExperienceAwarded { get; private set; }

        /// <summary>Party members who earn the XP after a win (everyone not dead).</summary>
        public IReadOnlyList<Combatant> ExperienceEarners { get; private set; } = new List<Combatant>();

        public event Action<Combatant> TurnStarted;

        public event Action<EncounterState> Ended;

        public IEnumerable<Combatant> FoesOf(Combatant combatant) => Combatants.Where(combatant.IsFoeOf);

        public IEnumerable<Combatant> AlliesOf(Combatant combatant) => Combatants.Where(c => c != combatant && c.IsOnTeamOf(combatant));

        /// <summary>B-1: creatures fighting beside the party (AI-controlled, no XP).</summary>
        public IEnumerable<Combatant> Allies => Combatants.Where(c => c.Side == CombatSide.Allies);

        /// <summary>Raised when a new round begins (after the first); a round is 6 seconds of game time.</summary>
        public event Action<int> RoundStarted;

        /// <summary>The party clock in seconds, for elixirs drunk mid-fight (0 when nothing sets it, as in tests).</summary>
        public Func<long> Now { get; set; } = () => 0;

        /// <summary>Puts a timed effect on a combatant (see <see cref="CombatEffect"/>).</summary>
        public void AddEffect(Combatant owner, CombatEffect effect)
        {
            owner.Effects.Add(effect);
            CombatEffects.Begin(owner, effect);
        }

        /// <summary>
        /// Lets every combatant with a matching reaction answer a trigger (one reaction each per round, skipping ones
        /// the player switched off), in initiative order. Stops once the triggering creature is out of the fight.
        /// </summary>
        public ReactionTrigger RaiseReactions(ReactionTrigger trigger)
        {
            if (!IsActive)
            {
                return trigger;
            }

            var reactors = _order.Count > 0 ? _order : Combatants;
            foreach (var reactor in reactors.Where(c => c.CanFight && !c.IsDelaying).ToList())
            {
                foreach (var reaction in CombatReactions.For(reactor).Where(r => r.Kinds.Contains(trigger.Kind)))
                {
                    if (reactor.Creature.Turn.ReactionsRemaining == 0 || !reactor.CanFight)
                    {
                        break;
                    }

                    if (reactor.DisabledReactions.Contains(reaction.Id) || !reaction.CanReact(this, reactor, trigger))
                    {
                        continue;
                    }

                    if (reactor.Creature.TryUse(ActionCost.Reaction))
                    {
                        reaction.React(this, reactor, trigger);
                    }
                }

                if (trigger.ActorStopped)
                {
                    break;
                }
            }

            CheckForEnd();
            return trigger;
        }

        /// <summary>Everyone rolls Perception for initiative; the first creature's turn begins.</summary>
        public void Start(string reason)
        {
            if (State != EncounterState.NotStarted)
            {
                throw new InvalidOperationException("The encounter has already started.");
            }

            _order.AddRange(Initiative.Roll(Combatants, Roller));
            if (PartyActsFirst)
            {
                // The tutorial fight: the party goes first, in its own rolled order; everyone else follows in theirs.
                var rolled = _order.ToList();
                _order.Clear();
                _order.AddRange(rolled.Where(c => c.Side == CombatSide.Party).Concat(rolled.Where(c => c.Side != CombatSide.Party)));
            }

            foreach (var combatant in Combatants)
            {
                // Allies' reactions get a chance before someone falls (Responsive Recovery).
                var falling = combatant;
                combatant.Creature.BeforeFalling = _ =>
                {
                    RaiseReactions(new ReactionTrigger(ReactionTriggerKind.AllyFalling, falling, falling));
                    DriveOff(falling);
                };
            }

            State = EncounterState.Active;
            Round = 1;
            Log.Add($"Combat! {reason}" + (PartyActsFirst ? " (Your party acts first in this first fight.)" : string.Empty), _order.Select(c => $"{c.Name}: initiative {c.Initiative} = d20 ({c.InitiativeRoll.NaturalRoll}) {c.InitiativeRoll.TotalModifier:+0;-0} {InitiativeName(c)}").ToArray());
            foreach (var line in (BeforeFirstTurn?.Invoke(this) ?? Enumerable.Empty<string>()).Concat(OpeningLines))
            {
                Log.Add(line);
            }

            _turnIndex = -1;
            AdvanceToNextTurn();
        }

        /// <summary>
        /// BB-2: a creature the story needs alive (<see cref="Combatant.EscapesDeath"/>) doesn't fall: at 0 Hit Points
        /// it breaks off with 1 Hit Point and is out of the fight, as if it had fled.
        /// </summary>
        private void DriveOff(Combatant falling)
        {
            if (!falling.EscapesDeath || falling.HasFled || falling.Creature.HitPoints > 0)
            {
                return;
            }

            falling.Creature.Heal(1);
            falling.IsFleeing = true;
            falling.HasFled = true;
            Log.Add($"{falling.Name} is beaten, breaks off and gets away into the dark.");
            Log.Float(falling, "Fled!");
        }

        /// <summary>BB-2: lines a set-piece fight puts in the log as it opens (its special rule), after the initiative line.</summary>
        public List<string> OpeningLines { get; } = new List<string>();

        /// <summary>BB-2: raised when a creature's turn ends, before the fight checks whether it is over.</summary>
        public event Action<Combatant> TurnEnded;

        /// <summary>P-2 (owner choice): a new game's first fight is a tutorial, so the party acts first whatever it rolls.</summary>
        public bool PartyActsFirst { get; set; }

        /// <summary>Runs after initiative and before the first turn (exploration: Defend raises shields). Returns log lines.</summary>
        public Func<Encounter, IEnumerable<string>> BeforeFirstTurn { get; set; }

        /// <summary>
        /// The flat check DC to target a creature because of how the actor perceives it (dim light: concealed, DC 5;
        /// darkness: hidden, DC 11), or 0. Set by the scene, which knows the light; null means everyone is seen clearly.
        /// </summary>
        public Func<Combatant, Combatant, int> SightFlatCheckDc { get; set; }

        /// <summary>Creatures that have already made an aura's save (immune to it for the fight).</summary>
        public ISet<(Combatant Source, Data.AbilityData Ability, Combatant Target)> AuraImmunity { get; } = new HashSet<(Combatant, Data.AbilityData, Combatant)>();

        /// <summary>The auras each creature was inside after its last action (to notice it walking into one).</summary>
        public Dictionary<Combatant, ISet<(Combatant Source, Data.AbilityData Ability)>> AurasInside { get; } = new Dictionary<Combatant, ISet<(Combatant, Data.AbilityData)>>();

        /// <summary>Who is hidden from or undetected by whom (Hide, Sneak, Seek, Avoid Notice).</summary>
        public Detection Detection { get; } = new Detection();

        private static string InitiativeName(Combatant c)
        {
            return c.InitiativeStatistic == null ? "Perception" : Rules.Statistics.StandardStatistics.Get(c.InitiativeStatistic).DisplayName;
        }

        /// <summary>Uses an action for the creature whose turn it is. Returns null and logs nothing if it can't.</summary>
        public ActionOutcome Perform(ICombatAction action, ActionTarget target, out string whyNot)
        {
            var actor = Active;
            whyNot = actor == null ? "It's nobody's turn." : action.WhyNot(this, actor, target);
            if (whyNot != null)
            {
                return null;
            }

            whyNot = ConditionBlock(action, actor);
            if (whyNot != null)
            {
                return null;
            }

            var cost = action.Cost(this, actor, target);
            if (cost > actor.Creature.Turn.ActionsRemaining)
            {
                whyNot = $"Needs {cost} action(s); {actor.Creature.Turn.ActionsRemaining} left.";
                return null;
            }

            if (!actor.Creature.TryUse(cost == 0 ? ActionCost.Free : ActionCost.OfActions(cost)))
            {
                whyNot = $"{actor.Name} can't act.";
                return null;
            }

            _actedThisTurn = true;
            var pending = actor.PendingStride;

            // Anything but Hide, Sneak or Step gives a hidden creature away: just before it acts, or after a Strike lands.
            var reveals = !Actions.Stealth.KeepsHidden(action);
            if (reveals && !Actions.Stealth.RevealsAfter(action))
            {
                Detection.Reveal(actor);
            }

            var outcome = FailedFlatCheck(action, actor, target) ?? action.Execute(this, actor, target);
            if (reveals)
            {
                Detection.Reveal(actor);
            }

            Actions.Stealth.Recheck(this);
            if (actor.PendingStride == pending)
            {
                // A free Stride has to come right after the action that granted it.
                actor.PendingStride = null;
            }

            if (outcome.MovedTo.HasValue)
            {
                // A grappler who moves away lets go.
                Actions.Grapples.ReleaseAllHeldBy(this, actor);
            }

            SpellWards.AfterHostile(this, action, actor, target);
            Spells.SpellZones.AfterAction(this, actor, action);
            Ai.Minions.Banish(this);
            CreatureHooks.AfterAction(this, actor);
            CheckForEnd();
            return outcome;
        }

        /// <summary>
        /// What the actor's conditions forbid, or null: paralyzed allows only Recall Knowledge and purely mental
        /// actions; fleeing allows only move actions and Escape; restrained allows no attack or manipulate actions
        /// except Escape. The HUD asks this too, to grey out buttons.
        /// </summary>
        public static string ConditionBlock(ICombatAction action, Combatant actor)
        {
            var conditions = actor.Creature.Conditions;
            if (conditions.OnlyMentalActions && !Actions.ActionTraits.IsPurelyMental(action))
            {
                return $"{actor.Name} is paralyzed: only Recall Knowledge or a purely mental action.";
            }

            if (conditions.MustFlee && !(action is Actions.EscapeAction) && !Actions.ActionTraits.IsMove(action))
            {
                return $"{actor.Name} is fleeing: every action has to go to getting away.";
            }

            if (action is Actions.EscapeAction || !conditions.BlocksAttackAndManipulate)
            {
                return null;
            }

            return Actions.ActionTraits.IsAttack(action) || Actions.ActionTraits.IsManipulate(action) ? $"{actor.Name} is restrained: only Escape will work." : null;
        }

        /// <summary>
        /// The flat checks some conditions put on an action, rolled after the actions are spent: grabbed (DC 5) for a
        /// manipulate action, and dazzled (DC 5) or blinded (DC 11) to target another creature. On a failure the
        /// actions are lost (an attack still counts toward the multiple attack penalty) and this returns the outcome.
        /// </summary>
        private ActionOutcome FailedFlatCheck(ICombatAction action, Combatant actor, ActionTarget target)
        {
            var conditions = actor.Creature.Conditions;
            if (Actions.ActionTraits.IsManipulate(action) && conditions.ManipulateFlatCheckDc > 0)
            {
                var flat = Rules.Checks.Check.Flat(Roller, conditions.ManipulateFlatCheckDc, actor.Creature, "the flat check to manipulate");
                if (!flat.Degree.IsSuccess())
                {
                    return Fumbled(action, actor, $"{actor.Name} fumbles the {action.Name} while held.", flat);
                }
            }

            var foe = target.Creature;
            var turnedAside = SpellWards.SanctuaryStops(this, action, actor, foe);
            if (turnedAside != null)
            {
                return Fumbled(action, actor, turnedAside, null);
            }

            // Sure Strike: this attack ignores the flat checks for a concealed or hidden target.
            if (Actions.ActionTraits.IsAttack(action) && actor.Effects.Any(e => e.IgnoresConcealment))
            {
                return null;
            }

            var sightDc = foe != null && foe != actor && SightFlatCheckDc != null && !(action is Actions.IIgnoresConcealment) ? SightFlatCheckDc(actor, foe) : 0;
            var wrongSpot = false;
            var detectionDc = foe != null && foe != actor ? Detection.TargetingDc(actor, foe, out wrongSpot) : 0;
            if (wrongSpot)
            {
                // Guessing where an undetected creature is: the guess was wrong (the check is secret, so nothing more is said).
                return Fumbled(action, actor, $"{actor.Name}'s {action.Name} finds nothing there.", null);
            }

            var ignores = action is Actions.IIgnoresConcealment;
            var ownDc = foe != null && foe != actor ? TargetConcealmentDc(actor, foe, ignores) : 0;
            var zoneDc = foe != null && foe != actor ? Spells.SpellZones.TargetingDc(this, actor, foe) : 0;
            ownDc = Math.Max(ownDc, ignores && zoneDc < Detection.HiddenFlatCheckDc ? 0 : zoneDc);
            // FF-16: fog and rain conceal distant creatures.
            var weatherDc = foe != null && foe != actor && !ignores ? Weather?.TargetingDc(actor, foe) ?? 0 : 0;
            var targetingDc = Math.Max(Math.Max(Math.Max(conditions.TargetingFlatCheckDc, ownDc), Math.Max(sightDc, detectionDc)), weatherDc);
            if (foe != null && foe != actor && targetingDc > 0)
            {
                var flat = Rules.Checks.Check.Flat(Roller, targetingDc, actor.Creature, "the flat check to target");
                if (!flat.Degree.IsSuccess())
                {
                    return Fumbled(action, actor, $"{actor.Name} can't make out {foe.Name}: the {action.Name} goes astray.", flat);
                }
            }

            return null;
        }

        /// <summary>
        /// The flat check from the target's own conditions: concealed (5) or invisible (11). Someone who can see the
        /// invisible (See the Unseen) treats an invisible creature as concealed instead.
        /// </summary>
        public const int ConcealedFlatCheckDc = 5;

        /// <summary>Lingering spell areas (Grease, Mist, Darkness) in this fight.</summary>
        public List<Spells.SpellZone> Zones { get; } = new List<Spells.SpellZone>();

        /// <summary>A-3: the level's difficult terrain (rubble, mud, undergrowth), set by the scene.</summary>
        public List<TerrainArea> TerrainAreas { get; } = new List<TerrainArea>();

        /// <summary>FF-16: the things in the fight that can be used (barrels, lamps, stalls...), set by the scene.</summary>
        public List<CombatProp> Props { get; } = new List<CombatProp>();

        /// <summary>FF-16: the weather the fight is in (clear and still when the scene sets none).</summary>
        public CombatWeather Weather { get; set; } = new CombatWeather();

        public static int TargetConcealmentDc(Combatant observer, Combatant target, bool ignoresConcealment = false)
        {
            var dc = target.Creature.Conditions.TargetedFlatCheckDc;
            if (dc >= Detection.HiddenFlatCheckDc && SeesInvisible(observer))
            {
                dc = ConcealedFlatCheckDc;
            }

            return ignoresConcealment && dc < Detection.HiddenFlatCheckDc ? 0 : dc;
        }

        /// <summary>The attacker is invisible to the target (or hidden from it), so the target is off-guard to it.</summary>
        public bool IsUnseenBy(Combatant attacker, Combatant target)
        {
            return Detection.IsUnseenBy(attacker, target)
                || (attacker.Creature.Conditions.Has(Rules.Conditions.ConditionCatalog.Invisible) && !SeesInvisible(target));
        }

        /// <summary>A spell lets this creature see invisible things (See the Unseen).</summary>
        public static bool SeesInvisible(Combatant observer) => observer != null && observer.Effects.Any(e => e.Kind == CombatEffectKind.SeeInvisible);

        private ActionOutcome Fumbled(ICombatAction action, Combatant actor, string summary, Rules.Checks.CheckResult flat)
        {
            if (Actions.ActionTraits.IsAttack(action))
            {
                actor.Creature.Turn.RecordAttack();
            }

            if (flat != null)
            {
                Log.Add(summary, $"Flat check: d20 ({flat.NaturalRoll}) vs DC {flat.Dc}: {CombatLog.DescribeFlatDegree(flat.Degree)}");
            }
            else
            {
                Log.Add(summary);
            }

            Log.Float(actor, "Fumbled", FloatingTextKind.Miss);
            return new ActionOutcome(summary);
        }

        public ActionOutcome Perform(ICombatAction action, ActionTarget target) => Perform(action, target, out _);

        /// <summary>Ends the active creature's turn and starts the next one.</summary>
        public void EndTurn()
        {
            var actor = Active;
            if (actor == null)
            {
                return;
            }

            // A turn taken after Delaying already had its persistent damage when the creature Delayed.
            var report = actor.Creature.EndTurn(Roller, persistentDamage: !_delayedTurn.Remove(actor));
            CombatEffects.Tick(Combatants, actor, atStart: false);
            LogPersistent(actor, report);
            ClassMoves.OnTurnEnded(this, actor);

            // A round passes for a creature's afflictions at the end of its turn. Party members' afflictions follow
            // the party clock instead (it moves 6 seconds a round in a fight), so they aren't counted twice.
            if (actor.HeroPoints == null && !actor.IsPlayerControlled)
            {
                foreach (var line in actor.Creature.Afflictions.Advance(Rules.Afflictions.GameTime.SecondsPerRound, Roller))
                {
                    Log.Add(line);
                }
            }

            if (actor.IsFleeing && actor.CanFight)
            {
                actor.HasFled = true;
                Log.Add($"{actor.Name} flees the fight!");
                Log.Float(actor, "Fled!");
            }

            CreatureHooks.AfterAction(this, actor);
            TurnEnded?.Invoke(actor);
            CheckForEnd();
            if (IsActive && !ReturnFromDelay())
            {
                AdvanceToNextTurn();
            }
        }

        private void LogPersistent(Combatant actor, Rules.Creatures.TurnEndReport report)
        {
            foreach (var tick in report.PersistentDamage)
            {
                Log.Add($"{actor.Name} takes {tick.DamageTaken} persistent {tick.DamageType} damage.");
            }
        }

        /// <summary>A-3: creatures out of the order for now, Delaying.</summary>
        public IEnumerable<Combatant> Delaying => _order.Where(c => c.IsDelaying && !c.IsRemoved);

        /// <summary>A-3: those Delaying who've asked to act after the current turn.</summary>
        public IReadOnlyList<Combatant> ReturningAfterThisTurn => _returning;

        /// <summary>
        /// Why the active creature can't Delay, or null. Delay is a free action whose trigger is the start of your
        /// turn, so it has to come before anything else; a fleeing creature can't Delay (Player Core).
        /// </summary>
        public string WhyCantDelay(Combatant actor)
        {
            if (actor == null || actor != Active || _actingMinion != null)
            {
                return "You can only Delay at the start of your own turn.";
            }

            if (_actedThisTurn || _delayedTurn.Contains(actor))
            {
                return "Delay has to be the first thing you do on your turn.";
            }

            if (actor.Creature.Conditions.MustFlee)
            {
                return $"{actor.Name} is fleeing and can't Delay.";
            }

            return actor.CanFight ? null : $"{actor.Name} can't act.";
        }

        /// <summary>
        /// A-3: the active creature Delays (Player Core, Remaster): it steps out of the initiative order and can come
        /// back after any later turn ends, taking the rest of this turn then; its place in the order moves there for good.
        /// Persistent damage and other harm due at the start or end of its turn happen now, and good effects that would
        /// have ended during this turn end now. Until it returns it can't use reactions. If a whole round goes by, the
        /// delayed turn is lost and its next turn starts as normal in its old place.
        /// </summary>
        public bool Delay(out string whyNot)
        {
            var actor = Active;
            whyNot = WhyCantDelay(actor);
            if (whyNot != null)
            {
                return false;
            }

            LogPersistent(actor, actor.Creature.PersistentDamageOnly(Roller));
            CombatEffects.EndBeneficialEndingThisTurn(Combatants, actor);
            _delayedTurn.Add(actor);
            actor.IsDelaying = true;
            Log.Add($"{actor.Name} delays.");
            CheckForEnd();
            if (IsActive && actor.CanFight == false)
            {
                actor.IsDelaying = false;
            }

            if (IsActive)
            {
                AdvanceToNextTurn();
            }

            return true;
        }

        /// <summary>A-3: asks for a Delaying creature to act once the current turn ends (or cancels the request).</summary>
        public string ReturnAfterThisTurn(Combatant combatant, bool wanted = true)
        {
            if (combatant == null || !combatant.IsDelaying)
            {
                return "Only a creature that is Delaying can return.";
            }

            _returning.Remove(combatant);
            if (wanted)
            {
                _returning.Add(combatant);
            }

            return null;
        }

        /// <summary>
        /// After a turn ends: the first Delaying creature that asked to come back takes its turn now (others wait for the
        /// next turn to end). Its place in the order moves here for good, after the creature whose turn just ended.
        /// </summary>
        private bool ReturnFromDelay()
        {
            var back = _returning.FirstOrDefault(c => c.IsDelaying && c.CanFight);
            _returning.RemoveAll(c => !c.IsDelaying || !c.CanFight);
            if (back == null)
            {
                return false;
            }

            _returning.Remove(back);
            var from = _order.IndexOf(back);
            _order.RemoveAt(from);
            if (from <= _turnIndex)
            {
                _turnIndex--;
            }

            var after = _turnIndex >= 0 && _turnIndex < _order.Count ? _order[_turnIndex] : null;
            _turnIndex++;
            _order.Insert(_turnIndex, back);
            back.IsDelaying = false;
            Log.Add(after != null ? $"{back.Name} stops delaying and acts after {after.Name}." : $"{back.Name} stops delaying and acts.");

            // The delayed turn carries on: the actions it began with, its start-of-turn effects already done.
            _actedThisTurn = false;
            TurnStarted?.Invoke(back);
            return true;
        }

        /// <summary>Re-checks whether one side is out (also called after every action).</summary>
        public void CheckForEnd()
        {
            if (!IsActive)
            {
                return;
            }

            // Q-8: a sleeping or stunned enemy keeps the fight going; the party side still loses once nobody can act.
            if (!Enemies.Any(e => e.InTheFight))
            {
                Finish(EncounterState.Victory);
            }
            else if (!Party.Any(p => p.CanFight))
            {
                Finish(EncounterState.Defeat);
            }
        }

        private void AdvanceToNextTurn()
        {
            for (var tries = 0; tries < _order.Count * 2 && IsActive; tries++)
            {
                _turnIndex++;
                if (_turnIndex >= _order.Count)
                {
                    _turnIndex = 0;
                    Round++;
                    Log.Add($"Round {Round}");
                    RoundStarted?.Invoke(Round);
                }

                var next = _order[_turnIndex];
                if (next.IsRemoved)
                {
                    continue;
                }

                if (next.IsDelaying)
                {
                    // A whole round went by: the delayed turn is lost and this one starts as normal.
                    next.IsDelaying = false;
                    _returning.Remove(next);
                    _delayedTurn.Remove(next);
                    Log.Add($"{next.Name} waited a whole round; the delayed turn is lost.");
                }

                BeginTurn(next);
                if (!IsActive)
                {
                    return;
                }

                if (next.CanFight)
                {
                    TurnStarted?.Invoke(next);
                    return;
                }

                // Unconscious or dying creatures still get their turn (for the recovery check) but can't act.
                next.Creature.EndTurn(Roller);
            }
        }

        private void BeginTurn(Combatant actor)
        {
            _actedThisTurn = false;
            CombatEffects.Tick(Combatants, actor, atStart: true);
            actor.ShieldRaised = false;
            actor.UsedFlourish = false;
            actor.TurnUses.Clear();
            actor.TurnStrikes.Clear();
            actor.EscapeFumbled = false;
            actor.PendingStride = null;
            var dyingBefore = actor.Creature.Conditions.ValueOf(Rules.Conditions.ConditionCatalog.Dying);
            var report = actor.Creature.StartTurn(Roller);
            if (report.RecoveryCheck != null)
            {
                var dyingAfter = actor.Creature.Conditions.ValueOf(Rules.Conditions.ConditionCatalog.Dying);
                var result = actor.Creature.IsDead ? "dies." : dyingAfter == 0 ? "stabilizes (still unconscious)." : $"is now dying {dyingAfter}.";
                Log.Add($"{actor.Name} makes a recovery check and {result}", $"Flat check: d20 ({report.RecoveryCheck.NaturalRoll}) vs DC {report.RecoveryCheck.Dc} (10 + dying {dyingBefore}): {CombatLog.DescribeDegree(report.RecoveryCheck.Degree)}");
                Log.Float(actor, actor.Creature.IsDead ? "Dead" : dyingAfter == 0 ? "Stable" : $"Dying {dyingAfter}");
                CheckForEnd();
            }
            else if (actor.CanFight)
            {
                Log.Add($"{actor.Name}'s turn.");
                CreatureHooks.StartOfTurn(this, actor);
                CheckForEnd();
            }
        }

        private void Finish(EncounterState state)
        {
            State = state;
            if (state == EncounterState.Victory)
            {
                AwardExperience();
                TendToTheFallen();
                Log.Add($"Victory! Each party member earns {ExperienceAwarded} XP.");
            }
            else
            {
                Log.Add("Defeat. The whole party is down.");
            }

            Ended?.Invoke(state);
        }

        /// <summary>
        /// XP for every enemy beaten or driven off, by its level against the party's. The encounter only works the
        /// amount out: the party state gives it to each surviving member, because levelling up waits for the player.
        /// </summary>
        private void AwardExperience()
        {
            var partyLevel = Math.Max(1, (int)Math.Round(Party.Average(p => p.Creature.Level)));
            ExperienceAwarded = Enemies.Sum(e => ExperienceRules.CreatureXp(e.ExperienceLevel ?? e.Creature.Level, partyLevel));
            ExperienceEarners = Party.Where(p => !p.Creature.IsDead).ToList();
        }

        /// <summary>
        /// After a win the party has time to tend the fallen: anyone still dying is stabilized and anyone at 0 HP comes
        /// round with 1 HP (a stable creature at 0 HP wakes with 1 HP given time). Real healing is Treat Wounds, resting
        /// and potions, from the character sheet and inventory.
        /// </summary>
        private void TendToTheFallen()
        {
            foreach (var member in Party.Where(p => !p.Creature.IsDead && p.Creature.HitPoints == 0))
            {
                member.Creature.LoseDying();
                member.Creature.Heal(1);
                member.Creature.Conditions.Remove(Rules.Conditions.ConditionCatalog.Prone);
                Log.Add($"{member.Name} is patched up and back on their feet with 1 HP.");
            }
        }
    }
}
