using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Inventory
{
    /// <summary>
    /// DD-4: what the party has done with the world's pickups and containers, by their permanent ids: picked up,
    /// searched, unlocked, and what is left inside a container once it has been opened. Kept with the party, so it
    /// holds across areas, and saved.
    /// </summary>
    public sealed class WorldObjectLedger
    {
        private readonly Dictionary<string, WorldObjectRecord> _records = new Dictionary<string, WorldObjectRecord>();

        public IEnumerable<WorldObjectRecord> All => _records.Values.OrderBy(r => r.Id, StringComparer.Ordinal);

        public int Count => _records.Count;

        /// <summary>The record for an object (made on first use).</summary>
        public WorldObjectRecord For(string id)
        {
            if (!_records.TryGetValue(id, out var record))
            {
                record = new WorldObjectRecord(id);
                _records[id] = record;
            }

            return record;
        }

        public bool Has(string id) => _records.ContainsKey(id);

        public void Clear() => _records.Clear();

        /// <summary>
        /// What the object holds now: its data's contents the first time, then the same pile (what's left) every time
        /// after. A pickup already taken holds nothing.
        /// </summary>
        public LootPile PileFor(WorldObjectData data, ContentRegistry registry)
        {
            var record = For(data.Id);
            if (record.Pile == null)
            {
                record.Pile = new LootPile();
                if (!record.Taken)
                {
                    record.Pile.AddSpecs(data.Items, registry);

                    record.Pile.AddCopper(data.Copper);
                }
            }

            return record.Pile;
        }
    }

    /// <summary>DD-4: one world object's state.</summary>
    public sealed class WorldObjectRecord
    {
        public WorldObjectRecord(string id)
        {
            Id = id;
        }

        public string Id { get; }

        /// <summary>A pickup that has been picked up (it's gone from the world).</summary>
        public bool Taken { get; set; }

        /// <summary>A container that has been opened and looked through.</summary>
        public bool Searched { get; set; }

        /// <summary>DD-5: it belonged to someone and the party took it (theft is judged once per object).</summary>
        public bool Stolen { get; set; }

        /// <summary>A locked container whose lock has been opened.</summary>
        public bool Unlocked { get; set; }

        /// <summary>What's inside, once the game has made it (null: still as its data says).</summary>
        public LootPile Pile { get; set; }
    }
}
