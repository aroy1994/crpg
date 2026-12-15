using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// BB-1: the end screen's lines that depend on who was given the proof (settings.ending), kept in one data file so
    /// the wording can change without code, and the readable shown as the end screen's last card.
    /// </summary>
    public sealed class EndingSettingsData
    {
        /// <summary>One entry per holder of the proof; the first whose flag is set gives its lines.</summary>
        public List<EndingPatronData> Patrons { get; set; } = new List<EndingPatronData>();

        /// <summary>The readable shown as the last card of the end screen, for every ending (optional).</summary>
        public string LastCard { get; set; }

        /// <summary>The words of the point-of-no-return card shown before the council.</summary>
        public NoReturnCardData NoReturn { get; set; } = new NoReturnCardData();

        public IEnumerable<string> Check()
        {
            if (Patrons.Count == 0)
            {
                yield return "ending needs at least one patron";
            }

            if (Patrons.Any(p => p == null || Checks.IsBlank(p.Id) || Checks.IsBlank(p.ProofFlag) || Checks.IsBlank(p.Lowmere) || Checks.IsBlank(p.Debts)))
            {
                yield return "every ending patron needs an id, a proofFlag, a lowmere line and a debts line";
            }

            foreach (var duplicate in Patrons.Where(p => p != null).GroupBy(p => p.Id).Where(g => g.Count() > 1))
            {
                yield return $"ending patron \"{duplicate.Key}\" is listed twice";
            }
        }
    }

    /// <summary>
    /// BB-1: the fixed words of the point-of-no-return card. The list itself is built from the quests
    /// (<see cref="QuestData.BeforeNoReturn"/>).
    /// </summary>
    public sealed class NoReturnCardData
    {
        public string Title { get; set; } = "Before the council";

        /// <summary>Shown in italics above the list.</summary>
        public string Intro { get; set; } = "Once the council begins, the vale will want its answer. This is what you would leave unfinished.";

        /// <summary>The heading over the side quests and over the companions' quests.</summary>
        public string SideHeading { get; set; } = "Side quests";

        public string CompanionHeading { get; set; } = "Companions";

        /// <summary>Added after the name of a quest that hasn't been started.</summary>
        public string NotStarted { get; set; } = "(not started)";

        /// <summary>Shown when nothing is unfinished.</summary>
        public string NothingLeft { get; set; } = "Nothing is left unfinished.";
    }

    /// <summary>The end-screen lines for one holder of the proof.</summary>
    public sealed class EndingPatronData
    {
        /// <summary>A short name for writers and tests ("thorne", "church", "bank", "blackwood").</summary>
        [JsonProperty(Required = Required.Always)]
        public string Id { get; set; }

        /// <summary>The bool flag set when this patron was given the proof.</summary>
        [JsonProperty(Required = Required.Always)]
        public string ProofFlag { get; set; }

        /// <summary>The line about the grant of Lowmere.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Lowmere { get; set; }

        /// <summary>The line about Lady Thorne's debts.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Debts { get; set; }
    }

    /// <summary>BB-1: papers that turn up in the player's pack after a completed rest (settings.rest-notes).</summary>
    public sealed class RestNotesSettingsData
    {
        public List<RestNoteData> Notes { get; set; } = new List<RestNoteData>();

        public IEnumerable<string> Check()
        {
            if (Notes.Any(n => n == null || Checks.IsBlank(n.Readable) || Checks.IsBlank(n.OnceFlag) || Checks.IsBlank(n.Toast)))
            {
                yield return "every rest note needs a readable, a onceFlag and a toast";
            }
        }
    }

    /// <summary>
    /// One paper left in the pack: after the first completed rest in one of <see cref="Areas"/> once every flag in
    /// <see cref="RequiresFlags"/> is set. It is left once (<see cref="OnceFlag"/>), with a one-time toast.
    /// </summary>
    public sealed class RestNoteData
    {
        /// <summary>The readable it is; it goes into the Library when it is left.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Readable { get; set; }

        /// <summary>The item put in the pack (optional; it should point at <see cref="Readable"/>).</summary>
        public string Item { get; set; }

        /// <summary>Bool flags that must all be set.</summary>
        public List<string> RequiresFlags { get; set; } = new List<string>();

        /// <summary>The areas where a rest counts (empty: anywhere).</summary>
        public List<string> Areas { get; set; } = new List<string>();

        /// <summary>The bool flag set when the note is left; it is never left twice.</summary>
        [JsonProperty(Required = Required.Always)]
        public string OnceFlag { get; set; }

        /// <summary>The line shown once when it is left.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Toast { get; set; }

        /// <summary>A Yarn node played once the toast has shown (optional): the party finds and reads the paper.</summary>
        public string Node { get; set; }
    }
}
