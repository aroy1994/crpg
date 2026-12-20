using System;

namespace Crpg.Game.World
{
    /// <summary>
    /// QB-2: the cross-section of a river cut into the land, as a depth below the land at a distance from the river's
    /// middle line. The water stands <see cref="WaterBelowBank"/> under the bank tops; under it the bed falls away to its
    /// deepest in the middle; out of it a steep muddy or stony bank face climbs to a ledge, and a gentle verge eases back
    /// up to the land. Plain numbers so the scene builder and the tests agree on one shape.
    /// </summary>
    public sealed class RiverProfile
    {
        public RiverProfile(float halfWidth, float middleDepth, float waterBelowBank, float faceWidth, float vergeWidth)
        {
            HalfWidth = halfWidth;
            MiddleDepth = middleDepth;
            WaterBelowBank = waterBelowBank;
            FaceWidth = faceWidth;
            VergeWidth = vergeWidth;
        }

        /// <summary>The Silverrun: 6 m of water between banks a metre high, a metre deep in the middle.</summary>
        public static readonly RiverProfile Silverrun = new RiverProfile(3f, 0.95f, 1.05f, 1.1f, 1.6f);

        /// <summary>The Clearspring: a brook you could step across on stones, cut a hand below its banks.</summary>
        public static readonly RiverProfile Brook = new RiverProfile(0.8f, 0.22f, 0.28f, 0.5f, 0.9f);

        /// <summary>How far the water reaches from the middle line, bank to bank (m).</summary>
        public float HalfWidth { get; }

        /// <summary>How deep the water is in the middle (m).</summary>
        public float MiddleDepth { get; }

        /// <summary>How far the water's surface lies under the bank tops (m).</summary>
        public float WaterBelowBank { get; }

        /// <summary>How wide the steep bank face is, from the waterline up to the ledge (m).</summary>
        public float FaceWidth { get; }

        /// <summary>How wide the gentle verge is, from the ledge back up to the land (m).</summary>
        public float VergeWidth { get; }

        /// <summary>Where the cut ends and the land is untouched, from the middle line (m).</summary>
        public float Reach => HalfWidth + FaceWidth + VergeWidth;

        /// <summary>The share of the bank's height the face climbs (the verge does the rest).</summary>
        private const float FaceShare = 0.6f;

        /// <summary>How deep under the land the ground lies at <paramref name="distance"/> from the middle line (m, >= 0).</summary>
        public float Depth(float distance)
        {
            var d = Math.Abs(distance);
            if (d <= HalfWidth)
            {
                // The bed: deepest in the middle, shelving to a hand under the water at the waterline.
                var t = d / HalfWidth;
                var shelf = 1f - (t * t);
                return WaterBelowBank + 0.05f + ((MiddleDepth - 0.05f) * shelf);
            }

            if (d <= HalfWidth + FaceWidth)
            {
                // The face: from just under the water up most of the way to the bank top.
                var t = Smooth((d - HalfWidth) / FaceWidth);
                return Lerp(WaterBelowBank + 0.05f, WaterBelowBank * (1f - FaceShare), t);
            }

            if (d <= Reach)
            {
                var t = Smooth((d - HalfWidth - FaceWidth) / VergeWidth);
                return Lerp(WaterBelowBank * (1f - FaceShare), 0f, t);
            }

            return 0f;
        }

        /// <summary>How much of a point is in the bank face (0..1): where the bank shows mud, stones and roots, not turf.</summary>
        public float Bank(float distance)
        {
            var d = Math.Abs(distance);
            if (d < HalfWidth - 0.3f || d > Reach)
            {
                return 0f;
            }

            if (d <= HalfWidth + FaceWidth)
            {
                return 1f;
            }

            return 1f - Smooth((d - HalfWidth - FaceWidth) / VergeWidth);
        }

        /// <summary>The steepest the cut gets (rise over run), for the walkable checks.</summary>
        public float SteepestSlope(float step = 0.05f)
        {
            var most = 0f;
            for (var d = 0f; d < Reach; d += step)
            {
                most = Math.Max(most, Math.Abs(Depth(d + step) - Depth(d)) / step);
            }

            return most;
        }

        private static float Smooth(float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return t * t * (3f - (2f * t));
        }

        private static float Lerp(float a, float b, float t) => a + ((b - a) * t);
    }
}
