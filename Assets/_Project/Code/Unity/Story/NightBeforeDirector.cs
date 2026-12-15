using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Ai;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.Unity.Combat;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Session;
using UnityEngine;

namespace Crpg.Unity.Story
{
    /// <summary>
    /// BB-2: stages "The Night Before" in Silverdell (Lady Thorne's manor yard). The rules are plain C#
    /// (<see cref="NightBefore"/>, <see cref="RaidTargets"/>); this shows the right figures, starts the fight and
    /// writes down what was lost. The scene builder places it with the encounter's figures under
    /// <see cref="marker"/> and the witness spots under <see cref="spots"/>, all hidden until the night comes.
    /// </summary>
    public sealed class NightBeforeDirector : MonoBehaviour
    {
        public const string AfterNode = "NightBefore_After";
        public const string FightReason = "The riders come over the wall.";

        public static NightBeforeDirector Instance { get; private set; }

        [SerializeField, Tooltip("The dormant encounter.night-before marker: raiders and allies are its figures.")]
        private EncounterMarker marker;

        [SerializeField, Tooltip("Parent of the witness spots and the chest (NightBeforeSpot children).")]
        private Transform spots;

        [SerializeField, Tooltip("CC-0b: the yard's barricades and dropped torches (no colliders): shown with the yard, hidden with it. May be empty.")]
        private GameObject dressing;

        /// <summary>CC-0b: what only dresses the yard for the night (barricades, torches). Nothing in it blocks or is fought over.</summary>
        public GameObject Dressing
        {
            get => dressing;
            set => dressing = value;
        }

        public EncounterMarker Marker
        {
            get => marker;
            set => marker = value;
        }

        public Transform Spots
        {
            get => spots;
            set => spots = value;
        }

        /// <summary>Who is in the yard tonight (null until the night begins).</summary>
        public NightBeforeRoster Roster { get; private set; }

        /// <summary>The witnesses and the chest in the fight being fought (null outside it).</summary>
        public RaidTargets Targets { get; private set; }

        private CombatController _combat;
        private bool _fightRequested;
        private bool _resumeChecked;
        private IEnemyBrain _brainBefore;
        private PartyState _checkedFor;
        private string _restArea;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            // Nothing of the night shows until it comes.
            foreach (var spot in AllSpots())
            {
                spot.gameObject.SetActive(false);
            }

            ShowDressing(false);
        }

        private void ShowDressing(bool show)
        {
            if (dressing != null)
            {
                dressing.SetActive(show);
            }
        }

        private void OnDestroy()
        {
            Unhook();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Called by the story director after a completed rest. True if the riders come tonight: the scene is queued
        /// and the night's dream and notes wait for another night.
        /// </summary>
        public static bool TryStart(PartyState party, string areaId)
        {
            if (Instance == null || party == null || StoryDirector.Instance == null || !NightBefore.IsDue(party, areaId))
            {
                return false;
            }

            NightBefore.Start(party);
            Instance._restArea = areaId;
            StoryDirector.Instance.Queue(NightBefore.Settings(party).StartNode);
            return true;
        }

        private void Update()
        {
            var party = GameSession.PartyForScene();
            if (party == null)
            {
                return;
            }

            if (party != _checkedFor)
            {
                _checkedFor = party;
                _resumeChecked = false;
            }

            // A save made after the riders came, or a lost fight loaded again: the scene is still owed.
            if (!_resumeChecked && StoryDirector.Instance != null)
            {
                _resumeChecked = true;
                if (NightBefore.IsPending(party) && StoryDirector.Instance.PendingCount == 0)
                {
                    StoryDirector.Instance.Queue(NightBefore.Settings(party).StartNode);
                }
            }

            if (_fightRequested && !DialogueController.IsAnyOpen)
            {
                _fightRequested = false;
                StartTheFight(party);
            }
        }

        // ---- The yard ----

        /// <summary>The <c>night_before_begin</c> command: the earned allies and the secured witnesses appear. Raiders stay hidden.</summary>
        public void SetTheYard(NightBeforeRoster roster)
        {
            Roster = roster;
            if (roster == null)
            {
                return;
            }

            ShowFigures(roster.AllyGroups.SelectMany(g => g.Creatures), CombatSide.Allies);
            foreach (var spot in AllSpots())
            {
                spot.gameObject.SetActive(roster.HasTarget(spot.TargetId));
            }

            ShowDressing(true);
        }

        /// <summary>The <c>night_before_open_door</c> command: everything of the night leaves the yard, and it is over.</summary>
        public void ClearTheYard()
        {
            HideTheYard();
            AfterTheNight(GameSession.PartyForScene());
        }

        /// <summary>
        /// The night is settled: whatever the rest would have left in the pack is left now (BB-1's unsigned note comes
        /// after the first rest in Silverdell, and this was it). Its scene plays after the night's own.
        /// </summary>
        private void AfterTheNight(PartyState party)
        {
            var settings = NightBefore.Settings(party);
            if (settings == null || StoryDirector.Instance == null)
            {
                return;
            }

            // After a load the rest's area is forgotten; the riders only ever come for a rest in one of these.
            StoryDirector.Instance.LeaveRestNotes(_restArea ?? settings.Areas.FirstOrDefault());
        }

        private void HideTheYard()
        {
            ShowDressing(false);
            foreach (var spot in AllSpots())
            {
                spot.gameObject.SetActive(false);
            }

            if (marker == null)
            {
                return;
            }

            foreach (var figure in marker.PlannedFigures.Where(f => f != null))
            {
                figure.gameObject.SetActive(false);
            }
        }

        /// <summary>The <c>night_before_fight</c> command: the fight starts once the conversation closes.</summary>
        public void RequestFight() => _fightRequested = true;

        private void StartTheFight(PartyState party)
        {
            _combat = FindAnyObjectByType<CombatController>();
            var settings = NightBefore.Settings(party);
            if (_combat == null || marker == null || settings == null || _combat.InCombat)
            {
                Debug.LogWarning("The night before can't start its fight here.");
                return;
            }

            if (Roster == null)
            {
                SetTheYard(NightBefore.Roster(party));
            }

            marker.Dormant = false;
            ShowFigures(Roster.Enemies, CombatSide.Enemies);
            Unhook();
            _combat.CombatStarted += OnCombatStarted;
            _combat.CombatEnded += OnCombatEnded;
            _combat.StartCombat(FightReason, marker);
        }

        /// <summary>Shows one planned figure of the side for each creature ID listed, and hides the side's others.</summary>
        private void ShowFigures(IEnumerable<string> creatureIds, CombatSide side)
        {
            if (marker == null)
            {
                return;
            }

            var wanted = creatureIds.ToList();
            foreach (var figure in marker.PlannedFigures.Where(f => f != null && f.Side == side))
            {
                var show = wanted.Remove(figure.ContentId);
                figure.gameObject.SetActive(show);
            }

            if (wanted.Count > 0)
            {
                Debug.LogWarning($"The night before has no figure for {string.Join(", ", wanted)}.");
            }
        }

        private IEnumerable<NightBeforeSpot> AllSpots() =>
            spots != null ? spots.GetComponentsInChildren<NightBeforeSpot>(true) : Enumerable.Empty<NightBeforeSpot>();

        // ---- The fight ----

        private void OnCombatStarted()
        {
            var party = GameSession.PartyForScene();
            var settings = NightBefore.Settings(party);
            var encounter = _combat.Encounter;
            if (settings == null || encounter == null || _combat.FightingEncounterId != settings.EncounterId)
            {
                return;
            }

            var standing = AllSpots().Where(s => s.gameObject.activeInHierarchy).ToList();
            var byId = settings.Targets.ToDictionary(t => t.Id);
            Targets = new RaidTargets(
                standing.Where(s => byId.ContainsKey(s.TargetId)).Select(s => new RaidTarget(s.TargetId, byId[s.TargetId].Name, _combat.Terrain.ToFeet(s.transform.position), byId[s.TargetId].IsWitness)),
                settings.TakeFeet,
                settings.GuardFeet);
            Targets.Attach(encounter);
            // Raised on the engine's step: the figure goes when the main thread next runs.
            Targets.TargetTaken += (target, _) => _combat.Stepper.OnMainThread(() => Hide(target.Id));
            _brainBefore = _combat.Brain;
            _combat.Brain = new RaidBrain(_brainBefore, Targets, settings.SnatcherIds);

            var leader = encounter.Combatants.FirstOrDefault(c => c.Side == CombatSide.Enemies && c.StatBlock != null && c.StatBlock.Id == Roster.LeaderId);
            if (leader != null)
            {
                // He must live to see C1 and the council: beaten, he gets away.
                leader.EscapesDeath = true;
            }

            if (Targets.All.Count > 0 && !string.IsNullOrEmpty(settings.RuleLine))
            {
                encounter.OpeningLines.Add(settings.RuleLine);
            }

            var barker = party.Members.FirstOrDefault(m => m.Build.CompanionId == settings.BarkCompanionId);
            if (barker != null && leader != null && Roster.LeaderId == settings.LeaderId && !string.IsNullOrEmpty(settings.BarkLine))
            {
                // Wren's one bark when she sees him: in the log, and where the player will see it at once.
                encounter.OpeningLines.Add(settings.BarkLine);
                StoryMessages.Post(settings.BarkLine);
            }
        }

        private void OnCombatEnded(EncounterState state)
        {
            var party = GameSession.PartyForScene();
            var taken = Targets?.Taken.Select(t => t.Id).ToList() ?? new List<string>();
            Unhook();
            if (state != EncounterState.Victory || party == null)
            {
                // A lost fight is loaded again from the autosave; the scene is still owed there.
                return;
            }

            NightBefore.Record(party, taken);
            ShowDressing(false);
            foreach (var spot in AllSpots())
            {
                spot.gameObject.SetActive(false);
            }

            if (StoryDirector.Instance != null)
            {
                StoryDirector.Instance.Queue(AfterNode);
            }

            AfterTheNight(party);
        }

        private void Hide(string targetId)
        {
            foreach (var spot in AllSpots().Where(s => s.TargetId == targetId))
            {
                spot.gameObject.SetActive(false);
            }
        }

        private void Unhook()
        {
            if (_combat != null)
            {
                _combat.CombatStarted -= OnCombatStarted;
                _combat.CombatEnded -= OnCombatEnded;
                if (_brainBefore != null)
                {
                    _combat.Brain = _brainBefore;
                    _brainBefore = null;
                }
            }

            Targets = null;
        }
    }
}
