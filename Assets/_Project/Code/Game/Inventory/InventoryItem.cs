using System;
using Crpg.Data;
using Crpg.Rules.Items;

namespace Crpg.Game.Inventory
{
    /// <summary>
    /// One item the party owns: which content item it is and how many. Consumables of the same kind stack
    /// (a stack of potions takes one grid space); everything else is one per instance.
    /// </summary>
    public sealed class InventoryItem
    {
        public InventoryItem(ItemData item, int quantity = 1)
        {
            Item = item ?? throw new ArgumentNullException(nameof(item));
            if (quantity < 1 || (!item.Stacks() && quantity != 1))
            {
                throw new ArgumentOutOfRangeException(nameof(quantity));
            }

            Quantity = quantity;
        }

        public ItemData Item { get; }

        public string ItemId => Item.Id;

        public int Quantity { get; internal set; }

        public int Width => Item.GridWidth;

        public int Height => Item.GridHeight;

        /// <summary>Each item's Bulk counts (10 light items make 1 Bulk).</summary>
        public Bulk Bulk => Item.BulkValue * Quantity;

        public int PriceCopper => Item.PriceCopper * Quantity;

        /// <summary>Hit Points this item has lost (a shield worn down by Shield Block); it stays until repaired.</summary>
        public int Damage { get; set; }

        public override string ToString() => Quantity > 1 ? $"{Item.Name} x{Quantity}" : Item.Name;
    }

    public static class ItemStacking
    {
        /// <summary>Consumables stack; gear, weapons, armor and magic items are one per space.</summary>
        public static bool Stacks(this ItemData item) => item.ItemType == ItemType.Consumable;
    }
}
