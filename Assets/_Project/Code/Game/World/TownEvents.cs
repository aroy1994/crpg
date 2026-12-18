using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Game.Party;
using Crpg.Rules.Statistics;
using Crpg.Rules.Checks;
using Crpg.Rules.Dice;

namespace Crpg.Game.World
{
    /// <summary>
    /// FF-15: the town's calendar days (<see cref="TownEventData"/>): which are on, who they gather, what food costs,
    /// their music, and the pickpocket on market day.
    /// </summary>
    public static class TownEvents
    {
        public static IReadOnlyList<TownEventData> Showing(PartyState party, string scene) =>
            party == null ? Array.Empty<TownEventData>()
                : party.Registry.OfType<TownEventData>().Where(e => e.Scene == scene && TownStates.IsOn(party, e)).ToList();

        public static IReadOnlyList<TownEventData> On(PartyState party, int day, int hour) =>
            party.Registry.OfType<TownEventData>().Where(e => TownStates.IsOn(party, e, day, hour)).ToList();

        /// <summary>Keeps every event's on-flag in step with the calendar (barks and Yarn ask the flags).</summary>
        public static void Sync(PartyState party)
        {
            foreach (var e in party.Registry.OfType<TownEventData>())
            {
                var on = TownStates.IsOn(party, e);
                if (party.Flags.GetBool(e.OnFlag) != on)
                {
                    party.Flags.Set(e.OnFlag, on);
                }
            }
        }

        public static bool Fits(GatheringData gathering, PersonData person) => person != null && gathering.Who.Any(w =>
            w == "all" || w == person.Id
            || (w.StartsWith("tag:") && person.Has(w.Substring(4)))
            || (w.StartsWith("role:") && (person.Role ?? string.Empty).IndexOf(w.Substring(5), StringComparison.OrdinalIgnoreCase) >= 0));

        /// <summary>Where an event sends this person now, or null. Sleep is kept, and work unless the gathering is over work.</summary>
        public static LifeStep Gather(IEnumerable<TownEventData> events, PersonData person, LifeStep step, long clockMinutes)
        {
            if (events == null || step == null || step.Pinned || step.Activity == ScheduleData.Sleep)
            {
                return null;
            }

            var hour = (int)TimeOfDay.HourOfDay(clockMinutes);
            foreach (var e in events)
            {
                var gathering = e.Gatherings.FirstOrDefault(g => Fits(g, person) && TownStates.InHours(hour, g.FromHour, g.ToHour)
                    && (g.OverWork || step.Activity != ScheduleData.Work));
                if (gathering != null)
                {
                    var seed = Math.Abs(StableHash(person.Id));
                    var spot = gathering.Spots[seed % gathering.Spots.Count];
                    return new LifeStep
                    {
                        Activity = ScheduleData.Wander, Spot = spot, Spots = new[] { spot }, Task = gathering.Task, Where = gathering.Where,
                        Indoors = false, Lantern = TimeOfDay.LampsLit(clockMinutes), Reason = "event",
                    };
                }
            }

            return null;
        }

        /// <summary>Food prices from the events on now (a factor; 1 when none).</summary>
        public static double FoodFactor(PartyState party, string scene, string itemId) =>
            Showing(party, scene).Where(e => IsFood(e, itemId)).Aggregate(1.0, (f, e) => f * e.FoodPrice);

        public static bool IsFood(TownEventData e, string itemId) =>
            !string.IsNullOrEmpty(itemId) && e.FoodItems.Any(f => f.EndsWith("-") ? itemId.StartsWith(f) : itemId == f);

        /// <summary>The event music for the area (null: none on).</summary>
        public static string Music(PartyState party, string scene, string areaId) =>
            Showing(party, scene).FirstOrDefault(e => !string.IsNullOrEmpty(e.Music) && (e.MusicAreas.Count == 0 || e.MusicAreas.Contains(areaId)))?.Music;

        /// <summary>
        /// The pickpocket's try, once a day while the party is in one of their areas: a Steal (Thievery against the
        /// target's Perception DC). The target is the party member with the lowest Perception DC (the easiest mark).
        /// Returns what happened, or null when nobody tried.
        /// </summary>
        public static string TryPickpocket(PartyState party, string scene, string areaId, IDiceRoller roller)
        {
            var e = Showing(party, scene).FirstOrDefault(x => x.Pickpocket != null && x.Pickpocket.AreaIds.Contains(areaId));
            var thief = e?.Pickpocket;
            if (thief == null || party.Members.Count == 0 || party.Clock.Day == party.Flags.GetInt(thief.DayFlag)
                || (!string.IsNullOrEmpty(thief.CaughtFlag) && party.Flags.GetBool(thief.CaughtFlag)))
            {
                return null;
            }

            party.Flags.Set(thief.DayFlag, party.Clock.Day);
            var mark = party.Members.OrderBy(m => m.Character.GetStatistic(StandardStatistics.Perception).Dc).First();
            var dc = mark.Character.GetStatistic(StandardStatistics.Perception).Dc;
            var die = roller.Roll(20);
            var degree = DegreeOfSuccessRules.Determine(die + thief.Thievery, dc, die);
            if (degree.IsSuccess())
            {
                var coins = Math.Min(thief.MaxCopper, party.Purse.Copper * thief.StealPercent / 100);
                if (coins > 0)
                {
                    party.Purse.TrySpend(coins);
                }

                return thief.RobbedLine.Replace("{name}", thief.Name).Replace("{coins}", Coins(coins)).Replace("{who}", mark.Name);
            }

            if (!string.IsNullOrEmpty(thief.CaughtFlag))
            {
                party.Flags.Set(thief.CaughtFlag, true);
            }

            return thief.CaughtLine.Replace("{name}", thief.Name).Replace("{who}", mark.Name);
        }

        private static string Coins(int copper) => copper >= 10 ? $"{copper / 10} silver" + (copper % 10 > 0 ? $" and {copper % 10} copper" : string.Empty) : $"{copper} copper";

        private static int StableHash(string s)
        {
            unchecked
            {
                var h = 23;
                foreach (var c in s ?? string.Empty)
                {
                    h = (h * 31) + c;
                }

                return h & 0x7fffffff;
            }
        }
    }
}
