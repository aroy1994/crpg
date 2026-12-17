using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Inventory
{
    /// <summary>What defeated enemies left behind, shown in the loot window. Coins go straight to the party purse when taken.</summary>
    public sealed class LootPile
    {
        private readonly List<InventoryItem> _items = new List<InventoryItem>();

        public IReadOnlyList<InventoryItem> Items => _items;

        public int Copper { get; private set; }

        public bool IsEmpty => _items.Count == 0 && Copper == 0;

        public event Action Changed;

        /// <summary>Adds a defeated creature's gear and coins (its data's loot list).</summary>
        public void AddFrom(CreatureData creature, ContentRegistry registry)
        {
            AddSpecs(creature.Loot, registry);
            Copper += creature.LootCopper;
            Changed?.Invoke();
        }

        /// <summary>DD-4: adds items by spec ("item.rope", "item.1st-rank-scroll@spell.heal"); repeats stack where items stack.</summary>
        public void AddSpecs(IEnumerable<string> specs, ContentRegistry registry)
        {
            foreach (var group in (specs ?? Enumerable.Empty<string>()).GroupBy(spec => spec))
            {
                var item = registry.Get<ItemData>(ItemSpec.ItemId(group.Key));
                var spellId = ItemSpec.SpellId(group.Key);
                var spell = spellId == null ? null : registry.Get<SpellData>(spellId);
                if (item.Stacks())
                {
                    Add(new InventoryItem(item, group.Count()) { Spell = spell });
                }
                else
                {
                    foreach (var _ in group)
                    {
                        Add(new InventoryItem(item) { Spell = spell });
                    }
                }
            }
        }

        /// <summary>Coins waiting to be picked up (a loaded save puts them back).</summary>
        public void AddCopper(int copper)
        {
            Copper += Math.Max(0, copper);
            Changed?.Invoke();
        }

        public void Add(InventoryItem item)
        {
            var stack = item.Item.Stacks() ? _items.FirstOrDefault(i => i.StacksWith(item)) : null;
            if (stack != null)
            {
                stack.Quantity += item.Quantity;
            }
            else
            {
                _items.Add(item);
            }

            Changed?.Invoke();
        }

        /// <summary>Moves an item into a character's pack. False if there's no room.</summary>
        public bool TryTake(InventoryItem item, CharacterInventory taker)
        {
            if (!_items.Contains(item) || !taker.Grid.TryAdd(item))
            {
                return false;
            }

            _items.Remove(item);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Takes an item out of the pile (to place it somewhere particular). False if it isn't here.</summary>
        public bool Remove(InventoryItem item)
        {
            if (!_items.Remove(item))
            {
                return false;
            }

            Changed?.Invoke();
            return true;
        }

        public void TakeCoins(Purse purse)
        {
            purse.Add(Copper);
            Copper = 0;
            Changed?.Invoke();
        }

        /// <summary>Takes everything that fits; what doesn't fit stays. Returns how many items were left behind.</summary>
        public int TakeAll(CharacterInventory taker, Purse purse)
        {
            TakeCoins(purse);
            foreach (var item in _items.ToList())
            {
                TryTake(item, taker);
            }

            return _items.Count;
        }

        /// <summary>
        /// DD-3/DD-4: takes everything; what doesn't fit in the pack goes to the party stash. Returns how many went to
        /// the stash (the UI says so).
        /// </summary>
        public int TakeAll(CharacterInventory taker, Purse purse, Stash overflow)
        {
            var left = TakeAll(taker, purse);
            if (left == 0 || overflow == null)
            {
                return 0;
            }

            foreach (var item in _items.ToList())
            {
                _items.Remove(item);
                overflow.Add(item);
            }

            Changed?.Invoke();
            return left;
        }

        /// <summary>DD-4: puts one item in the pack, or in the stash when the pack is full. True if it went to the stash.</summary>
        public bool TakeOrStash(InventoryItem item, CharacterInventory taker, Stash overflow)
        {
            if (TryTake(item, taker))
            {
                return false;
            }

            if (overflow == null || !Remove(item))
            {
                return false;
            }

            overflow.Add(item);
            return true;
        }
    }
}
