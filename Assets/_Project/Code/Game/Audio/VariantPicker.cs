using System;
using System.Collections.Generic;

namespace Crpg.Game.Audio
{
    /// <summary>
    /// BB-3: which of a cue's clips plays this time, and at what pitch. An effect with several clips never plays the
    /// same one twice running (three sword hits in a row shouldn't be one sound three times), and each play is tuned a
    /// little up or down. The random numbers come from outside, so a test can fix them.
    /// </summary>
    public sealed class VariantPicker
    {
        private readonly Func<double> _random;
        private readonly Dictionary<string, int> _last = new Dictionary<string, int>();

        /// <param name="random">Returns a number from 0 (inclusive) to 1 (exclusive). Null: the system's.</param>
        public VariantPicker(Func<double> random = null)
        {
            if (random == null)
            {
                var source = new Random();
                random = source.NextDouble;
            }

            _random = random;
        }

        /// <summary>The index of the clip to play out of <paramref name="count"/>; -1 when there are none.</summary>
        public int Pick(string cueId, int count)
        {
            if (count <= 0)
            {
                return -1;
            }

            if (count == 1)
            {
                return 0;
            }

            var key = cueId ?? string.Empty;
            var roll = Clamp01(_random());
            int index;
            if (_last.TryGetValue(key, out var last) && last >= 0 && last < count)
            {
                // Choose among the others: the roll picks one of count - 1 slots, skipping over the last one played.
                index = Math.Min(count - 2, (int)(roll * (count - 1)));
                if (index >= last)
                {
                    index++;
                }
            }
            else
            {
                index = Math.Min(count - 1, (int)(roll * count));
            }

            _last[key] = index;
            return index;
        }

        /// <summary>A playback pitch around 1: <paramref name="variation"/> 0.05 gives 0.95 to 1.05.</summary>
        public float Pitch(double variation)
        {
            if (variation <= 0)
            {
                return 1f;
            }

            return (float)(1.0 + (((Clamp01(_random()) * 2.0) - 1.0) * variation));
        }

        private static double Clamp01(double value) => double.IsNaN(value) ? 0 : Math.Max(0, Math.Min(0.999999, value));
    }
}
