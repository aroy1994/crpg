using System;

namespace Crpg.Game.Maps
{
    /// <summary>Where the objective marker sits on screen, and which way it points.</summary>
    public readonly struct EdgeMarkerSpot
    {
        public EdgeMarkerSpot(bool shown, float x, float y, float angle)
        {
            Shown = shown;
            X = x;
            Y = y;
            Angle = angle;
        }

        /// <summary>False while the objective itself is on screen: no marker is needed.</summary>
        public bool Shown { get; }

        public float X { get; }

        public float Y { get; }

        /// <summary>Clock angle the arrow points along: 0 is up, 90 is right.</summary>
        public float Angle { get; }
    }

    /// <summary>
    /// BB-6: the maths for the marker at the screen's edge. Everything is in one flat frame with the origin at the
    /// top-left and Y running down (UI Toolkit panel units); the caller turns the camera's answer into that frame.
    /// </summary>
    public static class EdgeMarker
    {
        /// <param name="x">The objective's position on screen (it may be far outside it).</param>
        /// <param name="y">As <paramref name="x"/>, from the top.</param>
        /// <param name="behind">The objective is behind the camera: its screen position is mirrored, so flip it.</param>
        /// <param name="width">The screen's size.</param>
        /// <param name="height">As <paramref name="width"/>.</param>
        /// <param name="left">Space kept clear at each side (the HUD's bands, plus a little air).</param>
        public static EdgeMarkerSpot Place(float x, float y, bool behind, float width, float height, float left, float top, float right, float bottom)
        {
            var centerX = width / 2f;
            var centerY = height / 2f;
            var dx = x - centerX;
            var dy = y - centerY;
            if (behind)
            {
                dx = -dx;
                dy = -dy;
            }

            var onScreen = !behind && x >= 0f && x <= width && y >= 0f && y <= height;
            if (onScreen || float.IsNaN(dx) || float.IsNaN(dy))
            {
                return new EdgeMarkerSpot(false, x, y, 0f);
            }

            // Straight behind the camera's centre: there's no direction to follow, so point down (towards the viewer).
            if (Math.Abs(dx) < 0.001f && Math.Abs(dy) < 0.001f)
            {
                dy = 1f;
            }

            var xMin = Math.Min(left, centerX);
            var xMax = Math.Max(width - right, centerX);
            var yMin = Math.Min(top, centerY);
            var yMax = Math.Max(height - bottom, centerY);

            // Walk from the centre towards the objective until the first side of the clear rectangle.
            var reachX = dx > 0f ? (xMax - centerX) / dx : dx < 0f ? (xMin - centerX) / dx : float.PositiveInfinity;
            var reachY = dy > 0f ? (yMax - centerY) / dy : dy < 0f ? (yMin - centerY) / dy : float.PositiveInfinity;
            var reach = Math.Min(reachX, reachY);
            var angle = (float)(Math.Atan2(dx, -dy) * 180.0 / Math.PI);
            return new EdgeMarkerSpot(true, centerX + (dx * reach), centerY + (dy * reach), angle < 0f ? angle + 360f : angle);
        }
    }
}
