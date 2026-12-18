using Crpg.Unity.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.UI.Party
{
    /// <summary>
    /// FF-6: a townsperson's passing line, drawn over their head in the game's own font at a readable size (it was
    /// a large world-space text in the system font).
    /// </summary>
    public sealed class BarkOverlay
    {
        public const float Width = 260f;

        private readonly VisualElement _root;
        private Label _label;

        public BarkOverlay(VisualElement root)
        {
            _root = root;
            AmbientBarks.DrawnByUi = true;
        }

        /// <summary>The line on show (for tests), or null.</summary>
        public string Showing => _label != null && _label.style.display == DisplayStyle.Flex ? _label.text : null;

        public void Tick(Camera camera)
        {
            var (line, at, alpha) = AmbientBarks.Current;
            if (_root?.panel == null || camera == null || string.IsNullOrEmpty(line) || alpha <= 0f)
            {
                if (_label != null)
                {
                    _label.style.display = DisplayStyle.None;
                }

                return;
            }

            var screen = camera.WorldToScreenPoint(at);
            if (screen.z <= 0f)
            {
                return;
            }

            if (_label == null)
            {
                _label = new Label { pickingMode = PickingMode.Ignore };
                _label.AddToClassList("bark-line");
                _label.style.position = Position.Absolute;
                _label.style.width = Width;
                _label.style.whiteSpace = WhiteSpace.Normal;
                _label.style.unityTextAlign = TextAnchor.LowerCenter;
                _label.style.fontSize = 15;
                _label.style.color = new Color(0.97f, 0.93f, 0.8f);
                _label.style.unityTextOutlineColor = new Color(0.08f, 0.06f, 0.04f);
                _label.style.unityTextOutlineWidth = 0.18f;
                _root.Add(_label);
            }

            var panel = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(screen.x, Screen.height - screen.y));
            var local = _root.WorldToLocal(panel);
            _label.text = line;
            _label.style.left = local.x - (Width / 2f);
            _label.style.top = local.y - 48f;
            _label.style.opacity = alpha;
            _label.style.display = DisplayStyle.Flex;
        }
    }
}
