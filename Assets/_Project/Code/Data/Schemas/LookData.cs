using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// HH-10/HH-11: one piece of the character generator: a face or body slider, a hairstyle, a beard, brows, a scar or
    /// tattoo, an age, or the clothes worn over an armour category. One file per piece ("look.slider.nose-width",
    /// "look.hair.bob"); a build's appearance saves these IDs, so they are never changed or reused. Which pieces and
    /// ranges an ancestry may use is in its <see cref="AppearanceProfileData"/>.
    /// The engine reads the UMA names here as plain strings: only the UMA layer (Crpg.Uma) knows what they are.
    /// </summary>
    public sealed class LookData : ContentItem
    {
        public const string Slider = "slider";
        public const string Hair = "hair";
        public const string Beard = "beard";
        public const string Brows = "brows";
        public const string Mark = "mark";
        public const string Age = "age";
        public const string Outfit = "outfit";
        public const string Underclothes = "underclothes";

        public static readonly IReadOnlyList<string> Kinds = new[] { Slider, Hair, Beard, Brows, Mark, Age, Outfit, Underclothes };

        /// <summary>The slider groups, in the order the generator shows them.</summary>
        public static readonly IReadOnlyList<string> SliderGroups = new[] { "head", "eyes", "nose", "mouth", "jaw", "ears", "body" };

        /// <summary>Mark groups: a whole-face texture (scars, freckles; one at a time) or a layer over the skin.</summary>
        public static readonly IReadOnlyList<string> MarkGroups = new[] { "scar", "freckles", "tattoo", "paint" };

        /// <summary>The one slider that sets the figure's height in meters (from the body type's range), not a DNA value.</summary>
        public const string HeightSlider = "look.slider.height";

        [JsonProperty(Required = Required.Always)]
        public string Kind { get; set; }

        /// <summary>Sliders: one of <see cref="SliderGroups"/>. Marks: one of <see cref="MarkGroups"/>.</summary>
        public string Group { get; set; }

        /// <summary>Sliders: the UMA DNA values this slider moves together (none for the height slider).</summary>
        public List<LookDnaData> Dna { get; set; } = new List<LookDnaData>();

        /// <summary>Sliders: the widest range any ancestry may use (0..1, UMA's DNA scale) and its usual value.</summary>
        public float Min { get; set; }

        public float Max { get; set; } = 1f;

        public float Default { get; set; } = 0.5f;

        /// <summary>Wardrobe pieces: the UMA wardrobe recipe names worn, by body type ID. A body type not listed can't wear it.</summary>
        public Dictionary<string, List<string>> Recipes { get; set; } = new Dictionary<string, List<string>>();

        /// <summary>Marks made by the UMA library builder (tattoos, paint), not shipped with UMA; offered only once built.</summary>
        public bool Generated { get; set; }

        /// <summary>Ages: DNA nudged by this much on top of the sliders (and still kept in the ancestry's ranges).</summary>
        public Dictionary<string, float> DnaOffsets { get; set; } = new Dictionary<string, float>();

        /// <summary>Ages: how far hair and brows turn grey (0 none, 1 fully).</summary>
        public float HairGrey { get; set; }

        /// <summary>Outfits: the armour categories ("none", "unarmored", "light", "medium", "heavy") they dress.</summary>
        public List<string> ArmorCategories { get; set; } = new List<string>();

        /// <summary>Outfits and underclothes: a tint ("#rrggbb") for the clothes, or null for their own colors.</summary>
        public string Tint { get; set; }

        /// <summary>The recipes for a body type (empty if it can't wear this).</summary>
        public IReadOnlyList<string> RecipesFor(string bodyType) =>
            bodyType != null && Recipes != null && Recipes.TryGetValue(bodyType, out var list) && list != null ? list : (IReadOnlyList<string>)new string[0];

        public bool Fits(string bodyType) => RecipesFor(bodyType).Count > 0;

        public override IEnumerable<string> CheckFields()
        {
            if (!Kinds.Contains(Kind))
            {
                yield return $"kind \"{Kind}\" is not one of {string.Join(", ", Kinds)}";
                yield break;
            }

            if (Id != null && !Id.StartsWith("look." + Kind + ".", System.StringComparison.Ordinal))
            {
                yield return $"a {Kind} look's ID starts with \"look.{Kind}.\"";
            }

            if (Kind == Slider)
            {
                if (!SliderGroups.Contains(Group))
                {
                    yield return $"slider group \"{Group}\" is not one of {string.Join(", ", SliderGroups)}";
                }

                if (Min < 0f || Max > 1f || Min >= Max || Default < Min || Default > Max)
                {
                    yield return "a slider needs 0 <= min <= default <= max <= 1 and min < max";
                }

                if (Id != HeightSlider && (Dna == null || Dna.Count == 0 || Dna.Any(d => d == null || Checks.IsBlank(d.Name))))
                {
                    yield return "a slider moves at least one named DNA value";
                }
            }
            else if (Kind == Mark && !MarkGroups.Contains(Group))
            {
                yield return $"mark group \"{Group}\" is not one of {string.Join(", ", MarkGroups)}";
            }

            if ((Kind == Hair || Kind == Beard || Kind == Brows || Kind == Mark || Kind == Outfit || Kind == Underclothes)
                && (Recipes == null || Recipes.Count == 0 || Recipes.Values.Any(r => r == null || r.Count == 0 || r.Any(Checks.IsBlank))))
            {
                yield return "a wardrobe piece lists at least one UMA recipe for each body type it fits";
            }

            if (Tint != null && !PortraitData.IsHex(Tint))
            {
                yield return $"tint \"{Tint}\" is not a #RRGGBB color";
            }

            if (HairGrey < 0f || HairGrey > 1f)
            {
                yield return "hairGrey must be 0 to 1";
            }
        }
    }

    /// <summary>One UMA DNA value a slider moves. Inverted ones go down as the slider goes up.</summary>
    public sealed class LookDnaData
    {
        public string Name { get; set; }

        public bool Invert { get; set; }
    }
}
