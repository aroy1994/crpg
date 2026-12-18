using System.Collections.Generic;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// FF-6: one paper on a town's notice board. It goes up at its story stage (A to E) and stays, curling, until the
    /// stage after next; a notice with no stage is up whenever its flags say (the party's deeds). The board shows the
    /// newest few, newest on top (docs/world/dell-valley.md section 7a).
    /// </summary>
    public sealed class NoticeData : ContentItem
    {
        /// <summary>The board it's pinned to (a readable ID: reading the board shows what's up).</summary>
        public string Board { get; set; }

        public string Text { get; set; }

        /// <summary>What the paper looks like, said after its words (torn, scratched), or null.</summary>
        public string Note { get; set; }

        /// <summary>"A" to "E", or null for a notice that follows the party's deeds.</summary>
        public string Stage { get; set; }

        /// <summary>Its place among the notices of its stage (a later one is pinned over an earlier one).</summary>
        public int Order { get; set; }

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> AllFlags { get; set; } = new List<string>();

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> AnyFlags { get; set; } = new List<string>();

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> NotFlags { get; set; } = new List<string>();

        /// <summary>At least <see cref="AtLeast"/> of these must be set (five kind favours done).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> CountFlags { get; set; } = new List<string>();

        public int AtLeast { get; set; }

        /// <summary>An int flag holding the day something last happened; the notice fades <see cref="FreshDays"/> after it.</summary>
        public string DayFlag { get; set; }

        public int FreshDays { get; set; }

        public static readonly string[] Stages = { "A", "B", "C", "D", "E" };

        public override IEnumerable<ContentReference> References()
        {
            foreach (var reference in base.References())
            {
                yield return reference;
            }

            yield return new ContentReference("board", Board, typeof(ReadableData));
            foreach (var flag in AllFlags)
            {
                yield return new ContentReference("allFlags", flag, typeof(FlagData));
            }

            foreach (var flag in AnyFlags)
            {
                yield return new ContentReference("anyFlags", flag, typeof(FlagData));
            }

            foreach (var flag in NotFlags)
            {
                yield return new ContentReference("notFlags", flag, typeof(FlagData));
            }

            foreach (var flag in CountFlags)
            {
                yield return new ContentReference("countFlags", flag, typeof(FlagData));
            }

            if (!string.IsNullOrEmpty(DayFlag))
            {
                yield return new ContentReference("dayFlag", DayFlag, typeof(FlagData));
            }
        }

        public override IEnumerable<string> CheckFields()
        {
            if (string.IsNullOrWhiteSpace(Text))
            {
                yield return "Text: needed.";
            }

            if (Stage != null && System.Array.IndexOf(Stages, Stage) < 0)
            {
                yield return "Stage: A, B, C, D, E or none.";
            }
        }
    }
}
