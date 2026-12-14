using System.Collections.Generic;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Characters
{
    /// <summary>
    /// Z-3 (R5-17): one place that decides which feats and spells are offered to the player. Content marked
    /// needsEngineSupport would do nothing in play, so creation, level-up and Prepare Spells leave it out. It stays in
    /// the data, and a build or save that already has it keeps working: this only filters what is offered.
    /// </summary>
    public static class EngineSupport
    {
        public static bool IsBuilt(SpellData spell) => spell != null && !spell.NeedsEngineSupport;

        public static bool IsBuilt(FeatData feat) => feat != null && !feat.NeedsEngineSupport;

        /// <summary>The spells to offer: all of them when <paramref name="hide"/> is off, otherwise only the built ones.</summary>
        public static IEnumerable<SpellData> Offered(IEnumerable<SpellData> spells, bool hide = true) =>
            hide ? spells.Where(s => IsBuilt(s)) : spells;

        /// <summary>
        /// The feats to offer. When hiding would leave nothing to pick, every feat is offered instead: a slot must
        /// never be impossible to fill, or the player couldn't finish the level.
        /// </summary>
        public static IReadOnlyList<FeatData> Offered(IEnumerable<FeatData> feats, bool hide = true)
        {
            var all = feats.ToList();
            if (!hide)
            {
                return all;
            }

            var built = all.Where(f => IsBuilt(f)).ToList();
            return built.Count > 0 ? built : all;
        }

        /// <summary>
        /// The picks to offer for a feat that grants another feat (Natural Ambition, General Training): the same rule
        /// as a feat slot. Other kinds of pick (a skill, a domain…) pass through unchanged.
        /// </summary>
        public static IReadOnlyList<string> OfferedPicks(FeatData feat, IReadOnlyList<string> options, ContentRegistry registry, bool hide = true)
        {
            if (!hide || feat?.Choice == null || feat.Choice.Kind != FeatChoiceKind.Feat)
            {
                return options;
            }

            var built = options.Where(id => !registry.TryGet<FeatData>(id, out var picked) || IsBuilt(picked)).ToList();
            return built.Count > 0 ? built : options;
        }
    }
}
