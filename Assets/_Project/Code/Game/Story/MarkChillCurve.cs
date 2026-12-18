using System;

namespace Crpg.Game.Story
{
    /// <summary>What a step of the Mark's chill did, so the sound knows when to swell in and when to let go.</summary>
    public enum ChillChange
    {
        None,

        /// <summary>The cold started coming in (from nothing).</summary>
        Began,

        /// <summary>It stopped coming in and started to lift.</summary>
        Released,
    }

    /// <summary>
    /// PT-1 (owner playtest item 5): the timing of the Mark's cold, the effect behind dreams and the Mark's touch. Frost
    /// creeps in from the screen's edges, the scene dims and greys, and it all lifts again. A dream holds it for as
    /// long as the dream lasts; a touch of the Mark (a violet flash, one of its lines) is a pulse that holds a few
    /// seconds and lets go. Coming in is slower than going out: the cold creeps, the release is a breath out.
    /// Plain C# so the curves can be tested.
    /// </summary>
    public sealed class MarkChillCurve
    {
        /// <summary>Seconds from nothing to full cold.</summary>
        public const double RiseSeconds = 1.8;

        /// <summary>Seconds from full cold to nothing.</summary>
        public const double FallSeconds = 1.2;

        /// <summary>How far the frost reaches in from each edge at full cold (0 the edge, 1 the middle): the middle stays clear.</summary>
        public const double FrostReach = 0.55;

        /// <summary>How much the frost's ragged edge wanders (fronds reaching further than the rest).</summary>
        public const double FrostRagged = 0.25;

        /// <summary>The soft width of the frost's front.</summary>
        public const double FrontSoftness = 0.08;

        private bool _held;
        private double _pulseLeft;
        private double _pulseStrength;
        private bool _wasComingIn;

        /// <summary>How cold it is now, 0 to 1 (changes at a steady rate; see <see cref="Eased"/> for what shows).</summary>
        public double Amount { get; private set; }

        /// <summary>The amount eased in and out, so the frost starts and stops gently.</summary>
        public double Eased => Smooth(Amount);

        /// <summary>Where it's heading: full while held, the pulse's strength while a pulse lasts, else nothing.</summary>
        public double Target => Math.Max(_held ? 1.0 : 0.0, _pulseLeft > 0.0 ? _pulseStrength : 0.0);

        /// <summary>A dream's cold: on for as long as it lasts.</summary>
        public void Hold(bool on) => _held = on;

        /// <summary>A touch of the Mark: comes in to <paramref name="strength"/>, holds, and lifts after <paramref name="seconds"/>.</summary>
        public void Pulse(double seconds, double strength)
        {
            // Two touches close together: the stronger one, for the longer time.
            _pulseStrength = _pulseLeft > 0.0 ? Math.Max(_pulseStrength, strength) : strength;
            _pulseLeft = Math.Max(_pulseLeft, seconds);
        }

        /// <summary>Moves time on.</summary>
        public ChillChange Step(double seconds)
        {
            if (_pulseLeft > 0.0)
            {
                _pulseLeft = Math.Max(0.0, _pulseLeft - seconds);
            }

            var target = Target;
            var before = Amount;
            if (Amount < target)
            {
                Amount = Math.Min(target, Amount + (seconds / RiseSeconds));
            }
            else if (Amount > target)
            {
                Amount = Math.Max(target, Amount - (seconds / FallSeconds));
            }

            // Coming in or holding; once that stops while some cold is left, it is lifting.
            var comingIn = target > 0.0 && target >= Amount;
            var change = ChillChange.None;
            if (before <= 0.0 && Amount > 0.0)
            {
                change = ChillChange.Began;
            }
            else if (_wasComingIn && !comingIn)
            {
                change = ChillChange.Released;
            }

            _wasComingIn = comingIn;
            return change;
        }

        /// <summary>
        /// 0 to 1: how much frost covers a point, from how far it is from the screen's edge (<paramref name="edge"/>: 0 at
        /// the edge, 1 in the middle), the frost pattern there (<paramref name="pattern"/>, 0 to 1: high values are
        /// where the frost is slow to reach) and how cold it is (<paramref name="amount"/>, eased).
        /// </summary>
        public static double FrostCover(double edge, double pattern, double amount)
        {
            if (amount <= 0.0)
            {
                return 0.0;
            }

            var front = (amount * FrostReach) - (edge + (Clamp01(pattern) * FrostRagged));
            return Smooth(Clamp01(front / FrontSoftness));
        }

        /// <summary>A slow cold shimmer, 0 to 1: two slow waves out of step, so it never quite repeats.</summary>
        public static double Shimmer(double t) =>
            0.5 + (0.3 * Math.Sin(t * 2.0 * Math.PI / 5.5)) + (0.2 * Math.Sin((t * 2.0 * Math.PI / 2.3) + 1.7));

        private static double Smooth(double x)
        {
            x = Clamp01(x);
            return x * x * (3.0 - (2.0 * x));
        }

        private static double Clamp01(double x) => x < 0.0 ? 0.0 : x > 1.0 ? 1.0 : x;
    }
}
