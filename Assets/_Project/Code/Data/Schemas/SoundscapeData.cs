using System.Collections.Generic;

namespace Crpg.Data
{
    /// <summary>
    /// FF-9: how the sound changes with the hour and the company: when night falls for the ambience and music, how much
    /// quieter night music is, the crowd murmur that swells with the people near, and how far music and ambience sit
    /// under a conversation.
    /// </summary>
    public sealed class SoundscapeSettingsData
    {
        /// <summary>Night runs from this hour to <see cref="NightEndsHour"/> (night ambience and music).</summary>
        public int NightStartsHour { get; set; } = 21;

        public int NightEndsHour { get; set; } = 5;

        /// <summary>Music at night plays at this share of its volume.</summary>
        public double NightMusicVolume { get; set; } = 0.6;

        /// <summary>The crowd murmur's cue (audio.place.*).</summary>
        public string CrowdCue { get; set; }

        /// <summary>People within this many meters of the party count toward the crowd.</summary>
        public double CrowdRange { get; set; } = 14;

        /// <summary>Fewer people than this make no murmur; this many and more make it full.</summary>
        public int CrowdFrom { get; set; } = 3;

        public int CrowdFull { get; set; } = 10;

        /// <summary>The murmur's volume when full (before the cue's own volume).</summary>
        public double CrowdVolume { get; set; } = 1;

        /// <summary>The murmur is quieter at night (fewer out, voices lower).</summary>
        public double CrowdNightVolume { get; set; } = 0.5;

        /// <summary>While someone is speaking in a conversation, music, ambience and the crowd play at this share.</summary>
        public double DialogueDuck { get; set; } = 0.5;

        public IEnumerable<string> Check()
        {
            if (NightStartsHour < 0 || NightStartsHour > 23 || NightEndsHour < 0 || NightEndsHour > 23)
            {
                yield return "soundscape: night hours must be 0 to 23";
            }

            if (CrowdFull <= CrowdFrom)
            {
                yield return "soundscape: crowdFull must be more than crowdFrom";
            }

            foreach (var (name, value) in new[] { ("nightMusicVolume", NightMusicVolume), ("crowdVolume", CrowdVolume), ("crowdNightVolume", CrowdNightVolume), ("dialogueDuck", DialogueDuck) })
            {
                if (value < 0 || value > 1)
                {
                    yield return $"soundscape: {name} must be 0 to 1";
                }
            }
        }

        /// <summary>Is this hour night (the range may wrap past midnight)?</summary>
        public bool IsNight(int hour) =>
            NightStartsHour <= NightEndsHour ? hour >= NightStartsHour && hour < NightEndsHour : hour >= NightStartsHour || hour < NightEndsHour;

        /// <summary>The crowd murmur's share (0 to 1) for this many people near.</summary>
        public double CrowdShare(int people) =>
            people < CrowdFrom ? 0 : people >= CrowdFull ? 1 : (double)(people - CrowdFrom + 1) / (CrowdFull - CrowdFrom + 1);
    }
}
