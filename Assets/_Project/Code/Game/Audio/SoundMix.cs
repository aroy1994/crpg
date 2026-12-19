using System;
using Crpg.Data;

namespace Crpg.Game.Audio
{
    /// <summary>QB-9: the mixer's groups, as far as ducking goes.</summary>
    public enum MixGroup
    {
        Music,
        Ambience,
        Place,
        Effects,
        Voice,
    }

    /// <summary>
    /// QB-9: the mix's rules. Dialogue is always on top: while a conversation is open, music, ambience and place sounds
    /// step back (further while a voiced line is playing) and effects a little; the voice itself is never ducked.
    /// </summary>
    public static class SoundMix
    {
        /// <summary>The share (0 to 1) a group plays at now.</summary>
        /// <param name="talking">A conversation is open (not a dream, which has its own music).</param>
        /// <param name="voiced">A voiced line is playing.</param>
        public static float Duck(MixGroup group, bool talking, bool voiced, SoundscapeSettingsData settings)
        {
            settings ??= new SoundscapeSettingsData();
            if (group == MixGroup.Voice || (!talking && !voiced))
            {
                return 1f;
            }

            if (group == MixGroup.Effects)
            {
                return (float)settings.EffectsDuck;
            }

            var duck = talking ? (float)settings.DialogueDuck : 1f;
            return voiced ? Math.Min(duck, (float)settings.VoiceDuck) : duck;
        }

        /// <summary>
        /// QB-9: how much of a sound that keeps hours plays at this minute of the clock: 1 within its hours, 0 outside,
        /// fading over <paramref name="fadeMinutes"/> centred on each end (birdsong thins out through dusk rather than
        /// stopping on the hour). Without hours (either below 0, or equal) it plays all day. The hours may cross midnight.
        /// </summary>
        public static float HoursGain(long clockMinutes, int fromHour, int toHour, int fadeMinutes)
        {
            if (fromHour < 0 || toHour < 0 || fromHour == toHour)
            {
                return 1f;
            }

            const int day = 24 * 60;
            var minute = (int)(((clockMinutes % day) + day) % day);
            var start = fromHour * 60;
            var length = ((toHour * 60) - start + day) % day;
            var at = (minute - start + day) % day;
            if (fadeMinutes <= 0)
            {
                return at < length ? 1f : 0f;
            }

            float half = fadeMinutes / 2f;
            if (at < length)
            {
                return Clamp01((at + half) / fadeMinutes) * Clamp01((length - at + half) / fadeMinutes);
            }

            var before = day - at;
            var after = at - length;
            return Math.Max(Clamp01((half - before) / fadeMinutes), Clamp01((half - after) / fadeMinutes));
        }

        private static float Clamp01(float value) => Math.Max(0f, Math.Min(1f, value));
    }
}
