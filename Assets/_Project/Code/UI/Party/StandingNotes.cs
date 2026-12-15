using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Story;
using Crpg.UI.Common;
using UnityEngine.UIElements;

namespace Crpg.UI.Party
{
    /// <summary>
    /// The S-9 notes: "Wren approves", "The Grey Company disapproves". Changes that arrive together (one choice, its
    /// rival change and any drift) show as one toast; the net change per ID decides approves or disapproves. Morality
    /// and the Mark never show. No numbers.
    /// </summary>
    public sealed class StandingNotes
    {
        /// <summary>How long a toast stays, in seconds.</summary>
        public const float ShowSeconds = 5f;

        private const int MaxToasts = 4;

        private readonly VisualElement _stack;
        private readonly List<StandingChange> _pending = new List<StandingChange>();
        private readonly List<(VisualElement toast, float until)> _shown = new List<(VisualElement, float)>();
        private PlayerStanding _standing;
        private readonly List<(string line, float seconds)> _heldText = new List<(string, float)>();
        private bool _holding;
        private float _heldFrom;

        /// <summary>Toasts waiting for a dream to end (tests read these).</summary>
        public int Held => _heldText.Count + (_holding ? _pending.Count : 0);

        public StandingNotes(VisualElement root)
        {
            _stack = UiKit.Box("toast-stack");
            _stack.pickingMode = PickingMode.Ignore;
            root.Add(_stack);
        }

        /// <summary>V-3: while a window is open the toasts move to the strip under it, so they don't cover its header.</summary>
        public void SetWindowsOpen(bool open)
        {
            _stack.EnableInClassList("toast-stack--windows", open);
        }

        /// <summary>Lines of the toasts on screen, newest last (tests read these).</summary>
        public IReadOnlyList<string> Visible => _shown.SelectMany(s => s.toast.Query<Label>().ToList().Select(l => l.text)).ToList();

        public void Watch(PlayerStanding standing)
        {
            if (_standing != null)
            {
                _standing.Changed -= OnChanged;
            }

            _standing = standing;
            if (_standing != null)
            {
                _standing.Changed += OnChanged;
            }
        }

        /// <summary>The words for a group of changes ("Wren approves").</summary>
        public static IEnumerable<string> Lines(PlayerStanding standing, IEnumerable<StandingChange> changes)
        {
            return changes.Where(c => c.Visible)
                .GroupBy(c => c.Id)
                .Select(g => (id: g.Key, net: g.Sum(c => c.Amount)))
                .Where(p => p.net != 0)
                .Select(p => $"{standing.NoteName(p.id)} {(p.net > 0 ? "approves" : "disapproves")}");
        }

        /// <summary>A plain message in the same stack ("Saved (quicksave).").</summary>
        public void ShowText(string line, float now, float seconds = ShowSeconds)
        {
            if (_holding || Crpg.Unity.Interface.HudLayout.HudHidden)
            {
                _heldText.Add((line, seconds));
                return;
            }

            AddText(line, now, seconds);
        }

        private void AddText(string line, float now, float seconds)
        {
            var toast = UiKit.Box("toast");
            toast.Add(UiKit.Label(line, "toast-line"));
            _stack.Add(toast);
            _shown.Add((toast, now + seconds));
        }

        /// <summary>Shows what arrived since the last frame and retires old toasts.</summary>
        public void Tick(float now) => Tick(now, false);

        /// <summary>
        /// As Tick; while <paramref name="hold"/> (a dream plays) nothing shows and new toasts wait, then they show
        /// in order, each for its full time, once it ends.
        /// </summary>
        public void Tick(float now, bool hold)
        {
            _stack.style.display = hold ? DisplayStyle.None : DisplayStyle.Flex;
            if (hold)
            {
                if (!_holding)
                {
                    _holding = true;
                    _heldFrom = now;
                }

                return;
            }

            if (_holding)
            {
                _holding = false;
                var paused = now - _heldFrom;
                for (var i = 0; i < _shown.Count; i++)
                {
                    _shown[i] = (_shown[i].toast, _shown[i].until + paused);
                }

                // BB-1: show the held lines directly. Going back through ShowText could put them on hold again (the HUD
                // can still count as hidden in the frame a dream ends), and they were then lost.
                var held = _heldText.ToList();
                _heldText.Clear();
                foreach (var (line, seconds) in held)
                {
                    AddText(line, now, seconds);
                }
            }

            if (_pending.Count > 0)
            {
                var lines = Lines(_standing, _pending).ToList();
                _pending.Clear();
                if (lines.Count > 0)
                {
                    var toast = UiKit.Box("toast");
                    foreach (var line in lines)
                    {
                        toast.Add(UiKit.Label(line, line.EndsWith("disapproves") ? "toast-line--down" : "toast-line--up"));
                    }

                    _stack.Add(toast);
                    _shown.Add((toast, now + ShowSeconds));
                }
            }

            for (var i = _shown.Count - 1; i >= 0; i--)
            {
                if (_shown[i].until <= now || _shown.Count > MaxToasts)
                {
                    _shown[i].toast.RemoveFromHierarchy();
                    _shown.RemoveAt(i);
                }
            }
        }

        private void OnChanged(StandingChange change)
        {
            if (change.Visible)
            {
                _pending.Add(change);
            }
        }
    }
}
