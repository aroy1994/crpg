using System.Collections.Generic;
using System.Linq;
using Crpg.Unity.Exploration;
using Crpg.Unity.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.UI.Party
{
    /// <summary>
    /// DD-6: while the Highlight key (Alt) is held, everything usable on screen lights up and shows a small name plate:
    /// pickups, containers, bodies, doors, readables, people. Plates never pile on each other: one that would overlap
    /// moves up a row, or fades if there's still no room. Nothing is shown near the screen edges.
    /// </summary>
    public sealed class HighlightOverlay
    {
        /// <summary>Plates are left out within this share of the screen's edges.</summary>
        public const float EdgeMargin = 0.04f;

        /// <summary>Only things this close to the camera (meters) get a plate.</summary>
        public const float Range = 45f;

        private readonly VisualElement _root;
        private readonly List<Label> _plates = new List<Label>();
        private readonly List<Interactable> _lit = new List<Interactable>();

        public HighlightOverlay(VisualElement root)
        {
            _root = root;
        }

        public bool Showing { get; private set; }

        /// <summary>The names on show (for tests and screenshots), faded ones included.</summary>
        public IEnumerable<string> Names => _plates.Where(p => p.style.display == DisplayStyle.Flex).Select(p => p.text);

        /// <summary>How many shown plates overlap another shown, unfaded plate (should be none).</summary>
        public int Overlaps { get; private set; }

        public void Tick(bool held, Camera camera)
        {
            if (!held || camera == null || _root?.panel == null)
            {
                Hide();
                return;
            }

            Showing = true;
            var things = Targets(camera).ToList();
            foreach (var lit in _lit.Where(l => l != null && !things.Any(t => t.interactable == l)))
            {
                lit.SetHovered(false);
            }

            _lit.Clear();
            var placed = new List<Rect>();
            var shown = 0;
            Overlaps = 0;
            foreach (var (interactable, name, top) in things)
            {
                if (interactable != null)
                {
                    interactable.SetHovered(true);
                    _lit.Add(interactable);
                }

                var panel = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(top.x, Screen.height - top.y));
                var local = _root.WorldToLocal(panel);
                var width = (name.Length * 7.2f) + 16f;
                const float height = 20f;
                var rect = new Rect(local.x - (width / 2f), local.y - height - 4f, width, height);
                var faded = false;
                for (var tries = 0; placed.Any(r => r.Overlaps(rect)); tries++)
                {
                    if (tries == 2)
                    {
                        faded = true;
                        break;
                    }

                    rect.y -= height + 2f;
                }

                var plate = Plate(shown++);
                plate.text = name;
                plate.style.left = rect.x;
                plate.style.width = rect.width;
                plate.style.top = rect.y;
                plate.style.opacity = faded ? 0.3f : 1f;
                plate.style.display = DisplayStyle.Flex;
                if (!faded)
                {
                    placed.Add(rect);
                }
            }

            for (var i = shown; i < _plates.Count; i++)
            {
                _plates[i].style.display = DisplayStyle.None;
            }
        }

        public void Hide()
        {
            if (!Showing)
            {
                return;
            }

            Showing = false;
            foreach (var lit in _lit.Where(l => l != null))
            {
                lit.SetHovered(false);
            }

            _lit.Clear();
            foreach (var plate in _plates)
            {
                plate.style.display = DisplayStyle.None;
            }
        }

        private Label Plate(int index)
        {
            while (_plates.Count <= index)
            {
                var label = new Label { pickingMode = PickingMode.Ignore };
                label.AddToClassList("highlight-name");
                _root.Add(label);
                _plates.Add(label);
            }

            return _plates[index];
        }

        /// <summary>Everything usable in view, nearest first: (its interactable, its name, the screen point above it).</summary>
        private static IEnumerable<(Interactable interactable, string name, Vector3 top)> Targets(Camera camera)
        {
            var seen = new HashSet<GameObject>();
            var found = new List<(Interactable, string, Vector3, float)>();
            void Consider(GameObject go, Interactable interactable, string name)
            {
                if (go == null || !go.activeInHierarchy || string.IsNullOrEmpty(name) || !seen.Add(go))
                {
                    return;
                }

                var bounds = BoundsOf(go);
                var distance = Vector3.Distance(camera.transform.position, bounds.center);
                var top = camera.WorldToScreenPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
                var view = camera.WorldToViewportPoint(bounds.center);
                if (distance > Range || view.z <= 0f || view.x < EdgeMargin || view.x > 1f - EdgeMargin || view.y < EdgeMargin || view.y > 1f - EdgeMargin)
                {
                    return;
                }

                found.Add((interactable, name, top, distance));
            }

            foreach (var interactable in Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (interactable.Kind == InteractableKind.Search && interactable.GetComponent<Searchable>() is Searchable s && s.Searched && s.IsPickup)
                {
                    continue;
                }

                // PT-3: doors read "Enter: the place" here too, as under the pointer.
                Consider(interactable.gameObject, interactable, interactable.IsDoorway ? interactable.HoverText.Split('\n')[0] : interactable.DisplayName);
            }

            foreach (var target in Object.FindObjectsByType<ExplorationTarget>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (target is HiddenSpot hidden && (hidden.Thing == null || !hidden.Thing.Found))
                {
                    continue; // never give away what hasn't been found
                }

                Consider(target.gameObject, target.GetComponent<Interactable>(), target.DisplayName);
            }

            return found.OrderBy(f => f.Item4).Select(f => (f.Item1, f.Item2, f.Item3));
        }

        private static Bounds BoundsOf(GameObject go)
        {
            var collider = go.GetComponentInChildren<Collider>();
            if (collider != null)
            {
                return collider.bounds;
            }

            var renderer = go.GetComponentInChildren<Renderer>();
            return renderer != null ? renderer.bounds : new Bounds(go.transform.position, Vector3.one);
        }
    }
}
