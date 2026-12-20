using System;

namespace Crpg.Game.Movement
{
    /// <summary>
    /// QB-10: how the party walks as a group behind its leader. Each follower used to be sent to its place behind the
    /// leader as it was that moment, at the leader's own pace: a target that kept running off as they reached it, so
    /// they braked and set off again every fifth of a second (a stuttering walk), fell behind on bends, and arrived late
    /// and in a bunch when the leader stopped. Now a follower aims a little ahead of its place while the leader walks
    /// (so it never brakes mid-walk), walks a little faster to catch up when behind and a little slower when it's close
    /// (so nobody bumps the one ahead), and once the leader stops it is sent to its exact place to brake into it.
    /// </summary>
    public static class FollowPace
    {
        /// <summary>How far ahead (seconds of the leader's movement) a follower aims while the leader walks.</summary>
        public const float LeadSeconds = 0.6f;

        /// <summary>Below this speed (m/s) the leader counts as stopped: followers go to their exact places.</summary>
        public const float StoppedBelow = 0.15f;

        /// <summary>Fastest and slowest a follower walks, against its usual pace.</summary>
        public const float MaxCatchUp = 1.25f;

        public const float MinPace = 0.85f;

        /// <summary>At or beyond this far behind its place (in formation spacings) a follower walks at its fastest.</summary>
        public const float CatchUpSpacings = 1.5f;

        /// <summary>Where a follower aims: its place, led ahead by the leader's movement while the leader walks.</summary>
        public static GroundPoint Aim(GroundPoint place, float leaderVelocityX, float leaderVelocityZ)
        {
            var speed = (float)Math.Sqrt((leaderVelocityX * leaderVelocityX) + (leaderVelocityZ * leaderVelocityZ));
            if (speed < StoppedBelow)
            {
                return place;
            }

            return new GroundPoint(place.X + (leaderVelocityX * LeadSeconds), place.Z + (leaderVelocityZ * LeadSeconds));
        }

        /// <summary>
        /// The follower's pace against its usual one: 1 at its place, faster the further behind it is, slower when it
        /// has drifted ahead of its place or would close on whoever walks in front of it. Always 1 once the leader has
        /// stopped (the agent brakes into its place).
        /// </summary>
        /// <param name="behind">Meters the follower is behind its place, along the way the leader walks (negative: ahead of it).</param>
        /// <param name="spacing">The formation's spacing (meters).</param>
        /// <param name="gapAhead">Meters to the nearest party member in front of it, or null for none.</param>
        public static float Pace(float behind, float spacing, bool leaderMoving, float? gapAhead = null)
        {
            if (!leaderMoving)
            {
                return 1f;
            }

            spacing = Math.Max(0.1f, spacing);
            float pace;
            if (behind >= 0f)
            {
                pace = 1f + ((MaxCatchUp - 1f) * Math.Min(1f, behind / (spacing * CatchUpSpacings)));
            }
            else
            {
                pace = 1f - ((1f - MinPace) * Math.Min(1f, -behind / (spacing * 0.5f)));
            }

            if (gapAhead.HasValue && gapAhead.Value < spacing * 0.75f)
            {
                // Too close to the one ahead: ease off rather than push into them.
                var close = 1f - (Math.Max(0f, gapAhead.Value) / (spacing * 0.75f));
                pace = Math.Min(pace, 1f - ((1f - MinPace) * close));
            }

            return Math.Min(MaxCatchUp, Math.Max(MinPace, pace));
        }
    }
}
