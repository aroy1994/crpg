using System;

namespace Crpg.Game.Animation
{
    /// <summary>
    /// QB-7: how far each part of a body may turn to look at something (degrees). The eyes go first, then the head, then
    /// the chest; past <see cref="GiveUpYaw"/> (behind the shoulder) nobody cranes round: they don't look at all.
    /// </summary>
    public sealed class LookLimits
    {
        /// <summary>A glance this small is the eyes alone; the head stays where it is.</summary>
        public float EyesOnlyYaw { get; set; } = 8f;

        public float MaxEyeYaw { get; set; } = 25f;

        public float MaxEyePitch { get; set; } = 15f;

        public float MaxHeadYaw { get; set; } = 60f;

        /// <summary>The head tips down this far at most (to a child, a seated friend) ...</summary>
        public float MaxHeadDown { get; set; } = 30f;

        /// <summary>... and up this far (to a tall one, someone on the steps).</summary>
        public float MaxHeadUp { get; set; } = 20f;

        /// <summary>Of a turn, the chest takes this share (none for a casual glance, some when talking).</summary>
        public float ChestShare { get; set; } = 0.4f;

        public float MaxChestYaw { get; set; } = 35f;

        /// <summary>Something further round than this is behind them: no look.</summary>
        public float GiveUpYaw { get; set; } = 150f;

        /// <summary>A glance about the room: eyes and head, no chest.</summary>
        public static LookLimits Glance => new LookLimits { ChestShare = 0f, MaxChestYaw = 0f, GiveUpYaw = 120f };

        /// <summary>Looking at someone being talked with: the shoulders come round too, as far as they go, wherever the other stands.</summary>
        public static LookLimits Talk => new LookLimits { GiveUpYaw = 180f };
    }

    /// <summary>QB-7: one look, shared out between the chest, the head and the eyes (degrees; yaw positive to the right, pitch positive down).</summary>
    public readonly struct LookPose
    {
        public LookPose(float chestYaw, float headYaw, float headPitch, float eyeYaw, float eyePitch)
        {
            ChestYaw = chestYaw;
            HeadYaw = headYaw;
            HeadPitch = headPitch;
            EyeYaw = eyeYaw;
            EyePitch = eyePitch;
        }

        public float ChestYaw { get; }

        public float HeadYaw { get; }

        public float HeadPitch { get; }

        public float EyeYaw { get; }

        public float EyePitch { get; }

        /// <summary>No look (straight ahead).</summary>
        public static LookPose None => default;

        public bool IsNone => ChestYaw == 0f && HeadYaw == 0f && HeadPitch == 0f && EyeYaw == 0f && EyePitch == 0f;

        /// <summary>The whole turn the look makes (chest, head and eyes together).</summary>
        public float TotalYaw => ChestYaw + HeadYaw + EyeYaw;

        public float TotalPitch => HeadPitch + EyePitch;
    }

    /// <summary>
    /// QB-7: shares a look between the eyes, head and chest within <see cref="LookLimits"/>, so a glance is a flick of
    /// the eyes, a bigger turn brings the head and then the shoulders, and nothing is ever wrung past what a neck does.
    /// Plain maths (the idle life applies it to the bones), so it's tested without Unity.
    /// </summary>
    public static class HeadLook
    {
        /// <param name="yaw">How far round the target is from straight ahead (degrees, -180 to 180, positive to the right).</param>
        /// <param name="pitch">How far below eye level it is (degrees, positive down).</param>
        public static LookPose Split(float yaw, float pitch, LookLimits limits = null)
        {
            limits ??= LookLimits.Talk;
            yaw = Wrap(yaw);
            if (Math.Abs(yaw) > limits.GiveUpYaw || float.IsNaN(yaw) || float.IsNaN(pitch))
            {
                return LookPose.None;
            }

            var headPitch = Clamp(pitch * 0.7f, -limits.MaxHeadUp, limits.MaxHeadDown);
            var eyePitch = Clamp(pitch - headPitch, -limits.MaxEyePitch, limits.MaxEyePitch);
            if (Math.Abs(yaw) <= limits.EyesOnlyYaw)
            {
                return new LookPose(0f, 0f, headPitch, Clamp(yaw, -limits.MaxEyeYaw, limits.MaxEyeYaw), eyePitch);
            }

            var chest = Clamp(yaw * limits.ChestShare, -limits.MaxChestYaw, limits.MaxChestYaw);
            // The eyes take a little of every turn (they lead it), the head most of what is left.
            var eyes = Clamp(yaw * 0.15f, -limits.MaxEyeYaw, limits.MaxEyeYaw);
            var head = Clamp(yaw - chest - eyes, -limits.MaxHeadYaw, limits.MaxHeadYaw);
            // Whatever the head couldn't reach, the eyes make up, as far as they go.
            eyes = Clamp(yaw - chest - head, -limits.MaxEyeYaw, limits.MaxEyeYaw);
            return new LookPose(chest, head, headPitch, eyes, eyePitch);
        }

        /// <summary>The furthest round a body can look with these limits (chest, head and eyes all the way).</summary>
        public static float Reach(LookLimits limits) => limits.MaxChestYaw + limits.MaxHeadYaw + limits.MaxEyeYaw;

        private static float Wrap(float degrees)
        {
            degrees %= 360f;
            if (degrees > 180f)
            {
                degrees -= 360f;
            }
            else if (degrees < -180f)
            {
                degrees += 360f;
            }

            return degrees;
        }

        private static float Clamp(float value, float min, float max) => value < min ? min : value > max ? max : value;
    }
}
