using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Game.Party;

namespace Crpg.Game.World
{
    /// <summary>Where a companion is now: a spot in the scene (or out of sight), and the words for it.</summary>
    public sealed class CompanionPlace
    {
        public string Companion { get; set; }

        /// <summary>The spot (a RoutineSpot ID); null when out of sight.</summary>
        public string Spot { get; set; }

        public string Where { get; set; }

        public bool KeepsAway { get; set; }

        /// <summary>Why the story moved them (a hide's "why"), or null.</summary>
        public string Hiding { get; set; }

        public bool Shown => Spot != null;
    }

    /// <summary>
    /// FF-11: companions waiting at camp aren't at the camp fire all day: each has a schedule in the valley. This picks
    /// where one is at an hour, and keeps an unhappy one away from the party. Plain C#; CompanionLivesDirector shows it.
    /// </summary>
    public static class CompanionLives
    {
        public static CompanionLivesSettingsData Settings(ContentRegistry registry) =>
            registry?.OfType<SettingsData>().Select(s => s.CompanionLives).FirstOrDefault(s => s != null) ?? new CompanionLivesSettingsData();

        /// <summary>The companions out in the valley: those waiting at camp who have a life there.</summary>
        public static IEnumerable<CompanionLifeData> InTheValley(PartyState party, CompanionLivesSettingsData settings) =>
            party.Camp.Select(m => m.Build.CompanionId).Where(id => !string.IsNullOrEmpty(id) && !party.Standing.HasLeft(id))
                .Select(settings.For).Where(life => life != null);

        public static bool KeepsAway(PartyState party, string companionId, CompanionLivesSettingsData settings) =>
            party.Standing.Get(companionId) <= settings.KeepAwayAt;

        /// <summary>
        /// Where the companion is at this clock time. <paramref name="distanceToParty"/> measures a spot from the party
        /// (null when the party isn't in the scene): one who keeps away takes the hour's furthest spot; otherwise the spot is
        /// steady through the hour (chosen by the day, so it changes from day to day).
        /// </summary>
        public static CompanionPlace Now(PartyState party, CompanionLifeData life, CompanionLivesSettingsData settings, long clockMinutes,
            System.Func<string, double?> distanceToParty = null)
        {
            var hour = TimeOfDay.MinuteOfDay(clockMinutes) / 60;
            var hide = life.Hides.FirstOrDefault(h => h.WhenFlags.All(f => party.Flags.GetBool(f)) && !h.UnlessFlags.Any(f => party.Flags.GetBool(f))
                && h.Slots.Any(s => CompanionLivesSettingsData.Covers(s, hour)));
            var slot = (hide?.Slots ?? life.Slots).First(s => CompanionLivesSettingsData.Covers(s, hour));
            var place = new CompanionPlace { Companion = life.Companion, Where = slot.Where, Hiding = hide?.Why, KeepsAway = KeepsAway(party, life.Companion, settings) };
            if (slot.Indoors || slot.Spots.Count == 0)
            {
                return place;
            }

            if (place.KeepsAway && distanceToParty != null && slot.Spots.Count > 1)
            {
                place.Spot = slot.Spots.OrderByDescending(s => distanceToParty(s) ?? 0).First();
                return place;
            }

            var day = (int)(clockMinutes / PartyClock.MinutesPerDay);
            place.Spot = slot.Spots[(day + life.Companion.Length) % slot.Spots.Count];
            return place;
        }
    }
}
