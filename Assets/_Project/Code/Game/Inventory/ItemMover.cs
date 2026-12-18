using System;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Inventory
{
    /// <summary>Where a dragged item comes from.</summary>
    public enum ItemPlace
    {
        Grid,
        Slot,
        Stash,
        Loot,
        Shop,
    }

    /// <summary>A dragged item and where it is now. Shop items aren't owned yet: <see cref="StockItem"/> is what would be bought.</summary>
    public sealed class ItemSource
    {
        private ItemSource(ItemPlace place, InventoryItem item, CharacterInventory owner, MerchantOffer offer)
        {
            Place = place;
            Item = item;
            Owner = owner;
            Offer = offer;
        }

        public ItemPlace Place { get; }

        public InventoryItem Item { get; }

        /// <summary>The character carrying it (grid or slot), else null.</summary>
        public CharacterInventory Owner { get; }

        public ItemData StockItem => Offer?.Item;

        /// <summary>U-1: the shop row being bought (with a scroll's spell), else null.</summary>
        public MerchantOffer Offer { get; }

        public ItemData Data => Item?.Item ?? StockItem;

        public static ItemSource InGrid(CharacterInventory owner, InventoryItem item) => new ItemSource(ItemPlace.Grid, item, owner, null);

        public static ItemSource InSlot(CharacterInventory owner, InventoryItem item) => new ItemSource(ItemPlace.Slot, item, owner, null);

        public static ItemSource InStash(InventoryItem item) => new ItemSource(ItemPlace.Stash, item, null, null);

        public static ItemSource InLoot(InventoryItem item) => new ItemSource(ItemPlace.Loot, item, null, null);

        public static ItemSource InShop(ItemData stockItem) => new ItemSource(ItemPlace.Shop, null, null, new MerchantOffer(stockItem));

        public static ItemSource InShop(MerchantOffer offer) => new ItemSource(ItemPlace.Shop, null, null, offer);
    }

    /// <summary>The shared places items move between: the stash, the loot pile, the party's money and the open shop.</summary>
    public sealed class ItemPlaces
    {
        public ItemPlaces(Stash stash, LootPile loot, Purse purse, Merchant merchant = null)
        {
            Stash = stash ?? throw new ArgumentNullException(nameof(stash));
            Loot = loot ?? throw new ArgumentNullException(nameof(loot));
            Purse = purse ?? throw new ArgumentNullException(nameof(purse));
            Merchant = merchant;
        }

        public Stash Stash { get; }

        public LootPile Loot { get; }

        public Purse Purse { get; }

        public Merchant Merchant { get; set; }
    }

    /// <summary>
    /// Moves items between characters' grids and slots, the stash, the loot pile and a shop, for drag and drop.
    /// Each move either happens completely or not at all; failures say why (null means it worked).
    /// </summary>
    public static class ItemMover
    {
        /// <summary>Into a character's pack at a cell. From the shop this buys (the cell is a preference: it goes where it fits).</summary>
        public static string ToGrid(ItemSource source, CharacterInventory target, GridPosition at, ItemPlaces places)
        {
            if (source.Place == ItemPlace.Shop)
            {
                return Buy(source, target, places);
            }

            var item = source.Item;
            if (source.Place == ItemPlace.Grid && source.Owner == target)
            {
                return target.Grid.TryPlace(item, at.X, at.Y) ? null : "It doesn't fit there.";
            }

            if (source.Place == ItemPlace.Slot && source.Owner == target)
            {
                return target.TryUnequip(item, at) ? null : "It doesn't fit there.";
            }

            if (!target.Grid.CanPlace(item, at.X, at.Y))
            {
                return "It doesn't fit there.";
            }

            Detach(source, places);
            target.Grid.TryPlace(item, at.X, at.Y);
            return null;
        }

        /// <summary>Into a character's pack wherever it fits (dropped on their portrait, or "take").</summary>
        public static string ToPack(ItemSource source, CharacterInventory target, ItemPlaces places)
        {
            if (source.Place == ItemPlace.Shop)
            {
                return Buy(source, target, places);
            }

            if (source.Owner == target && source.Place == ItemPlace.Grid)
            {
                return null;
            }

            var space = target.Grid.FindSpace(source.Item);
            return space == null ? "There's no room in the pack." : ToGrid(source, target, space.Value, places);
        }

        /// <summary>Into an equipment slot. Whatever it displaces goes into the target's pack.</summary>
        public static string ToSlot(ItemSource source, CharacterInventory target, EquipSlot slot, ItemPlaces places)
        {
            if (source.Place == ItemPlace.Shop)
            {
                return "Buy it first.";
            }

            var item = source.Item;
            var reason = target.Equipment.WhyNot(item, slot);
            if (reason != null)
            {
                return reason;
            }

            if (source.Owner == target)
            {
                return target.TryEquip(item, slot);
            }

            var oldSlot = source.Place == ItemPlace.Slot ? source.Owner.Equipment.SlotOf(item) : null;
            Detach(source, places);
            reason = target.TryEquip(item, slot);
            if (reason != null)
            {
                Reattach(source, places, oldSlot);
            }

            return reason;
        }

        public static string ToStash(ItemSource source, ItemPlaces places)
        {
            if (source.Place == ItemPlace.Shop)
            {
                return "Buy it first.";
            }

            if (source.Place == ItemPlace.Stash)
            {
                return null;
            }

            Detach(source, places);
            places.Stash.Add(source.Item);
            return null;
        }

        /// <summary>Sells a carried or stashed item to the open shop.</summary>
        public static string Sell(ItemSource source, ItemPlaces places)
        {
            if (places.Merchant == null)
            {
                return "No merchant is open.";
            }

            if (source.Place == ItemPlace.Shop)
            {
                return null;
            }

            var refused = places.Merchant.WhyNotBuy(source.Item.Item);
            if (refused != null)
            {
                return refused;
            }

            Detach(source, places);
            places.Purse.Add(places.Merchant.SellPriceOf(source.Item.Item, source.Item.Quantity));
            return null;
        }

        private static string Buy(ItemSource source, CharacterInventory target, ItemPlaces places)
        {
            return places.Merchant == null ? "No merchant is open." : places.Merchant.TryBuy(places.Merchant.Offers.FirstOrDefault(o => o.Spec == source.Offer?.Spec) ?? source.Offer, places.Purse, target);
        }

        private static void Detach(ItemSource source, ItemPlaces places)
        {
            switch (source.Place)
            {
                case ItemPlace.Grid:
                case ItemPlace.Slot:
                    source.Owner.Remove(source.Item);
                    break;
                case ItemPlace.Stash:
                    places.Stash.Remove(source.Item);
                    break;
                case ItemPlace.Loot:
                    places.Loot.Remove(source.Item);
                    break;
            }
        }

        /// <summary>Puts an item back after a move that failed half-way (it's always able to go back: the stash and loot have no limits, and its old pack space is free).</summary>
        private static void Reattach(ItemSource source, ItemPlaces places, EquipSlot? oldSlot)
        {
            switch (source.Place)
            {
                case ItemPlace.Grid:
                case ItemPlace.Slot:
                    if (oldSlot.HasValue && source.Owner.TryEquip(source.Item, oldSlot.Value) == null)
                    {
                        break;
                    }

                    if (!source.Owner.Grid.TryAdd(source.Item))
                    {
                        places.Stash.Add(source.Item);
                    }

                    break;
                case ItemPlace.Stash:
                    places.Stash.Add(source.Item);
                    break;
                case ItemPlace.Loot:
                    places.Loot.Add(source.Item);
                    break;
            }
        }
    }
}
