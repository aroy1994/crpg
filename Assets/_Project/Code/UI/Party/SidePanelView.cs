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

            // GG-5 and GG-6: what the keeper says about prices, and a robbed keeper's refusal.
            var shopData = _screens.ShopData;
            var party = _screens.Party;
            if (shopData != null)
            {
                var settings = Crpg.Game.Trade.Economy.Settings(Crpg.Unity.Content.ContentSource.Registry);
                foreach (var note in Crpg.Game.Trade.Economy.Holding(party, settings).Where(e => !string.IsNullOrEmpty(e.Note)).Select(e => e.Note).Distinct().Take(2))
                {
                    _body.Add(UiKit.Label(note, "muted"));
                }

                var refused = Crpg.Game.Trade.ShopEconomy.Refuses(shopData, party);
                if (refused != null)
                {
                    _body.Add(UiKit.Label(refused, "muted"));
                    _body.Add(UiKit.Button($"Make amends ({Purse.Format(settings.AmendsCopper)})", () =>
                    {
                        _screens.Say(Crpg.Game.Trade.ShopEconomy.MakeAmends(shopData, party, Crpg.Unity.Content.ContentSource.Registry) ?? "The keeper takes the coin, and nods.");
                        _screens.RefreshAll();
                    }, "side-amends"));
                    _body.Add(UiKit.Label("Party money: " + party.Purse, "gold"));
                    return;
                }

                _body.Add(UiKit.Label($"Restocks in {Crpg.Game.Trade.Economy.DaysToRestock(party, shopData.Id, settings)} day(s). Haggle once per item: Diplomacy, Deception or Intimidation (DC {Crpg.Game.Trade.Economy.HaggleDc(shopData.Level)}).", "muted"));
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
                var left = _merchant.Left?.Invoke(item);
                if (left != null)
                {
                    row.Add(UiKit.Label(left > 0 ? $"{left} left" : "sold out", "item-extra"));
                }

                var buy = UiKit.Button("Buy", () => Take(ItemSource.InShop(offer)));
                buy.SetEnabled(_screens.Party.Purse.CanAfford(_merchant.PriceOf(item)) && left != 0);
                row.Add(buy);
                if (shopData != null && !_merchant.Haggles.ContainsKey(item.Id))
                {
                    foreach (var (label, skill) in new[] { ("Haggle", "skill.diplomacy"), ("Bluff", "skill.deception"), ("Lean on", "skill.intimidation") })
                    {
                        row.Add(UiKit.Button(label, () =>
                        {
                            _screens.Say(_screens.Haggle(item, skill));
                            _screens.RefreshAll();
                        }, "side-haggle"));
                    }
                }
                _screens.Tip.Attach(row, () => InventoryView.Describe(item), () => item.Id);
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
