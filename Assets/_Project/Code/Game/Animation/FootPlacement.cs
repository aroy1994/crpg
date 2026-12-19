using System;

namespace Crpg.Game.Animation
{
    /// <summary>QB-7: limits for putting feet on uneven ground (meters).</summary>
    public sealed class FootSettings
    {
        /// <summary>The hips drop at most this far to let the lower foot reach down (a step down, the low side of a slope).</summary>
        public float MaxDrop { get; set; } = 0.35f;

        /// <summary>A foot is lifted at most this far onto something higher (a step, a root, the high side of a slope).</summary>
        public float MaxRaise { get; set; } = 0.3f;

        /// <summary>A body standing a little sunk in the ground (the navmesh lies a hand above or below the real ground) is lifted at most this far.</summary>
        public float MaxLift { get; set; } = 0.12f;

        /// <summary>Ground further off than this isn't this foot's ground (a ledge, a hole): the foot is left as the clip has it.</summary>
        public float Reach { get; set; } = 0.6f;

        public static FootSettings Default => new FootSettings();
    }

    /// <summary>QB-7: how far to move the hips and each foot (meters, up positive) so both feet stand on the ground.</summary>
    public readonly struct FootSolve
    {
        public FootSolve(float hips, float left, float right)
        {
            Hips = hips;
            Left = left;
            Right = right;
        }

        /// <summary>The hips move by this: with the lower foot (down to let it reach; up only a little, out of ground they stand sunk in).</summary>
        public float Hips { get; }

        /// <summary>Each foot moves by this from where the clip put it, after the hips have moved.</summary>
        public float Left { get; }

        public float Right { get; }

        public static FootSolve None => default;
    }

    /// <summary>
    /// QB-7: feet on slopes and steps. The clips are made on flat ground at the body's own level; where the ground under a
    /// foot is higher or lower, that foot goes up or down by the difference, and the hips sink by the lower foot's drop so
    /// the leg can reach (the other knee bends more). Plain maths; the idle life's foot pass bends the legs to it.
    /// </summary>
    public static class FootPlacement
    {
        /// <param name="bodyLevel">The height the body stands at (the level its clip's floor is at).</param>
        /// <param name="leftGround">The ground under the left foot, or null when there's none in reach.</param>
        /// <param name="rightGround">The ground under the right foot, or null.</param>
        public static FootSolve Solve(float bodyLevel, float? leftGround, float? rightGround, FootSettings settings = null)
        {
            settings ??= FootSettings.Default;
            var left = Offset(bodyLevel, leftGround, settings);
            var right = Offset(bodyLevel, rightGround, settings);
            // The hips go with the lower foot: down so it can reach, or up a little out of ground they stand sunk in.
            var hips = Math.Max(-settings.MaxDrop, Math.Min(settings.MaxLift, Math.Min(left, right)));
            return new FootSolve(hips, left - hips, right - hips);
        }

        /// <summary>Eases a solve toward the new one (so a foot doesn't jump as the ground under it changes).</summary>
        public static FootSolve Ease(FootSolve from, FootSolve to, float seconds, float rate = 12f)
        {
            var t = 1f - (float)Math.Exp(-rate * Math.Max(0f, seconds));
            return new FootSolve(Lerp(from.Hips, to.Hips, t), Lerp(from.Left, to.Left, t), Lerp(from.Right, to.Right, t));
        }

        private static float Offset(float level, float? ground, FootSettings settings)
        {
            // Too far below is a ledge or a hole; more than a step above is a bench or a table edge, not the floor.
            if (ground == null || float.IsNaN(ground.Value) || level - ground.Value > settings.Reach || ground.Value - level > settings.MaxRaise + 0.05f)
            {
                return 0f;
            }

            return Math.Max(-settings.MaxDrop, Math.Min(settings.MaxRaise, ground.Value - level));
        }

        private static float Lerp(float a, float b, float t) => a + ((b - a) * t);
    }
}
