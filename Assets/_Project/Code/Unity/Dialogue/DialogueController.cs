using System;
using Crpg.Game.Dialogue;
using Crpg.Game.Party;
using Crpg.Unity.Session;
using UnityEngine;
using Yarn.Unity;

namespace Crpg.Unity.Dialogue
{
    /// <summary>
    /// Connects Yarn Spinner to the game: owns the dialogue runner, keeps Yarn's variables in the party's save
    /// state, and registers every command and function from <see cref="DialogueBindings"/>. The UI's dialogue panel
    /// is the runner's presenter.
    /// </summary>
    [RequireComponent(typeof(DialogueRunner))]
    public sealed class DialogueController : MonoBehaviour
    {
        private DialogueRunner _runner;
        private PartyVariableStorage _storage;

        /// <summary>The conversation running now, if any (the game locks movement and shortcuts while it runs).</summary>
        public static DialogueController Active { get; private set; }

        public static bool IsAnyOpen => Active != null && Active.IsRunning;

        /// <summary>Z-4: counts conversations as they start, so a hint knows which conversation set it.</summary>
        public static int ConversationNumber { get; private set; }

        public DialogueRunner Runner => _runner;

        public DialogueApi Api { get; private set; }

        public bool IsRunning => _runner != null && _runner.IsDialogueRunning;

        /// <summary>Who the player is talking to (the NPC's name, for the panel when a line has no speaker).</summary>
        public string Partner { get; private set; }

        /// <summary>Raised when a conversation starts and when it ends.</summary>
        public event Action<bool> RunningChanged;

        private void Awake()
        {
            _runner = GetComponent<DialogueRunner>();
            _storage = GetComponent<PartyVariableStorage>();
            if (_storage == null)
            {
                _storage = gameObject.AddComponent<PartyVariableStorage>();
            }

            _runner.VariableStorage = _storage;
            var tracker = gameObject.AddComponent<ConversationTracker>();
            tracker.Ended = OnComplete;
            _runner.AddPresenter(tracker);
            // PT-2 (item 7): speakers and listeners turn to each other, line by line.
            var facing = gameObject.AddComponent<FacingPresenter>();
            facing.Quiet = () => IsDream;
            _runner.AddPresenter(facing);

            DialogueBindings.EnsureRegistered(_runner);
        }

        private void Start()
        {
            Bind(GameSession.PartyForScene());
        }

        /// <summary>Points dialogue at a party (the scene's party; a loaded game brings a new one with its own state).</summary>
        public void Bind(PartyState party)
        {
            Api = new DialogueApi(party)
            {
                Report = line => Crpg.Unity.Story.StoryMessages.Post(line),
                Autosave = reason =>
                {
                    if (SaveService.Current != null)
                    {
                        SaveService.Current.RequestAutosave(reason);
                    }
                },
                AutosaveNow = reason =>
                {
                    if (SaveService.Current != null)
                    {
                        SaveService.Current.RequestAutosaveNow(reason);
                    }
                },
            };
            _storage.State = party.Dialogue;
            if (_runner.YarnProject != null)
            {
                _storage.Program = _runner.YarnProject.Program;
            }
        }

        /// <summary>True while a dream plays (M5): the panel shows the dream presentation.</summary>
        public bool IsDream { get; private set; }

        /// <summary>Starts a dream (M5): a conversation in the dream presentation, with no partner.</summary>
        public void StartDream(string node)
        {
            if (IsAnyOpen || string.IsNullOrEmpty(node))
            {
                return;
            }

            IsDream = true;
            StartConversation(node, null);
        }

        /// <summary>
        /// FF-3: starts a story conversation and, when it ends of itself, offers a follow-up node (the person's
        /// "Ask about something else"), unless the talk started a fight or another conversation.
        /// </summary>
        public void StartConversation(string node, string partner, string followUp)
        {
            StartConversation(node, partner);
            if (Active == this && !string.IsNullOrEmpty(followUp) && _runner.Dialogue.NodeExists(followUp))
            {
                _followUp = followUp;
                _followUpPartner = partner;
            }
        }

        /// <summary>Starts a conversation at a Yarn node.</summary>
        public void StartConversation(string node, string partner)
        {
            if (IsAnyOpen || string.IsNullOrEmpty(node))
            {
                return;
            }

            if (Api == null || Api.Party != GameSession.PartyForScene())
            {
                Bind(GameSession.PartyForScene());
            }

            Partner = partner;
            // FF-2: talking with a townsperson is meeting them (the People tab lists them from now on).
            Crpg.Unity.World.PeopleBook.Meet(partner);
            Active = this;
            ConversationNumber++;
            DialogueBindings.Current = Api;
            Api.ForgetLastCheck();
            if (!IsDream)
            {
                // PT-2 (item 7): the person and the hero turn smoothly to face each other.
                ConversationFacing.Began(partner);
            }

            _runner.StartDialogue(node);
            RunningChanged?.Invoke(true);
        }

        private string _followUp;
        private string _followUpPartner;

        private void OnComplete()
        {
            IsDream = false;
            ConversationFacing.Ended();
            if (Active == this)
            {
                Active = null;
            }

            RunningChanged?.Invoke(false);
            var fight = Crpg.Unity.Story.StoryDirector.Instance != null && !string.IsNullOrEmpty(Crpg.Unity.Story.StoryDirector.Instance.PendingFight);
            if (!string.IsNullOrEmpty(_followUp) && !fight)
            {
                StartCoroutine(FollowUpSoon(_followUp, _followUpPartner));
            }

            _followUp = null;
        }

        private System.Collections.IEnumerator FollowUpSoon(string node, string partner)
        {
            // The runner finishes stopping a frame or two after it reports the end.
            for (var i = 0; i < 30 && (IsAnyOpen || _runner.IsDialogueRunning); i++)
            {
                yield return null;
            }

            yield return null;
            yield return null;

            if (!IsAnyOpen && !_runner.IsDialogueRunning && GameSession.PartyForScene() != null)
            {
                StartConversation(node, partner);
            }
        }

        private void OnDestroy()
        {
            if (Active == this)
            {
                Active = null;
            }
        }
    }
}
