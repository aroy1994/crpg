using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.World;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// FF-7: shows each town state's props and people while it is on (<see cref="TownStates"/>) and hides the scene
    /// objects a state names, putting them back when no state that is on wants them hidden.
    /// </summary>
    public sealed class TownStateDirector : MonoBehaviour
    {
        public const float CheckSeconds = 1f;

        private readonly Dictionary<string, GameObject> _groups = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, List<GameObject>> _hideable = new Dictionary<string, List<GameObject>>();
        private readonly HashSet<string> _on = new HashSet<string>();
        private float _next;

        public static TownStateDirector Instance { get; private set; }

        /// <summary>The states showing now (for tests and the developer panel).</summary>
        public IReadOnlyCollection<string> Showing => _on;

        /// <summary>FF-8: a state on show lays frost (footprints show in it).</summary>
        public static bool Frost { get; private set; }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                Frost = false;
            }
        }

        private void Update()
        {
            if (Time.unscaledTime < _next)
            {
                return;
            }

            _next = Time.unscaledTime + CheckSeconds;
            Refresh();
        }

        public void Refresh()
        {
            var registry = ContentSource.Registry;
            if (registry == null)
            {
                return;
            }

            if (_groups.Count == 0)
            {
                foreach (var mark in FindObjectsByType<TownStateMark>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    _groups[mark.StateId] = mark.gameObject;
                }
            }

            var party = GameSession.PartyForScene();
            var scene = gameObject.scene.name;
            var states = registry.OfType<TownStateData>().Where(s => s.Scene == scene).ToList();
            _on.Clear();
            foreach (var state in states.Where(s => party != null && TownStates.IsOn(party, s)))
            {
                _on.Add(state.Id);
            }

            Frost = states.Any(s => _on.Contains(s.Id) && s.Wear.Any(w => w.Kind == "frost"));
            foreach (var pair in _groups)
            {
                var show = _on.Contains(pair.Key);
                if (pair.Value != null && pair.Value.activeSelf != show)
                {
                    pair.Value.SetActive(show);
                }
            }

            var hidden = new HashSet<string>(states.Where(s => _on.Contains(s.Id)).SelectMany(s => s.Hide));
            foreach (var name in states.SelectMany(s => s.Hide).Distinct())
            {
                foreach (var go in Hideable(name))
                {
                    var show = !hidden.Contains(name);
                    if (go != null && go.activeSelf != show)
                    {
                        go.SetActive(show);
                    }
                }
            }
        }

        private List<GameObject> Hideable(string name)
        {
            if (!_hideable.TryGetValue(name, out var found))
            {
                found = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Where(t => t.name == name && t.gameObject.scene == gameObject.scene).Select(t => t.gameObject).ToList();
                _hideable[name] = found;
            }

            return found;
        }
    }
}
