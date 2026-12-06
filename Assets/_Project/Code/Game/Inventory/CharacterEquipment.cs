using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Inventory
{
    public enum EquipSlot
    {
        Armor,
        MainHand,
        OffHand,
        Worn,
    }

    /// <summary>
    /// What a character is wearing and holding (M3 spec: armor, main hand, off hand or shield, a simple list of worn
    /// items). A two-handed weapon in the main hand leaves the off hand empty.
    /// </summary>
    public sealed class CharacterEquipment
    {
        /// <summary>Worn items are capped at the invested-item limit (GM Core: no more than 10 invested items a day).</summary>
        public const int MaxWornItems = 10;

        private readonly List<InventoryItem> _worn = new List<InventoryItem>();

        public InventoryItem Armor { get; private set; }

        public InventoryItem MainHand { get; private set; }

        public InventoryItem OffHand { get; private set; }

        public IReadOnlyList<InventoryItem> Worn => _worn;

        public bool OffHandBlocked => MainHand?.Item is WeaponData weapon && weapon.Hands >= 2;

        public IEnumerable<InventoryItem> All
        {
            get
            {
                var held = new[] { Armor, MainHand, OffHand }.Where(i => i != null);
                return held.Concat(_worn);
            }
        }

        public InventoryItem In(EquipSlot slot)
        {
            switch (slot)
            {
                case EquipSlot.Armor: return Armor;
                case EquipSlot.MainHand: return MainHand;
                case EquipSlot.OffHand: return OffHand;
                default: return null;
            }
        }

        /// <summary>Why the item can't go in the slot, or null if it can.</summary>
        public string WhyNot(InventoryItem item, EquipSlot slot)
        {
            var data = item.Item;
            switch (slot)
            {
                case EquipSlot.Armor:
                    return data is ArmorData ? null : $"{data.Name} isn't armor.";
                case EquipSlot.MainHand:
                    return data is WeaponData ? null : $"{data.Name} isn't a weapon.";
                case EquipSlot.OffHand:
                    // A two-hander in the main hand is simply put away to free the hand (see Displaced).
                    if (data is ShieldData)
                    {
                        return null;
                    }

                    if (data is WeaponData weapon)
                    {
                        return weapon.Hands >= 2 ? $"{data.Name} needs both hands; put it in the main hand." : null;
                    }

                    // A light source (a torch, a lantern) is carried in the off hand (M7).
                    return data.LightBrightFeet > 0 ? null : $"{data.Name} can't be held in the off hand.";
                case EquipSlot.Worn:
                    // Mundane garments that hide the Mark (a high collar, a hood, gloves) can be worn too (B-7).
                    if (!data.HidesMark && (!(data is MagicItemData magic) || magic.Category != "worn"))
                    {
                        return $"{data.Name} isn't a worn item.";
                    }

                    return _worn.Count >= MaxWornItems ? $"No more than {MaxWornItems} worn items." : null;
                default:
                    return "Unknown slot.";
            }
        }

        /// <summary>
        /// Puts the item in the slot and returns whatever it pushed out (the old item, and the off-hand item when a
        /// two-handed weapon goes in the main hand). Throws if it can't go there; check <see cref="WhyNot"/> first.
        /// </summary>
        public List<InventoryItem> Equip(InventoryItem item, EquipSlot slot)
        {
            var reason = WhyNot(item, slot);
            if (reason != null)
            {
                throw new InvalidOperationException(reason);
            }

            var displaced = Displaced(item, slot);
            foreach (var old in displaced)
            {
                Unequip(old);
            }

            switch (slot)
            {
                case EquipSlot.Armor:
                    Armor = item;
                    break;
                case EquipSlot.MainHand:
                    MainHand = item;
                    break;
                case EquipSlot.OffHand:
                    OffHand = item;
                    break;
                case EquipSlot.Worn:
                    _worn.Add(item);
                    break;
            }

            return displaced;
        }

        /// <summary>What equipping the item would take off: the slot's old item, the off-hand item when a two-hander goes in the main hand, and a two-hander when something goes in the off hand.</summary>
        public List<InventoryItem> Displaced(InventoryItem item, EquipSlot slot)
        {
            var displaced = new List<InventoryItem>();
            switch (slot)
            {
                case EquipSlot.Armor:
                    Add(displaced, Armor);
                    break;
                case EquipSlot.MainHand:
                    Add(displaced, MainHand);
                    if (item.Item is WeaponData weapon && weapon.Hands >= 2)
                    {
                        Add(displaced, OffHand);
                    }

                    break;
                case EquipSlot.OffHand:
                    Add(displaced, OffHand);
                    if (OffHandBlocked)
                    {
                        Add(displaced, MainHand);
                    }

                    break;
            }

            displaced.Remove(item);
            return displaced;
        }

        /// <summary>Takes the item off wherever it is. False if it wasn't equipped.</summary>
        public bool Unequip(InventoryItem item)
        {
            if (item == null)
            {
                return false;
            }

            if (Armor == item)
            {
                Armor = null;
            }
            else if (MainHand == item)
            {
                MainHand = null;
            }
            else if (OffHand == item)
            {
                OffHand = null;
            }
            else
            {
                return _worn.Remove(item);
            }

            return true;
        }

        public bool IsEquipped(InventoryItem item) => All.Contains(item);

        /// <summary>The slot an equipped item is in, or null.</summary>
        public EquipSlot? SlotOf(InventoryItem item)
        {
            if (item == null)
            {
                return null;
            }

            if (Armor == item)
            {
                return EquipSlot.Armor;
            }

            if (MainHand == item)
            {
                return EquipSlot.MainHand;
            }

            if (OffHand == item)
            {
                return EquipSlot.OffHand;
            }

            return _worn.Contains(item) ? EquipSlot.Worn : (EquipSlot?)null;
        }

        /// <summary>Puts an item straight back where it was, skipping the checks (used to undo a failed move).</summary>
        internal void Restore(InventoryItem item, EquipSlot slot)
        {
            switch (slot)
            {
                case EquipSlot.Armor:
                    Armor = item;
                    break;
                case EquipSlot.MainHand:
                    MainHand = item;
                    break;
                case EquipSlot.OffHand:
                    OffHand = item;
                    break;
                case EquipSlot.Worn:
                    _worn.Add(item);
                    break;
            }
        }

        private static void Add(List<InventoryItem> list, InventoryItem item)
        {
            if (item != null)
            {
                list.Add(item);
            }
        }
    }
}
