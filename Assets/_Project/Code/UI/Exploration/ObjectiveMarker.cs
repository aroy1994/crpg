using Crpg.Game.Maps;
using Crpg.Game.Settings;
using Crpg.Game.Story;
using Crpg.UI.Common;
using Crpg.UI.Party;
using Crpg.Unity.Content;
using Crpg.Unity.Interface;
using Crpg.Unity.Movement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Crpg.UI.Exploration
{
    /// <summary>
    /// BB-6: points the way to the followed objective: a pip on the HUD compass, and a small arrow at the edge of the
    /// screen while the spot itself is out of view. When the objective is in another scene both point at the way out
    /// that leads towards it. Hidden in conversations, menus, dreams and fights, and when the "Objective markers"
    /// option is off. Where things are comes from <see cref="MapAtlas"/>; the placing maths is <see cref="EdgeMarker"/>.
    /// </summary>
    public sealed class ObjectiveMarker
    {
        /// <summary>Panel units kept between the arrow and the screen's sides (the HUD's bands are added top and bottom).</summary>
        private const float SideMargin = 30f;

        /// <summary>The spot is looked up again this often (seconds); the arrow itself moves every frame.</summary>
        private const float LookupEvery = 0.5f;

        private readonly PartyScreens _screens;
        private readonly VisualElement _root;
        private readonly VisualElement _edge;
        private VisualElement _pip;
        private PartyController _mover;
        private IsometricCameraRig _rig;
        private Camera _camera;
        private float _nextLookup;

        public ObjectiveMarker(PartyScreens screens, VisualElement root)
        {
            _screens = screens;
            _root = root;
            _edge = UiKit.Box("objective-edge");
            _edge.pickingMode = PickingMode.Ignore;
            // Drawn, not the "▲" glyph: that is an equal-sided triangle, so once turned nobody could tell which corner
            // was the point. This is a narrow arrowhead with a notched tail.
            var arrow = new VisualElement();
            arrow.AddToClassList("objective-edge-arrow");
            arrow.generateVisualContent += DrawArrow;
            arrow.pickingMode = PickingMode.Ignore;
            _edge.Add(arrow);
            _edge.style.display = DisplayStyle.None;
            // Under everything else on screen: an open window covers the arrow rather than the other way round.
            root.Insert(0, _edge);
        }

        /// <summary>Where the markers point right now (null: nothing to point at). Tests read it.</summary>
        public GuideSpot Target { get; private set; }

        public bool EdgeShown => _edge.style.display == DisplayStyle.Flex;

        public bool CompassShown => _pip != null && _pip.style.display == DisplayStyle.Flex;

        /// <summary>The arrow at the screen edge (tests look at it).</summary>
        public VisualElement Edge => _edge;

        /// <summary>Forget the cached spot: the next tick looks it up again (after following something else).</summary>
        public void Refresh() => _nextLookup = 0f;

        public void Tick()
        {
            var leader = Mover != null ? Mover.Leader : null;
            var hidden = !GameplayOptions.ObjectiveMarkers || HudLayout.HudHidden || UiPointer.IsMenuOpen() || _screens.InCombat || leader == null;
            if (hidden)
            {
                Show(_edge, false);
                Show(_pip, false);
                return;
            }

            var at = leader.transform.position;
            if (Time.unscaledTime >= _nextLookup)
            {
                _nextLookup = Time.unscaledTime + LookupEvery;
                var goal = QuestTracker.Current(_screens.Party.Quests, ContentSource.Registry);
                Target = MapView.Atlas.Guide(SceneManager.GetActiveScene().name, goal, at.x, at.z);
            }

            if (Target == null)
            {
                Show(_edge, false);
                Show(_pip, false);
                return;
            }

            PlacePip(Target.X - at.x, Target.Z - at.z);
            PlaceEdge(new Vector3(Target.X, at.y, Target.Z));
        }

        private PartyController Mover => _mover != null ? _mover : (_mover = Object.FindAnyObjectByType<PartyController>());

        private IsometricCameraRig Rig => _rig != null ? _rig : (_rig = Object.FindAnyObjectByType<IsometricCameraRig>());

        private Camera View => _camera != null ? _camera : (_camera = Rig != null ? Rig.GetComponentInChildren<Camera>() : Camera.main);

        private void PlacePip(float dx, float dz)
        {
            if (_pip == null)
            {
                // The compass is the party screens' (P-4); the pip is one more layer in it, turned to the bearing.
                var compass = _root.Q(className: "compass");
                if (compass == null || Rig == null)
                {
                    return;
                }

                _pip = UiKit.Box("compass-objective");
                _pip.pickingMode = PickingMode.Ignore;
                var mark = UiKit.Label("◆", "compass-objective-mark");
                mark.pickingMode = PickingMode.Ignore;
                _pip.Add(mark);
                compass.Add(_pip);
            }

            // Screen-up is the way the camera looks, so the bearing is taken from the camera's fixed heading.
            _pip.style.rotate = new Rotate(new Angle(MapProjection.ClockAngle(dx, dz, Rig.Yaw), AngleUnit.Degree));
            Show(_pip, true);
        }

        private void PlaceEdge(Vector3 world)
        {
            var panel = _root.panel;
            var camera = View;
            var width = _root.layout.width;
            var height = _root.layout.height;
            if (panel == null || camera == null || float.IsNaN(width) || width <= 0f || height <= 0f)
            {
                Show(_edge, false);
                return;
            }

            var screen = camera.WorldToScreenPoint(world);
            var local = _root.WorldToLocal(RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y)));
            var spot = EdgeMarker.Place(local.x, local.y, screen.z < 0f, width, height,
                SideMargin, HudLayout.TopBand + SideMargin, SideMargin, HudLayout.BottomBand + SideMargin);
            Show(_edge, spot.Shown);
            if (!spot.Shown)
            {
                return;
            }

            _edge.style.left = spot.X;
            _edge.style.top = spot.Y;
            _edge.style.rotate = new Rotate(new Angle(spot.Angle, AngleUnit.Degree));
            _edge.EnableInClassList("objective-edge--way", Target.IsExit);
        }

        /// <summary>A narrow arrowhead pointing up (the marker's rotation turns it towards the objective).</summary>
        private static void DrawArrow(MeshGenerationContext context)
        {
            var box = context.visualElement.contentRect;
            var paint = context.painter2D;
            paint.fillColor = new Color32(240, 190, 70, 255);
            paint.BeginPath();
            paint.MoveTo(new Vector2(box.center.x, box.yMin));
            paint.LineTo(new Vector2(box.xMax, box.yMax));
            paint.LineTo(new Vector2(box.center.x, box.yMax - (box.height * 0.3f)));
            paint.LineTo(new Vector2(box.xMin, box.yMax));
            paint.ClosePath();
            paint.Fill();
        }

        private static void Show(VisualElement element, bool shown)
        {
            if (element != null)
            {
                element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }
    }
}
