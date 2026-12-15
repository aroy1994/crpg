using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// BB-5: a body the player can pick for their own character in creation: a real character model in place of the
    /// stand-in capsule. One file per body; the ID is what a build's appearance saves ("body.model.carter"), so it is
    /// never changed or reused. An ancestry with no bodies here (or a computer without the model files) keeps the
    /// stand-in presets, and a content pack adds bodies by adding files.
    /// </summary>
    public sealed class HeroBodyData : ContentItem
    {
        /// <summary>Every body ID of this kind starts with this (the stand-in presets are body.slender and so on).</summary>
        public const string IdPrefix = "body.model.";

        /// <summary>The ancestry this body fits.</summary>
        [JsonProperty(Required = Required.Always)]
        public string AncestryId { get; set; }

        /// <summary>The model's name in the art table (Art/Generated/Characters/meshy-characters.json, "slug").</summary>
        [JsonProperty(Required = Required.Always)]
        public string Model { get; set; }

        /// <summary>Clothes colors the player may pick in place of the model's own (none listed = its own only).</summary>
        public List<HeroBodyTintData> Tints { get; set; } = new List<HeroBodyTintData>();

        public HeroBodyTintData Tint(string id) => string.IsNullOrEmpty(id) ? null : Tints.FirstOrDefault(t => t.Id == id);

        public override IEnumerable<string> CheckFields()
        {
            if (Id != null && !Id.StartsWith(IdPrefix, System.StringComparison.Ordinal))
            {
                yield return $"a body's ID starts with \"{IdPrefix}\"";
            }

            if (Checks.IsBlank(Model) || !Known.IsId("model." + Model))
            {
                yield return $"model \"{Model}\" should be a lowercase-hyphenated model name";
            }

            foreach (var tint in Tints)
            {
                if (tint == null || Checks.IsBlank(tint.Id) || Checks.IsBlank(tint.Name))
                {
                    yield return "every tint needs an id and a name";
                }
                else if (!PortraitData.IsHex(tint.Color))
                {
                    yield return $"tint \"{tint.Id}\" color \"{tint.Color}\" is not a #RRGGBB color";
                }
            }

            foreach (var message in Checks.Duplicates(Tints.Where(t => t != null).Select(t => t.Id), "tint"))
            {
                yield return message;
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            yield return new ContentReference("ancestryId", AncestryId, typeof(AncestryData));
        }
    }

    /// <summary>One clothes color of a hero body: the art table's tint name, a label and the color its swatch shows.</summary>
    public sealed class HeroBodyTintData
    {
        /// <summary>The tint's name in the art table ("tints"); saved in the build's appearance.</summary>
        public string Id { get; set; }

        public string Name { get; set; }

        /// <summary>"#RRGGBB": what the swatch shows (the table's own color for this tint).</summary>
        public string Color { get; set; }
    }
}
