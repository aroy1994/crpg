using System;
using System.Collections.Generic;

namespace Crpg.Game.Movement
{
    /// <summary>A point on the ground plane (Unity's X and Z), so movement math doesn't need Unity types.</summary>
    public readonly struct GroundPoint
    {
        public GroundPoint(float x, float z)
        {
            X = x;
            Z = z;
        }

        public float X { get; }

        public float Z { get; }

        public static float Distance(GroundPoint a, GroundPoint b)
        {
            var dx = a.X - b.X;
            var dz = a.Z - b.Z;
            return (float)Math.Sqrt((dx * dx) + (dz * dz));
        }

        public override string ToString() => $"({X:0.##}, {Z:0.##})";
    }

    /// <summary>
    /// Converts world distances to feet. PF2e measures everything in feet, so combat movement (M2) reads its
    /// numbers from here; the scale is one setting so the world can be resized without touching rules.
    /// </summary>
    public sealed class FeetConversion
    {
        public const float DefaultFeetPerUnit = 5f;

        public FeetConversion(float feetPerUnit = DefaultFeetPerUnit)
        {
            if (feetPerUnit <= 0f || float.IsNaN(feetPerUnit) || float.IsInfinity(feetPerUnit))
            {
                throw new ArgumentOutOfRangeException(nameof(feetPerUnit), feetPerUnit, "Feet per unit must be a positive number.");
            }

            FeetPerUnit = feetPerUnit;
        }

        public float FeetPerUnit { get; }

        public float ToFeet(float units) => units * FeetPerUnit;

        public float ToUnits(float feet) => feet / FeetPerUnit;

        /// <summary>Length in feet of a path through these points (e.g. a NavMesh path's corners), along the ground.</summary>
        public float PathLengthFeet(IReadOnlyList<GroundPoint> corners)
        {
            if (corners == null || corners.Count < 2)
            {
                return 0f;
            }

            var units = 0f;
            for (var i = 1; i < corners.Count; i++)
            {
                units += GroundPoint.Distance(corners[i - 1], corners[i]);
            }

            return ToFeet(units);
        }

        /// <summary>Rounded to whole feet for display, e.g. "35 ft".</summary>
        public string Describe(float feet) => $"{Math.Round(feet, MidpointRounding.AwayFromZero):0} ft";
    }
}
