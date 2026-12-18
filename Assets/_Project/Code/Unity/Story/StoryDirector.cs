using System.Linq;
using System.Collections.Generic;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.Unity.Combat;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Exploration;
using Crpg.Unity.Session;
using UnityEngine;

namespace Crpg.Unity.Story
{
    /// <summary>
    /// M5 scene glue for the story systems: posts quest updates as toasts, plays a companion's confrontation when
    /// their approval falls far enough, plays a dream after a completed rest, raises suspicion for each day in town
    /// with the Mark showing, and refreshes the party figures when companions join, leave or swap.
    /// Conversations queue up: each starts once nothing else is being said.
    /// </summary>
    public sealed class StoryDirector : MonoBehaviour
    {
        /// <summary>The Yarn node a companion's confrontation plays from: "&lt;ShortName&gt;_Confrontation".</summary>
        public const string ConfrontationSuffix = "_Confrontation";

        private readonly Queue<(string node, bool dream)> _pending = new Queue<(string, bool)>();
        private PartyState _party;
        private int _lastDay;
        private int _lastRoster = -1;
        private string _lastArea;
        private float _nextBanterCheck;

        public static StoryDirector Instance { get; private set; }

        /// <summary>T-7: companion banter plays (on by default). The scripted PlayMode tests switch it off so a chance
        /// exchange can't stand in for the scene they wait for; the banter tests switch it back on.</summary>
        public static bool BanterOn { get; set; } = true;

        /// <summary>The last dream started (tests and screenshots look at it).</summary>
        public string LastDream { get; private set; }

        public int PendingCount => _pending.Count;

        /// <summary>T-5: an encounter Yarn asked to fight (<c>fight</c>); it starts once the conversation closes.</summary>
        public string PendingFight { get; set; }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            Unbind();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            var party = GameSession.PartyForScene();
            if (party != _party)
            {
                Bind(party);
            }

            if (_party == null)
            {
                return;
            }

            // Companions joined, left or swapped: the figures follow (out of combat only).
            var roster = Roster(_party);
            if (roster != _lastRoster)
            {
                var combat = FindAnyObjectByType<CombatController>();
                if (combat == null || !combat.InCombat)
                {
                    _lastRoster = roster;
                    if (combat != null)
                    {
                        combat.RefreshPartyFigures();
                    }
                }
            }

            if (!string.IsNullOrEmpty(PendingFight) && !DialogueController.IsAnyOpen)
            {
                var id = PendingFight;
                PendingFight = null;
                var marker = FindObjectsByType<EncounterMarker>(FindObjectsInactive.Exclude).FirstOrDefault(m => m.EncounterId == id);
                var combat = FindAnyObjectByType<CombatController>();
                if (marker != null && combat != null)
                {
                    combat.StartCombat("Steel comes out.", marker);
                }
                else
                {
                    Debug.LogWarning($"No encounter {id} to fight in this scene.");
                }
            }

            if (BanterOn && _pending.Count == 0 && !DialogueController.IsAnyOpen && Time.unscaledTime >= _nextBanterCheck)
            {
                _nextBanterCheck = Time.unscaledTime + 0.5f;
                TryBanter();
            }

            if (_pending.Count > 0 && !DialogueController.IsAnyOpen)
            {
                var combat = FindAnyObjectByType<CombatController>();
                var controller = FindAnyObjectByType<DialogueController>();
                if (controller != null && (combat == null || !combat.InCombat))
                {
                    var (node, dream) = _pending.Dequeue();
                    if (dream)
                    {
                        LastDream = node;
                        controller.StartDream(node);
                    }
                    else
                    {
                        controller.StartConversation(node, null);
                    }
                }
            }
        }

        /// <summary>Queues a conversation (a dream when <paramref name="dream"/>) to start when the way is clear.</summary>
        public void Queue(string node, bool dream = false) => _pending.Enqueue((node, dream));

        /// <summary>U-1: the Yarn node "Talk" opens for this party member, or null when they have nothing to say.</summary>
        public static string TalkNodeFor(PartyState party, PartyMember member)
        {
            var id = member?.Build.CompanionId;
            return id != null && party != null && party.Registry.TryGet<CompanionData>(id, out var companion) && !string.IsNullOrEmpty(companion.TalkNode)
                ? companion.TalkNode
                : null;
        }

        /// <summary>
        /// U-1: the Talk action on a companion in the party. Opens their current conversation (quest, approval, idle
        /// lines) unless they have none, a fight is on or someone is already talking.
        /// </summary>
        public bool TalkTo(PartyMember member)
        {
            var node = TalkNodeFor(_party, member);
            var combat = FindAnyObjectByType<CombatController>();
            if (node == null || DialogueController.IsAnyOpen || (combat != null && combat.InCombat))
            {
                return false;
            }

            Queue(node);
            return true;
        }

        private static int Roster(PartyState party)
        {
            unchecked
            {
                var hash = party.Members.Count * 31 + party.Camp.Count;
                foreach (var member in party.Members)
                {
                    hash = hash * 17 + member.GetHashCode();
                }

                return hash;
            }
        }

        private void Bind(PartyState party)
        {
            // T-3: a story trigger can queue a scene before this director's first Update picks up the party; that queue
            // belongs to this game, so only a switch from one party to another (a load) throws it away.
            if (_party != null)
            {
                _pending.Clear();
            }

            Unbind();
            _party = party;
            _lastRoster = -1;
            if (_party == null)
            {
                return;
            }

            _lastDay = _party.Clock.Day;
            _party.Quests.Changed += OnQuest;
            _party.Standing.CompanionConfrontation += OnConfrontation;
            _party.Rested += OnRested;
            _party.Clock.Advanced += OnClock;
        }

        private void Unbind()
        {
            if (_party == null)
            {
                return;
            }

            _party.Quests.Changed -= OnQuest;
            _party.Standing.CompanionConfrontation -= OnConfrontation;
            _party.Rested -= OnRested;
            _party.Clock.Advanced -= OnClock;
            _party = null;
        }

        private readonly Crpg.Game.Story.JournalNotices _journalNotices = new Crpg.Game.Story.JournalNotices();

        private void OnQuest(QuestEvent change)
        {
            var name = _party.Registry.Get<QuestData>(change.QuestId).Name;
            var plain = change.Kind != QuestEventKind.Started && change.Kind != QuestEventKind.Completed && change.Kind != QuestEventKind.Failed;
            if (!_journalNotices.ShouldShow(change.QuestId, plain, Time.unscaledTimeAsDouble))
            {
                return;
            }

            switch (change.Kind)
            {
                case QuestEventKind.Started:
                    StoryMessages.Post($"New quest: {name}");
                    break;
                case QuestEventKind.Completed:
                    StoryMessages.Post($"Quest completed: {name}");
                    break;
                case QuestEventKind.Failed:
                    StoryMessages.Post($"Quest failed: {name}");
                    break;
                default:
                    StoryMessages.Post($"Journal updated: {name}");
                    break;
            }
        }

        private void OnConfrontation(string companionId)
        {
            var companion = _party.Registry.Get<CompanionData>(companionId);
            var shortName = string.IsNullOrEmpty(companion.ShortName) ? companion.Name : companion.ShortName;
            Queue(shortName + ConfrontationSuffix);
        }

        private void OnRested()
        {
            var exploration = FindAnyObjectByType<ExplorationController>();
            var area = exploration != null && exploration.CurrentArea != null ? exploration.CurrentArea.Id : null;

            // BB-2: the night before the council belongs to Harrow's riders. The dream waits for another night; a paper
            // for the pack is left once the night is settled (NightBeforeDirector calls LeaveRestNotes).
            if (NightBeforeDirector.TryStart(_party, area))
            {
                return;
            }

            QueueRestScene();
            LeaveRestNotes(area);
        }

        /// <summary>BB-1: a paper left in the pack while the party slept (the unsigned note). After the night's own scene.</summary>
        public void LeaveRestNotes(string area)
        {
            if (_party == null)
            {
                return;
            }

            foreach (var note in RestNotes.AfterRest(_party, area))
            {
                StoryMessages.Post(note.Toast);
                if (!string.IsNullOrEmpty(note.Node))
                {
                    Queue(note.Node);
                }
            }
        }

        private void QueueRestScene()
        {
            var dream = Dreams.Pick(_party);
            if (dream != null)
            {
                Dreams.Dreamt(dream, _party);
                Queue(dream.YarnNode, true);
                return;
            }

            // T-7: a quiet night with no dream is a chance for the companions to talk.
            if (BanterOn)
            {
                Play(Banter.Pick(_party, BanterData.RestTrigger));
            }
        }

        /// <summary>T-7: banter on entering a new area, or once its flags come true (out of combat, nothing else queued).</summary>
        private void TryBanter()
        {
            var combat = FindAnyObjectByType<CombatController>();
            if (combat != null && combat.InCombat)
            {
                return;
            }

            var exploration = FindAnyObjectByType<ExplorationController>();
            var area = exploration != null ? exploration.CurrentArea?.Id : null;
            if (area != _lastArea)
            {
                _lastArea = area;
                if (area != null && Play(Banter.Pick(_party, BanterData.AreaTrigger, area)))
                {
                    return;
                }
            }

            Play(Banter.Pick(_party, BanterData.FlagTrigger));
        }

        /// <summary>FF-6: banter for a moment (the party sat down at a fire); false when nobody has anything to say.</summary>
        public bool TryBanter(string trigger) => _party != null && Play(Banter.Pick(_party, trigger));

        private bool Play(BanterData banter)
        {
            if (banter == null)
            {
                return false;
            }

            Banter.Played(banter, _party);
            Debug.Log($"[Story] banter: {banter.Id}");
            Queue(banter.YarnNode);
            return true;
        }

        private void OnClock()
        {
            var day = _party.Clock.Day;
            if (day <= _lastDay)
            {
                return;
            }

            var exploration = FindAnyObjectByType<ExplorationController>();
            var inTown = exploration != null && exploration.CurrentArea != null && exploration.CurrentArea.Town;
            _party.Standing.SuspicionDays(day - _lastDay, _party.MarkVisible, inTown);
            _lastDay = day;
        }
    }
}
