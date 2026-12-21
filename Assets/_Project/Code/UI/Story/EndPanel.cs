using System.Collections.Generic;
using Crpg.Data;
using Crpg.Game.Story;
using Crpg.UI.Common;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Crpg.UI.Story
{
    /// <summary>
    /// T-6: the end screen of the first release: "The story continues…" over a summary of the player's choices
    /// (<see cref="StoryEnding"/>). BB-1: its last card is a note (<see cref="StoryEnding.LastCard"/>, Duke Blackwood's,
    /// the same for every ending); from there the player returns to Silverdell, where the epilogue dream and the next
    /// morning follow, or leaves to the main menu (the story's results are already saved).
    /// </summary>
    public sealed class EndPanel
    {
        /// <summary>BB-1: the button that closes the end screen and carries on in the vale.</summary>
        public const string ReturnLabel = "Return to Silverdell";

        /// <summary>BB-1: the button from the summary to the last card.</summary>
        public const string NextLabel = "Continue";

        private readonly VisualElement _panel;
        private ReadableData _lastCard;

        public EndPanel(VisualElement parent)
        {
            _panel = UiFrame.Apply(UiKit.Box("end-panel"), UiFrame.Wood); // QB-8
            _panel.style.display = DisplayStyle.None;
            parent.Add(_panel);
            StoryEnding.Shown += Show;
        }

        public bool IsOpen => _panel.style.display == DisplayStyle.Flex;

        /// <summary>The summary lines on screen (for tests).</summary>
        public IReadOnlyList<string> Lines { get; private set; } = new List<string>();

        /// <summary>BB-1: the words of the last card (for tests); empty when this ending has none.</summary>
        public string LastCardText => _lastCard?.Text ?? string.Empty;

        /// <summary>BB-1: the last card is the one on screen (the summary comes first).</summary>
        public bool OnLastCard { get; private set; }

        public void Detach() => StoryEnding.Shown -= Show;

        public void Show(IReadOnlyList<string> lines)
        {
            Lines = lines;
            _lastCard = StoryEnding.LastCard;
            ShowSummary();
            _panel.style.display = DisplayStyle.Flex;
            if (UnityEngine.Application.isPlaying)
            {
                // QB-13: audio.music.victory is "the end screen" in data, over whatever the area plays.
                Crpg.Unity.Audio.AudioDirector.Instance.MusicOverride = Crpg.Game.Audio.AudioIds.MusicVictory;
            }
        }

        private void ShowSummary()
        {
            OnLastCard = false;
            _panel.Clear();
            _panel.Add(UiKit.Label("The story continues…", "end-title"));
            _panel.Add(UiKit.Label("The first chapter of your story ends here. What you chose is remembered.", "readable-look"));
            var body = new ScrollView();
            body.AddToClassList("readable-scroll");
            foreach (var line in Lines)
            {
                body.Add(UiKit.Label("• " + line, "readable-text"));
            }

            _panel.Add(body);
            if (_lastCard != null)
            {
                _panel.Add(UiKit.Button(NextLabel, ShowLastCard, "crpg-button--primary"));
            }
            else
            {
                AddLeaveButtons();
            }
        }

        /// <summary>BB-1: turns to the last card. Nothing happens when this ending has none, or the screen is closed.</summary>
        public void ShowLastCard()
        {
            if (_lastCard == null || !IsOpen)
            {
                return;
            }

            OnLastCard = true;
            _panel.Clear();
            _panel.Add(UiKit.Label(_lastCard.Name, "end-title"));
            if (!string.IsNullOrEmpty(_lastCard.Description))
            {
                _panel.Add(UiKit.Label(_lastCard.Description, "readable-look"));
            }

            var body = new ScrollView();
            body.AddToClassList("readable-scroll");
            foreach (var paragraph in _lastCard.Text.Replace("\r", string.Empty).Split("\n\n"))
            {
                body.Add(UiKit.Label(paragraph.Trim(), "readable-text"));
            }

            _panel.Add(body);
            AddLeaveButtons();
        }

        private void AddLeaveButtons()
        {
            _panel.Add(UiKit.Button(ReturnLabel, Close, "crpg-button--primary"));
            _panel.Add(UiKit.Button("Leave to the main menu", () =>
            {
                Close();
                SceneManager.LoadScene(Crpg.Unity.Session.SceneNames.MainMenu);
            }));
        }

        public void Close()
        {
            _panel.style.display = DisplayStyle.None;
            Lines = new List<string>();
            _lastCard = null;
            OnLastCard = false;
            StoryEnding.Close();
            if (UnityEngine.Application.isPlaying && Crpg.Unity.Audio.AudioDirector.Instance.MusicOverride == Crpg.Game.Audio.AudioIds.MusicVictory)
            {
                Crpg.Unity.Audio.AudioDirector.Instance.MusicOverride = null; // back to the vale's own music
            }
        }
    }
}
