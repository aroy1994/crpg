using System;
using System.Collections.Generic;

namespace Crpg.Game.Movement
{
    /// <summary>
    /// Loose party formation: the first member on the target, the rest in pairs behind it. Offsets are worked out
    /// facing +Z and then turned to face the direction of travel, so a group walking east arrives facing east.
    /// </summary>
    public static class Formation
    {
        /// <summary>
        /// Offsets for <paramref name="count"/> members, facing +Z: slot 0 at the origin, then rows of two behind.
        /// </summary>
        public static IReadOnlyList<GroundPoint> LocalOffsets(int count, float spacing)
        {
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            if (spacing <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(spacing), "Spacing must be above 0.");
            }

            var offsets = new List<GroundPoint>(count);
            for (var slot = 0; slot < count; slot++)
            {
                offsets.Add(LocalOffset(slot, spacing));
            }

            return offsets;
        }

        public static GroundPoint LocalOffset(int slot, float spacing)
        {
            if (slot <= 0)
            {
                return new GroundPoint(0f, 0f);
            }

            var row = (slot + 1) / 2;
            var side = slot % 2 == 1 ? -1f : 1f;
            return new GroundPoint(side * spacing * 0.5f, -row * spacing);
        }

        /// <summary>Turns a +Z-facing offset to face <paramref name="heading"/> (a direction on the ground; any length).</summary>
        public static GroundPoint Rotate(GroundPoint offset, GroundPoint heading)
        {
            var length = (float)Math.Sqrt((heading.X * heading.X) + (heading.Z * heading.Z));
            if (length < 1e-5f)
            {
                return offset;
            }

            // Forward (+Z) maps to the heading; right (+X) maps to the heading turned 90° clockwise seen from above.
            var forwardX = heading.X / length;
            var forwardZ = heading.Z / length;
            var rightX = forwardZ;
            var rightZ = -forwardX;
            return new GroundPoint((offset.X * rightX) + (offset.Z * forwardX), (offset.X * rightZ) + (offset.Z * forwardZ));
        }

        /// <summary>World positions for each slot around <paramref name="target"/>, facing <paramref name="heading"/>.</summary>
        public static IReadOnlyList<GroundPoint> Place(GroundPoint target, GroundPoint heading, int count, float spacing)
        {
            var result = new List<GroundPoint>(count);
            foreach (var offset in LocalOffsets(count, spacing))
            {
                var turned = Rotate(offset, heading);
                result.Add(new GroundPoint(target.X + turned.X, target.Z + turned.Z));
            }

            return result;
        }
    }
}
