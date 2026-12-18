using System.Linq;
using Crpg.Game.Inventory;
using Crpg.UI.Common;
using Crpg.Unity.Session;
using UnityEngine.UIElements;

namespace Crpg.UI.Party
{
    public enum SidePanelMode
    {
        Stash,
        Merchant,
        Loot,
    }

    /// <summary>
    /// The window beside the inventory: the party stash, a merchant's goods, or the loot from a fight. Drag items
    /// between it and the inventory, or use its buttons.
    /// </summary>
    public sealed class SidePanelView
    {
        private readonly PartyScreens _screens;
        private readonly VisualElement _body;
        private readonly Label _title;
        private Crpg.Game.Inventory.Merchant _merchant;
        private Label _message;

        public SidePanelView(PartyScreens screens, VisualElement body, Label title)
        {
            _screens = screens;
            _body = body;
            _title = title;
        }

        public SidePanelMode Mode { get; private set; }

        public void ShowStash()
        {
            Mode = SidePanelMode.Stash;
            Refresh();
        }

        /// <summary>FF-3: the shopkeeper's Ask-about node, when they have one (a Talk button above the stock).</summary>
        public string TalkNode { get; set; }

        public void ShowMerchant(Crpg.Game.Inventory.Merchant merchant)
        {
            Mode = SidePanelMode.Merchant;
            _merchant = merchant;
            Refresh();
        }

        public void ShowLoot()
        {
            Mode = SidePanelMode.Loot;
            Refresh();
        }

        public void Say(string message)
        {
            if (_message != null)
            {
                _message.text = message;
            }
        }

        public void Refresh()
        {
            var keep = _message?.text ?? string.Empty;
            _body.Clear();
            switch (Mode)
            {
                case SidePanelMode.Stash: RenderStash(); break;
                case SidePanelMode.Merchant: RenderMerchant(); break;
                case SidePanelMode.Loot: RenderLoot(); break;
            }

            _message = UiKit.Label(keep, "problems");
            _body.Add(_message);
        }

        private void RenderStash()
        {
            _title.text = "Party Stash";
            _body.Add(UiKit.Label("Shared by the whole party. Drag items here to store them, or onto the pack to take them.", "muted"));
            var list = new ScrollView();
            list.AddToClassList("side-list");
            list.userData = DropTarget.Stash();
            var stash = _screens.Party.Stash;
            if (stash.Items.Count == 0)
            {
                list.Add(UiKit.Label("Empty.", "muted"));
            }

            foreach (var item in stash.Items.ToList())
            {
                list.Add(_screens.Inventory.ItemRow(item, () => ItemSource.InStash(item), () => Take(ItemSource.InStash(item))));
            }

            _body.Add(list);
        }

        private void RenderMerchant()
        {
            _title.text = _merchant?.Name ?? "Merchant";
            _body.Add(UiKit.Label("Buy at full price; drop your items here to sell them for half (gems, art and raw materials for full).", "muted"));
            // FF-3: the keeper has more to say than prices.
            if (!string.IsNullOrEmpty(TalkNode))
            {
                var node = TalkNode;
                var keeper = _merchant?.Name;
                _body.Add(UiKit.Button("Talk", () =>
                {
                    _screens.CloseAll();
                    UnityEngine.Object.FindAnyObjectByType<Crpg.Unity.Dialogue.DialogueController>()?.StartConversation(node, keeper);
                }, "side-talk"));
            }

            var list = new ScrollView();
            list.AddToClassList("side-list");
            list.userData = DropTarget.Sell();
            foreach (var stock in _merchant?.Offers ?? Enumerable.Empty<Crpg.Game.Inventory.MerchantOffer>())
            {
                var offer = stock;
                var item = stock.Item;
                var row = UiKit.Box("item-row");
                row.AddToClassList("item--" + item.ItemType.ToString().ToLowerInvariant());
                row.Add(UiKit.Label(offer.Name, "item-name"));
                var price = _merchant.PriceOf(item);
                row.Add(UiKit.Label(price == 0 ? "free" : Purse.Format(price), "item-extra"));
                var buy = UiKit.Button("Buy", () => Take(ItemSource.InShop(offer)));
                buy.SetEnabled(_screens.Party.Purse.CanAfford(_merchant.PriceOf(item)));
                row.Add(buy);
                _screens.Tip.Attach(row, () => InventoryView.Describe(item));
                _screens.Drag.MakeDraggable(row, () => ItemSource.InShop(offer));
                list.Add(row);
            }

            _body.Add(list);
            _body.Add(UiKit.Label("Party money: " + _screens.Party.Purse, "gold"));
        }

        private void RenderLoot()
        {
            _title.text = GameSession.LootTitle;
            var loot = GameSession.Loot;
            if (loot.Copper > 0)
            {
                _body.Add(UiKit.Row(UiKit.Label("Coins: " + Purse.Format(loot.Copper), "gold"), UiKit.Button("Take coins", () =>
                {
                    loot.TakeCoins(_screens.Party.Purse);
                    _screens.RefreshAll();
                })));
            }

            var list = new ScrollView();
            list.AddToClassList("side-list");
            if (loot.IsEmpty)
            {
                list.Add(UiKit.Label("Nothing left.", "muted"));
            }

            foreach (var item in loot.Items.ToList())
            {
                list.Add(_screens.Inventory.ItemRow(item, () => ItemSource.InLoot(item), () => Take(ItemSource.InLoot(item))));
            }

            _body.Add(list);
            _body.Add(UiKit.Button($"Take all ({_screens.SelectedMember.Name})", () =>
            {
                var stashed = loot.TakeAll(_screens.SelectedMember.Inventory, _screens.Party.Purse, _screens.Party.Stash);
                _screens.Say(stashed > 0 ? $"{stashed} item(s) didn't fit and went to the party stash." : string.Empty);
                _screens.RefreshAll();
            }, "crpg-button--primary"));
        }

        /// <summary>Puts an item into the selected member's pack (buying it from a shop).</summary>
        public void Take(ItemSource source)
        {
            _screens.Say(ItemMover.ToPack(source, _screens.SelectedMember.Inventory, _screens.Places) ?? string.Empty);
            _screens.RefreshAll();
        }
    }
}
