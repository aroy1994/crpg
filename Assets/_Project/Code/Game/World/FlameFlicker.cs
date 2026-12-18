using System;

namespace Crpg.Game.World
{
    /// <summary>
    /// PT-1: how bright a fire burns from moment to moment. A real fire doesn't wobble evenly like a lamp: it breathes
    /// slowly, crackles quickly on top of that, and now and then a gust makes it dip hard and recover. Three layers of
    /// smooth noise give that, and the result never leaves 1 ± <c>amount</c>. Plain math so it can be tested.
    /// </summary>
    public static class FlameFlicker
    {
        /// <summary>The light's brightness, as a multiple of its steady brightness, at time <paramref name="t"/> seconds.</summary>
        /// <param name="seed">Any number: two fires with different seeds don't flicker in step.</param>
        /// <param name="amount">How far it may stray from 1 (0.3 is a lively camp fire).</param>
        public static double Brightness(double seed, double t, double amount)
        {
            var breath = Noise(seed, t * 0.9);          // slow swell
            var crackle = Noise(seed + 17.3, t * 7.5);  // quick flutter
            var spit = Noise(seed + 41.9, t * 19.0);    // the fastest shimmer
            // A gust: rare, only the deep part of a slow wave, so most of the time it adds nothing.
            var gust = Math.Min(0.0, Noise(seed + 73.1, t * 0.45) + 0.45) * 1.8;
            var sum = (breath * 0.4) + (crackle * 0.35) + (spit * 0.15) + (gust * 0.4);
            return 1.0 + (amount * Math.Max(-1.0, Math.Min(1.0, sum)));
        }

        /// <summary>A small sideways drift of the light (metres, on one axis), so the shadows move with the flames.</summary>
        public static double Sway(double seed, double t, double metres) => Noise(seed + 101.7, t * 3.1) * metres;

        /// <summary>Smooth 1D value noise in -1..1: random heights at whole numbers, eased between.</summary>
        public static double Noise(double seed, double x)
        {
            var whole = Math.Floor(x);
            var f = x - whole;
            var a = Hash(seed, whole);
            var b = Hash(seed, whole + 1.0);
            var k = f * f * (3.0 - (2.0 * f));
            return a + ((b - a) * k);
        }

        private static double Hash(double seed, double n)
        {
            var h = Math.Sin((n * 127.1) + (seed * 311.7)) * 43758.5453;
            return ((h - Math.Floor(h)) * 2.0) - 1.0;
        }
    }
}
