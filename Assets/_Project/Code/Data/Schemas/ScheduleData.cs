using System.Collections.Generic;
using System.Linq;

namespace Crpg.Data
{
    /// <summary>
    /// EE-3: a named townsperson's whole day on the party clock (DD-9's routines are for the nameless townsfolk). Each
    /// slot runs from one hour to another (wrapping past midnight is fine) and says what they are doing, where (scene
    /// spots, or <see cref="Post"/> for the place the scene puts them, their shop or door), and the journal's words for it
    /// ("at the forge"). Together the slots cover all 24 hours, with a time to wake, work, eat and sleep.
    /// </summary>
    public sealed class ScheduleData : ContentItem
    {
        /// <summary>The spot ID for the person's own place in the scene (where the scene builder stands them).</summary>
        public const string Post = "post";

        public const string Wake = "wake";
        public const string Work = "work";
        public const string Meal = "meal";
        public const string Tavern = "tavern";
        public const string Wander = "wander";
        public const string Patrol = "patrol";
        public const string Home = "home";
        public const string Sleep = "sleep";

        /// <summary>FF-2: out of the valley (a travelling clerk between market days): out of sight.</summary>
        public const string Away = "away";

        public static readonly IReadOnlyCollection<string> Activities = new[] { Wake, Work, Meal, Tavern, Wander, Patrol, Home, Sleep, Away };

        /// <summary>Every day has these at least once.</summary>
        public static readonly IReadOnlyCollection<string> Required = new[] { Wake, Work, Meal, Sleep };

        /// <summary>Indoors and out of sight (no body, no click target).</summary>
        public static bool IsIndoors(string activity) => activity == Home || activity == Sleep || activity == Away;

        /// <summary>The scene object's name (the person under the scene's People, such as "Father Tobin").</summary>
        public string Person { get; set; }

        /// <summary>The area they live in: the journal lists people of areas the party has been to.</summary>
        public string AreaId { get; set; }

        /// <summary>Where they go out of the rain when a slot is outdoors and not work (a spot ID).</summary>
        public string Shelter { get; set; }

        /// <summary>The journal's words for the shelter ("under the Lucky Strike's eaves").</summary>
        public string ShelterWhere { get; set; }

        /// <summary>They keep to their post while any of these flags is set (a story scene needs them there).</summary>
        public List<string> PinWhile { get; set; } = new List<string>();

        /// <summary>The journal lists them only once all of these are set (someone who arrives with the story).</summary>
        public List<string> ShownWhen { get; set; } = new List<string>();

        /// <summary>The journal drops them once any of these is set (gone, exposed, recruited).</summary>
        public List<string> GoneWhen { get; set; } = new List<string>();

        public List<ScheduleSlotData> Slots { get; set; } = new List<ScheduleSlotData>();

        /// <summary>
        /// FF-2: the week's changes (Hildesday at chapel, Wendelsday at market): on the named days each of these slots
        /// takes its hours from the everyday ones.
        /// </summary>
        public List<ScheduleDayData> Days { get; set; } = new List<ScheduleDayData>();

        public override IEnumerable<string> CheckFields()
        {
            if (string.IsNullOrWhiteSpace(Person))
            {
                yield return "a schedule needs the person's scene name";
            }

            if (Slots.Count == 0)
            {
                yield return "a schedule needs slots";
                yield break;
            }

            var covered = new int[24];
            foreach (var slot in Slots)
            {
                if (slot.From < 0 || slot.From > 23 || slot.To < 0 || slot.To > 24 || slot.From == slot.To)
                {
                    yield return $"slot {slot.From}-{slot.To}: hours must be 0-24 and differ";
                    continue;
                }

                if (!Activities.Contains(slot.Activity))
                {
                    yield return $"slot {slot.From}-{slot.To}: activity \"{slot.Activity}\" must be one of {string.Join(", ", Activities)}";
                }

                if (!string.IsNullOrEmpty(slot.Task) && !RoutineData.Tasks.Contains(slot.Task))
                {
                    yield return $"slot {slot.From}-{slot.To}: task \"{slot.Task}\" must be one of {string.Join(", ", RoutineData.Tasks)}";
                }

                if (slot.Spots.Count == 0 || slot.Spots.Any(string.IsNullOrWhiteSpace))
                {
                    yield return $"slot {slot.From}-{slot.To}: needs at least one spot";
                }

                if (string.IsNullOrWhiteSpace(slot.Where))
                {
                    yield return $"slot {slot.From}-{slot.To}: needs the journal's words for where they are";
                }

                for (var h = slot.From; h != slot.To % 24; h = (h + 1) % 24)
                {
                    covered[h]++;
                }
            }

            for (var h = 0; h < 24; h++)
            {
                if (covered[h] != 1)
                {
                    yield return covered[h] == 0 ? $"hour {h} isn't covered" : $"hour {h} is in more than one slot";
                }
            }

            foreach (var day in Days)
            {
                if (day == null || day.On.Count == 0 || day.Slots.Count == 0)
                {
                    yield return "a weekday change needs its days and slots";
                    continue;
                }

                foreach (var slot in day.Slots)
                {
                    if (slot.From < 0 || slot.From > 23 || slot.To < 0 || slot.To > 24 || slot.From == slot.To || !Activities.Contains(slot.Activity)
                        || slot.Spots.Count == 0 || string.IsNullOrWhiteSpace(slot.Where))
                    {
                        yield return $"{string.Join("/", day.On)} slot {slot.From}-{slot.To}: needs hours 0-24, an activity, a spot and words";
                    }
                }
            }

            // A visitor who is away all the ordinary week has their whole day in a weekday change instead.
            var whole = Slots.All(s => s.Activity == Away) ? Days.SelectMany(d => d.Slots).ToList() : Slots;
            foreach (var activity in Required.Where(a => whole.All(s => s.Activity != a)))
            {
                yield return $"the day has no {activity} slot";
            }

            if (Slots.Any(s => s.Outdoors && s.Activity != Work && !IsIndoors(s.Activity)) && string.IsNullOrWhiteSpace(Shelter))
            {
                yield return "an outdoor slot needs a shelter from the rain";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            foreach (var flag in PinWhile)
            {
                yield return new ContentReference("pinWhile", flag, typeof(FlagData));
            }

            foreach (var flag in ShownWhen.Concat(GoneWhen))
            {
                yield return new ContentReference("shownWhen/goneWhen", flag, typeof(FlagData));
            }

            if (!string.IsNullOrEmpty(AreaId))
            {
                yield return new ContentReference("areaId", AreaId, typeof(AreaData));
            }
        }
    }

    /// <summary>FF-2: slots that replace the everyday ones on some weekdays.</summary>
    public sealed class ScheduleDayData
    {
        /// <summary>The weekdays ("Hildesday").</summary>
        public List<string> On { get; set; } = new List<string>();

        public List<ScheduleSlotData> Slots { get; set; } = new List<ScheduleSlotData>();
    }

    public sealed class ScheduleSlotData
    {
        public int From { get; set; }

        public int To { get; set; }

        public string Activity { get; set; } = ScheduleData.Work;

        /// <summary>Scene spot IDs (RoutineSpot markers), or "post".</summary>
        public List<string> Spots { get; set; } = new List<string>();

        /// <summary>The journal's words: "at the forge", "asleep at home".</summary>
        public string Where { get; set; }

        /// <summary>Out in the weather (rain sends them to the schedule's shelter, unless it's their work).</summary>
        public bool Outdoors { get; set; }

        /// <summary>A routine task while there (hammer, carry, sweep, kneel, talk, call).</summary>
        public string Task { get; set; }
    }
}
