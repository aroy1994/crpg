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
            _panel = UiKit.Box("hint-panel");
            _panel.style.display = DisplayStyle.None;
            parent.Add(_panel);
            HintEvents.Raised += OnRaised;
        }

        /// <summary>The hint on screen, or null.</summary>
        public HintData Showing { get; private set; }

        public void Detach() => HintEvents.Raised -= OnRaised;

        public void Tick(PartyState party, float now)
        {
            if (now < _nextCheck)
            {
                return;
            }

            _nextCheck = now + StateCheckSeconds;
            HintEvents.CheckState(party);
        }

        private void OnRaised(string trigger)
        {
            // One at a time: a hint already up keeps its place, and the new moment can fire again later.
            if (Showing != null)
            {
                return;
            }

            var hint = OptionsService.Hints.Fire(trigger);
            if (hint != null)
            {
                OptionsService.Save();
                Show(hint);
            }
        }

        public void Show(HintData hint)
        {
            Showing = hint;
            _panel.Clear();
            _panel.Add(UiKit.Label("Hint: " + hint.Name, "hint-title"));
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
        }
    }
}
