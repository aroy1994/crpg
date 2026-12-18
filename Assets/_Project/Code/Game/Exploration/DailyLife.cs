using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;

namespace Crpg.Game.Exploration
{
    /// <summary>EE-3: what a named townsperson is doing now, after the weather and the story have had their say.</summary>
    public sealed class LifeStep
    {
        public string Activity { get; set; }

        /// <summary>Where to be (a spot ID or "post").</summary>
        public string Spot { get; set; }

        /// <summary>The spots this slot moves between (one for most).</summary>
        public IReadOnlyList<string> Spots { get; set; }

        public string Task { get; set; }

        /// <summary>The journal's words for where they are.</summary>
        public string Where { get; set; }

        /// <summary>Out of sight indoors.</summary>
        public bool Indoors { get; set; }

        /// <summary>Carries a lantern (out of doors while the lamps are lit).</summary>
        public bool Lantern { get; set; }

        /// <summary>Gone in out of the rain.</summary>
        public bool Sheltering { get; set; }

        /// <summary>A story scene keeps them at their post.</summary>
        public bool Pinned { get; set; }

        /// <summary>FF-2: why the day changed ("need", "fight"), or null for the schedule as written.</summary>
        public string Reason { get; set; }
    }

    /// <summary>EE-3: how a townsperson takes the party passing close by.</summary>
    public enum PartyReaction
    {
        /// <summary>A nod and a word for the hour.</summary>
        Greet,

        /// <summary>The party has been seen stealing here: they keep their distance and say so.</summary>
        Wary,
    }

    /// <summary>
    /// EE-3: named townsfolk's days (<see cref="ScheduleData"/>) on the party clock, and their reactions: rain sends
    /// anyone out of doors and not at work to shelter, the night puts a lantern in hand, a story flag can keep someone
    /// at their post, a theft seen in the scene makes them wary of the party. Plain C#; Unity's NamedLife moves the figure.
    /// </summary>
    public static class DailyLife
    {
        public static ScheduleSlotData SlotAt(ScheduleData schedule, long clockMinutes) => SlotAt(schedule, clockMinutes, null);

        /// <summary>FF-2: the slot for the hour, from the weekday's changes first (Hildesday at chapel).</summary>
        public static ScheduleSlotData SlotAt(ScheduleData schedule, long clockMinutes, string weekday)
        {
            var hour = TimeOfDay.HourOfDay(clockMinutes);
            bool Covers(ScheduleSlotData s) => s.From < s.To ? hour >= s.From && hour < s.To : hour >= s.From || hour < s.To;
            if (schedule == null)
            {
                return null;
            }

            if (!string.IsNullOrEmpty(weekday))
            {
                var changed = schedule.Days.Where(d => d.On.Contains(weekday)).SelectMany(d => d.Slots).FirstOrDefault(Covers);
                if (changed != null)
                {
                    return changed;
                }
            }

            return schedule.Slots.FirstOrDefault(Covers);
        }

        /// <summary>What they're doing now. Null only for a schedule with a gap (content validation refuses those).</summary>
        public static LifeStep Now(ScheduleData schedule, long clockMinutes, bool raining, System.Func<string, bool> flagSet) =>
            Now(schedule, clockMinutes, raining, flagSet, null);

        public static LifeStep Now(ScheduleData schedule, long clockMinutes, bool raining, System.Func<string, bool> flagSet, string weekday)
        {
            if (schedule.PinWhile.Any(f => flagSet != null && flagSet(f)))
            {
                var work = schedule.Slots.FirstOrDefault(s => s.Activity == ScheduleData.Work);
                return new LifeStep
                {
                    Activity = ScheduleData.Work, Spot = ScheduleData.Post, Spots = new[] { ScheduleData.Post }, Pinned = true,
                    Where = work?.Where ?? "about the town", Lantern = TimeOfDay.LampsLit(clockMinutes),
                };
            }

            var slot = SlotAt(schedule, clockMinutes, weekday);
            if (slot == null)
            {
                return null;
            }

            var indoors = ScheduleData.IsIndoors(slot.Activity);
            var step = new LifeStep
            {
                Activity = slot.Activity, Spots = slot.Spots, Spot = slot.Spots[0], Task = slot.Task, Where = slot.Where, Indoors = indoors,
            };
            if (raining && slot.Outdoors && slot.Activity != ScheduleData.Work && !indoors && !string.IsNullOrEmpty(schedule.Shelter))
            {
                step.Sheltering = true;
                step.Spot = schedule.Shelter;
                step.Spots = new[] { schedule.Shelter };
                step.Task = "talk";
                step.Where = string.IsNullOrWhiteSpace(schedule.ShelterWhere) ? "sheltering from the rain" : schedule.ShelterWhere;
            }

            step.Lantern = !indoors && slot.Outdoors && TimeOfDay.LampsLit(clockMinutes);
            return step;
        }

        /// <summary>EE-3: rain on a DD-9 routine: wanderers go to the slot's shelter (or home); work goes on.</summary>
        public static RoutineSlotData RoutineInRain(RoutineSlotData slot)
        {
            if (slot == null || slot.Activity != RoutineData.Wander)
            {
                return slot;
            }

            return new RoutineSlotData
            {
                From = slot.From, To = slot.To, Lantern = slot.Lantern,
                Activity = string.IsNullOrEmpty(slot.Shelter) ? RoutineData.Home : RoutineData.Work,
                Spots = string.IsNullOrEmpty(slot.Shelter) ? new List<string>(slot.Spots.Take(1)) : new List<string> { slot.Shelter },
                Task = string.IsNullOrEmpty(slot.Shelter) ? null : "talk",
            };
        }

        public static PartyReaction ReactionTo(PartyState party, string scene) =>
            party != null && party.Thefts.SeenIn(scene) > 0 ? PartyReaction.Wary : PartyReaction.Greet;

        /// <summary>Draft lines: a word for the hour, or a wary one after a seen theft.</summary>
        public static IReadOnlyList<string> LinesFor(PartyReaction reaction, long clockMinutes)
        {
            if (reaction == PartyReaction.Wary)
            {
                return new[] { "I've my eye on you.", "Hands where I can see them.", "Keep walking. I know what you did." };
            }

            var hour = TimeOfDay.HourOfDay(clockMinutes);
            if (hour >= 5 && hour < 12)
            {
                return new[] { "Morning.", "Early start, is it?", "Morning to you." };
            }

            if (hour >= 12 && hour < 18)
            {
                return new[] { "Good day.", "Afternoon.", "Day to you." };
            }

            if (hour >= 18 && hour < 22)
            {
                return new[] { "Evening.", "Getting dark.", "Evening to you." };
            }

            return new[] { "Late to be about.", "Mind the dark.", "You'll want a lantern." };
        }

        /// <summary>A word between two townsfolk passing in the street.</summary>
        public static IReadOnlyList<string> PassingLines(long clockMinutes) => LinesFor(PartyReaction.Greet, clockMinutes);

        /// <summary>The journal line: "Father Tobin: usually at the chapel steps at this hour."</summary>
        public static string JournalLine(string name, LifeStep step)
        {
            if (step == null)
            {
                return name + ": nobody knows.";
            }

            return step.Sheltering ? $"{name}: {step.Where}, out of the rain." : $"{name}: usually {step.Where} at this hour.";
        }

        /// <summary>
        /// The people the journal lists, by name: those of areas the party has been to, once the story has brought them
        /// (<see cref="ScheduleData.ShownWhen"/>) and until it takes them away (<see cref="ScheduleData.GoneWhen"/>).
        /// </summary>
        public static IEnumerable<ScheduleData> Known(IEnumerable<ScheduleData> schedules, PartyState party) =>
            schedules.Where(s => (string.IsNullOrEmpty(s.AreaId) || party.VisitedAreas.Contains(s.AreaId))
                    && s.ShownWhen.All(f => party.Flags.GetBool(f))
                    && !s.GoneWhen.Any(f => party.Flags.GetBool(f)))
                .OrderBy(s => s.Name);
    }
}
