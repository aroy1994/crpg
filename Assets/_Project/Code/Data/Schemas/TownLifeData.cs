using System.Collections.Generic;
using System.Linq;

namespace Crpg.Data
{
    /// <summary>
    /// V-1: a townsperson's day, on the party clock. Each slot runs from one hour to another (wrapping past midnight
    /// is fine) and names an activity and the scene spots it happens at (<c>RoutineSpot</c> IDs). An hour no slot
    /// covers means the person is at home, indoors and out of sight.
    /// </summary>
    public sealed class RoutineData : ContentItem
    {
        /// <summary>Stand and work at one spot (a stall, the gate), turning now and then.</summary>
        public const string Work = "work";

        /// <summary>Walk between the slot's spots, pausing at each.</summary>
        public const string Wander = "wander";

        /// <summary>Walk the spots in order with a lantern (the night watch).</summary>
        public const string Patrol = "patrol";

        /// <summary>Indoors: walks to the slot's spot (a door) and goes inside.</summary>
        public const string Home = "home";

        public static readonly IReadOnlyCollection<string> Activities = new[] { Work, Wander, Patrol, Home };

        /// <summary>DD-9: the tasks a slot may name. EE-3: "buy" (haggles at the nearest stall), "play" (children running about).</summary>
        public static readonly IReadOnlyCollection<string> Tasks = new[] { "hammer", "carry", "sweep", "kneel", "talk", "call", "buy", "play" };

        public List<RoutineSlotData> Slots { get; set; } = new List<RoutineSlotData>();

        public override IEnumerable<string> CheckFields()
        {
            if (Slots.Count == 0)
            {
                yield return "a routine needs at least one slot";
            }

            foreach (var slot in Slots)
            {
                if (slot.From < 0 || slot.From > 23 || slot.To < 0 || slot.To > 24 || slot.From == slot.To)
                {
                    yield return $"slot {slot.From}-{slot.To}: hours must be 0-24 and differ";
                }

                if (!Activities.Contains(slot.Activity))
                {
                    yield return $"slot {slot.From}-{slot.To}: activity \"{slot.Activity}\" must be work, wander, patrol or home";
                }

                if (!string.IsNullOrEmpty(slot.Task) && !Tasks.Contains(slot.Task))
                {
                    yield return $"slot {slot.From}-{slot.To}: task \"{slot.Task}\" must be one of {string.Join(", ", Tasks)}";
                }

                if (slot.Task == "call" && slot.Calls.Count == 0)
                {
                    yield return $"slot {slot.From}-{slot.To}: a call task needs calls";
                }

                if (slot.Spots.Count == 0 || slot.Spots.Any(string.IsNullOrWhiteSpace))
                {
                    yield return $"slot {slot.From}-{slot.To}: needs at least one spot";
                }
            }
        }
    }

    public sealed class RoutineSlotData
    {
        /// <summary>The hour the slot starts (0–23).</summary>
        public int From { get; set; }

        /// <summary>The hour it ends (1–24); smaller than From for a slot that runs past midnight.</summary>
        public int To { get; set; }

        public string Activity { get; set; } = RoutineData.Wander;

        /// <summary>Scene spot IDs (RoutineSpot markers), such as "silverdell.market".</summary>
        public List<string> Spots { get; set; } = new List<string>();

        /// <summary>Carries a lantern (lit from dusk to dawn).</summary>
        public bool Lantern { get; set; }

        /// <summary>
        /// DD-9: what the person visibly does at the spot: "hammer" (strikes at the anvil), "carry" (walks with a load),
        /// "sweep" (a broom, small steps about the spot), "kneel" (washing, weeding), "talk" (chats), "call" (a seller crying
        /// wares). Empty: just stands or walks.
        /// </summary>
        public string Task { get; set; }

        /// <summary>EE-3: where a wander slot goes when it rains (a spot ID); empty: home.</summary>
        public string Shelter { get; set; }

        /// <summary>DD-9: what a "call" task cries out now and then (short lines).</summary>
        public List<string> Calls { get; set; } = new List<string>();
    }

    /// <summary>
    /// V-1: lines overheard in an area as the party passes (floating text over a townsperson, never a conversation).
    /// The story flags choose which set is current: after the blast, after M5, after M7.
    /// </summary>
    public sealed class BarkData : ContentItem
    {
        /// <summary>Where it can be heard (an area ID); empty for anywhere in a town.</summary>
        public string AreaId { get; set; }

        public List<string> Lines { get; set; } = new List<string>();

        public List<string> RequiresFlags { get; set; } = new List<string>();

        public List<string> RequiresNotFlags { get; set; } = new List<string>();

        /// <summary>Only while the Mark shows but is covered (gloves): "Gloves indoors?"</summary>
        public bool MarkHidden { get; set; }

        /// <summary>
        /// FF-7: a companion's own line (a companion ID): said once by that companion when the party comes near
        /// <see cref="Near"/> or <see cref="Spot"/>, never by the townsfolk. Its lines are said one after another.
        /// </summary>
        public string Companion { get; set; }

        /// <summary>FF-7: a scene object's name the party must be near (inside its box, or within <see cref="Radius"/>).</summary>
        public string Near { get; set; }

        /// <summary>FF-7: an activity spot ID the party must be near instead.</summary>
        public string Spot { get; set; }

        /// <summary>FF-7: how near, in meters (0: the default, 6).</summary>
        public float Radius { get; set; }

        /// <summary>FF-7: the hours it can be said (as town states count them), or null for any.</summary>
        public int? FromHour { get; set; }

        public int? ToHour { get; set; }

        /// <summary>FF-7: an int flag holding the day something happened; the lines are heard for <see cref="FreshDays"/> after it.</summary>
        public string DayFlag { get; set; }

        public int FreshDays { get; set; }

        public override IEnumerable<string> CheckFields()
        {
            if (Lines.Count == 0 || Lines.Any(string.IsNullOrWhiteSpace))
            {
                yield return "a bark set needs lines, none blank";
            }

            foreach (var line in Lines.Where(l => l != null && l.Split(' ').Length > 20))
            {
                yield return $"\"{line}\" is too long for a bark (20 words at most)";
            }

            if (!string.IsNullOrEmpty(Companion) && string.IsNullOrEmpty(Near) && string.IsNullOrEmpty(Spot))
            {
                yield return "a companion's line needs a near or a spot";
            }

            if ((FromHour == null) != (ToHour == null))
            {
                yield return "fromHour and toHour go together";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            foreach (var id in RequiresFlags.Concat(RequiresNotFlags))
            {
                yield return new ContentReference("requiresFlags", id, typeof(FlagData));
            }

            if (!string.IsNullOrEmpty(AreaId))
            {
                yield return new ContentReference("areaId", AreaId, typeof(AreaData));
            }

            if (!string.IsNullOrEmpty(Companion))
            {
                yield return new ContentReference("companion", Companion, typeof(CompanionData));
            }

            if (!string.IsNullOrEmpty(DayFlag))
            {
                yield return new ContentReference("dayFlag", DayFlag, typeof(FlagData));
            }
        }
    }
}
