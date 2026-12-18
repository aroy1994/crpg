using System.Collections.Generic;
using System.Linq;

namespace Crpg.Data
{
    /// <summary>
    /// FF-10: a small story left in the world with no quest marker, found by looking: a few props (and sometimes a
    /// person) placed like a town state, shown while its flags say so, and one thing to click that opens a short Yarn
    /// node (what the party sees, a choice or a letter to read). What it ties to (a favour, a person's memory, a
    /// reputation, a readable) is done in that node and in the people's topics.
    /// </summary>
    public sealed class FoundStoryData : TownStateData
    {
        /// <summary>What the clickable thing is called on hover ("An overturned cart").</summary>
        public string Touch { get; set; }

        /// <summary>The Yarn node it opens (Found_...).</summary>
        public string Node { get; set; }

        /// <summary>Where the clickable thing is (world x, z) and how big its click box is (meters, width and depth).</summary>
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public List<float> At { get; set; } = new List<float>();

        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public List<float> Size { get; set; } = new List<float> { 1.6f, 1.6f };

        /// <summary>The flag set the first time the party looks (flag.found-*).</summary>
        public string FoundFlag { get; set; }

        /// <summary>What triggers what, for docs/world-objects.md (draft).</summary>
        public string Ties { get; set; }

        /// <summary>The name of the clickable object in the scene (barks and examine lines point at it).</summary>
        public string ObjectName => "Found " + Touch;

        public override IEnumerable<string> CheckFields()
        {
            foreach (var problem in CheckState())
            {
                yield return problem;
            }

            if (string.IsNullOrWhiteSpace(Touch) || string.IsNullOrWhiteSpace(Node) || !Node.StartsWith("Found_"))
            {
                yield return "a found story needs a touch name and a Found_ node";
            }

            if (At.Count != 2 || Size.Count != 2 || Size.Any(s => s <= 0))
            {
                yield return "a found story needs at [x, z] and a size [w, d]";
            }

            if (string.IsNullOrWhiteSpace(Ties))
            {
                yield return "a found story says what it ties to";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            if (!string.IsNullOrEmpty(FoundFlag))
            {
                yield return new ContentReference("foundFlag", FoundFlag, typeof(FlagData));
            }
        }
    }
}
