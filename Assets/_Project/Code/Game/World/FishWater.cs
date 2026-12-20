using System;

namespace Crpg.Game.World
{
    /// <summary>
    /// Batch 16 QB-4 round 2: fish live only in clear water. Below the tailings seep the Silverrun runs grey with the
    /// mine's silt and nothing rises in it (dell-valley.md: the grey water gives up a boot, not a fish); above the seep,
    /// in the Clearspring and in the Clearspring's clear tongue along its own bank, they do. Reads the same numbers the
    /// water ribbon's vertices carry (<see cref="WaterLook"/>), so what the player sees and where fish rise agree.
    /// </summary>
    public static class FishWater
    {
        /// <summary>Silt at or above this is grey water: no fish.</summary>
        public const float GreyLimit = 0.5f;

        /// <summary>
        /// How grey the water is at one edge vertex of a ribbon: <paramref name="grey"/> is the row's grey (vertex
        /// colour red), <paramref name="tongue"/> the Clearspring tongue's strength there (uv1.x),
        /// <paramref name="tongueSide"/> which edge the tongue holds (uv1.y, 0 or 1) and <paramref name="edge"/> this
        /// vertex's edge (uv0.x, 0 or 1).
        /// </summary>
        public static float SiltAtEdge(float grey, float tongue, float tongueSide, float edge) =>
            WaterLook.SiltWithTongue(grey, tongue, Math.Abs(edge - tongueSide));

        /// <summary>True when fish can live in water this grey.</summary>
        public static bool Clear(float silt) => silt < GreyLimit;
    }
}
