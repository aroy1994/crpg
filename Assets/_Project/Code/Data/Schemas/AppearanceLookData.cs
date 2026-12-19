using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// HH-13: a generated character's look, as data: the ancestry it was made for, the body type, every slider value,
    /// the colors and the IDs of the hair, beard, brows, marks and age. Never a mesh: the UMA layer builds the figure
    /// from this each time. Saved inside the build's appearance (<see cref="BuildAppearanceData.Look"/>). Anything left
    /// out (a slider, a color) means the ancestry's default, picked by <see cref="Seed"/>, so a save made before the
    /// generator (or a hand-written build) gets a default look by ancestry.
    /// </summary>
    public sealed class AppearanceLookData
    {
        public const int CurrentVersion = 1;

        /// <summary>Hair, beard or brows chosen as "none" (bald, clean-shaven); null means "the default for the seed".</summary>
        public const string None = "none";

        /// <summary>Format of this block, for migrations of its own.</summary>
        public int Version { get; set; } = CurrentVersion;

        /// <summary>The ancestry this look was made for; a respec into another ancestry refits it.</summary>
        public string Ancestry { get; set; }

        /// <summary>The profile's body type ID ("type-1", "type-2").</summary>
        public string BodyType { get; set; }

        /// <summary>Picks the defaults for anything not set (the same seed always gives the same look).</summary>
        public int Seed { get; set; }

        /// <summary>Slider look ID to value (0..1, UMA's DNA scale; the height slider's 0..1 runs over the body type's range).</summary>
        public Dictionary<string, float> Sliders { get; set; } = new Dictionary<string, float>();

        /// <summary>"#rrggbb" colors; null means the ancestry's default.</summary>
        public string Skin { get; set; }

        public string HairColor { get; set; }

        public string EyeColor { get; set; }

        /// <summary>Look IDs, or <see cref="None"/>; null means the default picked by the seed.</summary>
        public string Hair { get; set; }

        public string Beard { get; set; }

        public string Brows { get; set; }

        public List<string> Marks { get; set; } = new List<string>();

        public string Age { get; set; }

        public AppearanceLookData Clone() => JsonConvert.DeserializeObject<AppearanceLookData>(JsonConvert.SerializeObject(this));

        /// <summary>A stable text form of the whole look: two looks with the same key build the same figure.</summary>
        public string Key()
        {
            var text = new StringBuilder();
            text.Append(Version).Append('|').Append(Ancestry).Append('|').Append(BodyType).Append('|').Append(Seed);
            foreach (var pair in (Sliders ?? new Dictionary<string, float>()).OrderBy(p => p.Key, System.StringComparer.Ordinal))
            {
                text.Append('|').Append(pair.Key).Append('=').Append(pair.Value.ToString("0.###", CultureInfo.InvariantCulture));
            }

            text.Append('|').Append(Skin).Append('|').Append(HairColor).Append('|').Append(EyeColor);
            text.Append('|').Append(Hair).Append('|').Append(Beard).Append('|').Append(Brows).Append('|').Append(Age);
            text.Append('|').Append(string.Join(",", Marks ?? new List<string>()));
            return text.ToString();
        }
    }
}
