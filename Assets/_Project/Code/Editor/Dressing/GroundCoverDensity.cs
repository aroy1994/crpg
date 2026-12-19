using UnityEngine;

namespace Crpg.Editor.Dressing
{
    /// <summary>
    /// QB-1: how likely a ground-cover clump is to be kept at a spot (0..1). Plain arithmetic, so the tests can check it.
    /// - It follows the painted grass: bare paths and yards get none, their worn edges a thin scatter;
    /// - grass grows in clumps (a few metres across) and in drifts (tens of metres), never as an even carpet;
    /// - it grows thick at the foot of walls, fences and buildings, where nobody walks or grazes;
    /// - reeds keep the banks thick; high hillsides thin out.
    /// The clumping averages a little under one, so the overall count stays close to what it was (EE-2's budget).
    /// </summary>
    public static class GroundCoverDensity
    {
        /// <summary>The share of clumps kept on open meadow before clumping (EE-2 kept 0.9).</summary>
        public const float Meadow = 0.95f;

        /// <summary>The least kept at the foot of a wall or fence, however thin the painted grass.</summary>
        public const float WallFoot = 1f;

        /// <summary>How far from a wall, fence or building the thick growth at its foot reaches (m).</summary>
        public const float WallReach = 1.3f;

        public static float Keep(float x, float z, float grass, bool high, bool wall, bool nearWater)
        {
            var keep = Mathf.Clamp01((grass - 0.2f) / 0.6f) * (high ? 0.6f : Meadow) * Clumping(x, z);
            if (nearWater)
            {
                keep = Mathf.Max(keep, 0.75f);
            }
            else if (wall)
            {
                keep = Mathf.Max(keep * 1.6f, WallFoot);
            }

            return Mathf.Clamp01(keep);
        }

        /// <summary>
        /// Clumps and drifts: a multiplier from under 0.1 (a thin patch) to over 2 (a thick clump). Round 2 (owner: "still
        /// evenly sprinkled"): clumps a few metres across with a sharp step between thick and thin, over broad drifts.
        /// </summary>
        public static float Clumping(float x, float z)
        {
            var drift = Mathf.PerlinNoise((x * 0.04f) + 5f, (z * 0.04f) + 91f);
            return Mathf.Lerp(0.1f, 1.9f, Clump(x, z)) * Mathf.Lerp(0.6f, 1.25f, drift);
        }

        /// <summary>0 in a thin patch, 1 in a clump (a few metres across).</summary>
        public static float Clump(float x, float z)
        {
            var clump = Mathf.PerlinNoise((x * 0.21f) + 31f, (z * 0.21f) + 77f);
            var t = Mathf.Clamp01((clump - 0.32f) / 0.36f);
            return t * t * (3f - (2f * t));
        }
    }
}
