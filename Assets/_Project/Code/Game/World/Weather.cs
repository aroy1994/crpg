using System;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Game.Party;

namespace Crpg.Game.World
{
    public enum WeatherKind
    {
        Clear,
        Overcast,
        Rain,
        Fog,
    }

    /// <summary>
    /// DD-8: the weather, worked out from the playthrough and the clock: it holds for a few hours, then may turn, by the
    /// region's chances (the Thornvale is damp; mornings are foggier). Because it follows from saved things (the
    /// playthrough id and the time), a save keeps the weather it had. An override (a story beat, a screenshot) wins.
    /// </summary>
    public static class WeatherRules
    {
        public static WeatherSettingsData Settings(ContentRegistry registry) =>
            registry.OfType<SettingsData>().Select(s => s.WorldLife?.Weather).FirstOrDefault(w => w != null && w.Regions.Count > 0) ?? new WeatherSettingsData();

        public static bool IsOutdoors(string scene, WeatherSettingsData settings) => settings.OutdoorScenes.Contains(scene);

        /// <summary>The weather now in <paramref name="scene"/> (indoors: always clear).</summary>
        public static WeatherKind Now(PartyState party, string scene, WeatherSettingsData settings)
        {
            if (!IsOutdoors(scene, settings))
            {
                return WeatherKind.Clear;
            }

            if (party.WeatherOverride.HasValue)
            {
                return party.WeatherOverride.Value;
            }

            var region = settings.Regions.FirstOrDefault(r => r.Scenes.Contains(scene)) ?? settings.Regions.FirstOrDefault() ?? new WeatherChancesData();
            var spell = Math.Max(1, settings.ChangeEveryHours) * 60;
            var period = party.Clock.Minutes / spell;
            return Roll(party.PlaythroughId, region, period, TimeOfDay.HourOfDay(period * spell));
        }

        /// <summary>The weather for one period of a playthrough in a region (the same every time it's asked).</summary>
        public static WeatherKind Roll(string playthrough, WeatherChancesData region, long period, double startHour)
        {
            var fog = region.Fog + (startHour >= 4 && startHour < 9 ? region.MorningFog : 0);
            var total = region.Clear + region.Overcast + region.Rain + fog;
            if (total <= 0)
            {
                return WeatherKind.Clear;
            }

            var roll = (int)(Hash($"{playthrough}|{region.Id}|{period}") % (uint)total);
            if ((roll -= region.Clear) < 0)
            {
                return WeatherKind.Clear;
            }

            if ((roll -= region.Overcast) < 0)
            {
                return WeatherKind.Overcast;
            }

            return roll - region.Rain < 0 ? WeatherKind.Rain : WeatherKind.Fog;
        }

        /// <summary>FNV-1a: stable across runs and machines (string.GetHashCode isn't).</summary>
        private static uint Hash(string text)
        {
            var hash = 2166136261u;
            foreach (var c in text)
            {
                hash = (hash ^ c) * 16777619u;
            }

            return hash;
        }
    }
}
