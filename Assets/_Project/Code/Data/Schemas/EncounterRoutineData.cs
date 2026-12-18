using System.Collections.Generic;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// GG-2: an enemy group's day before any fight. Places are offsets in metres from the encounter's marker in the
    /// scene (x across, z forward, turned with the marker), so the data needs no scene coordinates.
    /// </summary>
    public sealed class EncounterRoutineData
    {
        public const string Camp = "camp";
        public const string Lair = "lair";
        public const string Wander = "wander";
        public const string Post = "post";

        public static readonly IReadOnlyCollection<string> KindNames = new[] { Camp, Lair, Wander, Post };

        /// <summary>camp: people with a watch, meals and sleep; lair: beasts that sleep through part of the day; wander: never sleeps, drifts about; post: holds its place.</summary>
        public string Kind { get; set; } = Post;

        /// <summary>The hours they sleep (from, to; wrapping past midnight). Equal: they never sleep.</summary>
        public int SleepFrom { get; set; }

        public int SleepTo { get; set; }

        /// <summary>How many stay awake on watch while the others sleep (at their posts, or walking the patrol).</summary>
        public int Watch { get; set; }

        /// <summary>How many walk the patrol by day (the first figures).</summary>
        public int Patrollers { get; set; }

        /// <summary>The patrol's turning points, walked in a loop.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<float[]> Patrol { get; set; } = new List<float[]>();

        /// <summary>Their fire, where they eat at meal hours and sleep around at night (null: they sleep where they stand).</summary>
        public float[] Fire { get; set; }

        /// <summary>The hours they gather at the fire to eat (an hour each).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<int> MealHours { get; set; } = new List<int>();

        /// <summary>How far a wanderer drifts from where it started (metres).</summary>
        public float WanderMetres { get; set; } = 3f;

        public IEnumerable<string> Check()
        {
            if (!((IList<string>)KindNames).Contains(Kind))
            {
                yield return $"routine: kind is one of {string.Join(", ", KindNames)}";
            }

            if (SleepFrom < 0 || SleepFrom > 23 || SleepTo < 0 || SleepTo > 23 || Watch < 0 || Patrollers < 0)
            {
                yield return "routine: hours are 0-23; watch and patrollers 0 or more";
            }

            if (Patrollers > 0 && Patrol.Count < 2)
            {
                yield return "routine: patrollers need at least two patrol points";
            }

            foreach (var point in Patrol)
            {
                if (point == null || point.Length != 2)
                {
                    yield return "routine: patrol points are [x, z]";
                }
            }

            if (Fire != null && Fire.Length != 2)
            {
                yield return "routine: the fire is [x, z]";
            }

            foreach (var hour in MealHours)
            {
                if (hour < 0 || hour > 23)
                {
                    yield return "routine: meal hours are 0-23";
                }
            }
        }
    }
}
