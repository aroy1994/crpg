using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Maps;
using Crpg.UI.Common;
using Crpg.Unity.Content;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.UI.Exploration
{
    /// <summary>
    /// DD-2: the World tab of the map screen, a read-only atlas. Four painted layers (the known world, Western Eruvia,
    /// Westerland, the Thornvale), each zooming smoothly into the next: click the marked area, use the wheel, or the
    /// row of level names. Drag pans a zoomed-in layer. The game writes the names (the paintings have no lettering)
    /// from the atlas content, and a "You are here" marker stands at Silverdell. EE-1: the Thornvale level is also the
    /// travel map (<see cref="TravelLayer"/>).
    /// The maths is in <see cref="WorldAtlas"/>; this only draws and animates it.
    /// </summary>
    public sealed class AtlasView
    {
        public const string NoAtlasText = "There is no atlas in this game's content.";
        public const string NotPaintedText = "This map hasn't been painted yet.";
        public const string HereText = "You are here";

        /// <summary>How far the wheel zooms into one layer before the next layer takes over.</summary>
        public const float MaxZoom = 3f;

        private const float TransitionSeconds = 0.45f;
        private const float WheelStep = 1.18f;

        private readonly VisualElement _frame;
        private readonly VisualElement _crumbs;
        private readonly List<Label> _names = new List<Label>();
        private readonly Dictionary<string, Texture2D> _pictures = new Dictionary<string, Texture2D>();
        private VisualElement _sheet;
        private Image _image;
        private Label _here;
        private VisualElement _childMark;
        private IVisualElementScheduledItem _animation;

        // The view: the level shown, how far it is zoomed in (1 = the whole picture fits), and the picture fraction at
        // the frame's centre.
        private float _zoom = 1f;
        private Vector2 _centre = new Vector2(0.5f, 0.5f);
        private bool _dragging;
        private Vector2 _dragFrom;
        private Vector2 _pressAt;

        private readonly TravelLayer _travel;

        public AtlasView(VisualElement frame, VisualElement crumbs, TravelLayer travel = null)
        {
            _frame = frame;
            _crumbs = crumbs;
            _travel = travel;
            var data = ContentSource.Registry?.OfType<AtlasData>().FirstOrDefault();
            Atlas = data != null && data.Layers.Count > 0 ? new WorldAtlas(data) : null;
            Draw();
        }

        public WorldAtlas Atlas { get; }

        /// <summary>EE-1: the travel markers and panel (null when the atlas is only for reading).</summary>
        public TravelLayer Travel => _travel;

        public int Level { get; private set; }

        public float Zoom => _zoom;

        /// <summary>The line shown instead of the atlas, or null.</summary>
        public string Message { get; private set; }

        /// <summary>The names on the shown level (tests read them).</summary>
        public IReadOnlyList<Label> Names => _names;

        public VisualElement HereMarker => _here;

        /// <summary>True while a zoom between levels is running.</summary>
        public bool Animating => _animation != null;

        public static Texture2D Picture(string image) => string.IsNullOrEmpty(image) ? null : Resources.Load<Texture2D>("Atlas/" + image);

        private void Draw()
        {
            _frame.Clear();
            if (Atlas == null)
            {
                Message = NoAtlasText;
                _frame.Add(UiKit.Label(Message, "map-message"));
                return;
            }

            _sheet = UiKit.Box("map-sheet");
            _frame.Add(_sheet);
            _image = new Image { scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore };
            _image.AddToClassList("map-image");
            _sheet.Add(_image);

            _frame.RegisterCallback<GeometryChangedEvent>(_ => Layout());
            _frame.RegisterCallback<WheelEvent>(OnWheel);
            _frame.RegisterCallback<PointerDownEvent>(OnPointerDown);
            _frame.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            _frame.RegisterCallback<PointerUpEvent>(OnPointerUp);
            ShowLevel(0);
        }

        /// <summary>Goes to a level: zooming through the levels between, or at once when not animated (tests).</summary>
        public void GoTo(int level, bool animate = true)
        {
            if (Atlas == null)
            {
                return;
            }

            level = Mathf.Clamp(level, 0, Atlas.LevelCount - 1);
            StopAnimation();
            if (!animate || level == Level)
            {
                ShowLevel(level);
                return;
            }

            if (level > Level)
            {
                ZoomIn(() => GoTo(level));
            }
            else
            {
                ZoomOut(() => GoTo(level));
            }
        }

        /// <summary>Zooms from this level into the next: the marked area grows to fill the frame, then the next picture takes over.</summary>
        private void ZoomIn(System.Action then = null)
        {
            var rect = Atlas.ChildRect(Level);
            if (rect == null)
            {
                return;
            }

            var (zoom, centre) = Fill(rect.Value);
            Animate(zoom, centre, () =>
            {
                ShowLevel(Level + 1);
                then?.Invoke();
            });
        }

        /// <summary>The other way: the wider picture comes in showing just this level's area, then pulls back.</summary>
        private void ZoomOut(System.Action then = null)
        {
            if (Level == 0)
            {
                return;
            }

            ShowLevel(Level - 1);
            var (zoom, centre) = Fill(Atlas.ChildRect(Level).Value);
            _zoom = zoom;
            _centre = centre;
            Layout();
            Animate(1f, new Vector2(0.5f, 0.5f), then);
        }

        private void ShowLevel(int level)
        {
            Level = level;
            _zoom = 1f;
            _centre = new Vector2(0.5f, 0.5f);
            var layer = Atlas.Layer(level);
            if (!_pictures.TryGetValue(layer.Image, out var picture))
            {
                picture = Picture(layer.Image);
                _pictures[layer.Image] = picture;
            }

            _image.image = picture;
            Message = picture == null ? NotPaintedText : null;

            foreach (var old in _sheet.Children().Where(c => c != _image).ToList())
            {
                old.RemoveFromHierarchy();
            }

            _names.Clear();
            if (picture == null)
            {
                _sheet.Add(UiKit.Label(NotPaintedText, "map-message", "atlas-unpainted"));
            }

            // The next level's area, outlined: click it to zoom in.
            _childMark = null;
            var rect = Atlas.ChildRect(level);
            if (rect != null)
            {
                var (left, top, right, bottom) = rect.Value;
                _childMark = UiKit.Box("atlas-child");
                _childMark.pickingMode = PickingMode.Ignore;
                _childMark.style.left = Length.Percent(left * 100f);
                _childMark.style.top = Length.Percent(top * 100f);
                _childMark.style.width = Length.Percent((right - left) * 100f);
                _childMark.style.height = Length.Percent((bottom - top) * 100f);
                _sheet.Add(_childMark);
            }

            foreach (var (place, u, v) in Atlas.PlacesAt(level))
            {
                var label = UiKit.Label(place.Name, "atlas-name", "atlas-name--" + (place.Kind ?? "town").Replace(' ', '-'), "atlas-level-" + level);
                label.pickingMode = PickingMode.Ignore;
                label.userData = place;
                label.style.left = Length.Percent(u * 100f);
                label.style.top = Length.Percent(v * 100f);
                _sheet.Add(label);
                _names.Add(label);
            }

            _here = null;
            var here = Atlas.Here;
            if (here != null)
            {
                var (u, v) = Atlas.ToLayer(level, here.X, here.Y);
                // The words only where the place itself isn't named (or on the last map); elsewhere the arrow alone, beside its name.
                var named = _names.Any(n => ((AtlasPlaceData)n.userData).Id == here.Id);
                _here = UiKit.Label(named && level < Atlas.LevelCount - 1 ? "▼" : "▼ " + HereText, "atlas-here");
                _here.pickingMode = PickingMode.Ignore;
                _here.style.left = Length.Percent(u * 100f);
                _here.style.top = Length.Percent(v * 100f);
                _sheet.Add(_here);
            }

            _travel?.Draw(Atlas, _sheet, level);
            DrawCrumbs();
            Layout();
        }

        private void DrawCrumbs()
        {
            _crumbs.Clear();
            for (var i = 0; i < Atlas.LevelCount; i++)
            {
                var level = i;
                if (i > 0)
                {
                    _crumbs.Add(UiKit.Label("›", "atlas-crumb-gap"));
                }

                var button = UiKit.Button(Atlas.Layer(i).Name, () => GoTo(level), "crpg-button--quiet", "atlas-crumb");
                button.EnableInClassList("atlas-crumb--here", i == Level);
                _crumbs.Add(button);
            }
        }

        /// <summary>The zoom and centre at which a part of this level fills the frame.</summary>
        private (float zoom, Vector2 centre) Fill((float left, float top, float right, float bottom) rect)
        {
            var (width, height) = BaseSize();
            var room = _frame.contentRect;
            var zoom = Mathf.Min(room.width / (width * (rect.right - rect.left)), room.height / (height * (rect.bottom - rect.top)));
            return (zoom, new Vector2((rect.left + rect.right) / 2f, (rect.top + rect.bottom) / 2f));
        }

        /// <summary>The picture's size when it just fits the frame (zoom 1).</summary>
        private (float width, float height) BaseSize()
        {
            var room = _frame.contentRect;
            var aspect = Atlas.Aspect(Level);
            var width = Mathf.Min(room.width, room.height * aspect);
            return (width, width / aspect);
        }

        private void Layout()
        {
            if (_sheet == null)
            {
                return;
            }

            var room = _frame.contentRect;
            if (float.IsNaN(room.width) || room.width <= 0f || room.height <= 0f)
            {
                return;
            }

            var (width, height) = BaseSize();
            var w = width * _zoom;
            var h = height * _zoom;
            if (_animation == null)
            {
                _centre = ClampCentre(_centre, w, h, room);
            }

            _sheet.style.position = Position.Absolute;
            _sheet.style.width = w;
            _sheet.style.height = h;
            _sheet.style.left = (room.width / 2f) - (_centre.x * w);
            _sheet.style.top = (room.height / 2f) - (_centre.y * h);
        }

        /// <summary>A zoomed-in picture always covers the frame; one smaller than the frame stays centred.</summary>
        private static Vector2 ClampCentre(Vector2 centre, float w, float h, Rect room)
        {
            float Clamp(float c, float size, float space)
            {
                if (size <= space)
                {
                    return 0.5f;
                }

                var half = space / 2f / size;
                return Mathf.Clamp(c, half, 1f - half);
            }

            return new Vector2(Clamp(centre.x, w, room.width), Clamp(centre.y, h, room.height));
        }

        private void Animate(float zoom, Vector2 centre, System.Action done)
        {
            StopAnimation();
            var fromZoom = _zoom;
            var fromCentre = _centre;
            var start = Time.unscaledTime;
            _animation = _frame.schedule.Execute(() =>
            {
                var t = Mathf.Clamp01((Time.unscaledTime - start) / TransitionSeconds);
                var eased = t * t * (3f - (2f * t));

                // Zoom eases in log space, so the movement looks even at every scale.
                _zoom = Mathf.Exp(Mathf.Lerp(Mathf.Log(fromZoom), Mathf.Log(zoom), eased));
                _centre = Vector2.Lerp(fromCentre, centre, eased);
                Layout();
                if (t >= 1f)
                {
                    StopAnimation();
                    done?.Invoke();
                }
            }).Every(16);
        }

        private void StopAnimation()
        {
            _animation?.Pause();
            _animation = null;
        }

        // ---- Mouse: click the marked area to zoom in, wheel to zoom, drag to pan ----

        private Vector2 ToPicture(Vector2 framePoint)
        {
            var left = _sheet.resolvedStyle.left;
            var top = _sheet.resolvedStyle.top;
            return new Vector2((framePoint.x - left) / _sheet.resolvedStyle.width, (framePoint.y - top) / _sheet.resolvedStyle.height);
        }

        private void OnWheel(WheelEvent e)
        {
            if (Animating || Atlas == null)
            {
                return;
            }

            var at = ToPicture(_frame.WorldToLocal(e.mousePosition));
            if (e.delta.y < 0f)
            {
                if (_zoom * WheelStep > MaxZoom && Atlas.ZoomTargetAt(Level, at.x, at.y) > Level)
                {
                    ZoomIn();
                }
                else
                {
                    ZoomAbout(at, Mathf.Min(MaxZoom, _zoom * WheelStep));
                }
            }
            else if (_zoom <= 1.001f)
            {
                ZoomOut();
            }
            else
            {
                ZoomAbout(at, Mathf.Max(1f, _zoom / WheelStep));
            }

            e.StopPropagation();
        }

        /// <summary>Zooms in or out keeping the picture point under the mouse where it is.</summary>
        private void ZoomAbout(Vector2 at, float zoom)
        {
            var ratio = _zoom / zoom;
            _centre = at + ((_centre - at) * ratio);
            _zoom = zoom;
            Layout();
        }

        private void OnPointerDown(PointerDownEvent e)
        {
            if (e.button != 0 || Animating)
            {
                return;
            }

            _dragging = true;
            _pressAt = e.localPosition;
            _dragFrom = e.localPosition;
            _frame.CapturePointer(e.pointerId);
        }

        private void OnPointerMove(PointerMoveEvent e)
        {
            if (!_dragging || _zoom <= 1.001f)
            {
                return;
            }

            var moved = (Vector2)e.localPosition - _dragFrom;
            _dragFrom = e.localPosition;
            _centre -= new Vector2(moved.x / _sheet.resolvedStyle.width, moved.y / _sheet.resolvedStyle.height);
            Layout();
        }

        private void OnPointerUp(PointerUpEvent e)
        {
            if (!_dragging)
            {
                return;
            }

            _dragging = false;
            _frame.ReleasePointer(e.pointerId);

            // A click (not a drag) on the marked area zooms into it.
            if (((Vector2)e.localPosition - _pressAt).sqrMagnitude < 9f)
            {
                var at = ToPicture(e.localPosition);
                var radius = 22f / Mathf.Max(1f, _sheet.resolvedStyle.width); // the marker sits just under the name
                if (_travel != null && _travel.ClickAt(Atlas, Level, at.x, at.y, radius))
                {
                    return;
                }

                if (Atlas.ZoomTargetAt(Level, at.x, at.y) > Level)
                {
                    ZoomIn();
                }
            }
        }
    }
}
