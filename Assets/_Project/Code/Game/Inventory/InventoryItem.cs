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

        /// <summary>The spell a scroll or wand holds (chosen per copy), or null.</summary>
        public SpellData Spell { get; set; }

        /// <summary>A staff's charges for today (from the daily preparations of whoever prepared it).</summary>
        public int Charges { get; set; }

        /// <summary>A wand's once-a-day casting has been used since the last rest.</summary>
        public bool UsedToday { get; set; }

        /// <summary>The item ID plus its spell, as build and loot data write it.</summary>
        public string Spec => ItemSpec.Format(ItemId, Spell?.Id);

        /// <summary>Name with the spell it holds, e.g. "1st-rank Scroll: heal".</summary>
        public string DisplayName => Spell == null ? Item.Name : $"{Item.Name}: {Spell.Name}";

        /// <summary>Copies that go in one stack: same item and the same spell.</summary>
        public bool StacksWith(InventoryItem other) => other != null && other.ItemId == ItemId && other.Spell?.Id == Spell?.Id;

        public override string ToString() => Quantity > 1 ? $"{DisplayName} x{Quantity}" : DisplayName;
    }

    public static class ItemStacking
    {
        /// <summary>Consumables stack; gear, weapons, armor and magic items are one per space.</summary>
        public static bool Stacks(this ItemData item) => item.ItemType == ItemType.Consumable;
    }
}
