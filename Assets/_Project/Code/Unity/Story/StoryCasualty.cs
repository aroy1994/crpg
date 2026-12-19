using System.Collections;
using System.Linq;
using Crpg.Unity.Art;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.Story
{
    /// <summary>
    /// QA 0.1.10 H-7: someone a story scene throws down and leaves lying, as the opening's blast does to Foreman Coombs at
    /// the face (the story has him among the dead: Father Tobin says he was found in the adit, near the face). The blast
    /// flings him a little way and he falls on his back with the party's own fall; once the flag is set, a game loaded
    /// later finds him lying there, not standing.
    /// </summary>
    public sealed class StoryCasualty : MonoBehaviour
    {
        /// <summary>How far the blast throws them (meters) and how long that takes (seconds).</summary>
        public const float ThrowMeters = 1.2f;

        public const float ThrowSeconds = 0.4f;

        /// <summary>The fall: the same backward fall the party takes (the second death clip).</summary>
        public const int FallVariant = 1;

        [SerializeField, Tooltip("A boolean flag.* ID: once it's set, they're lying here (a loaded game past the scene).")]
        private string downFlag = "";

        public string DownFlag
        {
            get => downFlag;
            set => downFlag = value;
        }

        /// <summary>True once they've been thrown down (or were found lying on load). Tests look at it.</summary>
        public bool IsDown { get; private set; }

        private void Start()
        {
            var party = GameSession.PartyForScene();
            if (!IsDown && party != null && !string.IsNullOrEmpty(downFlag) && party.Flags.GetBool(downFlag))
            {
                LieDown(snap: true);
            }
        }

        /// <summary>Thrown away from a point (the blast), then down on their back.</summary>
        public void Throw(Vector3 awayFrom)
        {
            if (IsDown || !isActiveAndEnabled)
            {
                LieDown(snap: true);
                return;
            }

            StartCoroutine(Throwing(awayFrom));
        }

        private IEnumerator Throwing(Vector3 awayFrom)
        {
            IsDown = true;
            var obstacle = GetComponent<NavMeshObstacle>();
            if (obstacle != null)
            {
                obstacle.enabled = false;
            }

            var flat = transform.position - awayFrom;
            flat.y = 0f;
            var direction = flat.sqrMagnitude > 0.01f ? flat.normalized : -transform.forward;
            // Facing the blast as it hits, so the backward fall carries them away from it.
            transform.rotation = Quaternion.LookRotation(-direction);
            Fall(snap: false);
            for (var t = 0f; t < ThrowSeconds; t += Time.deltaTime)
            {
                // Fast at first, then skidding to a stop.
                var speed = (ThrowMeters / ThrowSeconds) * 2f * (1f - (t / ThrowSeconds));
                transform.position += direction * (speed * Time.deltaTime);
                yield return null;
            }

            if (obstacle != null)
            {
                obstacle.enabled = true;
            }
        }

        /// <summary>Lying there at once (a load past the scene) or falling now.</summary>
        public void LieDown(bool snap)
        {
            IsDown = true;
            Fall(snap);
        }

        private void Fall(bool snap)
        {
            // A figure with the fight driver falls like a party member; one with only the shared humanoid controller
            // plays its fall directly; a body with no fall at all is tipped onto its back.
            var driver = GetComponentsInChildren<FigureAnimator>(true).FirstOrDefault(f => f.isActiveAndEnabled);
            if (driver != null && driver.Animator != null && driver.Animator.runtimeAnimatorController != null)
            {
                driver.SetStoryDown(true, snap, FallVariant);
                return;
            }

            var animator = GetComponentsInChildren<Animator>(true).FirstOrDefault(a => a.isActiveAndEnabled && a.runtimeAnimatorController != null);
            var state = HumanoidAnimatorParameters.DeathStates[FallVariant];
            if (StoryClips.Has(animator, state))
            {
                if (animator.parameters.Any(p => p.name == HumanoidAnimatorParameters.DeathVariant))
                {
                    animator.SetInteger(HumanoidAnimatorParameters.DeathVariantHash, FallVariant);
                }

                if (animator.parameters.Any(p => p.name == HumanoidAnimatorParameters.Dead))
                {
                    animator.SetBool(HumanoidAnimatorParameters.DeadHash, true);
                }

                if (snap)
                {
                    animator.Play(Animator.StringToHash(state), 0, 1f);
                }
                else
                {
                    animator.CrossFadeInFixedTime(Animator.StringToHash(state), 0.1f, 0);
                }

                return;
            }

            StartCoroutine(TipOver(snap ? 0f : 0.35f));
        }

        private IEnumerator TipOver(float seconds)
        {
            // The body's pivot is its middle (a capsule a metre up): on its back, the middle lies a hand above the floor.
            var from = transform.rotation;
            var to = Quaternion.AngleAxis(-90f, transform.right) * from;
            var startY = transform.position.y;
            var groundY = startY - (transform.lossyScale.y * 0.7f);
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                var k = t / seconds;
                transform.rotation = Quaternion.Slerp(from, to, k * k);
                transform.position = new Vector3(transform.position.x, Mathf.Lerp(startY, groundY, k * k), transform.position.z);
                yield return null;
            }

            transform.rotation = to;
            transform.position = new Vector3(transform.position.x, groundY, transform.position.z);
        }
    }
}
