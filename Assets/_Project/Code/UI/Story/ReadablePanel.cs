using Crpg.Data;
using Crpg.Game.Story;
using Crpg.UI.Common;
using UnityEngine.UIElements;

namespace Crpg.UI.Story
{
    /// <summary>
    /// T-4: the reading panel: a letter, a notice or an inscription in the middle of the screen, with what it looks like
    /// in italics above the text. Opened through <see cref="Readables"/> (Yarn's <c>read</c>, or double-clicking a
    /// readable item); closing it lets a waiting conversation go on.
    /// </summary>
    public sealed class ReadablePanel
    {
        private readonly VisualElement _panel;

        public ReadablePanel(VisualElement parent)
        {
            _panel = UiFrame.Apply(UiKit.Box("readable-panel"), UiFrame.Parchment); // QB-8
            _panel.style.display = DisplayStyle.None;
            parent.Add(_panel);
            Readables.Opened += Show;
        }

        public bool IsOpen => _panel.style.display == DisplayStyle.Flex;

        /// <summary>The text on screen (for tests).</summary>
        public string Text { get; private set; } = string.Empty;

        public void Detach() => Readables.Opened -= Show;

        public void Show(ReadableData readable)
        {
            _panel.Clear();
            _panel.Add(UiFrame.AsTitle(UiKit.Label(readable.Name, "readable-title")));
            if (!string.IsNullOrEmpty(readable.Description))
            {
                _panel.Add(UiKit.Label(readable.Description, "readable-look"));
            }

            var body = new ScrollView();
            body.AddToClassList("readable-scroll");
            foreach (var paragraph in readable.Text.Replace("\r", string.Empty).Split("\n\n"))
            {
                body.Add(UiKit.Label(paragraph.Trim(), "readable-text"));
            }

            _panel.Add(body);
            _panel.Add(UiKit.Button("Put it down", Close));
            Text = readable.Text;
            _panel.style.display = DisplayStyle.Flex;
        }

        public void Close()
        {
            _panel.style.display = DisplayStyle.None;
            Text = string.Empty;
            Readables.Close();
        }
    }
}
