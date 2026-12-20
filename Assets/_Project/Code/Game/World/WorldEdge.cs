using System;

namespace Crpg.Game.World
{
    /// <summary>
    /// QB-3: how a level ends. Past the walkable ground every side rises into something you plainly can't cross and that
    /// plainly goes on (thick forest, hills, a cliff, or the gorge a river leaves by), and mist lies thicker the further
    /// out it is, so the scenery fades instead of stopping.
    /// </summary>
    public static class WorldEdge
    {
        /// <summary>The mist starts at the walkable edge (m past it; round 3: was 4 m inside)...</summary>
        public const float MistStart = 0f;

        /// <summary>...and is at its thickest this far out.</summary>
        public const float MistFull = 50f;

        /// <summary>How thick the edge mist is (0..1) at <paramref name="outside"/> metres past the walkable edge.</summary>
        public static float MistDensity(float outside)
        {
            var t = Math.Max(0f, Math.Min(1f, (outside - MistStart) / (MistFull - MistStart)));
            // Slow to start (the playable ground and the first trees past it stay clear), then thickening. Round 3: a
            // smoother start than smoothstep, so close to the camera it never lies over the wood as a flat pale sheet.
            return t * t * t * ((t * ((6f * t) - 15f)) + 10f);
        }

        /// <summary>
        /// The view limits for a level: the walkable bounds grown by how far its scenery reaches, less a margin so the
        /// camera never sees the scenery's own last edge.
        /// </summary>
        public static (float xMin, float xMax, float zMin, float zMax) ViewLimits(float xMin, float xMax, float zMin, float zMax, float sceneryReach, float margin = 20f)
        {
            var grow = Math.Max(0f, sceneryReach - margin);
            return (xMin - grow, xMax + grow, zMin - grow, zMax + grow);
        }
    }

    /// <summary>QB-3: what a level's boundary turns into on one side.</summary>
    public enum EdgeKind
    {
        Forest,
        Hills,
        Cliff,
        Gorge,
    }
}
