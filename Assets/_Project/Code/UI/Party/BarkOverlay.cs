using System.Collections.Generic;
using System.Linq;
using Crpg.Unity.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.UI.Party
{
    /// <summary>
    /// FF-6/FF-8: townsfolk's and companions' passing lines, drawn as small bubbles over their heads in the game's own
    /// font: a dark, soft-edged box that reads over any ground, fading out. Bubbles never overlap: one that would is
    /// lifted above the one in its way.
    /// </summary>
    public sealed class BarkOverlay
    {
        public const float MaxWidth = 260f;
        public const float RowHeight = 19f;
        public const float CharWidth = 7.4f;
        public const float Gap = 4f;

        private readonly VisualElement _root;
        private readonly List<Label> _labels = new List<Label>();

        public BarkOverlay(VisualElement root)
        {
            _root = root;
            AmbientBarks.DrawnByUi = true;
        }

        /// <summary>The first line on show (for tests), or null.</summary>
        public string Showing => _labels.FirstOrDefault(l => l.style.display == DisplayStyle.Flex)?.text;

        /// <summary>Every bubble on show now, with its box in panel space (for tests).</summary>
        public IReadOnlyList<(string text, Rect box)> Bubbles =>
            _labels.Where(l => l.style.display == DisplayStyle.Flex).Select(l => (l.text, Box(l))).ToList();

        private static Rect Box(Label label) => new Rect(label.style.left.value.value, label.style.top.value.value, label.style.width.value.value, label.style.height.value.value);

        public void Tick(Camera camera)
        {
            var lines = AmbientBarks.Showing;
            var placed = new List<Rect>();
            var shown = 0;
            if (_root?.panel != null && camera != null)
            {
                // Nearest the bottom of the screen first: those keep their place, the ones behind lift above them.
                var onScreen = lines.Where(l => !string.IsNullOrEmpty(l.line) && l.alpha > 0f)
                    .Select(l => (l.line, l.alpha, screen: camera.WorldToScreenPoint(l.at)))
                    .Where(l => l.screen.z > 0f)
                    .OrderBy(l => l.screen.y)
                    .ToList();
                foreach (var (line, alpha, screen) in onScreen)
                {
                    var label = Bubble(shown++);
                    var rows = AmbientBarks.Wrap(line, 34).Split('\n');
                    var width = Mathf.Min(MaxWidth, (rows.Max(r => r.Length) * CharWidth) + 18f);
                    var height = (rows.Length * RowHeight) + 8f;
                    var panel = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(screen.x, Screen.height - screen.y));
                    var local = _root.WorldToLocal(panel);
                    var box = new Rect(local.x - (width / 2f), local.y - height - 6f, width, height);
                    for (var tries = 0; tries < 8; tries++)
                    {
                        var hit = placed.FirstOrDefault(p => p.Overlaps(box));
                        if (hit == default)
                        {
                            break;
                        }

                        box.y = hit.yMin - height - Gap;
                    }

                    placed.Add(box);
                    label.text = string.Join("\n", rows);
                    label.style.left = box.x;
                    label.style.top = box.y;
                    label.style.width = box.width;
                    label.style.height = box.height;
                    label.style.opacity = alpha;
                    label.style.display = DisplayStyle.Flex;
                }
            }

            for (var i = shown; i < _labels.Count; i++)
            {
                _labels[i].style.display = DisplayStyle.None;
            }
        }

        private Label Bubble(int index)
        {
            while (_labels.Count <= index)
            {
                var label = new Label { pickingMode = PickingMode.Ignore };
                label.AddToClassList("bark-line");
                label.style.position = Position.Absolute;
                label.style.whiteSpace = WhiteSpace.Normal;
                label.style.unityTextAlign = TextAnchor.MiddleCenter;
                label.style.fontSize = 15;
                label.style.color = new Color(0.97f, 0.93f, 0.8f);
                label.style.backgroundColor = new Color(0.08f, 0.06f, 0.05f, 0.72f);
                label.style.borderTopLeftRadius = label.style.borderTopRightRadius = 7f;
                label.style.borderBottomLeftRadius = label.style.borderBottomRightRadius = 7f;
                label.style.borderTopWidth = label.style.borderBottomWidth = label.style.borderLeftWidth = label.style.borderRightWidth = 1f;
                var edge = new Color(0.55f, 0.45f, 0.3f, 0.6f);
                label.style.borderTopColor = label.style.borderBottomColor = label.style.borderLeftColor = label.style.borderRightColor = edge;
                label.style.paddingLeft = label.style.paddingRight = 6f;
                label.style.paddingTop = label.style.paddingBottom = 2f;
                label.style.marginLeft = label.style.marginTop = 0f;
                _root.Add(label);
                _labels.Add(label);
            }

            return _labels[index];
        }
    }
}
