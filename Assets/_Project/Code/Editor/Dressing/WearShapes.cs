using UnityEngine;

namespace Crpg.Editor.Dressing
{
    /// <summary>
    /// QB-4: the shapes of the wall marks (u across, v up, both 0 to 1). The ground kinds share DD-7's soft blob; these
    /// have a direction: street mud is thickest at the wall's foot and thrown up in drops; soot is darkest where it
    /// leaves the door head or the stack and spreads as it rises; a mended patch is a squarish piece of newer work with
    /// a darker seam round it.
    /// </summary>
    public static class WearShapes
    {
        /// <summary>The kinds drawn with their own shape rather than the blob.</summary>
        public static readonly string[] Shaped = { "splash", "streak", "patch" };

        public static float Alpha(string kind, float u, float v)
        {
            switch (kind)
            {
                case "splash":
                    {
                        // A ragged top edge at 30-60% up, a solid foot, and drops above the edge.
                        var edge = 0.32f + (0.28f * Mathf.PerlinNoise(u * 9f, 3.1f)) + (0.08f * Mathf.PerlinNoise(u * 31f, 7.7f));
                        var body = Mathf.Clamp01((edge - v) * 6f) * (0.75f + (0.25f * Mathf.PerlinNoise(u * 23f, v * 23f)));
                        var drops = Mathf.PerlinNoise(u * 41f, v * 37f) > 0.72f && v < edge + 0.3f ? 0.7f * (1f - ((v - edge) / 0.3f)) : 0f;
                        var sides = Mathf.Clamp01(Mathf.Min(u, 1f - u) * 8f);
                        return Mathf.Clamp01(Mathf.Max(body, drops)) * sides;
                    }

                case "streak":
                    {
                        // A plume: narrow and dark at the bottom middle, wider and fainter as it rises.
                        var half = 0.18f + (0.3f * v);
                        var wander = 0.06f * (Mathf.PerlinNoise(v * 5f, 1.3f) - 0.5f);
                        var across = Mathf.Abs(u - 0.5f - wander) / half;
                        var core = Mathf.Clamp01(1f - across);
                        var fade = Mathf.Clamp01(1f - v) * Mathf.Clamp01(v * 12f + 0.3f);
                        return Mathf.Clamp01(core * core * fade * (0.8f + (0.4f * Mathf.PerlinNoise(u * 13f, v * 9f))));
                    }

                case "patch":
                    {
                        // A squarish piece with slightly uneven edges.
                        var inset = 0.08f + (0.04f * Mathf.PerlinNoise(u * 7f, v * 7f));
                        var d = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                        return Mathf.Clamp01((d - inset) * 30f) * 0.9f;
                    }

                default:
                    return 0f;
            }
        }

        /// <summary>A brightness multiplier on the kind's colour: the patch's seam is darker; the splash darker low down where it's wet.</summary>
        public static float Shade(string kind, float u, float v)
        {
            switch (kind)
            {
                case "patch":
                    {
                        var d = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                        return d < 0.16f ? 0.55f : 0.9f + (0.2f * Mathf.PerlinNoise(u * 11f, v * 4f));
                    }

                case "splash":
                    return 0.75f + (0.35f * v) + (0.1f * Mathf.PerlinNoise(u * 17f, v * 17f));
                default:
                    return 1f;
            }
        }
    }
}
