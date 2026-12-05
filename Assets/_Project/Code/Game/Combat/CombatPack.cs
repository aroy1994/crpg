using System.Collections.Generic;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Combat
{
    /// <summary>
    /// The consumables a combatant can use in a fight (potions, elixirs, bombs), with counts. What's used is recorded so
    /// the inventory can be brought up to date when the fight ends.
    /// </summary>
    public sealed class CombatPack
    {
        private readonly Dictionary<string, ConsumableData> _items = new Dictionary<string, ConsumableData>();
        private readonly Dictionary<string, int> _counts = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _used = new Dictionary<string, int>();

        public CombatPack(IEnumerable<(ConsumableData item, int count)> items = null)
        {
            foreach (var (item, count) in items ?? Enumerable.Empty<(ConsumableData, int)>())
            {
                Add(item, count);
            }
        }

        /// <summary>Distinct items still in the pack.</summary>
        public IEnumerable<ConsumableData> Items => _items.Values.Where(i => Count(i.Id) > 0);

        /// <summary>How many of each item were used, by item ID.</summary>
        public IReadOnlyDictionary<string, int> Used => _used;

        public int Count(string itemId) => _counts.TryGetValue(itemId, out var n) ? n : 0;

        public void Add(ConsumableData item, int count = 1)
        {
            _items[item.Id] = item;
            _counts[item.Id] = Count(item.Id) + count;
        }

        /// <summary>Takes one out. False if there's none.</summary>
        public bool Use(string itemId)
        {
            if (Count(itemId) <= 0)
            {
                return false;
            }

            _counts[itemId]--;
            _used[itemId] = (_used.TryGetValue(itemId, out var n) ? n : 0) + 1;
            return true;
        }
    }
}
