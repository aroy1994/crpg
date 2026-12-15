using System;
using Crpg.Data;

namespace Crpg.Game.Maps
{
    /// <summary>
    /// BB-6: turns world positions into positions on a map picture and back. The picture shows the map's rectangle
    /// with north (+Z) at the top and east (+X) to the right; a map position is a fraction of the picture, (0, 0) at
    /// the top-left and (1, 1) at the bottom-right, so it works at any picture size.
    /// </summary>
    public readonly struct MapProjection
    {
        public MapProjection(float xMin, float zMin, float xMax, float zMax)
        {
            if (xMax <= xMin || zMax <= zMin)
            {
                throw new ArgumentException("A map rectangle needs a width and a depth.");
            }

            XMin = xMin;
            ZMin = zMin;
            XMax = xMax;
            ZMax = zMax;
        }

        public MapProjection(MapBoundsData bounds)
            : this(bounds.XMin, bounds.ZMin, bounds.XMax, bounds.ZMax)
        {
        }

        public float XMin { get; }

        public float ZMin { get; }

        public float XMax { get; }

        public float ZMax { get; }

        public float Width => XMax - XMin;

        public float Depth => ZMax - ZMin;

        /// <summary>Width over height of the picture.</summary>
        public float Aspect => Width / Depth;

        /// <summary>A world position as a fraction of the picture: u from the left, v from the top.</summary>
        public (float u, float v) ToMap(float worldX, float worldZ) => ((worldX - XMin) / Width, (ZMax - worldZ) / Depth);

        public (float x, float z) ToWorld(float u, float v) => (XMin + (u * Width), ZMax - (v * Depth));

        public bool Contains(float worldX, float worldZ) => worldX >= XMin && worldX <= XMax && worldZ >= ZMin && worldZ <= ZMax;

        /// <summary>
        /// The picture's size in pixels with its long side at <paramref name="longSide"/>, keeping the rectangle's
        /// shape (never less than 16 pixels on the short side, so a corridor still gets a picture).
        /// </summary>
        public (int width, int height) PixelSize(int longSide)
        {
            var aspect = Aspect;
            var width = aspect >= 1f ? longSide : (int)Math.Round(longSide * aspect);
            var height = aspect >= 1f ? (int)Math.Round(longSide / aspect) : longSide;
            return (Math.Max(16, width), Math.Max(16, height));
        }

        /// <summary>
        /// The angle of a direction on the ground as a clock angle on the map or on the compass: 0 is up, 90 is right.
        /// On a map north is up, so <paramref name="upHeading"/> is 0; on screen "up" is the way the camera looks, so
        /// it is the camera's fixed heading.
        /// </summary>
        public static float ClockAngle(float worldDx, float worldDz, float upHeading = 0f)
        {
            var angle = (float)(Math.Atan2(worldDx, worldDz) * 180.0 / Math.PI) - upHeading;
            angle %= 360f;
            return angle < 0f ? angle + 360f : angle;
        }
    }
}
