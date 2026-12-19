using System.Collections.Generic;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// FF-1 ("Nature that lives"): the valley in Leaffall. Every number for the sun's path and the moon, the wind, the
    /// cloud shadows, morning mist and frost, the turning leaves and when each kind of animal is about. Part of
    /// settings.world-life, so the owner can tune them without code.
    /// </summary>
    public sealed class NatureSettingsData
    {
        /// <summary>The party day (day 1 = 3 Leaffall 812) of a full moon (day 5, owner 2026-12-18); the phase counts from it.</summary>
        public int FullMoonDay { get; set; } = 5;

        /// <summary>Days from one full moon to the next.</summary>
        public double MoonCycleDays { get; set; } = 29.53;

        /// <summary>Moonlight under a new moon, as a share of the night look's key light under a full one.</summary>
        public double NewMoonLight { get; set; } = 0.35;

        /// <summary>Sunrise and sunset in Leaffall (hours, local).</summary>
        public double SunriseHour { get; set; } = 6.5;

        public double SunsetHour { get; set; } = 18.25;

        /// <summary>How far the sun swings round from morning to evening, either side of the look's own angle.</summary>
        public double SunSwingDegrees { get; set; } = 40;

        /// <summary>The sun's lowest pitch at sunrise and sunset (degrees): long shadows, never flat on the ground.</summary>
        public double LowSunPitch { get; set; } = 12;

        /// <summary>Wind strength (0 still, 1 a gale) by weather: Clear, Overcast, Rain, Fog.</summary>
        // The file's values replace these defaults (rather than adding to them).
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<double> WindByWeather { get; set; } = new List<double> { 0.35, 0.5, 0.75, 0.1 };

        /// <summary>
        /// Gusts add up to this share of the wind (0.25: a quarter stronger at the top of one), easing in and out over
        /// about GustSeconds. Playtest 2026-12-19 #1 (QB-1, keep it calm): slower and softer than the first 0.3 every 9 s.
        /// </summary>
        public double Gust { get; set; } = 0.25;

        public double GustSeconds { get; set; } = 24;

        /// <summary>How long (seconds, roughly) the wind takes to settle to a new weather's strength instead of jumping.</summary>
        public double WindEaseSeconds { get; set; } = 20;

        /// <summary>The wind blows towards this compass bearing (degrees, 0 north), swinging slowly by WindVeer either way.</summary>
        public double WindBearing { get; set; } = 60;

        public double WindVeer { get; set; } = 25;

        /// <summary>Cloud shadows: the size of the pattern (m), how fast it drifts at full wind (m/s), how dark (0-1).</summary>
        public double CloudShadowSize { get; set; } = 90;

        public double CloudShadowSpeed { get; set; } = 3;

        // The file's values replace these defaults (rather than adding to them).
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<double> CloudShadowByWeather { get; set; } = new List<double> { 0.35, 0.2, 0.1, 0 };

        /// <summary>Morning mist in the low ground: from and to (hours), and how thick by weather.</summary>
        public double MistFromHour { get; set; } = 4.5;

        public double MistToHour { get; set; } = 9.5;

        // The file's values replace these defaults (rather than adding to them).
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<double> MistByWeather { get; set; } = new List<double> { 0.7, 0.85, 0.4, 1 };

        /// <summary>Frost on cold dawns, from this party day on (later in the story), until this hour.</summary>
        public int FrostFromDay { get; set; } = 18;

        public double FrostToHour { get; set; } = 9;

        /// <summary>Turning leaves: shares of trees still green, gold and rust (weights).</summary>
        // The file's values replace these defaults (rather than adding to them).
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<double> LeafShares { get; set; } = new List<double> { 0.3, 0.4, 0.3 };

        /// <summary>Falling leaves a second near one tree, at full wind (fewer in a calm).</summary>
        public double LeavesPerTree { get; set; } = 0.25;

        /// <summary>When each kind of animal is about: [from, to] hours (to may pass midnight). Missing: all day.</summary>
        // The file's values replace these defaults (rather than adding to them).
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public Dictionary<string, List<double>> AnimalHours { get; set; } = new Dictionary<string, List<double>>
        {
            ["crow"] = new List<double> { 6.5, 18.5 },
            ["sparrow"] = new List<double> { 6.5, 18 },
            ["heron"] = new List<double> { 6, 19 },
            ["squirrel"] = new List<double> { 7, 17.5 },
            ["fish"] = new List<double> { 6, 20 },
            ["owl"] = new List<double> { 19, 5.5 },
            ["frog"] = new List<double> { 19, 5 },
            ["moths"] = new List<double> { 19, 1 },
            ["fox"] = new List<double> { 17, 21 },
            ["deer"] = new List<double> { 5, 9.5 },
            ["chicken"] = new List<double> { 6, 19 },
        };

        public IEnumerable<string> Check()
        {
            if (MoonCycleDays <= 1 || SunsetHour <= SunriseHour || GustSeconds <= 0 || WindEaseSeconds <= 0 || Gust < 0 || CloudShadowSize <= 0)
            {
                yield return "nature: the moon's cycle, the sun's hours, the gusts and the cloud shadows need sensible values";
            }

            foreach (var list in new[] { WindByWeather, CloudShadowByWeather, MistByWeather })
            {
                if (list == null || list.Count != 4)
                {
                    yield return "nature: a by-weather list needs four values (clear, overcast, rain, fog)";
                }
            }

            if (LeafShares == null || LeafShares.Count != 3)
            {
                yield return "nature: leafShares needs three weights (green, gold, rust)";
            }

            foreach (var hours in AnimalHours ?? new Dictionary<string, List<double>>())
            {
                if (hours.Value == null || hours.Value.Count != 2)
                {
                    yield return $"nature: animal hours for {hours.Key} need [from, to]";
                }
            }
        }
    }
}
