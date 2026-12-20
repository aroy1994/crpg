using System;

namespace Crpg.Game.World
{
    /// <summary>
    /// QB-3: the patch of ground the game camera sees, and where the view may go so it never shows past the scenery.
    /// The camera looks down at <c>pitch</c> degrees along a fixed <c>yaw</c> from <c>distance</c> metres; the four corners
    /// of the picture meet the ground (y = 0) at four points, a trapezium wider and further away at the top. Its box
    /// (as offsets from the point looked at) is what the pan clamp keeps inside the scene's view limits.
    /// </summary>
    public readonly struct ViewFootprint
    {
        public ViewFootprint(float minX, float maxX, float minZ, float maxZ)
        {
            MinX = minX;
            MaxX = maxX;
            MinZ = minZ;
            MaxZ = maxZ;
        }

        /// <summary>The box round the seen ground, as offsets from the point looked at (m).</summary>
        public float MinX { get; }

        public float MaxX { get; }

        public float MinZ { get; }

        public float MaxZ { get; }

        /// <summary>
        /// The seen ground for a camera <paramref name="distance"/> back from the point it looks at. A corner ray that
        /// never comes down to the ground (above the horizon) counts as reaching <paramref name="farReach"/> (the far clip).
        /// </summary>
        public static ViewFootprint Of(float pitchDegrees, float yawDegrees, float distance, float verticalFovDegrees, float aspect, float farReach)
        {
            var p = pitchDegrees * (Math.PI / 180.0);
            var y = yawDegrees * (Math.PI / 180.0);
            var forward = (x: Math.Cos(p) * Math.Sin(y), y: -Math.Sin(p), z: Math.Cos(p) * Math.Cos(y));
            var up = (x: Math.Sin(p) * Math.Sin(y), y: Math.Cos(p), z: Math.Sin(p) * Math.Cos(y));
            var right = (x: Math.Cos(y), y: 0.0, z: -Math.Sin(y));
            var camera = (x: -forward.x * distance, y: -forward.y * distance, z: -forward.z * distance);
            var tanV = Math.Tan(verticalFovDegrees * 0.5 * (Math.PI / 180.0));
            var tanH = tanV * aspect;

            double minX = double.MaxValue, maxX = double.MinValue, minZ = double.MaxValue, maxZ = double.MinValue;
            foreach (var (sx, sy) in new[] { (-1.0, -1.0), (1.0, -1.0), (-1.0, 1.0), (1.0, 1.0) })
            {
                var dir = (
                    x: forward.x + (right.x * sx * tanH) + (up.x * sy * tanV),
                    y: forward.y + (right.y * sx * tanH) + (up.y * sy * tanV),
                    z: forward.z + (right.z * sx * tanH) + (up.z * sy * tanV));
                var length = Math.Sqrt((dir.x * dir.x) + (dir.y * dir.y) + (dir.z * dir.z));
                var t = dir.y < -1e-6 ? -camera.y / dir.y : double.MaxValue;
                t = Math.Min(t, farReach / length);
                var hitX = camera.x + (dir.x * t);
                var hitZ = camera.z + (dir.z * t);
                minX = Math.Min(minX, hitX);
                maxX = Math.Max(maxX, hitX);
                minZ = Math.Min(minZ, hitZ);
                maxZ = Math.Max(maxZ, hitZ);
            }

            return new ViewFootprint((float)minX, (float)maxX, (float)minZ, (float)maxZ);
        }

        /// <summary>
        /// Where the point looked at may be so the seen ground stays inside the limits (xMin..xMax, zMin..zMax): the
        /// nearest such point to (x, z). Where the limits are narrower than the view, the view sits in their middle.
        /// </summary>
        public (float x, float z) Keep(float x, float z, float xMin, float xMax, float zMin, float zMax)
        {
            return (KeepAxis(x, xMin - MinX, xMax - MaxX), KeepAxis(z, zMin - MinZ, zMax - MaxZ));
        }

        private static float KeepAxis(float value, float low, float high)
        {
            if (low > high)
            {
                return (low + high) * 0.5f;
            }

            return Math.Max(low, Math.Min(high, value));
        }
    }
}
