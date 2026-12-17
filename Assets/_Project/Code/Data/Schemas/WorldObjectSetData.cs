using System.Collections.Generic;
using System.Linq;

namespace Crpg.Data
{
    /// <summary>
    /// DD-4: the pickups and containers of one scene, each put where someone would have left it (the "why" says who and
    /// why; docs/world-objects.md lists them all). The editor places them in the scene from this file
    /// (Crpg > World > Place World Objects); the game reads what each holds from here, so contents can change without
    /// touching the scene. Saves record what was taken by each object's permanent Id.
    /// </summary>
    public sealed class WorldObjectSetData : ContentItem
    {
        /// <summary>The scene the objects stand in.</summary>
        public string Scene { get; set; }

        public List<WorldObjectData> Objects { get; set; } = new List<WorldObjectData>();

        public override IEnumerable<ContentReference> References()
        {
            return base.References().Concat((Objects ?? new List<WorldObjectData>()).SelectMany(o =>
                (o.Items ?? new List<string>()).Select(spec => new ContentReference(o.Id + " item", ItemSpec.ItemId(spec), typeof(ItemData)))
                .Concat((o.Items ?? new List<string>()).Where(spec => ItemSpec.SpellId(spec) != null).Select(spec => new ContentReference(o.Id + " spell", ItemSpec.SpellId(spec), typeof(SpellData))))
                .Concat(string.IsNullOrEmpty(o.Key) ? Enumerable.Empty<ContentReference>() : new[] { new ContentReference(o.Id + " key", o.Key, typeof(ItemData)) })));
        }

        public override IEnumerable<string> CheckFields()
        {
            if (string.IsNullOrWhiteSpace(Scene))
            {
                yield return "Scene: needed.";
            }

            foreach (var o in Objects ?? new List<WorldObjectData>())
            {
                if (string.IsNullOrWhiteSpace(o.Id) || !o.Id.StartsWith("wo."))
                {
                    yield return $"\"{o.Id}\": a world object id starts with \"wo.\".";
                }

                if (o.Kind != WorldObjectData.Pickup && o.Kind != WorldObjectData.Container)
                {
                    yield return $"{o.Id}: kind must be \"{WorldObjectData.Pickup}\" or \"{WorldObjectData.Container}\".";
                }

                if (string.IsNullOrWhiteSpace(o.Name) || string.IsNullOrWhiteSpace(o.Why))
                {
                    yield return $"{o.Id}: needs a name and a why.";
                }

                if ((o.Items == null || o.Items.Count == 0) && o.Copper <= 0)
                {
                    yield return $"{o.Id}: holds nothing.";
                }

                if (o.Kind == WorldObjectData.Pickup && !string.IsNullOrEmpty(o.Lock))
                {
                    yield return $"{o.Id}: a pickup can't be locked.";
                }

                if (o.Offset != null && o.Offset.Count != 2)
                {
                    yield return $"{o.Id}: offset is [x, z].";
                }
            }

            foreach (var duplicate in (Objects ?? new List<WorldObjectData>()).GroupBy(o => o.Id).Where(g => g.Count() > 1))
            {
                yield return $"\"{duplicate.Key}\" is listed twice.";
            }
        }
    }

    /// <summary>DD-4: one pickup or container.</summary>
    public sealed class WorldObjectData
    {
        public const string Pickup = "pickup";
        public const string Container = "container";

        /// <summary>Permanent: saves name it ("wo.silverdell.smith-nail-crate").</summary>
        public string Id { get; set; }

        /// <summary>pickup (click to take) or container (opens a search window).</summary>
        public string Kind { get; set; } = Pickup;

        /// <summary>The model: a piece of the clutter set ("chest_wood", "herb_bundle").</summary>
        public string Model { get; set; }

        /// <summary>What it's called under the pointer and on the search window.</summary>
        public string Name { get; set; }

        /// <summary>The landmark it stands beside (a scene object's name); empty: X and Z are world positions.</summary>
        public string Near { get; set; }

        /// <summary>From the landmark, in meters [east, north]; or the world position when there's no landmark.</summary>
        public List<float> Offset { get; set; }

        public float Yaw { get; set; }

        /// <summary>Item specs it holds ("item.rope", "item.1st-rank-scroll@spell.heal").</summary>
        public List<string> Items { get; set; } = new List<string>();

        public int Copper { get; set; }

        /// <summary>A lock grade (poor, simple, average, good, superior) for a locked container; empty: not locked.</summary>
        public string Lock { get; set; }

        /// <summary>The key that opens the lock (an item id), if any.</summary>
        public string Key { get; set; }

        /// <summary>DD-5: whose it is (an individual or faction id); empty: nobody's (free to take).</summary>
        public string Owner { get; set; }

        /// <summary>Why it is here: who left it and what for (for docs/world-objects.md and the builder).</summary>
        public string Why { get; set; }
    }
}
