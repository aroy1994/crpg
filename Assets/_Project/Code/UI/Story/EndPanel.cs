using System.Collections.Generic;
using Crpg.Game.Story;
using Crpg.UI.Common;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Crpg.UI.Story
{
    /// <summary>
    /// T-6: the end screen of the first release: "The story continues…" over a summary of the player's choices
    /// (<see cref="StoryEnding"/>). The player can keep exploring the vale or leave to the main menu.
    /// </summary>
    public sealed class EndPanel
    {
        private readonly VisualElement _panel;

        public EndPanel(VisualElement parent)
        {
            _panel = UiKit.Box("end-panel");
            _panel.style.display = DisplayStyle.None;
            parent.Add(_panel);
            StoryEnding.Shown += Show;
        }

        public bool IsOpen => _panel.style.display == DisplayStyle.Flex;

        /// <summary>The summary lines on screen (for tests).</summary>
        public IReadOnlyList<string> Lines { get; private set; } = new List<string>();

        public void Detach() => StoryEnding.Shown -= Show;

        public void Show(IReadOnlyList<string> lines)
        {
            _panel.Clear();
            _panel.Add(UiKit.Label("The story continues…", "end-title"));
            _panel.Add(UiKit.Label("The first chapter of your story ends here. What you chose is remembered.", "readable-look"));
            var body = new ScrollView();
            body.AddToClassList("readable-scroll");
            foreach (var line in lines)
            {
                body.Add(UiKit.Label("• " + line, "readable-text"));
            }

            _panel.Add(body);
            _panel.Add(UiKit.Button("Keep exploring the vale", Close, "crpg-button--primary"));
            _panel.Add(UiKit.Button("Leave to the main menu", () =>
            {
                Close();
                SceneManager.LoadScene(Crpg.Unity.Session.SceneNames.MainMenu);
            }));
            Lines = lines;
            _panel.style.display = DisplayStyle.Flex;
        }

        public void Close()
        {
            _panel.style.display = DisplayStyle.None;
            Lines = new List<string>();
            StoryEnding.Close();
        }
    }
}
