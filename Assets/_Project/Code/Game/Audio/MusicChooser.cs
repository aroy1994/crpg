using System;

namespace Crpg.Game.Audio
{
    /// <summary>U-6: what's happening, as far as the music is concerned.</summary>
    public sealed class MusicSituation
    {
        /// <summary>The area's own music (its data), or null.</summary>
        public string AreaMusic { get; set; }

        /// <summary>The area's evening music, or null to keep <see cref="AreaMusic"/> all day.</summary>
        public string AreaMusicDusk { get; set; }

        /// <summary>FF-9: the area's night music, or null to keep the dusk (or day) music through the night.</summary>
        public string AreaMusicNight { get; set; }

        /// <summary>FF-9: it is night by the soundscape settings' hours.</summary>
        public bool Night { get; set; }

        /// <summary>Minutes on the party clock (the hour picks day or dusk).</summary>
        public long ClockMinutes { get; set; }

        public bool InCombat { get; set; }

        /// <summary>QB-9: foes are looking for the party (see <see cref="MusicMood"/>).</summary>
        public bool Tension { get; set; }

        /// <summary>QB-9: the music for tension (null: tension leaves the music as it is).</summary>
        public string TensionMusic { get; set; }

        /// <summary>The fight's threat: trivial, low, moderate, severe or extreme (null when unknown).</summary>
        public string Threat { get; set; }

        public bool InDream { get; set; }

        /// <summary>FF-15: a town event's music here (market day, the burying), over the area's own.</summary>
        public string EventMusic { get; set; }

        /// <summary>Music the scene asks for itself (the title screen, the end screen), above everything else.</summary>
        public string Override { get; set; }
    }

    /// <summary>
    /// U-6: picks the music cue for a situation. A scene's own override first, then a dream, then a fight (severe and
    /// extreme fights get their own), then (QB-9) tension while foes look for the party, then the area by time of day.
    /// Returns null for silence. A place that is silent on purpose (the graveyard) stays silent under tension too; only
    /// a fight brings music there.
    /// </summary>
    public static class MusicChooser
    {
        /// <summary>Evening starts at 18:00 and lasts until 06:00 (the hours dusk music plays).</summary>
        public const int DuskStartsHour = 18;
        public const int DayStartsHour = 6;

        public static string Choose(MusicSituation situation)
        {
            if (situation == null)
            {
                return null;
            }

            if (!string.IsNullOrEmpty(situation.Override))
            {
                return situation.Override;
            }

            if (situation.InDream)
            {
                return AudioIds.MusicDream;
            }

            if (situation.InCombat)
            {
                return IsHardFight(situation.Threat) ? AudioIds.MusicSevereCombat : AudioIds.MusicCombat;
            }

            if (situation.Tension && !string.IsNullOrEmpty(situation.TensionMusic) && HasMusic(situation))
            {
                return situation.TensionMusic;
            }

            if (!string.IsNullOrEmpty(situation.EventMusic))
            {
                return situation.EventMusic;
            }

            if (situation.Night && !string.IsNullOrEmpty(situation.AreaMusicNight))
            {
                return situation.AreaMusicNight;
            }

            return IsDusk(situation.ClockMinutes) && !string.IsNullOrEmpty(situation.AreaMusicDusk) ? situation.AreaMusicDusk : situation.AreaMusic;
        }

        /// <summary>QB-9: the area plays music at some hour (or an event brings some); false where silence is meant.</summary>
        public static bool HasMusic(MusicSituation situation) =>
            !string.IsNullOrEmpty(situation.AreaMusic) || !string.IsNullOrEmpty(situation.AreaMusicDusk) || !string.IsNullOrEmpty(situation.AreaMusicNight)
            || !string.IsNullOrEmpty(situation.EventMusic);

        public static bool IsHardFight(string threat) =>
            string.Equals(threat, "severe", StringComparison.OrdinalIgnoreCase) || string.Equals(threat, "extreme", StringComparison.OrdinalIgnoreCase);

        public static bool IsDusk(long clockMinutes)
        {
            var hour = (int)(clockMinutes % Party.PartyClock.MinutesPerDay / 60);
            return hour >= DuskStartsHour || hour < DayStartsHour;
        }
    }
}
