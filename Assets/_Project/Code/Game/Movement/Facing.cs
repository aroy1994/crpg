using System;
using System.Collections.Generic;

namespace Crpg.Game.Movement
{
    /// <summary>
    /// PT-2 (item 7): turning on the spot to face someone, in plain math so it can be tested without Unity. Yaw is in
    /// degrees the way Unity measures it about the up axis: 0 looks along +Z, 90 along +X.
    /// </summary>
    public static class Facing
    {
        /// <summary>The fastest turn, degrees a second (a brisk half-turn takes about two thirds of a second).</summary>
        public const float MaxTurnSpeed = 300f;

        /// <summary>The slowest turn near the end, so the last few degrees still settle instead of creeping.</summary>
        public const float MinTurnSpeed = 45f;

        /// <summary>How much of the remaining angle is covered per second: the turn eases out instead of stopping dead.</summary>
        public const float Ease = 6f;

        /// <summary>Close enough to call it done (degrees).</summary>
        public const float Settled = 1.5f;

        /// <summary>The owner's test (PT-2): a speaker counts as facing the hero within this many degrees.</summary>
        public const float FacingTolerance = 20f;

        /// <summary>The yaw that looks from one point to another; null when they're on top of each other.</summary>
        public static float? YawToward(GroundPoint from, GroundPoint to)
        {
            var dx = to.X - from.X;
            var dz = to.Z - from.Z;
            if ((dx * dx) + (dz * dz) < 0.0001f)
            {
                return null;
            }

            return Normalize((float)(Math.Atan2(dx, dz) * 180.0 / Math.PI));
        }

        /// <summary>The signed shortest turn from one yaw to another, -180 to 180.</summary>
        public static float Delta(float from, float to)
        {
            var delta = Normalize(to - from);
            return delta > 180f ? delta - 360f : delta;
        }

        /// <summary>A yaw folded into 0 to 360.</summary>
        public static float Normalize(float yaw)
        {
            var folded = yaw % 360f;
            return folded < 0f ? folded + 360f : folded;
        }

        /// <summary>
        /// One frame of a smooth turn: quick at first, easing out near the end, never more than
        /// <see cref="MaxTurnSpeed"/> and never overshooting. Never a snap, however far the turn.
        /// </summary>
        public static float Step(float current, float target, float seconds)
        {
            var delta = Delta(current, target);
            var left = Math.Abs(delta);
            if (left <= 0.01f || seconds <= 0f)
            {
                return left <= 0.01f ? Normalize(target) : current;
            }

            var speed = Math.Min(MaxTurnSpeed, Math.Max(MinTurnSpeed, left * Ease));
            var turn = Math.Min(left, speed * seconds);
            return Normalize(current + (Math.Sign(delta) * turn));
        }

        /// <summary>True when someone at <paramref name="at"/> turned to <paramref name="yaw"/> is looking at <paramref name="other"/>.</summary>
        public static bool IsFacing(GroundPoint at, float yaw, GroundPoint other, float tolerance = FacingTolerance)
        {
            var toward = YawToward(at, other);
            return toward == null || Math.Abs(Delta(yaw, toward.Value)) <= tolerance;
        }

        /// <summary>
        /// Who faces whom while someone speaks (a conversation, or a bark aimed at the party): the speaker faces the
        /// hero (or, when the hero speaks, the person they're talking to), and everyone else in the scene faces the speaker.
        /// Returns, for each participant, the index of the one they should face (or -1: leave them be).
        /// </summary>
        /// <param name="count">How many participants there are.</param>
        /// <param name="speaker">The index of the one speaking.</param>
        /// <param name="hero">The index of the hero (the party's leader).</param>
        /// <param name="partner">The index of the one the hero is talking with (-1: none yet).</param>
        public static int[] WhoFacesWhom(int count, int speaker, int hero, int partner)
        {
            var targets = new int[count];
            for (var i = 0; i < count; i++)
            {
                targets[i] = -1;
            }

            if (speaker < 0 || speaker >= count)
            {
                // Narration: the hero and the one they're talking to keep facing each other.
                if (hero >= 0 && hero < count && partner >= 0 && partner < count && partner != hero)
                {
                    targets[hero] = partner;
                    targets[partner] = hero;
                }

                return targets;
            }

            for (var i = 0; i < count; i++)
            {
                if (i != speaker)
                {
                    targets[i] = speaker;
                }
            }

            if (speaker != hero && hero >= 0 && hero < count)
            {
                targets[speaker] = hero;
            }
            else if (speaker == hero && partner >= 0 && partner < count && partner != hero)
            {
                targets[speaker] = partner;
            }

            return targets;
        }

        /// <summary>
        /// Plays a whole turn as frames of <paramref name="frameSeconds"/> (tests, and anything that wants to know how
        /// long a turn takes). Returns every yaw along the way, the last one settled on the target.
        /// </summary>
        public static IReadOnlyList<float> Simulate(float from, float target, float frameSeconds, int maxFrames = 600)
        {
            var yaws = new List<float> { Normalize(from) };
            var yaw = from;
            for (var i = 0; i < maxFrames && Math.Abs(Delta(yaw, target)) > 0.01f; i++)
            {
                yaw = Step(yaw, target, frameSeconds);
                yaws.Add(yaw);
            }

            return yaws;
        }
    }
}
