using System;

namespace Crpg.Game.Animation
{
    /// <summary>QB-7: where the camera stands for a conversation (angles in degrees, distances in meters).</summary>
    public readonly struct CameraShot
    {
        public CameraShot(float yaw, float pitch, float distance, float lookHeight)
        {
            Yaw = yaw;
            Pitch = pitch;
            Distance = distance;
            LookHeight = lookHeight;
        }

        /// <summary>The compass way the camera looks along (0 is north).</summary>
        public float Yaw { get; }

        /// <summary>Degrees down from level.</summary>
        public float Pitch { get; }

        /// <summary>From the camera to the point it looks at.</summary>
        public float Distance { get; }

        /// <summary>How far above the ground the point it looks at is (the faces, not the feet).</summary>
        public float LookHeight { get; }
    }

    /// <summary>QB-7: the numbers of the conversation shot, tunable in one place.</summary>
    public sealed class DialogueFramingSettings
    {
        /// <summary>The camera never swings further than this from the player's fixed angle.</summary>
        public float MaxSwing { get; set; } = 22f;

        /// <summary>Three-quarter: the camera sits this far round from straight in front of the speaker's face.</summary>
        public float ThreeQuarter { get; set; } = 35f;

        /// <summary>The view tips down less than in play, to see faces rather than the tops of heads.</summary>
        public float PitchDrop { get; set; } = 12f;

        /// <summary>The push-in: the view comes to this share of the player's zoom ...</summary>
        public float Zoom { get; set; } = 0.62f;

        /// <summary>... but never closer than this, and never further out than the player had it.</summary>
        public float MinDistance { get; set; } = 6f;

        /// <summary>The point looked at rises to about chest height of a 1.8 m figure.</summary>
        public float LookHeight { get; set; } = 1.3f;

        public static DialogueFramingSettings Default => new DialogueFramingSettings();
    }

    /// <summary>
    /// QB-7: the conversation camera. From the player's isometric view it swings a little round toward a three-quarter
    /// view of whoever speaks, tips up a little, pushes in and looks at faces. At blend 0 every number is exactly the
    /// player's own, so the view comes back to where they had it. Plain maths, tested without Unity.
    /// </summary>
    public static class DialogueFraming
    {
        /// <param name="rigYaw">The player's fixed camera yaw.</param>
        /// <param name="rigPitch">The player's camera pitch.</param>
        /// <param name="playerDistance">The player's zoom.</param>
        /// <param name="speakerFacing">The way the speaker faces (degrees), or null when nobody is seen speaking.</param>
        public static CameraShot Shot(float rigYaw, float rigPitch, float playerDistance, float? speakerFacing, DialogueFramingSettings settings = null)
        {
            settings ??= DialogueFramingSettings.Default;
            var yaw = rigYaw + Swing(rigYaw, speakerFacing, settings);
            var pitch = Math.Max(20f, rigPitch - settings.PitchDrop);
            var distance = Math.Min(playerDistance, Math.Max(settings.MinDistance, playerDistance * settings.Zoom));
            return new CameraShot(yaw, pitch, distance, settings.LookHeight);
        }

        /// <summary>
        /// How far (signed, degrees) to swing from the player's yaw toward a three-quarter view of the speaker's face:
        /// the nearer of the two three-quarter angles, never more than <see cref="DialogueFramingSettings.MaxSwing"/>.
        /// </summary>
        public static float Swing(float rigYaw, float? speakerFacing, DialogueFramingSettings settings = null)
        {
            settings ??= DialogueFramingSettings.Default;
            if (speakerFacing == null || float.IsNaN(speakerFacing.Value))
            {
                return 0f;
            }

            // To see a face the camera looks back along it: its yaw is the speaker's facing turned half round.
            var faceOn = speakerFacing.Value + 180f;
            var left = Delta(rigYaw, faceOn - settings.ThreeQuarter);
            var right = Delta(rigYaw, faceOn + settings.ThreeQuarter);
            var swing = Math.Abs(left) <= Math.Abs(right) ? left : right;
            return Clamp(swing, -settings.MaxSwing, settings.MaxSwing);
        }

        /// <summary>
        /// The shot part-way in: <paramref name="blend"/> 0 is exactly the player's view, 1 the conversation shot, eased
        /// so it starts and stops gently.
        /// </summary>
        public static CameraShot Blend(CameraShot player, CameraShot conversation, float blend)
        {
            if (blend <= 0f)
            {
                return player;
            }

            var t = Smooth(Math.Min(1f, blend));
            return new CameraShot(
                player.Yaw + (Delta(player.Yaw, conversation.Yaw) * t),
                Lerp(player.Pitch, conversation.Pitch, t),
                Lerp(player.Distance, conversation.Distance, t),
                Lerp(player.LookHeight, conversation.LookHeight, t));
        }

        /// <summary>The smallest signed turn (degrees) from one yaw to another.</summary>
        public static float Delta(float from, float to)
        {
            var d = (to - from) % 360f;
            if (d > 180f)
            {
                d -= 360f;
            }
            else if (d < -180f)
            {
                d += 360f;
            }

            return d;
        }

        private static float Smooth(float t) => t * t * (3f - (2f * t));

        private static float Lerp(float a, float b, float t) => a + ((b - a) * t);

        private static float Clamp(float value, float min, float max) => value < min ? min : value > max ? max : value;
    }
}
