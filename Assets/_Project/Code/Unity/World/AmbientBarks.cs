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
            SayNow();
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

        private static bool Busy(ExplorationController exploration) =>
            Crpg.Unity.Dialogue.DialogueController.IsAnyOpen || Crpg.Unity.Interface.UiPointer.IsMenuOpen()
            || (exploration.Combat != null && exploration.Combat.InCombat);

        /// <summary>Townsfolk out in the street (routines and the older walking rounds).</summary>
        private static IEnumerable<Transform> Speakers() =>
            FindObjectsByType<RoutineWalker>(FindObjectsInactive.Exclude).Where(w => w.IsOut).Select(w => w.transform)
                .Concat(FindObjectsByType<TownsfolkRound>(FindObjectsInactive.Exclude).Select(t => t.transform));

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
            _speaker = speaker;
            _shownAt = Time.time;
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
