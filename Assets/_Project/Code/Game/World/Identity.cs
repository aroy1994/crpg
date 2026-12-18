using System;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;

namespace Crpg.Game.World
{
    /// <summary>
    /// FF-13: who the player character is, as dialogue asks it. One id answers: an ancestry, heritage, background,
    /// class or saint id, or "mark.N" (the Mark shows at stage N or later). Options for it carry a tag like "[Dwarf]"
    /// or "[Miner]", named from the content item itself, so new content needs no code.
    /// </summary>
    public static class Identity
    {
        public const string MarkPrefix = "mark.";

        public static readonly string[] Kinds = { "ancestry.", "heritage.", "background.", "class.", "saint.", MarkPrefix };

        public static bool IsIdentity(string id) => !string.IsNullOrEmpty(id) && Kinds.Any(k => id.StartsWith(k, StringComparison.Ordinal));

        public static bool Matches(PartyState party, string id)
        {
            var build = party?.MainCharacter?.Build;
            if (build == null || string.IsNullOrEmpty(id))
            {
                return false;
            }

            if (id.StartsWith(MarkPrefix, StringComparison.Ordinal))
            {
                return int.TryParse(id.Substring(MarkPrefix.Length), out var stage) && party.MarkVisible && party.Standing.GetMarkStage() >= stage;
            }

            return id == build.AncestryId || id == build.HeritageId || id == build.BackgroundId || id == build.ClassId || id == build.SaintId;
        }

        /// <summary>The tag's words: the content item's own name ("Dwarf", "Miner", "Cleric"), or "The Mark".</summary>
        public static string Label(ContentRegistry registry, string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return string.Empty;
            }

            if (id.StartsWith(MarkPrefix, StringComparison.Ordinal))
            {
                return "The Mark";
            }

            return registry != null && registry.TryGet<ContentItem>(id, out var item) && !string.IsNullOrEmpty(item.Name) ? item.Name : id;
        }

        /// <summary>The option tag as shown: "[Dwarf]".</summary>
        public static string Tag(ContentRegistry registry, string id) => "[" + Label(registry, id) + "]";
    }
}
