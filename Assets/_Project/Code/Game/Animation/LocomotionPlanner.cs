using System;

namespace Crpg.Game.Animation
{
    /// <summary>Z-6: how a figure is moving its legs.</summary>
    public enum Gait
    {
        Idle = 0,
        Walk = 1,
        Run = 2,
    }

    /// <summary>
    /// Z-6: the numbers the walk and run clips were made at, and when to change between them. All speeds are meters a
    /// second for a figure at scale 1; a smaller figure takes shorter steps, so every speed here is multiplied by its scale.
    /// </summary>
    public sealed class LocomotionProfile
    {
        /// <summary>Ground speed at which the walk clip's feet match the ground.</summary>
        public float WalkClipSpeed { get; set; } = 1.35f;

        /// <summary>Ground speed at which the run clip's feet match the ground.</summary>
        public float RunClipSpeed { get; set; } = 3.5f;

        /// <summary>Below this the figure stands (an agent settling on its spot still creeps a little).</summary>
        public float MoveThreshold { get; set; } = 0.1f;

        /// <summary>A walking figure breaks into a run above this speed.</summary>
        public float RunAbove { get; set; } = 2.6f;

        /// <summary>A running figure drops to a walk below this speed (lower than <see cref="RunAbove"/>, so it doesn't flicker).</summary>
        public float WalkBelow { get; set; } = 2.3f;

        /// <summary>Slowest and fastest a clip is played; past these the feet slide a little instead of the legs looking wrong.</summary>
        public float MinPlayback { get; set; } = 0.5f;

        public float MaxPlayback { get; set; } = 2f;

        public static LocomotionProfile Default => new LocomotionProfile();

        /// <summary>For an animator that has only a walk clip (the old idle-walk-talk controllers): never runs.</summary>
        public static LocomotionProfile WalkOnly => new LocomotionProfile { RunAbove = float.PositiveInfinity, WalkBelow = float.PositiveInfinity, MaxPlayback = 2.5f };
    }

    /// <summary>Z-6: what the animator should show for one frame of movement.</summary>
    public readonly struct LocomotionPlan
    {
        public LocomotionPlan(Gait gait, float playbackSpeed)
        {
            Gait = gait;
            PlaybackSpeed = playbackSpeed;
        }

        public Gait Gait { get; }

        /// <summary>How fast to play the gait's clip so the feet keep pace with the ground (1 = as made).</summary>
        public float PlaybackSpeed { get; }

        /// <summary>The gait as the blend tree's number: 0 idle, 1 walk, 2 run.</summary>
        public float Blend => (int)Gait;
    }

    /// <summary>
    /// Z-6: picks idle, walk or run from a figure's ground speed and says how fast to play the clip so its feet don't
    /// slide. The spec offered two ways to stop the slide (scale the clip, or slow the characters to the clip): this
    /// scales the clip and switches to the run clip for fast movers, so nobody's movement speed changes.
    /// </summary>
    public static class LocomotionPlanner
    {
        /// <param name="groundSpeed">Meters a second over the ground.</param>
        /// <param name="figureScale">The figure's size (1 = a 1.8 m adult; Tobs is 0.6).</param>
        /// <param name="previous">Last frame's gait, for the walk/run hysteresis.</param>
        public static LocomotionPlan Plan(float groundSpeed, float figureScale, Gait previous, LocomotionProfile profile = null)
        {
            profile ??= LocomotionProfile.Default;
            var scale = Math.Max(0.1f, figureScale);
            var speed = Math.Abs(groundSpeed);
            if (speed < profile.MoveThreshold)
            {
                return new LocomotionPlan(Gait.Idle, 1f);
            }

            // In the figure's own terms: a half-size figure moving 1 m/s works as hard as a full-size one at 2 m/s.
            var relative = speed / scale;
            var running = previous == Gait.Run ? relative >= profile.WalkBelow : relative > profile.RunAbove;
            var clipSpeed = running ? profile.RunClipSpeed : profile.WalkClipSpeed;
            var playback = clipSpeed > 0f ? relative / clipSpeed : 1f;
            playback = Math.Min(profile.MaxPlayback, Math.Max(profile.MinPlayback, playback));
            return new LocomotionPlan(running ? Gait.Run : Gait.Walk, playback);
        }

        /// <summary>
        /// How far the feet slip over the ground each second with this plan (0 = none): the gap between the figure's
        /// speed and the speed the clip's feet show. Only non-zero when the playback hit its limits.
        /// </summary>
        public static float SlideSpeed(float groundSpeed, float figureScale, LocomotionPlan plan, LocomotionProfile profile = null)
        {
            profile ??= LocomotionProfile.Default;
            if (plan.Gait == Gait.Idle)
            {
                return Math.Abs(groundSpeed);
            }

            var clipSpeed = plan.Gait == Gait.Run ? profile.RunClipSpeed : profile.WalkClipSpeed;
            return Math.Abs(Math.Abs(groundSpeed) - (clipSpeed * plan.PlaybackSpeed * Math.Max(0.1f, figureScale)));
        }
    }
}
