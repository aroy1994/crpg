using System;
using System.Collections.Generic;
using System.Linq;

namespace Crpg.Game.Inventory
{
    /// <summary>
    /// The shared party stash (M3 spec): no space or Bulk limit, reachable out of combat (a chest in the test scene,
    /// camp and town later). Consumables of the same kind stack.
    /// </summary>
    public sealed class Stash
    {
        private readonly List<InventoryItem> _items = new List<InventoryItem>();

        public IReadOnlyList<InventoryItem> Items => _items;

        public event Action Changed;

        public void Add(InventoryItem item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            var stack = item.Item.Stacks() ? _items.FirstOrDefault(i => i.ItemId == item.ItemId) : null;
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

        public bool Remove(InventoryItem item)
        {
            if (!_items.Remove(item))
            {
                return false;
            }

            Changed?.Invoke();
            return true;
        }
    }
}
