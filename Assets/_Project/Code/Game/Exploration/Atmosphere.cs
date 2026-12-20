using System;

namespace Crpg.Game.Exploration
{
    /// <summary>
    /// QB-5: one layer of air laid over an area look: the morning mist, an overcast sky or rain. It pulls the fog toward
    /// its own colour and closer in, and can soften the key light and its shadows and nudge the exposure. The colour
    /// grade of each layer is a post-processing volume of its own (weighted the same way); this is the arithmetic part.
    /// </summary>
    public sealed class AtmosphereOverlay
    {
        public string Name;

        /// <summary>The air's colour (linear red, green, blue).</summary>
        public float FogR, FogG, FogB;

        /// <summary>How far the look's fog colour moves toward the air's at full weight (0 none, 1 all the way).</summary>
        public float FogColourShare;

        /// <summary>The fog's start and end distances are multiplied by these at full weight (below 1: thicker air).</summary>
        public float FogStartScale = 1f, FogEndScale = 1f;

        /// <summary>The key light's strength and its shadows' strength are multiplied by these at full weight.</summary>
        public float KeyScale = 1f, ShadowScale = 1f;

        /// <summary>Stops added to the exposure at full weight.</summary>
        public float ExposureShift;
    }

    /// <summary>
    /// QB-5: the air over an area look (Art Direction section 5): when the morning mist lies, and how the mist, an
    /// overcast sky and rain change a look's row of numbers. Kept out of Unity so it can be tested; AreaLookDirector
    /// carries the result into the scene. The row is AreaLookLight.ToRow's: the indices below must match it.
    /// </summary>
    public static class Atmosphere
    {
        public const int KeyIntensity = 3;
        public const int Shadow = 6;
        public const int FogR = 17;
        public const int FogG = 18;
        public const int FogB = 19;
        public const int FogStart = 20;
        public const int FogEnd = 21;
        public const int Exposure = 22;

        /// <summary>The shortest row the layers can work on (AreaLookLight.RowLength is 26).</summary>
        public const int MinRowLength = 23;

        /// <summary>Morning mist: rising from half past four, thickest from half past five to eight, gone by half past nine.</summary>
        public const double MistRises = 4.5, MistFull = 5.5, MistThins = 8.0, MistGone = 9.5;

        /// <summary>
        /// Cool, pale mist low on the ground: the fog comes much closer and the low sun's shadows go soft.
        /// The fog never closes in so far that the party is lost in it: at the closest zoom the camera is 8 m away.
        /// </summary>
        public static readonly AtmosphereOverlay Mist = new AtmosphereOverlay
        {
            Name = "Mist", FogR = 0.62f, FogG = 0.66f, FogB = 0.7f, FogColourShare = 0.65f,
            FogStartScale = 0.45f, FogEndScale = 0.4f, KeyScale = 0.85f, ShadowScale = 0.6f, ExposureShift = 0.05f,
        };

        /// <summary>
        /// A grey sky: flatter, closer air and soft shadows. The shadows are this layer's (the area look owns the sun's
        /// shadow strength; WeatherDirector's old 45 % cut is here now). The sun's dimming stays the weather director's.
        /// </summary>
        public static readonly AtmosphereOverlay Overcast = new AtmosphereOverlay
        {
            Name = "Overcast", FogR = 0.56f, FogG = 0.59f, FogB = 0.62f, FogColourShare = 0.5f,
            FogStartScale = 0.8f, FogEndScale = 0.7f, ShadowScale = 0.55f, ExposureShift = 0.05f,
        };

        /// <summary>Rain: darker, wetter, close grey air.</summary>
        public static readonly AtmosphereOverlay Rain = new AtmosphereOverlay
        {
            Name = "Rain", FogR = 0.42f, FogG = 0.46f, FogB = 0.5f, FogColourShare = 0.55f,
            FogStartScale = 0.6f, FogEndScale = 0.55f, ShadowScale = 0.5f, ExposureShift = -0.05f,
        };

        /// <summary>The three layers in the order their weights come from <see cref="Weights"/>.</summary>
        public static readonly AtmosphereOverlay[] Layers = { Mist, Overcast, Rain };

        /// <summary>How much morning mist lies at a moment on the clock (0 none, 1 thickest).</summary>
        public static float MorningMist(long clockMinutes)
        {
            var hour = TimeOfDay.HourOfDay(clockMinutes);
            if (hour < MistRises || hour >= MistGone)
            {
                return 0f;
            }

            if (hour < MistFull)
            {
                return (float)((hour - MistRises) / (MistFull - MistRises));
            }

            if (hour < MistThins)
            {
                return 1f;
            }

            return (float)(1 - ((hour - MistThins) / (MistGone - MistThins)));
        }

        /// <summary>
        /// The weights of the mist, overcast and rain layers. <paramref name="onClock"/> is the share of the picture
        /// whose look follows the clock (the towns: 0 in the mine, the chapel, the tavern and the Burnt Mill's fixed
        /// dusk), so only those get the morning mist. Cloud and rain are the weather's own amounts (0 to 1; rain falls
        /// only from cloud); the weather is already clear indoors (WeatherRules, WeatherDirector). Rain and cloud thin the mist.
        /// </summary>
        public static float[] Weights(float onClock, long clockMinutes, float cloud, float rain)
        {
            onClock = Clamp01(onClock);
            cloud = Clamp01(cloud);
            rain = Clamp01(rain);
            var mist = MorningMist(clockMinutes) * (1f - (0.5f * cloud)) * (1f - rain);
            var overcast = Math.Max(0f, cloud - rain);
            return new[] { mist * onClock, overcast, rain };
        }

        /// <summary>A copy of <paramref name="row"/> with one layer laid over it at <paramref name="weight"/> (0 to 1).</summary>
        public static float[] Apply(float[] row, AtmosphereOverlay layer, float weight)
        {
            if (row == null || row.Length < MinRowLength)
            {
                throw new ArgumentException("An area look row.", nameof(row));
            }

            var result = (float[])row.Clone();
            weight = Clamp01(weight);
            if (layer == null || weight <= 0f)
            {
                return result;
            }

            var share = Clamp01(layer.FogColourShare) * weight;
            result[FogR] = Lerp(row[FogR], layer.FogR, share);
            result[FogG] = Lerp(row[FogG], layer.FogG, share);
            result[FogB] = Lerp(row[FogB], layer.FogB, share);
            result[FogStart] = row[FogStart] * Lerp(1f, layer.FogStartScale, weight);
            // The end always stays a few metres past the start, so the fog never becomes a wall.
            result[FogEnd] = Math.Max(result[FogStart] + 10f, row[FogEnd] * Lerp(1f, layer.FogEndScale, weight));
            result[KeyIntensity] = row[KeyIntensity] * Lerp(1f, layer.KeyScale, weight);
            result[Shadow] = row[Shadow] * Lerp(1f, layer.ShadowScale, weight);
            result[Exposure] = row[Exposure] + (layer.ExposureShift * weight);
            return result;
        }

        /// <summary>Every layer laid over the row at its weight, in order.</summary>
        public static float[] ApplyAll(float[] row, float[] weights)
        {
            if (weights == null || weights.Length != Layers.Length)
            {
                throw new ArgumentException("One weight per layer.", nameof(weights));
            }

            var result = row;
            for (var i = 0; i < Layers.Length; i++)
            {
                result = Apply(result, Layers[i], weights[i]);
            }

            return result;
        }

        private static float Lerp(float a, float b, float t) => a + ((b - a) * t);

        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
