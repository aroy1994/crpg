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
        {
            Name = name;
            Stock = (stock ?? throw new ArgumentNullException(nameof(stock))).ToList();
        }

        public string Name { get; }

        public IReadOnlyList<ItemData> Stock { get; }

        public static int BuyPrice(ItemData item, int quantity = 1) => item.PriceCopper * quantity;

        /// <summary>What the merchant pays, rounded down to the copper.</summary>
        public static int SellPrice(ItemData item, int quantity = 1)
        {
            var total = item.PriceCopper * quantity;
            return item.SellsAtFullPrice ? total : total / 2;
        }

        /// <summary>Buys one into the buyer's pack. Returns why not, or null on success.</summary>
        public string TryBuy(ItemData item, Purse purse, CharacterInventory buyer)
        {
            if (!Stock.Contains(item))
            {
                return $"{Name} doesn't sell {item.Name}.";
            }

            if (!purse.CanAfford(BuyPrice(item)))
            {
                return $"Not enough money: {item.Name} costs {Purse.Format(BuyPrice(item))}.";
            }

            var bought = new InventoryItem(item);
            if (!buyer.Grid.TryAdd(bought))
            {
                return "There's no room in the pack.";
            }

            purse.TrySpend(BuyPrice(item));
            return null;
        }

        /// <summary>Sells a whole item or stack from the character (grid or slot) for its sell price.</summary>
        public void Sell(InventoryItem item, Purse purse, CharacterInventory seller)
        {
            if (!seller.Remove(item))
            {
                throw new InvalidOperationException($"{item} isn't carried by this character.");
            }

            purse.Add(SellPrice(item.Item, item.Quantity));
        }
    }
}
