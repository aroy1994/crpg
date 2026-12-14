using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>Z-5: the four sections of the Journal's Library, and the category every book and readable carries.</summary>
    public static class LibraryCategories
    {
        public const string Book = "book";
        public const string Letter = "letter";
        public const string Inscription = "inscription";
        public const string Notice = "notice";

        /// <summary>In the order the Library shows its sections.</summary>
        public static readonly IReadOnlyList<string> All = new[] { Book, Letter, Inscription, Notice };

        /// <summary>The section heading: "Books", "Letters", "Inscriptions", "Notices".</summary>
        public static string Heading(string category)
        {
            switch (category)
            {
                case Book: return "Books";
                case Letter: return "Letters";
                case Inscription: return "Inscriptions";
                case Notice: return "Notices";
                default: return category;
            }
        }
    }

    /// <summary>
    /// Z-5: a lore book (docs/world/lore-books.md): a text found in the world and kept in the Journal's Library.
    /// <c>description</c> says what it looks like; <c>text</c> is the words on it (blank lines between paragraphs;
    /// &lt;i&gt; and &lt;b&gt; mark italics and bold). A text in Elder script shows only its description until it has
    /// been rendered (its <c>renderedFlag</c> is set by the conversation that reads it).
    /// </summary>
    public sealed class BookData : ContentItem
    {
        [JsonProperty(Required = Required.Always)]
        public string Text { get; set; }

        /// <summary>One of <see cref="LibraryCategories.All"/>.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Category { get; set; }

        /// <summary>Where it is found, as the Library shows it ("Chapel of St. Wendel").</summary>
        [JsonProperty(Required = Required.Always)]
        public string Place { get; set; }

        /// <summary>The area it lies in (optional).</summary>
        public string AreaId { get; set; }

        /// <summary>Who wrote it, as the Library shows it (optional).</summary>
        public string WrittenBy { get; set; }

        /// <summary>A note the Library adds under the text (optional). For Elder script it shows only once rendered.</summary>
        public string Note { get; set; }

        /// <summary>The text is in the world only once this bool flag is true (optional): the sermon waits for Rook.</summary>
        public string RequiresFlag { get; set; }

        /// <summary>Written in Elder script: unreadable until rendered roughly.</summary>
        public bool ElderScript { get; set; }

        /// <summary>Elder script only: the bool flag that says the party has had it rendered.</summary>
        public string RenderedFlag { get; set; }

        /// <summary>What reading it for the first time gives (optional).</summary>
        public BookRewardData Reward { get; set; }

        public override IEnumerable<string> CheckFields()
        {
            if (Checks.IsBlank(Text))
            {
                yield return "a book needs its text";
            }

            if (!LibraryCategories.All.Contains(Category))
            {
                yield return $"category \"{Category}\" must be one of {string.Join(", ", LibraryCategories.All)}";
            }

            if (Checks.IsBlank(Place))
            {
                yield return "a book needs the place it is found";
            }

            if (ElderScript != !string.IsNullOrEmpty(RenderedFlag))
            {
                yield return "Elder script needs a renderedFlag, and only Elder script has one";
            }

            if (Reward != null)
            {
                if (Checks.IsBlank(Reward.Text))
                {
                    yield return "a reward needs text saying what it gives";
                }

                var recall = Reward.RecallCreatures.Count + Reward.RecallTraits.Count > 0;
                if (recall != (Reward.RecallKnowledgeBonus > 0))
                {
                    yield return "a Recall Knowledge reward needs a bonus above 0 and the creatures or traits it covers";
                }

                if (!recall && string.IsNullOrEmpty(Reward.SetFlag))
                {
                    yield return "a reward must set a flag or give a Recall Knowledge bonus";
                }
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            if (!string.IsNullOrEmpty(AreaId))
            {
                yield return new ContentReference("areaId", AreaId, typeof(AreaData));
            }

            foreach (var flag in new[] { RequiresFlag, RenderedFlag, Reward?.SetFlag }.Where(f => !string.IsNullOrEmpty(f)))
            {
                yield return new ContentReference("flag", flag, typeof(FlagData));
            }

            foreach (var creature in Reward?.RecallCreatures ?? new List<string>())
            {
                yield return new ContentReference("reward.recallCreatures", creature, typeof(CreatureData));
            }

            foreach (var trait in Reward?.RecallTraits ?? new List<string>())
            {
                yield return new ContentReference("reward.recallTraits", trait, typeof(TraitData));
            }
        }
    }

    /// <summary>Z-5: what a book gives the first time it is read. It never fires twice.</summary>
    public sealed class BookRewardData
    {
        /// <summary>What the player is told ("+1 to Recall Knowledge about ward-wraiths").</summary>
        [JsonProperty(Required = Required.Always)]
        public string Text { get; set; }

        /// <summary>A bool story flag set to true (optional): a new line of dialogue waits on it.</summary>
        public string SetFlag { get; set; }

        /// <summary>A circumstance bonus to Recall Knowledge about the creatures below (0 for none).</summary>
        public int RecallKnowledgeBonus { get; set; }

        /// <summary>Creature IDs the bonus covers.</summary>
        public List<string> RecallCreatures { get; set; } = new List<string>();

        /// <summary>Creature traits the bonus covers (any creature with one of them).</summary>
        public List<string> RecallTraits { get; set; } = new List<string>();
    }
}
