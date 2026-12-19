using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Characters.Looks
{
    /// <summary>
    /// HH-10/HH-11: the character generator's content, looked up: each ancestry's profile, the sliders by group, an
    /// ancestry's range for a slider and the pieces it may wear. Everything comes from data
    /// (<see cref="AppearanceProfileData"/>, <see cref="LookData"/>); nothing here names an ancestry.
    /// </summary>
    public sealed class LookBook
    {
        /// <summary>The armour category of "nothing worn".</summary>
        public const string NoArmor = "none";

        private readonly ContentRegistry _registry;
        private readonly List<LookData> _sliders;

        public LookBook(ContentRegistry registry)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _sliders = registry.OfType<LookData>().Where(l => l.Kind == LookData.Slider)
                .OrderBy(l => GroupIndex(l.Group)).ThenBy(l => l.Id, StringComparer.Ordinal).ToList();
        }

        public ContentRegistry Registry => _registry;

        /// <summary>
        /// Whether a piece can be shown on this computer. The UMA layer narrows it to what its library holds (the
        /// generated tattoos only exist once the library builder has run); by default everything is.
        /// </summary>
        public Func<LookData, bool> Available { get; set; } = _ => true;

        public IReadOnlyList<LookData> Sliders => _sliders;

        public IEnumerable<LookData> SlidersIn(string group) => _sliders.Where(s => s.Group == group);

        public AppearanceProfileData ProfileFor(string ancestryId) =>
            ancestryId == null ? null : _registry.OfType<AppearanceProfileData>().FirstOrDefault(p => p.AncestryId == ancestryId);

        public bool HasProfile(string ancestryId) => ProfileFor(ancestryId) != null;

        public LookData Look(string id) => id != null && _registry.TryGet<LookData>(id, out var look) ? look : null;

        /// <summary>The ancestry's range for a slider, kept inside the slider's own range.</summary>
        public LookRangeData Range(AppearanceProfileData profile, LookData slider)
        {
            LookRangeData own = null;
            profile?.Sliders?.TryGetValue(slider.Id, out own);
            var min = Math.Max(slider.Min, own?.Min ?? slider.Min);
            var max = Math.Min(slider.Max, own?.Max ?? slider.Max);
            if (max < min)
            {
                max = min;
            }

            var def = Clamp(own?.Default ?? slider.Default, min, max);
            return new LookRangeData { Min = min, Max = max, Default = def };
        }

        /// <summary>The pieces of one kind an ancestry offers, that fit the body type and can be shown here.</summary>
        public IReadOnlyList<LookData> Options(AppearanceProfileData profile, string kind, string bodyType)
        {
            if (profile == null)
            {
                return new LookData[0];
            }

            IEnumerable<string> ids;
            switch (kind)
            {
                case LookData.Hair: ids = profile.Hair; break;
                case LookData.Beard: ids = profile.Beards; break;
                case LookData.Brows: ids = profile.Brows; break;
                case LookData.Mark: ids = profile.Marks; break;
                case LookData.Age: ids = profile.Ages; break;
                default: return new LookData[0];
            }

            return (ids ?? new List<string>()).Select(Look)
                .Where(l => l != null && l.Kind == kind && (kind == LookData.Age ? AgeFits(l, bodyType) : l.Fits(bodyType)) && Available(l))
                .ToList();
        }

        /// <summary>An age with no face texture (the base face) fits every body.</summary>
        private static bool AgeFits(LookData age, string bodyType) => age.Recipes == null || age.Recipes.Count == 0 || age.Fits(bodyType);

        /// <summary>The clothes worn for an armour category ("none" when nothing is worn).</summary>
        public LookData OutfitFor(string armorCategory, string bodyType)
        {
            var category = string.IsNullOrEmpty(armorCategory) ? NoArmor : armorCategory;
            var outfits = _registry.OfType<LookData>().Where(l => l.Kind == LookData.Outfit && l.Fits(bodyType) && Available(l)).OrderBy(l => l.Id, StringComparer.Ordinal).ToList();
            return outfits.FirstOrDefault(o => o.ArmorCategories.Contains(category))
                ?? outfits.FirstOrDefault(o => o.ArmorCategories.Contains(NoArmor));
        }

        /// <summary>Teen rating: the underclothes every generated body wears (never null while the content has them).</summary>
        public LookData UnderclothesFor(string bodyType) =>
            _registry.OfType<LookData>().Where(l => l.Kind == LookData.Underclothes && l.Fits(bodyType)).OrderBy(l => l.Id, StringComparer.Ordinal).FirstOrDefault();

        /// <summary>The armour category of an armour item ID as the outfits name it, or "none".</summary>
        public string ArmorCategoryOf(string armorId)
        {
            if (string.IsNullOrEmpty(armorId) || !_registry.TryGet<ArmorData>(armorId, out var armor))
            {
                return NoArmor;
            }

            return armor.Category.ToString().ToLowerInvariant();
        }

        public static int GroupIndex(string group)
        {
            for (var i = 0; i < LookData.SliderGroups.Count; i++)
            {
                if (LookData.SliderGroups[i] == group)
                {
                    return i;
                }
            }

            return LookData.SliderGroups.Count;
        }

        internal static float Clamp(float value, float min, float max) => value < min ? min : value > max ? max : value;
    }
}
