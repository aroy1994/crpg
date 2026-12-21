using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Maps;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.UI.Common;
using Crpg.UI.Party;
using Crpg.Unity.Content;
using Crpg.Unity.Movement;
using Crpg.Unity.Settings;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Crpg.UI.Exploration
{
    /// <summary>
    /// BB-6: the map screen (M). A parchment sheet with the scene's baked map, its place names in ink, the party's
    /// position, and a pin for every open objective that has a spot here; clicking a pin (or a line in the list
    /// beside the map) follows that objective. A scene with no map says so. The positions and the picture come from
    /// map data (<see cref="MapData"/>) and the maths from <see cref="MapProjection"/>; this only draws them.
    /// </summary>
    public sealed class MapView
    {
        /// <summary>Shown where the scene has no map data, or a map with style "none" and no line of its own.</summary>
        public const string NoMapText = "There is no map of this place.";

        /// <summary>Shown where a map should have a picture but the bake hasn't made one yet.</summary>
        public const string NotDrawnText = "This map hasn't been drawn yet.";

        private readonly PartyScreens _screens;
        private readonly VisualElement _screen;
        private readonly List<(MapPin pin, Button button)> _pins = new List<(MapPin, Button)>();
        private VisualElement _frame;
        private VisualElement _sheet;
        private Label _partyMarker;
        private MapProjection? _projection;
        private PartyController _mover;
        private bool _worldTab;

        public MapView(PartyScreens screens, VisualElement safeArea)
        {
            _screens = screens;
            _screen = UiKit.Box("map-screen");
            _screen.style.display = DisplayStyle.None;
            safeArea.Add(_screen);
        }

        public bool IsOpen => _screen.style.display == DisplayStyle.Flex;

        /// <summary>The whole screen's element (tests look inside it).</summary>
        public VisualElement Screen => _screen;

        /// <summary>The open scene's map data; null when nothing describes the scene.</summary>
        public MapData Map { get; private set; }

        /// <summary>The line shown instead of a map (null while a map is showing).</summary>
        public string Message { get; private set; }

        /// <summary>The pins on the sheet, with the objective each stands for.</summary>
        public IReadOnlyList<(MapPin pin, Button button)> Pins => _pins;

        /// <summary>The party's arrow on the sheet (null when there's no sheet).</summary>
        public VisualElement PartyMarker => _partyMarker;

        /// <summary>DD-2: the World tab's atlas while that tab is showing, else null.</summary>
        public AtlasView World { get; private set; }

        public bool WorldTabShown => _worldTab;

        /// <summary>Switches between this place's map and the world atlas.</summary>
        public void ShowTab(bool world)
        {
            _worldTab = world;
            if (IsOpen)
            {
                Draw();
            }
        }

        private static MapAtlas _atlas;
        private static ContentRegistry _atlasFor;

        /// <summary>The maps of the loaded content (rebuilt when the content is loaded again).</summary>
        public static MapAtlas Atlas
        {
            get
            {
                var registry = ContentSource.Registry;
                if (_atlas == null || _atlasFor != registry)
                {
                    _atlas = new MapAtlas(registry);
                    _atlasFor = registry;
                }

                return _atlas;
            }
        }

        /// <summary>The baked picture of a map, or null if it hasn't been baked (they live in a Resources/Maps folder).</summary>
        public static Texture2D Picture(MapData map) =>
            map == null || !map.HasPicture ? null : Resources.Load<Texture2D>("Maps/" + map.ImageName);

        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        public void Open()
        {
            // The map takes the whole safe area; windows left open would show through its dimmed edges.
            _screens.CloseAll();
            Draw();
            if (!IsOpen)
            {
                Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.UiOpen); // QB-13: as every window does
            }

            _screen.style.display = DisplayStyle.Flex;
        }

        /// <summary>EE-1: opens the World tab on the travel map (from an exit or the map key).</summary>
        public void OpenTravel()
        {
            _worldTab = true;
            Open();
            if (World?.Atlas != null)
            {
                World.GoTo(TravelLayer.TravelLevel(World.Atlas), false);
            }
        }

        public void Close()
        {
            if (IsOpen)
            {
                Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.UiClose); // QB-13
            }

            _screen.style.display = DisplayStyle.None;
            _screens.Tip?.Hide();
        }

        /// <summary>Called every frame: keeps the party's arrow where the party is while the map is open.</summary>
        public void Tick()
        {
            if (IsOpen)
            {
                PlaceParty();
            }
        }

        private PartyState Party => _screens.Party;

        private PartyController Mover => _mover != null ? _mover : (_mover = Object.FindAnyObjectByType<PartyController>());

        private void Draw()
        {
            _screen.Clear();
            _pins.Clear();
            _sheet = null;
            _partyMarker = null;
            _projection = null;
            World = null;
            var scene = SceneManager.GetActiveScene().name;
            Map = Atlas.ForScene(scene);

            var panel = UiFrame.Apply(UiKit.Box("map-panel"), UiFrame.Parchment); // QB-8
            _screen.Add(panel);
            var header = UiKit.Box("map-header");
            header.Add(UiFrame.AsTitle(UiKit.Label(_worldTab ? "The World" : Map != null ? Map.Name : LoadingPlaceName(scene), "map-title")));
            var here = UiKit.Button("This place", () => ShowTab(false), "crpg-button--quiet", "map-tab");
            here.EnableInClassList("map-tab--on", !_worldTab);
            header.Add(here);
            var world = UiKit.Button("World", () => ShowTab(true), "crpg-button--quiet", "map-tab");
            world.EnableInClassList("map-tab--on", _worldTab);
            header.Add(world);

            // PT-3 (playtest #8): travel was only reachable through the World tab's last level; this goes straight there.
            var travelButton = UiKit.Button(Crpg.Game.Travel.WayLabels.TravelButton, OpenTravel, "map-travel");
            travelButton.name = "map-travel";
            header.Add(travelButton);
            var keys = UiKit.Label($"{GameInput.Keys(GameInput.AreaMap)} or {GameInput.Keys(GameInput.Menu)} closes the map", "map-hint");
            header.Add(keys);
            header.Add(UiKit.Button("×", Close, "crpg-button--quiet", "map-close"));
            panel.Add(header);

            var body = UiKit.Box("map-body");
            panel.Add(body);
            _frame = UiKit.Box("map-frame");
            if (_worldTab)
            {
                // The atlas: the level names above, the picture below; no objective list (nothing to follow out there yet).
                body.AddToClassList("map-body--world");
                var crumbs = UiKit.Box("atlas-crumbs");
                body.Add(crumbs);
                body.Add(_frame);
                var travel = new TravelLayer(body);
                travel.Travelled += Close;
                World = new AtlasView(_frame, crumbs, travel);
                Message = World.Message;
                return;
            }

            body.Add(_frame);

            var picture = Picture(Map);
            var hasBounds = Map != null && Map.Bounds.IsSet && Map.Bounds.Width > 0f && Map.Bounds.Depth > 0f;
            if (Map == null || !Map.HasPicture || !hasBounds)
            {
                Message = Map == null || Map.HasPicture ? (Map == null ? NoMapText : NotDrawnText)
                    : string.IsNullOrWhiteSpace(Map.NoMapText) ? NoMapText : Map.NoMapText;
                _frame.Add(UiKit.Label(Message, "map-message"));
            }
            else
            {
                Message = null;
                _projection = new MapProjection(Map.Bounds);
                DrawSheet(picture);
            }

            body.Add(Legend(scene));
        }

        private static string LoadingPlaceName(string scene) => Crpg.Game.Story.LoadingTips.PlaceName(ContentSource.Registry, scene);

        private void DrawSheet(Texture2D picture)
        {
            var projection = _projection.Value;
            _sheet = UiKit.Box("map-sheet");
            _frame.Add(_sheet);

            // The sheet keeps the map's shape whatever room the frame has: sized in code, as USS has no aspect ratio.
            _frame.RegisterCallback<GeometryChangedEvent>(_ => FitSheet(projection.Aspect));

            if (picture != null)
            {
                var image = new Image { image = picture, scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore };
                image.AddToClassList("map-image");
                _sheet.Add(image);
            }
            else
            {
                // Not baked yet: the names and pins still go on bare parchment, with a line saying why it's bare.
                _sheet.Add(UiKit.Label(NotDrawnText, "map-message"));
            }

            foreach (var exit in Map.Exits)
            {
                AddLabel(exit, "map-exit");
            }

            foreach (var place in Map.Places)
            {
                AddLabel(place, "map-place");
            }

            var goal = QuestTracker.Current(Party.Quests, ContentSource.Registry);
            foreach (var pin in Atlas.OpenPins(Party.Quests, ContentSource.Registry).Where(p => p.Map == Map))
            {
                AddPin(pin, QuestTracker.IsTracked(goal, pin.Quest.Id, pin.Objective.Id));
            }

            // The followed objective is somewhere else: mark the way out that leads towards it.
            var leader = Mover != null ? Mover.Leader : null;
            var from = leader != null ? leader.transform.position : Vector3.zero;
            var guide = Atlas.Guide(Map.Scene, goal, from.x, from.z);
            if (guide != null && guide.IsExit)
            {
                var way = UiKit.Label("◆", "map-pin", "map-pin--tracked", "map-pin--way");
                Place(way, guide.X, guide.Z);
                _screens.Tip?.Attach(way, () => $"<b>{goal.Quest.Name}</b>\n{goal.Objective.Text}\nThis way: {guide.Name}");
                _sheet.Add(way);
            }

            _partyMarker = UiKit.Label("▲", "map-party");
            _partyMarker.pickingMode = PickingMode.Ignore;
            _sheet.Add(_partyMarker);
            PlaceParty();
        }

        private void FitSheet(float aspect)
        {
            if (_sheet == null || _frame == null)
            {
                return;
            }

            var room = _frame.contentRect;
            if (float.IsNaN(room.width) || room.width <= 0f || room.height <= 0f)
            {
                return;
            }

            var width = Mathf.Min(room.width, room.height * aspect);
            _sheet.style.width = width;
            _sheet.style.height = width / aspect;
        }

        private void AddLabel(MapSpotData spot, string className)
        {
            if (string.IsNullOrWhiteSpace(spot.Name))
            {
                return;
            }

            var label = UiKit.Label(spot.Name, className);
            label.pickingMode = PickingMode.Ignore;
            Place(label, spot.X, spot.Z);
            _sheet.Add(label);
        }

        private void AddPin(MapPin pin, bool tracked)
        {
            var button = new Button { text = "◆" };
            button.AddToClassList("map-pin");
            button.EnableInClassList("map-pin--tracked", tracked);
            UiKit.ActOnPress(button, () => Track(pin.Quest.Id, pin.Objective.Id));
            Place(button, pin.X, pin.Z);
            _screens.Tip?.Attach(button, () => $"<b>{pin.Quest.Name}</b>\n{pin.Objective.Text}\n{(tracked ? "Following this." : "Click to follow this.")}");
            _sheet.Add(button);
            _pins.Add((pin, button));
        }

        /// <summary>Follows an objective (the pins and the list both come here) and redraws.</summary>
        public void Track(string questId, string objectiveId)
        {
            Party.Quests.Track(questId, objectiveId);
            _screens.Tip?.Hide();
            if (IsOpen)
            {
                Draw();
            }
        }

        /// <summary>Puts an element's centre at a world position (its USS class shifts it by half its own size).</summary>
        private void Place(VisualElement element, float worldX, float worldZ)
        {
            var (u, v) = _projection.Value.ToMap(worldX, worldZ);
            element.style.left = Length.Percent(Mathf.Clamp01(u) * 100f);
            element.style.top = Length.Percent(Mathf.Clamp01(v) * 100f);
        }

        private void PlaceParty()
        {
            var leader = Mover != null ? Mover.Leader : null;
            if (_partyMarker == null || _projection == null || leader == null)
            {
                if (_partyMarker != null)
                {
                    _partyMarker.style.display = DisplayStyle.None;
                }

                return;
            }

            _partyMarker.style.display = DisplayStyle.Flex;
            Place(_partyMarker, leader.transform.position.x, leader.transform.position.z);

            // North is up on the map, so the arrow turns by the leader's own heading.
            _partyMarker.style.rotate = new Rotate(new Angle(leader.transform.eulerAngles.y, AngleUnit.Degree));
        }

        /// <summary>The list beside the map: every open objective that has a spot on some map; click to follow it.</summary>
        private VisualElement Legend(string scene)
        {
            var legend = new ScrollView(ScrollViewMode.Vertical);
            legend.AddToClassList("map-legend");
            legend.Add(UiKit.Label("Objectives", "map-legend-title"));
            var goal = QuestTracker.Current(Party.Quests, ContentSource.Registry);
            var rows = Atlas.OpenPins(Party.Quests, ContentSource.Registry)
                .GroupBy(p => (p.Quest.Id, p.Objective.Id))
                .Select(g => (first: g.First(), here: g.Any(p => p.Map.Scene == scene), elsewhere: g.First().Map.Name))
                .OrderByDescending(r => QuestTracker.IsTracked(goal, r.first.Quest.Id, r.first.Objective.Id))
                .ThenByDescending(r => r.here)
                .ThenBy(r => r.first.Quest.Name)
                .ToList();
            if (rows.Count == 0)
            {
                legend.Add(UiKit.Label("Nothing to mark yet.", "map-legend-empty"));
            }

            foreach (var (first, here, elsewhere) in rows)
            {
                var tracked = QuestTracker.IsTracked(goal, first.Quest.Id, first.Objective.Id);
                var text = $"{(tracked ? "◆" : "○")} {first.Objective.Text}\n<size=12>{first.Quest.Name}{(here ? string.Empty : " · " + elsewhere)}</size>";
                var row = new Button { text = text, enableRichText = true };
                row.AddToClassList("map-legend-row");
                row.EnableInClassList("map-legend-row--tracked", tracked);
                UiKit.ActOnPress(row, () => Track(first.Quest.Id, first.Objective.Id));
                legend.Add(row);
            }

            return legend;
        }
    }
}
