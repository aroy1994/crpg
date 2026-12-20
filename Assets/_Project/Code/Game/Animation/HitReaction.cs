using System;

namespace Crpg.Game.Animation
{
    /// <summary>QB-10: the numbers behind a flinch (degrees, meters, seconds).</summary>
    public sealed class HitReactionSettings
    {
        /// <summary>How far the upper body is knocked away from the blow at full weight.</summary>
        public float MaxLeanDegrees { get; set; } = 14f;

        /// <summary>The lightest blow still leans the body this much of the way (a scratch is still felt).</summary>
        public float MinWeight { get; set; } = 0.25f;

        /// <summary>A blow taking this share of the creature's hit points (or more) is a full-weight blow.</summary>
        public float FullWeightShare { get; set; } = 0.25f;

        /// <summary>How long the lean takes to reach its peak, then how long it takes to fade.</summary>
        public float LeanRiseSeconds { get; set; } = 0.08f;

        public float LeanFadeSeconds { get; set; } = 0.45f;

        /// <summary>A critical hit knocks the body back this far, then it steps back into place.</summary>
        public float StaggerMeters { get; set; } = 0.22f;

        public float StaggerRiseSeconds { get; set; } = 0.15f;

        /// <summary>Held at the far point a moment, then back over this long.</summary>
        public float StaggerHoldSeconds { get; set; } = 0.2f;

        public float StaggerReturnSeconds { get; set; } = 0.6f;

        public static HitReactionSettings Default => new HitReactionSettings();
    }

    /// <summary>
    /// QB-10: how a body answers a blow, apart from the clip: which way it's knocked (away from the attacker, in the
    /// body's own frame, so a blow from the side bends it sideways), how hard (the damage against its hit points), and
    /// on a critical hit a stagger back and a recovery. Unity bends the spine and moves the figure by these numbers; the
    /// creature's place in the fight never moves.
    /// </summary>
    public static class HitReaction
    {
        /// <summary>
        /// 0 to 1: how hard a blow lands for this creature. A critical hit is always full weight; otherwise the share of
        /// its hit points the blow took, so 8 damage rocks a level 1 fighter and barely moves a level 20 one.
        /// </summary>
        public static float Weight(int damage, int maxHitPoints, bool critical, HitReactionSettings settings = null)
        {
            settings ??= HitReactionSettings.Default;
            if (damage <= 0)
            {
                return 0f;
            }

            if (critical)
            {
                return 1f;
            }

            var share = maxHitPoints > 0 ? (float)damage / maxHitPoints : 1f;
            var weight = share / Math.Max(0.01f, settings.FullWeightShare);
            return Math.Min(1f, Math.Max(settings.MinWeight, weight));
        }

        /// <summary>
        /// The direction the body is pushed, in its own frame (x to its right, z ahead), as a unit vector: straight away
        /// from the attacker. Zero when the attacker stands on the same spot (no direction to read).
        /// </summary>
        /// <param name="bodyYaw">The body's facing in degrees round from +Z (north), clockwise seen from above.</param>
        public static (float right, float forward) PushDirection(float bodyYaw, float bodyX, float bodyZ, float fromX, float fromZ)
        {
            var dx = bodyX - fromX;
            var dz = bodyZ - fromZ;
            var length = (float)Math.Sqrt((dx * dx) + (dz * dz));
            if (length < 1e-4f)
            {
                return (0f, 0f);
            }

            dx /= length;
            dz /= length;
            var yaw = bodyYaw * (float)Math.PI / 180f;
            var forwardX = (float)Math.Sin(yaw);
            var forwardZ = (float)Math.Cos(yaw);
            // The body's right is its forward turned 90 degrees clockwise seen from above.
            var rightX = forwardZ;
            var rightZ = -forwardX;
            return ((dx * rightX) + (dz * rightZ), (dx * forwardX) + (dz * forwardZ));
        }

        /// <summary>0 to 1 over time: a quick rise to the peak of the lean, then an easy fade back to nothing.</summary>
        public static float LeanCurve(float secondsSinceHit, HitReactionSettings settings = null)
        {
            settings ??= HitReactionSettings.Default;
            if (secondsSinceHit <= 0f)
            {
                return 0f;
            }

            if (secondsSinceHit < settings.LeanRiseSeconds)
            {
                return Smooth(secondsSinceHit / settings.LeanRiseSeconds);
            }

            var fade = (secondsSinceHit - settings.LeanRiseSeconds) / Math.Max(0.01f, settings.LeanFadeSeconds);
            return fade >= 1f ? 0f : 1f - Smooth(fade);
        }

        /// <summary>The lean in degrees at a moment after a blow of this weight.</summary>
        public static float LeanDegrees(float secondsSinceHit, float weight, HitReactionSettings settings = null)
        {
            settings ??= HitReactionSettings.Default;
            return LeanCurve(secondsSinceHit, settings) * Math.Min(1f, Math.Max(0f, weight)) * settings.MaxLeanDegrees;
        }

        /// <summary>How far (meters) a staggered body is pushed back at a moment after a critical hit: out, a beat, back in.</summary>
        public static float StaggerOffset(float secondsSinceHit, HitReactionSettings settings = null)
        {
            settings ??= HitReactionSettings.Default;
            var t = secondsSinceHit;
            if (t <= 0f)
            {
                return 0f;
            }

            if (t < settings.StaggerRiseSeconds)
            {
                return settings.StaggerMeters * Smooth(t / settings.StaggerRiseSeconds);
            }

            t -= settings.StaggerRiseSeconds;
            if (t < settings.StaggerHoldSeconds)
            {
                return settings.StaggerMeters;
            }

            t -= settings.StaggerHoldSeconds;
            var back = t / Math.Max(0.01f, settings.StaggerReturnSeconds);
            return back >= 1f ? 0f : settings.StaggerMeters * (1f - Smooth(back));
        }

        /// <summary>Seconds until a reaction has fully faded (the stagger is the longest).</summary>
        public static float Duration(bool stagger, HitReactionSettings settings = null)
        {
            settings ??= HitReactionSettings.Default;
            var lean = settings.LeanRiseSeconds + settings.LeanFadeSeconds;
            return stagger ? Math.Max(lean, settings.StaggerRiseSeconds + settings.StaggerHoldSeconds + settings.StaggerReturnSeconds) : lean;
        }

        private static float Smooth(float t)
        {
            t = Math.Min(1f, Math.Max(0f, t));
            return t * t * (3f - (2f * t));
        }
    }
}
