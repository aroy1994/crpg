using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Items;

namespace Crpg.Game.Inventory
{
    /// <summary>
    /// One character's backpack grid plus what they wear and hold, and the Bulk of it all. Moving things between
    /// the grid and the slots never loses an item: if a displaced item has no room, the move doesn't happen.
    /// </summary>
    public sealed class CharacterInventory
    {
        public CharacterInventory(int gridWidth = InventoryGrid.DefaultWidth, int gridHeight = InventoryGrid.DefaultHeight)
        {
            Grid = new InventoryGrid(gridWidth, gridHeight);
            Grid.Changed += () => Changed?.Invoke();
        }

        public InventoryGrid Grid { get; }

        public CharacterEquipment Equipment { get; } = new CharacterEquipment();

        /// <summary>Raised when anything moves, is equipped, added or removed.</summary>
        public event Action Changed;

        public IEnumerable<InventoryItem> AllItems => Grid.Items.Concat(Equipment.All);

        /// <summary>
        /// Everything carried. Worn armor counts its listed Bulk; armor carried in the pack counts 1 more
        /// (Player Core, see <see cref="BulkRules.CarriedArmor"/>).
        /// </summary>
        public Bulk TotalBulk
        {
            get
            {
                var packed = Grid.Items.Select(i => i.Item is ArmorData ? BulkRules.CarriedArmor(i.Bulk) : i.Bulk);
                return Bulk.Sum(packed.Concat(Equipment.All.Select(i => i.Bulk)));
            }
        }

        /// <summary>
        /// Equips an item from the grid (or from outside, e.g. the stash). Whatever it displaces goes into the grid;
        /// if there's no room for that, nothing changes. Returns why it failed, or null.
        /// </summary>
        public string TryEquip(InventoryItem item, EquipSlot slot)
        {
            var reason = Equipment.WhyNot(item, slot);
            if (reason != null)
            {
                return reason;
            }

            // Moving between slots (main hand to off hand) takes it out of the old one first.
            var itemOldSlot = Equipment.SlotOf(item);
            Equipment.Unequip(item);
            var wasInGrid = Grid.Contains(item);
            var gridPosition = wasInGrid ? Grid.PositionOf(item) : default;
            if (wasInGrid)
            {
                Grid.Remove(item);
            }

            // Make room first so a full pack can't swallow an item.
            var displaced = Equipment.Displaced(item, slot);
            var oldSlots = displaced.Select(d => Equipment.SlotOf(d).Value).ToList();
            var placed = new List<InventoryItem>();
            foreach (var old in displaced)
            {
                Equipment.Unequip(old);
                if (!Grid.TryAdd(old))
                {
                    foreach (var p in placed)
                    {
                        Grid.Remove(p);
                    }

                    if (wasInGrid)
                    {
                        Grid.TryPlace(item, gridPosition.X, gridPosition.Y);
                    }

                    for (var i = 0; i < displaced.Count; i++)
                    {
                        Equipment.Restore(displaced[i], oldSlots[i]);
                    }

                    if (itemOldSlot.HasValue)
                    {
                        Equipment.Restore(item, itemOldSlot.Value);
                    }

                    return "There's no room in the pack for what you'd take off.";
                }

                placed.Add(old);
            }

            Equipment.Equip(item, slot);
            Changed?.Invoke();
            return null;
        }

        /// <summary>Takes an equipped item off into the grid, at a cell if given. False if there's no room (there).</summary>
        public bool TryUnequip(InventoryItem item, GridPosition? at = null)
        {
            if (!Equipment.IsEquipped(item))
            {
                return false;
            }

            var spot = at ?? Grid.FindSpace(item);
            if (spot == null || !Grid.CanPlace(item, spot.Value.X, spot.Value.Y))
            {
                return false;
            }

            Equipment.Unequip(item);
            Grid.TryPlace(item, spot.Value.X, spot.Value.Y);
            Changed?.Invoke();
            return true;
        }

        /// <summary>The slot an item goes to when double-clicked: armor, shield to the off hand, weapons to the main hand, worn items.</summary>
        public static EquipSlot? DefaultSlotFor(InventoryItem item)
        {
            switch (item.Item)
            {
                case ArmorData _:
                    return EquipSlot.Armor;
                case ShieldData _:
                    return EquipSlot.OffHand;
                case WeaponData _:
                    return EquipSlot.MainHand;
                case MagicItemData magic when magic.Category == "worn":
                    return EquipSlot.Worn;
                default:
                    return null;
            }
        }

        /// <summary>Takes an item out of the character's possession entirely (grid or slot).</summary>
        public bool Remove(InventoryItem item)
        {
            if (Grid.Remove(item))
            {
                return true;
            }

            if (Equipment.Unequip(item))
            {
                Changed?.Invoke();
                return true;
            }

            return false;
        }

        /// <summary>Sets up a build's starting kit: armor worn, first weapon in hand, shield or a second one-handed weapon in the off hand, the rest packed.</summary>
        public void LoadStartingKit(BuiltCharacter built, ContentRegistry registry = null)
        {
            if (built.Armor != null)
            {
                Equipment.Equip(new InventoryItem(built.Armor), EquipSlot.Armor);
            }

            foreach (var weapon in built.Weapons)
            {
                var item = new InventoryItem(weapon);
                if (Equipment.MainHand == null)
                {
                    Equipment.Equip(item, EquipSlot.MainHand);
                }
                else
                {
                    Grid.TryAdd(item);
                }
            }

            if (built.Shield != null)
            {
                var shield = new InventoryItem(built.Shield);
                if (Equipment.WhyNot(shield, EquipSlot.OffHand) == null)
                {
                    Equipment.Equip(shield, EquipSlot.OffHand);
                }
                else
                {
                    Grid.TryAdd(shield);
                }
            }

            for (var i = 0; i < built.Gear.Count; i++)
            {
                var spellId = i < built.Build.Gear.Count ? ItemSpec.SpellId(built.Build.Gear[i]) : null;
                var spell = spellId != null && registry != null ? registry.Get<SpellData>(spellId) : null;
                Grid.TryAdd(new InventoryItem(built.Gear[i]) { Spell = spell });
            }

            Changed?.Invoke();
        }
    }
}
