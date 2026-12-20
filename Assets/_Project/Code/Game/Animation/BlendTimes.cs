using System;

namespace Crpg.Game.Animation
{
    /// <summary>
    /// QB-10: every cross-fade in the shared humanoid controller, in one place (seconds, fixed time). The controller
    /// builder reads these, so a blend is tuned here once instead of in each transition. The rule of thumb: what the
    /// player caused or must notice (a swing, a flinch, a fall) comes in fast; what settles (back to standing, into a
    /// pose held still) goes out slow, so nothing pops.
    /// </summary>
    public static class BlendTimes
    {
        /// <summary>Into a swing, a throw or a cast: quick, so the blow reads at once.</summary>
        public const float AttackIn = 0.1f;

        /// <summary>Into a flinch: quicker still, it's the answer to a blow already landing.</summary>
        public const float HitIn = 0.06f;

        /// <summary>Into a stagger (a critical hit): as quick as a flinch.</summary>
        public const float StaggerIn = 0.06f;

        /// <summary>Into a duck or a raised shield.</summary>
        public const float DefendIn = 0.1f;

        /// <summary>Out of any one-off, back to standing or the fighting stance, ending as its clip ends.</summary>
        public const float OneShotOut = 0.25f;

        /// <summary>Out of a stagger: a slower recovery, the weight of the blow still in it.</summary>
        public const float StaggerOut = 0.35f;

        /// <summary>Into the fall: soft enough that a flinch in progress turns into the fall rather than snapping.</summary>
        public const float DeathIn = 0.2f;

        /// <summary>From lying down back up (revived, or a story scene stands the body up).</summary>
        public const float Rise = 0.5f;

        /// <summary>Standing still into a held pose (the fighting stance, talking).</summary>
        public const float HeldIn = 0.3f;

        /// <summary>A held pose back to standing when its switch goes off.</summary>
        public const float HeldOut = 0.3f;

        /// <summary>A held pose into walking: a little quicker, the feet must not slide while the stance fades.</summary>
        public const float HeldToMoving = 0.2f;

        /// <summary>Kneeling and praying in and out (story scenes).</summary>
        public const float KneelIn = 0.25f;

        public const float KneelOut = 0.45f;

        /// <summary>Sneaking in and out of the crouch.</summary>
        public const float SneakIn = 0.25f;

        public const float SneakOut = 0.25f;

        /// <summary>A life clip (sit, lean, work) that plays once, back to standing.</summary>
        public const float LifeOut = 0.3f;

        /// <summary>Any life clip broken off by walking away.</summary>
        public const float LifeToMoving = 0.25f;

        /// <summary>The latest point (of the clip's length) a one-off may start blending out.</summary>
        public const float LatestExit = 0.95f;

        /// <summary>The earliest point: a very short clip still shows most of itself before it fades.</summary>
        public const float EarliestExit = 0.6f;

        /// <summary>
        /// Where (as a fraction of the clip) a one-off should start blending out so the blend ends just as the clip does:
        /// later and the body freezes on the clip's last frame for the rest of the blend, earlier and it cuts the move short.
        /// </summary>
        /// <param name="clipSeconds">The clip's length as made.</param>
        /// <param name="playbackSpeed">How fast the state plays it (1 = as made).</param>
        /// <param name="blendOutSeconds">The blend's length in real seconds.</param>
        public static float ExitTime(float clipSeconds, float playbackSpeed, float blendOutSeconds)
        {
            var played = clipSeconds / Math.Max(0.01f, playbackSpeed);
            if (played <= 0.01f)
            {
                return LatestExit;
            }

            var exit = 1f - (Math.Max(0f, blendOutSeconds) / played);
            return Math.Min(LatestExit, Math.Max(EarliestExit, exit));
        }
    }
}
