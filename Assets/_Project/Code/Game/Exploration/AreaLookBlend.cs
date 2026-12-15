using System;

namespace Crpg.Game.Exploration
{
    /// <summary>The three lit times a place's look is written for; the clock blends between them.</summary>
    public enum LookTime
    {
        Day,
        Dusk,
        Night,
    }

    /// <summary>
    /// CC-2: the arithmetic of area looks, kept out of Unity so it can be tested. A look is a row of numbers (colours,
    /// intensities, fog distances); the picture on screen is a weighted mix of rows: by the time of day (day, dusk,
    /// night) and, while the party walks from one area to another, by how far the change has gone.
    /// </summary>
    public static class AreaLookBlend
    {
        /// <summary>
        /// How much of the day, dusk and night looks shows, from the clock's daylight (1 day, 0 night) and twilight
        /// (1 mid-dusk or mid-dawn). The three always add up to 1. Same blend the town's light has used since V-1:
        /// night to day by daylight, then toward dusk by twilight.
        /// </summary>
        public static float[] TimeWeights(double daylight, double twilight)
        {
            var d = Clamp01((float)daylight);
            var t = Clamp01((float)twilight);
            return new[] { d * (1f - t), t, (1f - d) * (1f - t) };
        }

        /// <summary>The weights at a moment on the party clock.</summary>
        public static float[] TimeWeights(long clockMinutes) =>
            TimeWeights(TimeOfDay.Daylight(clockMinutes), TimeOfDay.Twilight(clockMinutes));

        /// <summary>All of one time (for a place with no sky, or a screenshot held at one hour).</summary>
        public static float[] TimeWeights(LookTime time)
        {
            var weights = new float[3];
            weights[(int)time] = 1f;
            return weights;
        }

        /// <summary>A clock hour in the middle of a time: noon, half past seven in the evening, one at night.</summary>
        public static long ClockMinutesFor(LookTime time) =>
            time == LookTime.Day ? 12 * 60 : time == LookTime.Dusk ? (19 * 60) + 30 : 25 * 60;

        /// <summary>The weighted sum of rows of equal length. Rows with no weight are skipped (they may be null).</summary>
        public static float[] Mix(float[][] rows, float[] weights)
        {
            if (rows == null || weights == null || rows.Length != weights.Length)
            {
                throw new ArgumentException("One weight per row.");
            }

            float[] result = null;
            for (var r = 0; r < rows.Length; r++)
            {
                if (weights[r] <= 0f || rows[r] == null)
                {
                    continue;
                }

                result = result ?? new float[rows[r].Length];
                if (rows[r].Length != result.Length)
                {
                    throw new ArgumentException("Rows must have the same length.");
                }

                for (var i = 0; i < result.Length; i++)
                {
                    result[i] += rows[r][i] * weights[r];
                }
            }

            return result;
        }

        /// <summary>
        /// Post-processing volumes don't add up by weight: each one is laid over the ones below it ("mine, by this
        /// much"). To show shares w1, w2, w3 (adding up to 1) of three stacked volumes, the first gets 1, the second
        /// w2 / (w1 + w2), the third w3 / (w1 + w2 + w3), and so on. A volume with no share gets 0.
        /// </summary>
        public static float[] StackWeights(float[] shares)
        {
            var stack = new float[shares.Length];
            var below = 0f;
            for (var i = 0; i < shares.Length; i++)
            {
                var share = Math.Max(0f, shares[i]);
                below += share;
                stack[i] = share <= 0f || below <= 0f ? 0f : share / below;
            }

            return stack;
        }

        /// <summary>Slow at both ends, so a change of area neither starts nor stops with a jolt.</summary>
        public static float Ease(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - (2f * t));
        }

        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }

    /// <summary>
    /// CC-2: which area look shows, and the cross-fade when the party walks into another area. Each look has a share;
    /// the shares add up to 1. Walking on into a third area before a fade ends just fades from the mix on screen.
    /// </summary>
    public sealed class AreaLookTransition
    {
        private readonly float[] _from;
        private readonly float[] _shares;
        private float _progress = 1f;

        public AreaLookTransition(int looks, int start = 0)
        {
            if (looks <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(looks));
            }

            _from = new float[looks];
            _shares = new float[looks];
            Snap(start);
        }

        /// <summary>The look being faded to (or shown).</summary>
        public int Target { get; private set; }

        /// <summary>True while a fade is under way.</summary>
        public bool Blending => _progress < 1f;

        /// <summary>Each look's share of the picture now.</summary>
        public float[] Shares => (float[])_shares.Clone();

        /// <summary>Shows one look at once, with no fade (scene start, screenshots).</summary>
        public void Snap(int look)
        {
            Target = Index(look);
            _progress = 1f;
            Array.Clear(_shares, 0, _shares.Length);
            _shares[Target] = 1f;
        }

        /// <summary>Starts a fade to another look from whatever shows now. Asking for the current target changes nothing.</summary>
        public void GoTo(int look)
        {
            look = Index(look);
            if (look == Target)
            {
                return;
            }

            Array.Copy(_shares, _from, _shares.Length);
            Target = look;
            _progress = 0f;
        }

        /// <summary>Moves the fade on by <paramref name="deltaSeconds"/> of a fade that lasts <paramref name="blendSeconds"/>.</summary>
        public void Step(float deltaSeconds, float blendSeconds)
        {
            if (_progress >= 1f)
            {
                return;
            }

            _progress = blendSeconds <= 0f ? 1f : Math.Min(1f, _progress + (Math.Max(0f, deltaSeconds) / blendSeconds));
            var eased = AreaLookBlend.Ease(_progress);
            for (var i = 0; i < _shares.Length; i++)
            {
                _shares[i] = (_from[i] * (1f - eased)) + (i == Target ? eased : 0f);
            }
        }

        private int Index(int look)
        {
            if (look < 0 || look >= _shares.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(look));
            }

            return look;
        }
    }
}
