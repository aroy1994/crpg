using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// HH-9/HH-10/HH-11: what the character generator offers one ancestry ("appearance.dwarf"): its two body types (each
    /// a UMA base race and a height range), its own slider ranges (so a dwarf can't get an elf's ears), its colors
    /// (skin, or fur, scales or bark), and the hairstyles, beards, brows, marks and ages it may pick. A content pack adds
    /// an ancestry's generator by adding one of these; nothing in code lists ancestries.
    /// </summary>
    public sealed class AppearanceProfileData : ContentItem
    {
        public const string IdPrefix = "appearance.";

        [JsonProperty(Required = Required.Always)]
        public string AncestryId { get; set; }

        /// <summary>Always two today; the first is the default.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<BodyTypeData> BodyTypes { get; set; } = new List<BodyTypeData>();

        /// <summary>This ancestry's range for a slider, by slider ID; a slider not listed uses the slider's own range.</summary>
        public Dictionary<string, LookRangeData> Sliders { get; set; } = new Dictionary<string, LookRangeData>();

        /// <summary>What the skin color is called for this ancestry ("Skin", "Fur", "Scales", "Bark", "Feathers").</summary>
        public string SkinLabel { get; set; } = "Skin";

        [JsonProperty(Required = Required.Always)]
        public List<SwatchData> SkinTones { get; set; } = new List<SwatchData>();

        public List<SwatchData> HairColors { get; set; } = new List<SwatchData>();

        [JsonProperty(Required = Required.Always)]
        public List<SwatchData> EyeColors { get; set; } = new List<SwatchData>();

        /// <summary>Hairstyle look IDs; an empty list means only bald.</summary>
        public List<string> Hair { get; set; } = new List<string>();

        public List<string> Beards { get; set; } = new List<string>();

        public List<string> Brows { get; set; } = new List<string>();

        public List<string> Marks { get; set; } = new List<string>();

        [JsonProperty(Required = Required.Always)]
        public List<string> Ages { get; set; } = new List<string>();

        /// <summary>
        /// Features of the ancestry the UMA human base can't show yet (a muzzle, a beak, a tail), in words, for the
        /// owner's art list; shown nowhere in the game.
        /// </summary>
        public List<string> NotYetShown { get; set; } = new List<string>();

        public BodyTypeData BodyType(string id) => BodyTypes.FirstOrDefault(b => b.Id == id);

        public override IEnumerable<string> CheckFields()
        {
            if (Id != null && Id != IdPrefix + (AncestryId ?? string.Empty).Replace("ancestry.", string.Empty))
            {
                yield return $"an appearance profile is named for its ancestry (\"{IdPrefix}<ancestry>\")";
            }

            if (BodyTypes.Count < 2)
            {
                yield return "every ancestry has two body types";
            }

            foreach (var body in BodyTypes)
            {
                if (body == null || Checks.IsBlank(body.Id) || Checks.IsBlank(body.Name) || Checks.IsBlank(body.UmaRace))
                {
                    yield return "every body type needs an id, a name and a UMA race";
                }
                else if (body.HeightMin <= 0.3f || body.HeightMax <= body.HeightMin || body.HeightMax > 3f)
                {
                    yield return $"body type \"{body.Id}\": heightMin must be above 0.3 m and below heightMax (at most 3 m)";
                }
            }

            foreach (var message in Checks.Duplicates(BodyTypes.Where(b => b != null).Select(b => b.Id), "body type"))
            {
                yield return message;
            }

            foreach (var pair in Sliders ?? new Dictionary<string, LookRangeData>())
            {
                var r = pair.Value;
                if (r == null || r.Min < 0f || r.Max > 1f || r.Min >= r.Max || r.Default < r.Min || r.Default > r.Max)
                {
                    yield return $"slider range \"{pair.Key}\" needs 0 <= min <= default <= max <= 1 and min < max";
                }
            }

            foreach (var swatch in SkinTones.Concat(HairColors).Concat(EyeColors))
            {
                if (swatch == null || Checks.IsBlank(swatch.Id) || !PortraitData.IsHex(swatch.Color))
                {
                    yield return "every swatch needs an id and a #RRGGBB color";
                }
            }

            if (SkinTones.Count == 0 || EyeColors.Count == 0 || Ages.Count == 0)
            {
                yield return "a profile offers at least one skin tone, one eye color and one age";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            yield return new ContentReference("ancestryId", AncestryId, typeof(AncestryData));
            foreach (var id in (Sliders ?? new Dictionary<string, LookRangeData>()).Keys.Concat(Hair).Concat(Beards).Concat(Brows).Concat(Marks).Concat(Ages))
            {
                yield return new ContentReference("looks", id, typeof(LookData));
            }
        }
    }

    /// <summary>One body type: the UMA race it is built on, its height range in meters, and which animations it uses.</summary>
    public sealed class BodyTypeData
    {
        /// <summary>"type-1" or "type-2"; saved in the look, so never changed.</summary>
        public string Id { get; set; }

        public string Name { get; set; }

        /// <summary>The UMA race name ("Human Male 3.0", "ElfFemale30"); every race used is checked by the UMA library builder.</summary>
        public string UmaRace { get; set; }

        /// <summary>Uses the women's idle, walk, run and talk clips (Humanoid_Female.overrideController).</summary>
        public bool FemaleClips { get; set; }

        public float HeightMin { get; set; }

        public float HeightMax { get; set; }
    }

    /// <summary>A slider's range for one ancestry (0..1, UMA's DNA scale).</summary>
    public sealed class LookRangeData
    {
        public float Min { get; set; }

        public float Max { get; set; } = 1f;

        public float Default { get; set; } = 0.5f;
    }

    /// <summary>A named color the generator offers.</summary>
    public sealed class SwatchData
    {
        public string Id { get; set; }

        public string Name { get; set; }

        /// <summary>"#rrggbb".</summary>
        public string Color { get; set; }
    }
}
