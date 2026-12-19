using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using Crpg.Unity.Exploration;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// V-1: overheard lines. Now and then, while the party walks a town, a townsperson near the leader says a line
    /// from the area's current bark set (data, <c>bark.*</c>, chosen by story flags), shown as floating text over
    /// their head for a few seconds. At most two per area per visit; never during a fight, a conversation or a menu.
    /// </summary>
    public sealed class AmbientBarks : MonoBehaviour
    {
        public const float HearingRange = 10f;
        public const float ShowSeconds = 5f;

        [SerializeField] private Vector2 secondsBetween = new Vector2(7f, 14f);

        private readonly BarkPicker _picker = new BarkPicker();
        private readonly BarkPairPicker _pairs = new BarkPairPicker();
        private Coroutine _talking;

        /// <summary>DD-9: two townsfolk closer than this can play a pair.</summary>
        public const float PairDistance = 4f;

        /// <summary>Seconds each line of a pair stays up.</summary>
        public const float PairLineSeconds = 3.4f;

        /// <summary>The last pair heard (for tests).</summary>
        public string LastPair { get; private set; }
        private float _next;
        private TextMesh _text;
        private Transform _speaker;
        private float _shownAt;

        /// <summary>The last line said, and by whom (for tests and screenshots).</summary>
        public string LastLine { get; private set; }

        public Transform LastSpeaker => _speaker;

        public BarkPicker Picker => _picker;

        private void Start() => _next = Time.time + 3f;

        private void Update()
        {
            UpdateText();
            var exploration = FindAnyObjectByType<ExplorationController>();
            var party = GameSession.PartyForScene();
            if (exploration == null || party == null)
            {
                return;
            }

            _picker.Enter(exploration.CurrentArea?.Id);
            if (Time.time < _next || Busy(exploration))
            {
                return;
            }

            _next = Time.time + Random.Range(secondsBetween.x, secondsBetween.y);
            if (_talking == null && TalkNow() == null)
            {
                SayNow();
            }
        }

        /// <summary>
        /// FF-4: the town reacting to something the party did (the bell rung): the townsperson nearest the leader says a
        /// line from that bark set at once, whatever its conditions. Returns the line, or null when nobody is near.
        /// </summary>
        /// <summary>FF-5: says a line over someone (a soaked companion's grumble).</summary>
        public static void SayOver(Transform speaker, string line)
        {
            var barks = FindAnyObjectByType<AmbientBarks>();
            if (barks != null && speaker != null && !string.IsNullOrEmpty(line))
            {
                barks.Show(speaker, line);
            }
        }

        public static string Cue(string barkId)
        {
            var barks = FindAnyObjectByType<AmbientBarks>();
            var leader = FindAnyObjectByType<PartyController>()?.Leader;
            if (barks == null || leader == null || ContentSource.Registry == null || !ContentSource.Registry.TryGet<BarkData>(barkId, out var bark) || bark.Lines.Count == 0)
            {
                return null;
            }

            var speaker = Speakers().Where(s => Vector3.Distance(s.position, leader.transform.position) <= HearingRange * 3f)
                .OrderBy(s => Vector3.Distance(s.position, leader.transform.position)).FirstOrDefault();
            if (speaker == null)
            {
                return null;
            }

            var line = bark.Lines[Random.Range(0, bark.Lines.Count)];
            barks.Show(speaker, line);
            return line;
        }

        /// <summary>Says a line now if anyone is near and the visit hasn't heard enough. Returns the line or null.</summary>
        public string SayNow()
        {
            var party = GameSession.PartyForScene();
            var leader = FindAnyObjectByType<PartyController>()?.Leader;
            if (party == null || leader == null || ContentSource.Registry == null)
            {
                return null;
            }

            var speaker = Speakers().Where(s => Vector3.Distance(s.position, leader.transform.position) <= HearingRange)
                .OrderBy(s => Vector3.Distance(s.position, leader.transform.position)).FirstOrDefault();
            if (speaker == null)
            {
                return null;
            }

            var line = _picker.Next(ContentSource.Registry.OfType<BarkData>(), party, n => Random.Range(0, n));
            if (line == null)
            {
                return null;
            }

            Show(speaker, line);
            return line;
        }

        /// <summary>
        /// DD-9: if two townsfolk stand together near the party, plays a pair between them (one line at a time, over each
        /// speaker in turn). Returns the pair or null.
        /// </summary>
        public BarkPairData TalkNow()
        {
            var party = GameSession.PartyForScene();
            var leader = FindAnyObjectByType<PartyController>()?.Leader;
            if (party == null || leader == null || ContentSource.Registry == null || _talking != null)
            {
                return null;
            }

            var near = Speakers().Where(s => Vector3.Distance(s.position, leader.transform.position) <= HearingRange).ToList();
            var two = near.SelectMany(a => near.Where(b => b != a && Vector3.Distance(a.position, b.position) <= PairDistance).Select(b => (a, b))).FirstOrDefault();
            if (two.a == null)
            {
                return null;
            }

            var area = FindAnyObjectByType<ExplorationController>()?.CurrentArea?.Id;
            var pair = _pairs.Next(ContentSource.Registry.OfType<BarkPairData>(), area, party, n => Random.Range(0, n));
            if (pair == null)
            {
                return null;
            }

            LastPair = pair.Id;
            _talking = StartCoroutine(Play(pair, two.a, two.b));
            return pair;
        }

        private System.Collections.IEnumerator Play(BarkPairData pair, Transform a, Transform b)
        {
            // Playtest #3: two townsfolk talking turn to each other (once they stand still).
            Crpg.Unity.Dialogue.ConversationFacing.TurnTo(Crpg.Unity.Dialogue.ConversationFacing.BodyOf(a), Crpg.Unity.Dialogue.ConversationFacing.BodyOf(b));
            Crpg.Unity.Dialogue.ConversationFacing.TurnTo(Crpg.Unity.Dialogue.ConversationFacing.BodyOf(b), Crpg.Unity.Dialogue.ConversationFacing.BodyOf(a));
            foreach (var line in pair.Lines)
            {
                var speaker = line.Speaker == "B" ? b : a;
                if (speaker == null)
                {
                    break;
                }

                Show(speaker, line.Text);
                yield return new WaitForSeconds(PairLineSeconds);
            }

            _talking = null;
        }

        private static bool Busy(ExplorationController exploration) =>
            Crpg.Unity.Dialogue.DialogueController.IsAnyOpen || Crpg.Unity.Interface.UiPointer.IsMenuOpen()
            || (exploration.Combat != null && exploration.Combat.InCombat);

        /// <summary>Townsfolk out in the street (routines and the older walking rounds).</summary>
        public static IEnumerable<Transform> Speakers() =>
            FindObjectsByType<RoutineWalker>(FindObjectsInactive.Exclude).Where(w => w.IsOut).Select(w => w.transform)
                .Concat(FindObjectsByType<TownsfolkRound>(FindObjectsInactive.Exclude).Select(t => t.transform))
                // FF-2: the named townsfolk out of doors (once nameless extras).
                .Concat(NamedLife.Everyone.Where(n => n != null && n.IsShown && n.Person != null && n.Step != null && !n.Step.Indoors).Select(n => n.transform));

        /// <summary>DD-5: someone says a line now (a theft seen, a theft missed).</summary>
        public void Say(Transform speaker, string line) => Show(speaker, line);

        /// <summary>PT-2 (item 7): a line said to the party (a greeting): the speaker faces the hero and the party turns to them.</summary>
        public void SayToParty(Transform speaker, string line)
        {
            Show(speaker, line);
            Crpg.Unity.Dialogue.ConversationFacing.BarkAtParty(speaker);
        }

        /// <summary>FF-2: a reply a moment later (two townsfolk talking).</summary>
        public void SayLater(Transform speaker, string line, float seconds) => StartCoroutine(Later(speaker, line, seconds));

        private System.Collections.IEnumerator Later(Transform speaker, string line, float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (speaker != null)
            {
                Show(speaker, line);
            }
        }

        /// <summary>
        /// The line on show now, where it hangs in the world (over the speaker's head) and how faded (1 full); null
        /// line when nothing is said. The UI draws it in the game's own font (FF-6), so the world text below stays off.
        /// </summary>
        public static (string line, Vector3 at, float alpha) Current { get; private set; }

        /// <summary>FF-6: the UI draws barks; the old world-space text is only a fallback for scenes with no UI.</summary>
        public static bool DrawnByUi { get; set; }

        /// <summary>FF-8: at most this many lines hang in the air at once (the oldest goes first).</summary>
        public const int MaxShown = 4;

        private static readonly List<(Transform speaker, string line, float at)> Said = new List<(Transform, string, float)>();

        /// <summary>FF-8: every line in the air now, over its speaker's head, with its fade (the UI draws them as bubbles).</summary>
        public static IReadOnlyList<(string line, Vector3 at, float alpha)> Showing
        {
            get
            {
                var talking = Crpg.Unity.Dialogue.DialogueController.IsAnyOpen;
                Said.RemoveAll(s => s.speaker == null || Time.time - s.at > ShowSeconds || talking);
                return Said.Select(s => (s.line, Over(s.speaker), Mathf.Clamp01((ShowSeconds - (Time.time - s.at)) / 0.8f))).ToList();
            }
        }

        private static Vector3 Over(Transform speaker) => speaker.position + (Vector3.up * (2.2f * speaker.lossyScale.y + 0.2f));

        private void Show(Transform speaker, string line)
        {
            if (_text == null)
            {
                var go = new GameObject("Bark");
                _text = go.AddComponent<TextMesh>();
                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                _text.font = font;
                _text.fontSize = 56;
                _text.characterSize = 0.045f;
                _text.anchor = TextAnchor.LowerCenter;
                _text.alignment = TextAlignment.Center;
                go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            }

            LastLine = line;
            // FF-8: a new line from the same speaker replaces theirs; others keep theirs.
            Said.RemoveAll(s => s.speaker == speaker || s.speaker == null);
            Said.Add((speaker, line, Time.time));
            if (Said.Count > MaxShown)
            {
                Said.RemoveAt(0);
            }

            _speaker = speaker;
            _shownAt = Time.time;
            if (speaker != null && speaker.GetComponentInParent<PartyMember>() != null)
            {
                // PT-2 (item 7): a companion talking to the party: the others turn to them.
                Crpg.Unity.Dialogue.ConversationFacing.PartyBark(speaker);
            }

            _text.text = Wrap(line, 34);
            _text.gameObject.SetActive(true);
            UpdateText();
        }

        private void UpdateText()
        {
            if (_text == null || !_text.gameObject.activeSelf)
            {
                return;
            }

            var age = Time.time - _shownAt;
            if (_speaker == null || age > ShowSeconds || Crpg.Unity.Dialogue.DialogueController.IsAnyOpen)
            {
                _text.gameObject.SetActive(false);
                Current = (null, Vector3.zero, 0f);
                return;
            }

            var camera = Camera.main;
            _text.transform.position = _speaker.position + (Vector3.up * (2.2f * _speaker.lossyScale.y + 0.2f));
            if (camera != null)
            {
                _text.transform.rotation = camera.transform.rotation;
            }

            var fade = Mathf.Clamp01((ShowSeconds - age) / 0.8f);
            _text.color = new Color(0.97f, 0.93f, 0.8f, fade);
            Current = (LastLine, _text.transform.position, fade);
            _text.GetComponent<MeshRenderer>().enabled = !DrawnByUi;
        }

        /// <summary>Breaks a line into rows of about this many characters.</summary>
        public static string Wrap(string line, int width)
        {
            var rows = new List<string>();
            var row = string.Empty;
            foreach (var word in line.Split(' '))
            {
                if (row.Length > 0 && row.Length + word.Length + 1 > width)
                {
                    rows.Add(row);
                    row = word;
                }
                else
                {
                    row = row.Length == 0 ? word : row + " " + word;
                }
            }

            rows.Add(row);
            return string.Join("\n", rows);
        }
    }
}
