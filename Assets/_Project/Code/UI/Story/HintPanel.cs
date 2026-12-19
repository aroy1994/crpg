using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.UI.Common;
using Crpg.Unity.Settings;
using UnityEngine.UIElements;

namespace Crpg.UI.Story
{
    /// <summary>
    /// B-8: the small dismissible tutorial hint panel. It listens for hint moments, asks the hint list for one not yet
    /// seen, and shows it; the options file remembers it so it never shows again (the Journal keeps it to reread).
    /// </summary>
    public sealed class HintPanel
    {
        /// <summary>How often the state-based hints (low HP, a quest, a level up, the Mark) are checked.</summary>
        public const float StateCheckSeconds = 1f;

        private readonly VisualElement _panel;
        private float _nextCheck;

        public HintPanel(VisualElement parent)
        {
            _panel = UiFrame.Apply(UiKit.Box("hint-panel"), UiFrame.Dark); // QB-8 (PT-3's first-time tips)
            _panel.style.display = DisplayStyle.None;
            parent.Add(_panel);
            _panel.RegisterCallback<GeometryChangedEvent>(_ => Place());
            parent.RegisterCallback<GeometryChangedEvent>(_ => Place());
            HintEvents.Raised += OnRaised;
        }

        // ---- H-5: never over the area panel ----

        /// <summary>Where the hint sits with nothing in its way (the stylesheet's place), in UI points.</summary>
        public const float DefaultTop = 120f;

        public const float DefaultRight = 16f;

        /// <summary>The space kept between the hint and a panel it moves clear of.</summary>
        public const float Gap = 8f;

        private VisualElement _avoid;

        /// <summary>The hint box (tests read where it is).</summary>
        public VisualElement Element => _panel;

        /// <summary>
        /// H-5: a panel the hint must never cover (the area panel at the top right). The hint goes below it, or beside
        /// it when there's no room below, and follows it as it grows, shrinks, shows or hides.
        /// </summary>
        public void Avoid(VisualElement other)
        {
            _avoid = other;
            other?.RegisterCallback<GeometryChangedEvent>(_ => Place());
            Place();
        }

        /// <summary>Moves the hint clear of the panel it avoids (in the hint's parent's space).</summary>
        public void Place()
        {
            var parent = _panel.parent;
            if (parent == null || float.IsNaN(parent.layout.width) || float.IsNaN(_panel.layout.width))
            {
                return;
            }

            UnityEngine.Rect? avoid = null;
            if (_avoid != null && _avoid.panel != null && IsOnScreen(_avoid) && _avoid.layout.width > 0f)
            {
                avoid = parent.WorldToLocal(_avoid.worldBound);
            }

            var (top, right) = Placement(new UnityEngine.Vector2(parent.layout.width, parent.layout.height), avoid, _panel.layout.size);
            if (!UnityEngine.Mathf.Approximately(_panel.resolvedStyle.top, top))
            {
                _panel.style.top = top;
            }

            if (!UnityEngine.Mathf.Approximately(_panel.resolvedStyle.right, right))
            {
                _panel.style.right = right;
            }
        }

        /// <summary>
        /// H-5: where the hint goes (its top and right offsets) in a space of <paramref name="space"/>, clear of
        /// <paramref name="avoid"/>: its usual place if that's clear, else just below the panel, else just left of it,
        /// else below it anyway (a tiny screen: better low than covering the area panel's buttons).
        /// </summary>
        public static (float top, float right) Placement(UnityEngine.Vector2 space, UnityEngine.Rect? avoid, UnityEngine.Vector2 hint)
        {
            if (!avoid.HasValue || !Overlaps(At(space, hint, DefaultTop, DefaultRight), avoid.Value))
            {
                return (DefaultTop, DefaultRight);
            }

            var area = avoid.Value;
            var below = area.yMax + Gap;
            if (below + hint.y <= space.y - Gap)
            {
                return (UnityEngine.Mathf.Max(DefaultTop, below), DefaultRight);
            }

            var besideRight = space.x - area.xMin + Gap;
            if (space.x - besideRight - hint.x >= Gap)
            {
                return (DefaultTop, besideRight);
            }

            return (below, DefaultRight);
        }

        private static bool IsOnScreen(VisualElement element)
        {
            for (var e = element; e != null; e = e.parent)
            {
                if (e.resolvedStyle.display == DisplayStyle.None)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>The hint's box with its top and right offsets.</summary>
        public static UnityEngine.Rect At(UnityEngine.Vector2 space, UnityEngine.Vector2 hint, float top, float right) =>
            new UnityEngine.Rect(space.x - right - hint.x, top, hint.x, hint.y);

        private static bool Overlaps(UnityEngine.Rect a, UnityEngine.Rect b) =>
            a.xMin < b.xMax && b.xMin < a.xMax && a.yMin < b.yMax && b.yMin < a.yMax;

        /// <summary>The hint on screen, or null.</summary>
        public HintData Showing { get; private set; }

        public void Detach() => HintEvents.Raised -= OnRaised;

        public void Tick(PartyState party, float now, bool exploring = false)
        {
            if (now < _nextCheck)
            {
                return;
            }

            _nextCheck = now + StateCheckSeconds;
            HintEvents.CheckState(party, exploring);
        }

        private void OnRaised(string trigger)
        {
            // One at a time: a hint already up keeps its place. V-4: the new moment waits its turn (some, like winning a
            // first fight, happen only once), and shows when this one is dismissed.
            if (Showing != null)
            {
                if (!_waiting.Contains(trigger))
                {
                    _waiting.Add(trigger);
                }

                return;
            }

            var hint = OptionsService.Hints.Fire(trigger);
            if (hint != null)
            {
                OptionsService.Save();
                Show(hint);
            }
        }

        /// <summary>P-1 (fix 3): a hint stays at least this long before the player's next action closes it.</summary>
        public const float MinimumSeconds = 1.5f;

        private float _shownAt;

        /// <summary>
        /// P-1 (fix 3): the player did something (clicked elsewhere, pressed a key): a hint that has been up a moment
        /// closes by itself, so it never has to be clicked away.
        /// </summary>
        public void OnPlayerAction(float now, UnityEngine.Vector2? pointer = null)
        {
            if (Showing == null || now - _shownAt < MinimumSeconds)
            {
                return;
            }

            if (pointer.HasValue && _panel.panel != null)
            {
                var size = _panel.panel.visualTree.layout.size;
                var p = new UnityEngine.Vector2(pointer.Value.x / UnityEngine.Screen.width * size.x, (1f - (pointer.Value.y / UnityEngine.Screen.height)) * size.y);
                if (_panel.worldBound.Contains(p))
                {
                    return;
                }
            }

            Dismiss();
        }

        public void Show(HintData hint)
        {
            Showing = hint;
            _shownAt = UnityEngine.Time.unscaledTime;
            _panel.Clear();
            _panel.Add(UiFrame.AsTitle(UiKit.Label("Hint: " + hint.Name, "hint-title")));
            _panel.Add(UiFrame.NewRule());
            _panel.Add(UiKit.Label(hint.Text, "hint-text"));
            _panel.Add(UiKit.Row(
                UiKit.Button("Got it", Dismiss),
                UiKit.Button("Turn hints off", () =>
                {
                    OptionsService.Current.Gameplay.Hints = false;
                    Crpg.Game.Settings.GameplayOptions.Hints = false;
                    OptionsService.Save();
                    Dismiss();
                })));
            _panel.style.display = DisplayStyle.Flex;
        }

        public void Dismiss()
        {
            Showing = null;
            _panel.style.display = DisplayStyle.None;
            while (_waiting.Count > 0)
            {
                var next = _waiting[0];
                _waiting.RemoveAt(0);
                OnRaised(next);
                if (Showing != null)
                {
                    break;
                }
            }
        }

        /// <summary>Moments that happened while another hint was up, oldest first.</summary>
        private readonly System.Collections.Generic.List<string> _waiting = new System.Collections.Generic.List<string>();
    }
}
