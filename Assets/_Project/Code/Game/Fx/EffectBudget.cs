using System;

namespace Crpg.Game.Fx
{
    /// <summary>
    /// QB-6: how much the effects may cost at each graphics level. Medium is the 60 fps laptop target; Low drops the
    /// small touches first (breath, motes, drips) and High may spend a little more. The level names match the options
    /// screen's ("low", "medium", "high"); anything else is read as Medium.
    /// </summary>
    public sealed class EffectBudget
    {
        public const string Low = "low";
        public const string Medium = "medium";
        public const string High = "high";

        private static readonly EffectBudget LowBudget = new EffectBudget(Low, 0.35f, 24, 28f, 0, 0.3f, false);
        private static readonly EffectBudget MediumBudget = new EffectBudget(Medium, 0.7f, 48, 40f, 3, 0.65f, true);
        private static readonly EffectBudget HighBudget = new EffectBudget(High, 1f, 96, 55f, 6, 1f, true);

        private EffectBudget(string level, float rateScale, int liveBursts, float cullMetres, int breathFigures, float splashScale, bool smallTouches)
        {
            Level = level;
            RateScale = rateScale;
            LiveBursts = liveBursts;
            CullMetres = cullMetres;
            BreathFigures = breathFigures;
            SplashScale = splashScale;
            SmallTouches = smallTouches;
        }

        public string Level { get; }

        /// <summary>Ambient emitters (smoke, sparks, leaves, mist) emit this share of their full rate.</summary>
        public float RateScale { get; }

        /// <summary>One-shot bursts (hits, sigils, breath, splashes) alive at once; a burst over the cap is skipped.</summary>
        public int LiveBursts { get; }

        /// <summary>An ambient emitter further than this from the camera's focus is paused, as is one off screen.</summary>
        public float CullMetres { get; }

        /// <summary>How many figures near the camera show their breath in the cold.</summary>
        public int BreathFigures { get; }

        /// <summary>Rain splashes around the camera, against the full rate.</summary>
        public float SplashScale { get; }

        /// <summary>The small touches (dust motes in beams, eave drips) are on.</summary>
        public bool SmallTouches { get; }

        public static EffectBudget For(string level)
        {
            if (string.Equals(level, Low, StringComparison.OrdinalIgnoreCase))
            {
                return LowBudget;
            }

            return string.Equals(level, High, StringComparison.OrdinalIgnoreCase) ? HighBudget : MediumBudget;
        }

        /// <summary>A looping emitter's particle cap at this level (never below one, so it still shows something).</summary>
        public int MaxParticles(int full) => Math.Max(1, (int)Math.Round(full * RateScale));

        /// <summary>Whether one more burst may start with this many alive.</summary>
        public bool CanBurst(int alive) => alive < LiveBursts;

        /// <summary>An ambient emitter plays only on screen and within reach of the camera's focus.</summary>
        public bool ShouldPlay(bool onScreen, float metresFromFocus) => onScreen && metresFromFocus <= CullMetres;
    }
}
