using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Game.Party;

namespace Crpg.Game.World
{
    /// <summary>
    /// FF-1: the valley's sky and air worked out from the clock, the day and the weather, with no randomness, so a
    /// screenshot at an hour always looks the same. The scene's NatureDirector shows them.
    /// </summary>
    public static class Nature
    {
        public static NatureSettingsData Settings(ContentRegistry registry) =>
            registry?.OfType<SettingsData>().Select(s => s.WorldLife?.Nature).FirstOrDefault(n => n != null) ?? new NatureSettingsData();

        /// <summary>The moon's age as a share of its cycle: 0 new, 0.5 full.</summary>
        public static double MoonPhase(int day, NatureSettingsData s)
        {
            var age = ((day - s.FullMoonDay) / s.MoonCycleDays) + 0.5;
            return age - Math.Floor(age);
        }

        /// <summary>How much of the moon's face is lit (0 new, 1 full).</summary>
        public static double MoonLit(double phase) => (1 - Math.Cos(phase * 2 * Math.PI)) / 2;

        /// <summary>The night's key light as a share of the night look's (new moon dim, full moon all of it).</summary>
        public static double Moonlight(int day, NatureSettingsData s) =>
            s.NewMoonLight + ((1 - s.NewMoonLight) * MoonLit(MoonPhase(day, s)));

        /// <summary>
        /// The sun's height: 0 at sunrise and sunset, 1 at midday, below 0 at night (a share of the way to the lowest).
        /// </summary>
        public static double SunHeight(long clockMinutes, NatureSettingsData s)
        {
            var hour = TimeOfDay.HourOfDay(clockMinutes);
            var noon = (s.SunriseHour + s.SunsetHour) / 2;
            var half = (s.SunsetHour - s.SunriseHour) / 2;
            var x = (hour - noon) / half;
            if (Math.Abs(x) <= 1)
            {
                return Math.Cos(x * Math.PI / 2);
            }

            // Night: down to -1 at midnight's far side of noon.
            var nightHalf = 12 - half;
            var past = Math.Min(Math.Abs(hour - noon), 24 - Math.Abs(hour - noon)) - half;
            return -Math.Sin(Math.Min(1, past / nightHalf) * Math.PI / 2);
        }

        /// <summary>How far through the daylight the sun is: 0 at sunrise, 1 at sunset (held at the ends at night).</summary>
        public static double SunProgress(long clockMinutes, NatureSettingsData s)
        {
            var hour = TimeOfDay.HourOfDay(clockMinutes);
            return Math.Max(0, Math.Min(1, (hour - s.SunriseHour) / (s.SunsetHour - s.SunriseHour)));
        }

        /// <summary>The key light's pitch and yaw for the clock, from the look's own (its midday) angle.</summary>
        public static (double Pitch, double Yaw) SunAngles(long clockMinutes, double lookPitch, double lookYaw, NatureSettingsData s)
        {
            var height = Math.Max(0, SunHeight(clockMinutes, s));
            var pitch = s.LowSunPitch + ((lookPitch - s.LowSunPitch) * height);
            var hour = TimeOfDay.HourOfDay(clockMinutes);
            var day = hour >= s.SunriseHour && hour <= s.SunsetHour;
            // By day the sun swings round from the east side to the west; at night the moon keeps the look's angle.
            var yaw = day ? lookYaw + (((SunProgress(clockMinutes, s) * 2) - 1) * s.SunSwingDegrees) : lookYaw;
            return (day ? pitch : lookPitch, yaw);
        }

        /// <summary>Wind strength now (0 still, about 1 a gale), for the weather and the time in seconds.</summary>
        public static double Wind(WeatherKind weather, double seconds, NatureSettingsData s)
        {
            var baseWind = ByWeather(s.WindByWeather, weather);
            var t = seconds / s.GustSeconds;
            var gust = Math.Max(0, (Math.Sin(t * 2 * Math.PI) * 0.6) + (Math.Sin((t * 2.7 * Math.PI) + 1.3) * 0.4));
            return baseWind * (1 + (2 * s.Gust * gust));
        }

        /// <summary>Where the wind blows towards (compass degrees), swinging slowly over minutes.</summary>
        public static double WindBearing(double seconds, NatureSettingsData s) =>
            s.WindBearing + (Math.Sin(seconds / 240 * 2 * Math.PI) * s.WindVeer);

        /// <summary>How thick the morning mist lies in the low ground (0 none, 1 full).</summary>
        public static double Mist(long clockMinutes, WeatherKind weather, NatureSettingsData s)
        {
            var hour = TimeOfDay.HourOfDay(clockMinutes);
            if (hour < s.MistFromHour || hour > s.MistToHour)
            {
                return 0;
            }

            // Thickest just after sunrise, thinning as the sun climbs.
            var x = (hour - s.MistFromHour) / (s.MistToHour - s.MistFromHour);
            var shape = Math.Sin(Math.Min(1, x * 1.6) * Math.PI / 2) * (1 - Math.Pow(Math.Max(0, (x - 0.4) / 0.6), 1.5));
            return ByWeather(s.MistByWeather, weather) * Math.Max(0, shape);
        }

        /// <summary>Frost on the ground (0 none, 1 white): cold clear dawns, from the story's later days.</summary>
        public static double Frost(int day, long clockMinutes, WeatherKind weather, NatureSettingsData s)
        {
            if (day < s.FrostFromDay || weather == WeatherKind.Rain)
            {
                return 0;
            }

            var hour = TimeOfDay.HourOfDay(clockMinutes);
            if (hour >= s.FrostToHour && hour < 20)
            {
                return 0;
            }

            // Settles through the night, thaws in the morning sun.
            var amount = hour >= 20 ? Math.Min(1, (hour - 20) / 6) : hour < s.SunriseHour ? 1 : 1 - ((hour - s.SunriseHour) / (s.FrostToHour - s.SunriseHour));
            return Math.Max(0, Math.Min(1, amount)) * (weather == WeatherKind.Clear ? 1 : 0.5);
        }

        /// <summary>Whether a kind of animal is about at this hour (by its hours in the settings; none: always).</summary>
        public static bool AnimalAbout(string kind, long clockMinutes, NatureSettingsData s)
        {
            if (kind == null || s.AnimalHours == null || !s.AnimalHours.TryGetValue(kind, out var hours) || hours == null || hours.Count != 2)
            {
                return true;
            }

            var hour = TimeOfDay.HourOfDay(clockMinutes);
            return hours[0] <= hours[1] ? hour >= hours[0] && hour < hours[1] : hour >= hours[0] || hour < hours[1];
        }

        /// <summary>Which autumn colour a tree takes: 0 green, 1 gold, 2 rust, from its own number (stable per tree).</summary>
        public static int LeafColour(int treeNumber, NatureSettingsData s)
        {
            var shares = s.LeafShares;
            var total = shares.Sum();
            var pick = ((uint)treeNumber * 2654435761u % 10000) / 10000.0 * total;
            for (var i = 0; i < shares.Count; i++)
            {
                pick -= shares[i];
                if (pick < 0)
                {
                    return i;
                }
            }

            return shares.Count - 1;
        }

        /// <summary>
        /// Whether a building's windows (or its glow) are lit now, from its name: the lamps go on as each household
        /// comes home after dusk (by 20:30), off at its bedtime (21:30 to 23:30), and on again for a while before dawn as
        /// they get up. The Lucky Strike keeps going until past one; the chapel's lamp burns all night.
        /// </summary>
        public static bool WindowLit(string name, long clockMinutes)
        {
            if (!TimeOfDay.LampsLit(clockMinutes))
            {
                return false;
            }

            var hour = TimeOfDay.HourOfDay(clockMinutes);
            name ??= string.Empty;
            if (name.Contains("Chapel") || name == "Lit Windows")
            {
                return true;
            }

            if (!name.EndsWith(" Window") && !name.EndsWith(" Glow"))
            {
                return true; // street and night lamps burn dusk to dawn
            }

            if (name.Contains("Lucky Strike"))
            {
                return hour >= 12 || hour < 1.5;
            }

            var household = name.Replace(" Window", string.Empty).Replace(" Glow", string.Empty);
            var h = (uint)household.Aggregate(17, (a, c) => (a * 31) + c);
            double Share(int salt) => ((h ^ (uint)(salt * 2654435761u)) % 1000) / 1000.0;
            var home = 18 + (Share(1) * 2.5);
            var bed = 21.5 + (Share(2) * 2);
            var up = 4.75 + (Share(3) * 1.25);
            return (hour >= home && hour < bed) || (hour >= up && hour < 12);
        }

        private static double ByWeather(IReadOnlyList<double> values, WeatherKind weather) =>
            values != null && (int)weather < values.Count ? values[(int)weather] : 0;
    }
}
