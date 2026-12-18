using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Settings
{
    /// <summary>
    /// HH-7: firearms content carries <see cref="Trait"/> and stays out of the game (character creation, level-up feats,
    /// anything that offers content) until settings.firearms turns it on. Off by default: the firearms lore isn't approved.
    /// </summary>
    public static class FirearmsGate
    {
        public const string Trait = "trait.firearms-gated";
        public const string SettingsId = "settings.firearms";

        /// <summary>A test or the developer switch can force it on for a session.</summary>
        public static bool? Override { get; set; }

        public static bool On(ContentRegistry registry)
        {
            if (Override is bool forced)
            {
                return forced;
            }

            return registry != null && registry.TryGet<SettingsData>(SettingsId, out var settings) && settings.Firearms?.Enabled == true;
        }

        /// <summary>False for gated content while firearms are off.</summary>
        public static bool Allows(ContentRegistry registry, ContentItem item) => item == null || Allows(registry, item.Traits);

        /// <summary>False for gated traits while firearms are off.</summary>
        public static bool Allows(ContentRegistry registry, System.Collections.Generic.IEnumerable<string> traits)
        {
            return traits == null || !traits.Contains(Trait) || On(registry);
        }
    }
}
