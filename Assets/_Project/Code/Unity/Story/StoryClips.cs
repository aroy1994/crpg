using System.Collections;
using UnityEngine;

namespace Crpg.Unity.Story
{
    /// <summary>
    /// PT-2 (item 8): one-off movements for scene changes and wake-ups, played by state name on the shared humanoid
    /// controller and then eased back to standing. The states are the Mixamo clips the controller builder wires in
    /// (see Editor/LifeClipLibrary.cs); a state the controller doesn't have yet is skipped, so the scene still plays
    /// (as a walk, or the old stand-up) until the clips are imported.
    /// </summary>
    public static class StoryClips
    {
        /// <summary>"Opening Door Inwards": the hero opens a door and steps through.</summary>
        public const string OpenDoor = "Life_Party_DoorIn";

        /// <summary>"Open Door Outwards": a gate or hatch pushed open.</summary>
        public const string OpenGate = "Life_Party_DoorOut";

        /// <summary>"Start Climbing Ladder": the hero takes hold of a ladder to leave.</summary>
        public const string ClimbStart = "Life_Party_ClimbStart";

        /// <summary>"Climbing To Top": the hero climbs up into view at the top of a ladder.</summary>
        public const string ClimbTop = "Life_Party_ClimbTop";

        /// <summary>"Getting Up": up off the floor from lying on the back (after the blast).</summary>
        public const string GettingUp = "Life_Sleep_GetUpBack";

        /// <summary>"Standing Up": up from lying asleep (the chapel cot).</summary>
        public const string StandingUp = "Life_Sleep_GetUp";

        /// <summary>The longest a clip is let run before the figure is put back to standing.</summary>
        public const float LongestSeconds = 4f;

        /// <summary>True when this figure's controller has the state.</summary>
        public static bool Has(Animator animator, string state) =>
            !string.IsNullOrEmpty(state) && animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null
            && animator.HasState(0, Animator.StringToHash(state));

        /// <summary>The figure's animator under a party member or person, or null.</summary>
        public static Animator Of(Component body) => body != null ? body.GetComponentInChildren<Animator>() : null;

        /// <summary>
        /// Plays the state through once, then back to standing; yields at once when the controller doesn't have it.
        /// <paramref name="untilFraction"/> ends the wait early (a fade can start while the door is still opening).
        /// </summary>
        public static IEnumerator Play(Animator animator, string state, float untilFraction = 0.92f, float fade = 0.2f)
        {
            if (!Has(animator, state))
            {
                yield break;
            }

            var hash = Animator.StringToHash(state);
            animator.CrossFadeInFixedTime(hash, fade, 0);
            var start = Time.time;
            while (animator != null && Time.time - start < LongestSeconds)
            {
                yield return null;
                if (animator == null || !animator.isActiveAndEnabled)
                {
                    yield break;
                }

                var now = animator.GetCurrentAnimatorStateInfo(0);
                if (now.shortNameHash == hash && !animator.IsInTransition(0) && now.normalizedTime >= untilFraction)
                {
                    break;
                }
            }

            if (animator != null && animator.isActiveAndEnabled)
            {
                animator.CrossFadeInFixedTime(Crpg.Unity.Art.HumanoidAnimatorParameters.LocomotionState, 0.3f, 0);
            }
        }
    }
}
