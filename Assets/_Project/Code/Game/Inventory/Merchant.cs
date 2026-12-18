using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Inventory
{
    /// <summary>
    /// A shop. GM Core: items are bought at their full Price and sold for half, except art objects, gems and raw
    /// materials (and coins), which trade at full value. The merchant has endless stock of what it sells.
    /// </summary>
    public sealed class Merchant
    {
        public Merchant(string name, IEnumerable<ItemData> stock)
            : this(name, (stock ?? throw new ArgumentNullException(nameof(stock))).Select(i => new MerchantOffer(i)))
        {
        }

        public Merchant(string name, IEnumerable<MerchantOffer> offers)
        {
            Name = name;
            Offers = (offers ?? throw new ArgumentNullException(nameof(offers))).ToList();
            Stock = Offers.Select(o => o.Item).Distinct().ToList();
        }

        public string Name { get; }

        /// <summary>DD-3: this merchant buys Touched remains (the chapel, to burn them); every other one refuses.</summary>
        public bool BuysTouched { get; set; }

        /// <summary>The trait on things the Touch has warped.</summary>
        public const string TouchedTrait = "trait.touched";

        /// <summary>Why this merchant won't buy the item, or null when it will.</summary>
        public string WhyNotBuy(ItemData item) =>
            item != null && !BuysTouched && item.Traits != null && item.Traits.Contains(TouchedTrait) ? $"{Name} won't touch it. The chapel takes such things, to burn." : Refuses?.Invoke(item);

        /// <summary>GG-6: the keeper's own refusals (what they've no use for, or won't trade after a theft); null: none.</summary>
        public Func<ItemData, string> Refuses { get; set; }

        /// <summary>GG-5: the whole price factor for an item (story, stock, opinion, haggle, inside the limit). When set it
        /// replaces <see cref="PriceFactor"/> and <see cref="ItemFactor"/>, which it already folds in.</summary>
        public Func<ItemData, double> BuyFactor { get; set; }

        /// <summary>GG-5: the factor on what the keeper pays (null: the rules' half price).</summary>
        public Func<ItemData, double> SellFactor { get; set; }

        /// <summary>GG-5: how many are left (null: endless), and what happens on a sale to the party.</summary>
        public Func<ItemData, int> Left { get; set; }

        public Action<ItemData> Sold { get; set; }

        /// <summary>GG-6: this visit's haggles, by item ID (a price shift; tried once per item per visit).</summary>
        public System.Collections.Generic.Dictionary<string, double> Haggles { get; } = new System.Collections.Generic.Dictionary<string, double>();

        /// <summary>What the keeper pays for a whole stack now.</summary>
        public int SellPriceOf(ItemData item, int quantity = 1) =>
            SellFactor == null ? SellPrice(item, quantity) : (int)Math.Floor(SellPrice(item, quantity) * SellFactor(item));

        /// <summary>U-1: what the shop lists, one row each; a scroll offer names its spell.</summary>
        public IReadOnlyList<MerchantOffer> Offers { get; }

        /// <summary>The items behind the offers (a scroll stocked with two spells is listed once).</summary>
        public IReadOnlyList<ItemData> Stock { get; }

        /// <summary>Builds a shop's offers from its data stock ("item.id" or "item.id@spell.id").</summary>
        public static IEnumerable<MerchantOffer> OffersFrom(IEnumerable<string> specs, ContentRegistry registry)
        {
            foreach (var spec in specs)
            {
                var itemId = ItemSpec.ItemId(spec);
                var spellId = ItemSpec.SpellId(spec);
                if (!registry.Contains(itemId) || (spellId != null && !registry.Contains(spellId)))
                {
                    continue;
                }

                yield return new MerchantOffer(registry.Get<ItemData>(itemId), spellId == null ? null : registry.Get<SpellData>(spellId));
            }
        }

        public static int BuyPrice(ItemData item, int quantity = 1) => item.PriceCopper * quantity;

        /// <summary>FF-2: what the keeper remembers of the party bends their prices (a factor; 1 for most).</summary>
        public double PriceFactor { get; set; } = 1;

        /// <summary>This keeper's price for the party.</summary>
        public int PriceOf(ItemData item, int quantity = 1) =>
            (int)Math.Round(BuyPrice(item, quantity) * (BuyFactor?.Invoke(item) ?? PriceFactor * (ItemFactor?.Invoke(item.Id) ?? 1)));

        /// <summary>FF-15: a factor for one item (market day's cheaper food); null for none.</summary>
        public Func<string, double> ItemFactor { get; set; }

        /// <summary>What the merchant pays, rounded down to the copper.</summary>
        public static int SellPrice(ItemData item, int quantity = 1)
        {
            var total = item.PriceCopper * quantity;
            return item.SellsAtFullPrice ? total : total / 2;
        }

        /// <summary>Buys one plain copy (no spell) into the buyer's pack. Returns why not, or null on success.</summary>
        public string TryBuy(ItemData item, Purse purse, CharacterInventory buyer)
        {
            var offer = Offers.FirstOrDefault(o => o.Item == item && o.Spell == null) ?? Offers.FirstOrDefault(o => o.Item == item);
            return offer == null ? $"{Name} doesn't sell {item.Name}." : TryBuy(offer, purse, buyer);
        }

        /// <summary>Buys one copy of an offer (a scroll comes with its spell). Returns why not, or null on success.</summary>
        public string TryBuy(MerchantOffer offer, Purse purse, CharacterInventory buyer)
        {
            if (offer == null || !Offers.Any(o => o.Spec == offer.Spec))
            {
                return $"{Name} doesn't sell {offer?.Name}.";
            }

            var item = offer.Item;
            if (Left != null && Left(item) <= 0)
            {
                return $"{Name} has sold out of {offer.Name}.";
            }

            if (!purse.CanAfford(PriceOf(item)))
            {
                return $"Not enough money: {offer.Name} costs {Purse.Format(PriceOf(item))}.";
            }

            var bought = new InventoryItem(item) { Spell = offer.Spell };
            if (!buyer.Grid.TryAdd(bought))
            {
                return "There's no room in the pack.";
            }

            purse.TrySpend(PriceOf(item));
            Sold?.Invoke(item);
            return null;
        }

        /// <summary>Sells a whole item or stack from the character (grid or slot) for its sell price.</summary>
        public void Sell(InventoryItem item, Purse purse, CharacterInventory seller)
        {
            if (!seller.Remove(item))
            {
                throw new InvalidOperationException($"{item} isn't carried by this character.");
            }

            purse.Add(SellPriceOf(item.Item, item.Quantity));
        }
    }

    /// <summary>U-1: one row in a shop: an item, and for a scroll or wand the spell it holds.</summary>
    public sealed class MerchantOffer
    {
        public MerchantOffer(ItemData item, SpellData spell = null)
        {
            Item = item ?? throw new ArgumentNullException(nameof(item));
            Spell = spell;
        }

        public ItemData Item { get; }

        public SpellData Spell { get; }

        public string Spec => ItemSpec.Format(Item.Id, Spell?.Id);

        /// <summary>"1st-rank Scroll: heal", or the item's name.</summary>
        public string Name => Spell == null ? Item.Name : $"{Item.Name}: {Spell.Name}";
    }
}
