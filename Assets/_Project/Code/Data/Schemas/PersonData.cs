using System.Collections.Generic;
using System.Linq;

namespace Crpg.Data
{
    /// <summary>
    /// FF-2: a townsperson as a person: who they are, where they live and work, their household, the people they're tied
    /// to and how, a trait or two, and their day (<see cref="ScheduleData"/>). Silverdell's people come from
    /// <c>docs/world/dell-valley.md</c> section 2. The journal's People tab shows what the party has learned of them.
    /// </summary>
    public sealed class PersonData : ContentItem
    {
        /// <summary>How two people are tied. Never courtship or romance (content rules).</summary>
        public static readonly IReadOnlyCollection<string> TieKinds = new[]
        {
            "friend", "rival", "spouse", "sibling", "parent", "child", "kin", "debt", "grudge", "employer", "worker",
        };

        /// <summary>The traits that change what a person does and says (see <c>PeopleSettingsData</c>).</summary>
        public static readonly IReadOnlyCollection<string> TraitList = new[]
        {
            "devout", "gossip", "drinker", "honest", "greedy", "grieving", "proud", "kind", "fearful", "quick-tempered",
            "lazy", "sharp", "cheerful", "quiet", "curious", "hard-working", "child",
        };

        /// <summary>The scene this person lives in ("Silverdell").</summary>
        public string Scene { get; set; }

        /// <summary>The name of their figure in the scene (and of their schedule's person), when it differs from Name.</summary>
        public string SceneName { get; set; }

        /// <summary>What they are, in a few words ("housekeeper of Thorne Manor").</summary>
        public string Role { get; set; }

        /// <summary>Where they live, as the journal says it.</summary>
        public string Home { get; set; }

        /// <summary>Where they work, as the journal says it.</summary>
        public string Work { get; set; }

        /// <summary>The household, as the journal says it ("lives alone"; "with her nephew Jago").</summary>
        public string Household { get; set; }

        /// <summary>The people they live with (person IDs).</summary>
        public List<string> HouseholdMembers { get; set; } = new List<string>();

        public List<PersonTieData> Ties { get; set; } = new List<PersonTieData>();

        public List<string> Traits { get; set; } = new List<string>();

        /// <summary>Their day; empty for people who are never in the scene (a visitor away, the absent).</summary>
        public string ScheduleId { get; set; }

        /// <summary>Their standing with the party, if they have one (individual.*).</summary>
        public string IndividualId { get; set; }

        /// <summary>The faction whose standing colours their greeting (faction.*), if any.</summary>
        public string FactionId { get; set; }

        /// <summary>The source doc's number ("P14"), for cross-checking.</summary>
        public string Source { get; set; }

        /// <summary>Not in the valley in the first release (Nan Grieve, away at her aunt's).</summary>
        public bool Absent { get; set; }

        /// <summary>The figure's look, for a new figure the builder makes (a Batch 9 model name, or "child").</summary>
        public string Look { get; set; }

        public string FigureName => string.IsNullOrEmpty(SceneName) ? Name : SceneName;

        public bool Has(string trait) => Traits.Contains(trait);

        public override IEnumerable<string> CheckFields()
        {
            if (string.IsNullOrWhiteSpace(Scene))
            {
                yield return "a person needs the scene they live in";
            }

            if (string.IsNullOrWhiteSpace(Role) || string.IsNullOrWhiteSpace(Home))
            {
                yield return "a person needs a role and a home";
            }

            if (Ties.Count < 2 || Ties.Count > 3)
            {
                yield return $"a person has two or three ties (has {Ties.Count})";
            }

            foreach (var tie in Ties)
            {
                if (tie == null || string.IsNullOrWhiteSpace(tie.Person) || !TieKinds.Contains(tie.Kind))
                {
                    yield return $"tie {tie?.Person}: kind \"{tie?.Kind}\" must be one of {string.Join(", ", TieKinds)}";
                }
                else if (tie.Person == Id)
                {
                    yield return "a person can't be tied to themselves";
                }
            }

            if (Traits.Count < 1 || Traits.Count > 3)
            {
                yield return $"a person has one to three traits (has {Traits.Count})";
            }

            foreach (var trait in Traits.Where(t => !TraitList.Contains(t)))
            {
                yield return $"trait \"{trait}\" must be one of {string.Join(", ", TraitList)}";
            }

            if (!Absent && Scene == "Silverdell" && string.IsNullOrWhiteSpace(ScheduleId))
            {
                yield return "a person in the valley needs a schedule";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            foreach (var tie in Ties.Where(t => !string.IsNullOrEmpty(t?.Person)))
            {
                yield return new ContentReference("ties", tie.Person, typeof(PersonData));
            }

            foreach (var member in HouseholdMembers)
            {
                yield return new ContentReference("householdMembers", member, typeof(PersonData));
            }

            if (!string.IsNullOrEmpty(ScheduleId))
            {
                yield return new ContentReference("scheduleId", ScheduleId, typeof(ScheduleData));
            }

            if (!string.IsNullOrEmpty(IndividualId))
            {
                yield return new ContentReference("individualId", IndividualId, typeof(IndividualData));
            }

            if (!string.IsNullOrEmpty(FactionId))
            {
                yield return new ContentReference("factionId", FactionId, typeof(FactionData));
            }
        }
    }

    public sealed class PersonTieData
    {
        public string Person { get; set; }

        /// <summary>One of <see cref="PersonData.TieKinds"/>.</summary>
        public string Kind { get; set; }

        /// <summary>The tie in the journal's words ("her nephew"; "owes him for the cart").</summary>
        public string Words { get; set; }
    }
}
