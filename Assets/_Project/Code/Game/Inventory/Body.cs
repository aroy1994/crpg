using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Inventory
{
    /// <summary>
    /// DD-3: someone or something defeated, lying where it fell, with what it carried. Each body has its own pile
    /// (searched one at a time, never pooled with the others). Bodies stay while the party is in the area and are
    /// saved with the scene.
    /// </summary>
    public sealed class Body
    {
        public Body(string id, string creatureId, string name, float x, float y, float z, LootPile pile = null)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            CreatureId = creatureId;
            Name = name;
            X = x;
            Y = y;
            Z = z;
            Pile = pile ?? new LootPile();
        }

        /// <summary>Unique in the scene; saves find the body again by it.</summary>
        public string Id { get; }

        public string CreatureId { get; }

        public string Name { get; }

        public float X { get; }

        public float Y { get; }

        public float Z { get; }

        public LootPile Pile { get; }

        /// <summary>The party has looked through it (it shows dimmer, with no glint).</summary>
        public bool Searched { get; set; }

        public bool IsEmpty => Pile.IsEmpty;

        /// <summary>A body carrying what the creature's data says it carries.</summary>
        public static Body Of(CreatureData creature, ContentRegistry registry, string id, float x, float y, float z)
        {
            var body = new Body(id, creature.Id, creature.Name, x, y, z);
            body.Pile.AddFrom(creature, registry);
            return body;
        }
    }

    /// <summary>The bodies in the current area. Leaving the area clears them.</summary>
    public sealed class BodyList
    {
        private readonly List<Body> _bodies = new List<Body>();

        public IReadOnlyList<Body> All => _bodies;

        public int Count => _bodies.Count;

        public event Action<Body> Added;

        public void Add(Body body)
        {
            if (_bodies.Any(b => b.Id == body.Id))
            {
                throw new InvalidOperationException($"There is already a body '{body.Id}'.");
            }

            _bodies.Add(body);
            Added?.Invoke(body);
        }

        public Body Find(string id) => _bodies.FirstOrDefault(b => b.Id == id);

        public void Clear() => _bodies.Clear();

        /// <summary>A fresh id for a new body: the creature's, numbered.</summary>
        public string NewId(string creatureId)
        {
            var stem = "body." + (creatureId ?? "unknown").Replace("creature.", string.Empty);
            var n = 1;
            while (_bodies.Any(b => b.Id == stem + "." + n))
            {
                n++;
            }

            return stem + "." + n;
        }
    }
}
