using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Game.Characters.Looks;
using Crpg.Game.Inventory;
using Crpg.UI.Common;
using Crpg.Unity.Characters;
using UnityEngine.UIElements;

namespace Crpg.UI.Creation.Appearance
{
    /// <summary>
    /// HH-13: Hesketh's mirror on screen. The character generator over a copy of the hero's look, with the portrait
    /// as its preview; "Keep this look" pays the fee (only for a change) and the hero is rebuilt with it, "Leave it"
    /// closes without paying. Created by the party screens like the end screen, and detached with them.
    /// </summary>
    public sealed class MirrorPanel
    {
        private readonly VisualElement _panel;
        private MirrorRequest _request;
        private BuildAppearanceData _editing;
        private Image _portrait;
        private string _message;

        public MirrorPanel(VisualElement parent)
        {
            _panel = UiFrame.Apply(UiKit.Box("window"), UiFrame.Wood);
            _panel.AddToClassList("mirror-panel");
            _panel.style.display = DisplayStyle.None;
            parent.Add(_panel);
            MirrorVisit.Opened += Show;
        }

        public bool IsOpen => _panel.style.display == DisplayStyle.Flex;

        public void Detach() => MirrorVisit.Opened -= Show;

        public void Show(MirrorRequest request)
        {
            _request = request;
            _editing = new BuildAppearanceData { Look = request.Look.Clone() };
            _message = null;
            Render();
            _panel.style.display = DisplayStyle.Flex;
        }

        private void Render()
        {
            _panel.Clear();
            _panel.Add(UiKit.Label("Hesketh's mirror", "window-title"));
            var changed = _editing.Look.Key() != _request.Look.Key();
            var fee = changed ? $"Fee: {Purse.Format(_request.FeeCopper)}" : "Change something to pay the fee; looking is free.";
            _panel.Add(UiKit.Label(fee + (_message != null ? "  " + _message : string.Empty), "muted"));
            _portrait = new Image();
            _portrait.AddToClassList("portrait-large");
            _panel.Add(_portrait);
            var scroll = new ScrollView();
            scroll.AddToClassList("window-body");
            _panel.Add(scroll);
            AppearanceGeneratorView.Render(scroll, _editing, _request.Member.Build.AncestryId, Change, null, ShowPortrait);
            _panel.Add(UiKit.Row(
                UiKit.Button("Keep this look", Keep, "crpg-button--primary"),
                UiKit.Button("Leave it", Leave)));
        }

        private void Change(System.Action change)
        {
            change();
            Render();
        }

        private void ShowPortrait(BuildAppearanceData appearance)
        {
            if (_portrait != null)
            {
                _portrait.image = AppearancePortraits.Get(CreationCatalog.AppearancePortraits[0].Id, appearance);
            }
        }

        private void Keep()
        {
            if (!MirrorVisit.Close(_editing.Look.Clone()))
            {
                // Not enough coin: the visit stays open so the player can leave without the change.
                _message = "You can't afford it.";
                Render();
                return;
            }

            Hide();
        }

        private void Leave()
        {
            MirrorVisit.Close(null);
            Hide();
        }

        private void Hide()
        {
            _panel.style.display = DisplayStyle.None;
            _panel.Clear();
            _request = null;
            _editing = null;
        }
    }
}
