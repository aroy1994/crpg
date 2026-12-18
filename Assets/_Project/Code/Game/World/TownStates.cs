using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;

namespace Crpg.Game.World
{
    /// <summary>
    /// FF-7: whether a town state (<see cref="TownStateData"/>) shows now: its stages, flags (int flags count when above
    /// zero), days, weekdays and hours must all hold.
    /// </summary>
    public static class TownStates
    {
        public static bool IsOn(PartyState party, TownStateData state) =>
            IsOn(party, state, party.Clock.Day, Activities.Hour(party));

        public static bool IsOn(PartyState party, TownStateData state, int day, int hour)
        {
            if (state.Stages.Count > 0 && !state.Stages.Contains(StoryStage.Letter(party)))
            {
                return false;
            }

            bool Set(string id) => NoticeBoard.IsSet(party, id);
            if (!state.AllFlags.All(Set) || (state.AnyFlags.Count > 0 && !state.AnyFlags.Any(Set)) || state.NotFlags.Any(Set))
            {
                return false;
            }

            if ((state.FromDay > 0 && day < state.FromDay) || (state.ToDay > 0 && day > state.ToDay))
            {
                return false;
            }

            if (state.Weekdays.Count > 0 && !state.Weekdays.Contains(Week.Weekday(day, Week.Settings(party.Registry))))
            {
                return false;
            }

            return InHours(hour, state.FromHour, state.ToHour);
        }

        /// <summary>From the hour up to (not including) the end hour; an end before the start runs past midnight.</summary>
        public static bool InHours(int hour, int? from, int? to)
        {
            if (from is not int start || to is not int end)
            {
                return true;
            }

            return start < end ? hour >= start && hour < end : hour >= start || hour < end;
        }

        /// <summary>The scene's states showing now.</summary>
        public static IReadOnlyList<TownStateData> Showing(PartyState party, string scene) =>
            party.Registry.OfType<TownStateData>().Where(s => s.Scene == scene && IsOn(party, s)).ToList();
    }

    /// <summary>
    /// FF-7: a companion's own lines for places and pastimes (bark sets with a <see cref="BarkData.Companion"/>): each
    /// said once, when the party comes near its place, at its hours, with its flags.
    /// </summary>
    public static class CompanionLines
    {
        /// <summary>The companion's lines that could be said now; <paramref name="near"/> answers whether the party is at the place.</summary>
        public static IEnumerable<BarkData> Due(PartyState party, string companionId, System.Func<BarkData, bool> near)
        {
            var hour = Activities.Hour(party);
            return party.Registry.OfType<BarkData>()
                .Where(b => b.Companion == companionId && !party.Quests.BanterSeen.Contains(b.Id)
                    && b.RequiresFlags.All(f => NoticeBoard.IsSet(party, f)) && !b.RequiresNotFlags.Any(f => NoticeBoard.IsSet(party, f))
                    && TownStates.InHours(hour, b.FromHour, b.ToHour) && near(b))
                // Lines with flags first: "if you win big" beats the plain line at the same table.
                .OrderByDescending(b => b.RequiresFlags.Count)
                .ThenBy(b => b.Id, System.StringComparer.Ordinal);
        }

        public static void Said(PartyState party, BarkData line) => party.Quests.BanterSeen.Add(line.Id);
    }
}
