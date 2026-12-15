using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Characters
{
    /// <summary>
    /// BB-5: which bodies character creation offers. An ancestry's model bodies (<see cref="HeroBodyData"/>) replace
    /// the stand-in presets when at least one of them can be shown on this computer; otherwise the presets stay, so an
    /// ancestry with no bodies in the data, or a copy of the game without the model files, works as it did before.
    /// What "can be shown" means is the caller's to say (the scene's figure library); nothing here knows about models.
    /// </summary>
    public static class HeroBodies
    {
        /// <summary>The stand-in preset a new character starts with, and falls back to.</summary>
        public static string DefaultPreset => CreationCatalog.Bodies[1].Id;

        public static bool IsModel(string bodyId) => bodyId != null && bodyId.StartsWith(HeroBodyData.IdPrefix, StringComparison.Ordinal);

        /// <summary>The body's data, or null for a stand-in preset or a body no installed pack has.</summary>
        public static HeroBodyData Find(ContentRegistry registry, string bodyId) =>
            IsModel(bodyId) && registry != null && registry.TryGet<HeroBodyData>(bodyId, out var body) ? body : null;

        /// <summary>The ancestry's model bodies that can be shown, in ID order (so the list never reshuffles).</summary>
        public static IReadOnlyList<HeroBodyData> ModelsFor(ContentRegistry registry, string ancestryId, Func<string, bool> canShow)
        {
            if (registry == null || ancestryId == null || canShow == null)
            {
                return Array.Empty<HeroBodyData>();
            }

            return registry.OfType<HeroBodyData>()
                .Where(b => b.AncestryId == ancestryId && canShow(b.Id))
                .OrderBy(b => b.Id, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>What the Body row offers: the ancestry's models when there are any to show, else the stand-in presets.</summary>
        public static IReadOnlyList<PresetOption> Offered(ContentRegistry registry, string ancestryId, Func<string, bool> canShow)
        {
            var models = ModelsFor(registry, ancestryId, canShow);
            return models.Count == 0 ? CreationCatalog.Bodies : models.Select(b => new PresetOption(b.Id, b.Name)).ToList();
        }

        /// <summary>The clothes tints the appearance's body offers (none for a stand-in preset, which uses the color swatches).</summary>
        public static IReadOnlyList<HeroBodyTintData> TintsFor(ContentRegistry registry, string bodyId) =>
            (IReadOnlyList<HeroBodyTintData>)Find(registry, bodyId)?.Tints ?? Array.Empty<HeroBodyTintData>();

        /// <summary>
        /// Makes the appearance's body one the ancestry can wear: a body that isn't on offer is swapped for the first
        /// that is, and a tint the body doesn't have is dropped. One case is left alone on purpose: a model body of
        /// this ancestry that can't be shown here (a build made where the models are, opened where they aren't) keeps
        /// its ID, so the look comes back with the models. Returns true if anything changed.
        /// </summary>
        public static bool Fit(BuildAppearanceData appearance, ContentRegistry registry, string ancestryId, Func<string, bool> canShow)
        {
            if (appearance == null)
            {
                return false;
            }

            var before = (appearance.Body, appearance.ClothingTint);
            var offered = Offered(registry, ancestryId, canShow);
            var own = Find(registry, appearance.Body);
            var keepsUnshownModel = own != null && own.AncestryId == ancestryId && ModelsFor(registry, ancestryId, canShow).Count == 0;
            if (!keepsUnshownModel && offered.All(o => o.Id != appearance.Body))
            {
                appearance.Body = offered.Any(o => o.Id == DefaultPreset) ? DefaultPreset : offered[0].Id;
            }

            var body = Find(registry, appearance.Body);
            if (!string.IsNullOrEmpty(appearance.ClothingTint) && body?.Tint(appearance.ClothingTint) == null)
            {
                appearance.ClothingTint = null;
            }

            return before != (appearance.Body, appearance.ClothingTint);
        }
    }
}
