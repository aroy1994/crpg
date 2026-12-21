using System.Collections.Generic;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// GG-E: one hand-written Encyclopedia page: a core rule with no data item of its own (degrees of success,
    /// Will saves...) or a world page (places, people, factions, faith, history...). Rules pages for data items are
    /// built from their data and need no file.
    /// </summary>
    public sealed class EncyclopediaEntryData : ContentItem
    {
        /// <summary>The category it's listed under (see <see cref="Categories"/>).</summary>
        public string Category { get; set; }

        /// <summary>The page, in paragraphs (a blank line between).</summary>
        public string Text { get; set; }

        /// <summary>The hover definition; the first sentence of the text when empty.</summary>
        public string Short { get; set; }

        /// <summary>Words that link here, plurals included (the page's name always does).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> Keywords { get; set; } = new List<string>();

        /// <summary>A flag that must be set for the page to show; empty: known from the start.</summary>
        public string Unlock { get; set; }

        /// <summary>Sections added later, each with its own flag.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<EncyclopediaSectionData> Sections { get; set; } = new List<EncyclopediaSectionData>();

        /// <summary>Drafted by Claude Code from the world docs, for the owner's review.</summary>
        public bool Draft { get; set; }

        /// <summary>
        /// QB-13: this page was merged into another page (its page ID, e.g. "ency.faction.hollow-banners"). Its text and
        /// sections join that page under their own flags, its keywords link there, and its own ID still opens that page,
        /// so links and old saves keep working. The ID itself is never deleted or reused.
        /// </summary>
        public string AliasOf { get; set; }

        public static readonly string[] Categories =
        {
            "Rules", "Places", "People", "Factions", "Saints and Faith", "History", "Creatures", "Customs and Daily Life", "Magic and the Law", "The Mark",
        };

        public override IEnumerable<string> CheckFields()
        {
            if (string.IsNullOrWhiteSpace(Text))
            {
                yield return "an encyclopedia page needs text";
            }

            if (System.Array.IndexOf(Categories, Category) < 0)
            {
                yield return $"unknown encyclopedia category \"{Category}\"";
            }

            if (!string.IsNullOrEmpty(AliasOf) && (!AliasOf.StartsWith("ency.", System.StringComparison.Ordinal) || AliasOf == Id))
            {
                yield return $"aliasOf must name another encyclopedia page (ency.*), not \"{AliasOf}\"";
            }

            foreach (var section in Sections)
            {
                if (string.IsNullOrEmpty(section.Flag) || string.IsNullOrWhiteSpace(section.Text))
                {
                    yield return "an added section needs a flag and text";
                }
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var reference in base.References())
            {
                yield return reference;
            }

            if (!string.IsNullOrEmpty(Unlock))
            {
                yield return new ContentReference("unlock", Unlock, typeof(FlagData));
            }

            foreach (var section in Sections)
            {
                yield return new ContentReference("sections.flag", section.Flag, typeof(FlagData));
            }
        }
    }

    public sealed class EncyclopediaSectionData
    {
        public string Flag { get; set; }

        /// <summary>An optional heading.</summary>
        public string Title { get; set; }

        public string Text { get; set; }
    }
}
