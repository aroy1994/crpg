using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Maps;
using Crpg.Game.Travel;
using Crpg.UI.Common;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.UI.Exploration
{
    /// <summary>
    /// EE-1: the travel map, drawn over the atlas's Thornvale level. A marker stands on each atlas place that has
    /// destinations; clicking it lists that place's areas (greyed out with the reason when they can't be picked),
    /// and picking one asks once, with the destination and the time on the road. The rules are in
    /// <see cref="TravelPlanner"/> and <see cref="TravelService"/>; this only draws them.
    /// </summary>
    public sealed class TravelLayer
    {
        public const string Title = "Travel";
        public const string GoText = "Travel";
        public const string StayText = "Stay";
        public const string UnlockText = "Unlock every area (developer)";

        private readonly VisualElement _overlay;
        private readonly List<(AtlasPlaceData place, VisualElement marker)> _markers = new List<(AtlasPlaceData, VisualElement)>();
        private VisualElement _panel;

        public TravelLayer(VisualElement overlay)
        {
            _overlay = overlay;
        }

        /// <summary>Raised after a successful pick (the map closes).</summary>
        public event System.Action Travelled;

        /// <summary>The markers on the shown level (tests read them).</summary>
        public IReadOnlyList<(AtlasPlaceData place, VisualElement marker)> Markers => _markers;

        /// <summary>The place whose list is open, or null.</summary>
        public AtlasPlaceData OpenPlace { get; private set; }

        /// <summary>The destination waiting for "Travel", or null.</summary>
        public TravelOption Pending { get; private set; }

        /// <summary>The last refusal or note shown.</summary>
        public string Note { get; private set; }

        public VisualElement Panel => _panel;

        /// <summary>Called when the atlas shows a level: the markers go on the travel level only.</summary>
        public void Draw(WorldAtlas atlas, VisualElement sheet, int level)
        {
            _markers.Clear();
            Close();
            if (atlas == null || level != TravelLevel(atlas))
            {
                return;
            }

            var options = TravelService.Options();
            foreach (var group in options.Where(o => o.Place != null).GroupBy(o => o.Place.Id))
            {
                var place = group.First().Place;
                var (u, v) = atlas.ToLayer(level, place.X, place.Y);
                var marker = UiKit.Box("travel-marker");
                marker.pickingMode = PickingMode.Ignore;
                marker.EnableInClassList("travel-marker--open", group.Any(o => o.CanGo));
                marker.EnableInClassList("travel-marker--here", group.Any(o => o.State == TravelState.Here));
                marker.style.left = Length.Percent(u * 100f);
                marker.style.top = Length.Percent(v * 100f);
                sheet.Add(marker);
                _markers.Add((place, marker));
            }
        }

        /// <summary>The level travel happens on: the first drawn in true miles (the Thornvale), else the last.</summary>
        public static int TravelLevel(WorldAtlas atlas)
        {
            for (var i = 0; i < atlas.LevelCount; i++)
            {
                if (atlas.Layer(i).Miles > 0f)
                {
                    return i;
                }
            }

            return atlas.LevelCount - 1;
        }

        /// <summary>A click on the picture at (u, v): opens the nearest marker's list if it's close enough.</summary>
        public bool ClickAt(WorldAtlas atlas, int level, float u, float v, float pickRadius)
        {
            if (_markers.Count == 0)
            {
                return false;
            }

            var best = _markers.Select(m => (m.place, d: Distance(atlas, level, m.place, u, v))).OrderBy(m => m.d).First();
            if (best.d > pickRadius)
            {
                return false;
            }

            OpenList(best.place.Id);
            return true;
        }

        private static float Distance(WorldAtlas atlas, int level, AtlasPlaceData place, float u, float v)
        {
            var (pu, pv) = atlas.ToLayer(level, place.X, place.Y);
            return new Vector2(pu - u, (pv - v) / atlas.Aspect(level)).magnitude;
        }

        /// <summary>Lists one place's destinations.</summary>
        public void OpenList(string placeId)
        {
            var options = TravelService.Options().Where(o => o.Place != null && o.Place.Id == placeId).ToList();
            if (options.Count == 0)
            {
                return;
            }

            OpenPlace = options[0].Place;
            Pending = null;
            Show(panel =>
            {
                panel.Add(UiKit.Label(OpenPlace.Name, "travel-title"));
                foreach (var option in options)
                {
                    var row = UiKit.Box("travel-row");
                    var picked = option;
                    var button = UiKit.Button(option.Area.Name, () => Ask(picked.Area.Id), "travel-option");
                    button.SetEnabled(option.CanGo);
                    row.Add(button);
                    var detail = option.CanGo ? TravelService.Duration(option.Minutes) + " on foot" : option.Reason;
                    var line = UiKit.Label(detail, option.CanGo ? "travel-time" : "travel-reason");
                    row.Add(line);
                    button.tooltip = detail;
                    panel.Add(row);
                }

                AddDeveloperSwitch(panel, () => OpenList(placeId));
                panel.Add(UiKit.Button("Close", Close, "travel-close"));
            });
        }

        /// <summary>The short confirm: where, and how long on the road.</summary>
        public void Ask(string areaId)
        {
            var option = TravelService.Option(areaId);
            if (option == null)
            {
                return;
            }

            if (!option.CanGo)
            {
                Note = option.Reason;
                return;
            }

            Pending = option;
            Show(panel =>
            {
                panel.Add(UiKit.Label($"Travel to {option.Area.Name}?", "travel-title"));
                panel.Add(UiKit.Label($"About {TravelService.Duration(option.Minutes)} on the road.", "travel-time"));
                var buttons = UiKit.Box("travel-buttons");
                buttons.Add(UiKit.Button(GoText, Confirm, "crpg-button--primary", "travel-go"));
                buttons.Add(UiKit.Button(StayText, () => OpenList(option.Place.Id), "travel-stay"));
                panel.Add(buttons);
            });
        }

        /// <summary>Travels to the pending destination, or shows why it can't.</summary>
        public void Confirm()
        {
            if (Pending == null)
            {
                return;
            }

            var why = TravelService.Go(Pending.Area.Id);
            if (why != null)
            {
                Note = why;
                Show(panel =>
                {
                    panel.Add(UiKit.Label(why, "travel-reason"));
                    panel.Add(UiKit.Button("Close", Close, "travel-close"));
                });
                return;
            }

            Pending = null;
            Close();
            Travelled?.Invoke();
        }

        public void Close()
        {
            _panel?.RemoveFromHierarchy();
            _panel = null;
            OpenPlace = null;
            Pending = null;
        }

        private void Show(System.Action<VisualElement> fill)
        {
            _panel?.RemoveFromHierarchy();
            _panel = UiFrame.Apply(UiKit.Box("travel-panel"), UiFrame.Dark); // QB-8
            _panel.style.position = Position.Absolute;
            _panel.style.right = 16;
            _panel.style.top = 16;
            fill(_panel);
            _overlay.Add(_panel);
        }

        private static void AddDeveloperSwitch(VisualElement panel, System.Action redraw)
        {
            if (!DeveloperMode.IsOn)
            {
                return;
            }

            var toggle = new Toggle(UnlockText) { value = TravelService.UnlockAll };
            toggle.AddToClassList("travel-dev");
            toggle.RegisterValueChangedCallback(e =>
            {
                TravelService.UnlockAll = e.newValue;
                redraw();
            });
            panel.Add(toggle);
        }
    }
}
