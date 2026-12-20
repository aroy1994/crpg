using System;

namespace Crpg.Game.World
{
    /// <summary>
    /// QB-2: how rain shows on surfaces. The weather's wetness (0 dry, 1 soaked; it follows the rain and dries slower than
    /// it wets) is shared with every world material; indoors nothing is wet. A wet surface darkens as it soaks up water
    /// (porous mud and timber most, stone less) and gains a sheen; tops catch more of it than walls, and undersides none.
    /// Hollows in the mud hold puddles that shine like water. The shaders (CrpgWetness.hlsl) do the same sums.
    /// </summary>
    public static class WetSurfaces
    {
        /// <summary>How much darker a soaked, fully porous surface gets (a share of its colour).</summary>
        public const float SoakDarken = 0.45f;

        /// <summary>The sheen a soaked surface gets at least (smoothness), for porous and for hard surfaces.</summary>
        public const float PorousSheen = 0.55f;

        public const float HardSheen = 0.85f;

        /// <summary>The wetness the world's materials show: the weather's, or none indoors.</summary>
        public static float Shown(float weatherWetness, bool indoors) => indoors ? 0f : Clamp01(weatherWetness);

        /// <summary>How wet a face is, by which way it faces (<paramref name="up"/> is its normal's height, -1 to 1).</summary>
        public static float Exposure(float wetness, float up) => Clamp01(wetness) * Clamp01((up * 1.25f) + 0.35f);

        /// <summary>A wet surface's colour factor (multiply the colour by it).</summary>
        public static float Darken(float exposure, float porosity) => 1f - (SoakDarken * Clamp01(porosity) * Clamp01(exposure));

        /// <summary>A wet surface's smoothness.</summary>
        public static float Smoothness(float dry, float exposure, float porosity)
        {
            var wet = Math.Max(dry, PorousSheen + ((HardSheen - PorousSheen) * (1f - Clamp01(porosity))));
            return dry + ((wet - dry) * Clamp01(exposure));
        }

        /// <summary>How much of a puddle shows where the ground holds water (<paramref name="hollow"/> 0..1).</summary>
        public static float Puddle(float wetness, float hollow) => Clamp01(((Clamp01(hollow) * 2f) - 0.6f) * Clamp01(wetness) * 1.6f);

        private static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));
    }
}
