using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Story
{
    /// <summary>V-4: what the loading screen says: where the party is going and a tip the player may see yet.</summary>
    public static class LoadingTips
    {
        /// <summary>Tips the player may see now: those without a story flag, and those whose flag is set.</summary>
        public static IReadOnlyList<TipData> Allowed(ContentRegistry registry, StoryFlags flags) =>
            registry.OfType<TipData>()
                .Where(t => string.IsNullOrEmpty(t.AfterFlag) || (flags != null && flags.IsDeclared(t.AfterFlag) && flags.GetBool(t.AfterFlag)))
                .ToList();

        /// <summary>One allowed tip; <paramref name="pick"/> chooses an index below its argument (a random number).</summary>
        public static TipData Pick(ContentRegistry registry, StoryFlags flags, Func<int, int> pick)
        {
            var tips = Allowed(registry, flags);
            return tips.Count == 0 ? null : tips[pick(tips.Count)];
        }

        /// <summary>QB-8: lore lines the player may see now (the same flag rule as tips).</summary>
        public static IReadOnlyList<LoreLineData> AllowedLore(ContentRegistry registry, StoryFlags flags) =>
            registry.OfType<LoreLineData>()
                .Where(l => string.IsNullOrEmpty(l.AfterFlag) || (flags != null && flags.IsDeclared(l.AfterFlag) && flags.GetBool(l.AfterFlag)))
                .ToList();

        /// <summary>QB-8: one allowed lore line for the loading screen, or null when there are none.</summary>
        public static LoreLineData PickLore(ContentRegistry registry, StoryFlags flags, Func<int, int> pick)
        {
            var lines = AllowedLore(registry, flags);
            return lines.Count == 0 ? null : lines[pick(lines.Count)];
        }

        /// <summary>
        /// The destination's name: the area's, when the scene holds one; the town's (the scene name) when it holds several,
        /// or the first area's when the scene name isn't a place name (Opening_Deepdelve).
        /// </summary>
        public static string PlaceName(ContentRegistry registry, string scene)
        {
            var areas = registry.OfType<AreaData>().Where(a => a.Scene == scene).ToList();
            if (areas.Count == 1)
            {
                return areas[0].Name;
            }

            if (areas.Count > 1)
            {
                return scene.Contains("_") ? areas[0].Name : scene;
            }

            return string.Empty;
        }
    }
}
