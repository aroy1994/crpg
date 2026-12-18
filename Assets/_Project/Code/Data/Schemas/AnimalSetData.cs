using System.Collections.Generic;
using System.Linq;

namespace Crpg.Data
{
    /// <summary>
    /// DD-10: the animals of a scene: chickens pecking in yards, dogs and cats about the doors, crows on the roofs, a
    /// horse at the stable, goats in Old Dell. Each group wanders its patch and scatters from the party. A group with
    /// no model shows as a placeholder shape, and only while the developer switch is on.
    /// </summary>
    public sealed class AnimalSetData : ContentItem
    {
        public static readonly IReadOnlyCollection<string> Kinds = new[]
        {
            "chicken", "dog", "cat", "crow", "horse", "goat",
            // FF-1: the valley's wildlife.
            "sparrow", "heron", "owl", "squirrel", "fish", "frog", "moths", "fox", "deer",
        };

        public string Scene { get; set; }

        public List<AnimalGroupData> Groups { get; set; } = new List<AnimalGroupData>();

        public override IEnumerable<string> CheckFields()
        {
            if (string.IsNullOrWhiteSpace(Scene))
            {
                yield return "an animal set needs a scene";
            }

            foreach (var g in Groups)
            {
                if (!Kinds.Contains(g.Kind))
                {
                    yield return $"{g.Id}: kind \"{g.Kind}\" must be one of {string.Join(", ", Kinds)}";
                }

                if (g.At == null || g.At.Count != 2 || g.Count < 1 || g.Radius <= 0f)
                {
                    yield return $"{g.Id}: needs at [x, z], a count of 1 or more and a radius";
                }
            }
        }
    }

    public sealed class AnimalGroupData
    {
        public string Id { get; set; }

        public string Kind { get; set; }

        /// <summary>The patch's centre [x, z] (crows: a roof; the height is found by looking down).</summary>
        public List<float> At { get; set; }

        public int Count { get; set; } = 1;

        /// <summary>How far from the centre they roam (metres).</summary>
        public float Radius { get; set; } = 3f;

        /// <summary>
        /// A Resources path of a model ("Wildlife/crow"), or a Meshy animal prefab ("meshy-animals/dog", MQ-7); empty:
        /// none yet, a placeholder in developer mode.
        /// </summary>
        public string Model { get; set; }

        /// <summary>Tethered (a horse at the rail): stands, shifts, never wanders or flees.</summary>
        public bool Tethered { get; set; }
    }
}
