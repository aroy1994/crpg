using System.Collections.Generic;
using Crpg.Game.Sneaking;
using Crpg.Unity.Exploration;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.UI.Party
{
    /// <summary>
    /// GG-0: a small mark over each watcher that has noticed something, outside a fight: a pale "?" when suspicious,
    /// an amber "?" when searching and a red "!" when alert. Unaware watchers show nothing, sleepers a "z" (GG-2).
    /// </summary>
    public sealed class AwarenessOverlay
    {
        public const float Size = 26f;
        public const float HeadHeight = 2.15f;

        private readonly VisualElement _root;
        private readonly List<Label> _marks = new List<Label>();

        public AwarenessOverlay(VisualElement root)
        {
            _root = root;
        }

        /// <summary>The marks on show now (for tests).</summary>
        public IReadOnlyList<string> Showing
        {
            get
            {
                var shown = new List<string>();
                foreach (var mark in _marks)
                {
                    if (mark.style.display == DisplayStyle.Flex)
                    {
                        shown.Add(mark.text);
                    }
                }

                return shown;
            }
        }

        public static string MarkFor(AlertState state) => state == AlertState.Alert ? "!" : state == AlertState.Unaware ? null : "?";

        public static Color ColourFor(AlertState state) =>
            state == AlertState.Alert ? new Color(0.86f, 0.22f, 0.18f)
            : state == AlertState.Searching ? new Color(0.95f, 0.66f, 0.2f)
            : new Color(0.93f, 0.9f, 0.78f);

        public void Tick(Camera camera, bool hide)
        {
            var shown = 0;
            var director = WatchDirector.Instance;
            if (!hide && director != null && camera != null && _root?.panel != null)
            {
                foreach (var (who, state, _) in director.Watching())
                {
                    // GG-2: a sleeper shows a soft "z" (a sign it can be slipped past, or caught napping).
                    var asleep = director.IsAsleep(who.GetComponent<Crpg.Unity.Combat.CombatantView>());
                    var text = asleep ? "z" : MarkFor(state);
                    if (text == null)
                    {
                        continue;
                    }

                    var screen = camera.WorldToScreenPoint(who.position + (Vector3.up * HeadHeight));
                    if (screen.z <= 0f)
                    {
                        continue;
                    }

                    var panel = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(screen.x, Screen.height - screen.y));
                    var local = _root.WorldToLocal(panel);
                    var mark = Mark(shown++);
                    mark.text = text;
                    mark.style.color = asleep ? new Color(0.6f, 0.7f, 0.85f) : ColourFor(state);
                    mark.style.left = local.x - (Size / 2f);
                    mark.style.top = local.y - Size;
                    mark.style.display = DisplayStyle.Flex;
                }
            }

            for (var i = shown; i < _marks.Count; i++)
            {
                _marks[i].style.display = DisplayStyle.None;
            }
        }

        private Label Mark(int index)
        {
            while (_marks.Count <= index)
            {
                var mark = new Label { pickingMode = PickingMode.Ignore };
                mark.AddToClassList("awareness-mark");
                mark.style.position = Position.Absolute;
                mark.style.width = Size;
                mark.style.height = Size;
                mark.style.fontSize = 22;
                mark.style.unityFontStyleAndWeight = FontStyle.Bold;
                mark.style.unityTextAlign = TextAnchor.MiddleCenter;
                mark.style.textShadow = new TextShadow { offset = new Vector2(1f, 1f), blurRadius = 3f, color = new Color(0f, 0f, 0f, 0.85f) };
                _root.Add(mark);
                _marks.Add(mark);
            }

            return _marks[index];
        }
    }
}
