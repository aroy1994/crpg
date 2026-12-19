using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.Art
{
    /// <summary>
    /// U-5: walks a dressed figure when its creature moves. The creature's NavMeshAgent is on a parent (the combatant);
    /// the figure's Animator (Polytope parts with the Kevin Iglesias idle and walk) gets that agent's speed, like
    /// <see cref="LookTestWalker"/> does for townsfolk.
    /// </summary>
    public sealed class FigureMotion : MonoBehaviour
    {
        [SerializeField, Tooltip("Ground speed (m/s) at which the walk clip's feet match the ground at scale 1.")]
        private float walkClipSpeed = 1.9f;

        private NavMeshAgent _agent;
        private Animator _animator;
        private FigureLocomotion _locomotion;

        private void Awake()
        {
            _agent = GetComponentInParent<NavMeshAgent>();
            _animator = GetComponentInChildren<Animator>();
        }

        private void Update()
        {
            if (_animator == null || _agent == null)
            {
                return;
            }

            var speed = _agent.enabled ? _agent.velocity.magnitude : 0f;
            speed = Mathf.Max(speed, Crpg.Unity.Movement.TurnInPlace.StepFor(_agent)); // QB-7: steps through a turn on the spot
            // Z-6: the same planner as FigureAnimator (which replaces this on newly built figures), so a scene built
            // before Z-6 still walks properly once its figures use the shared humanoid controller.
            _locomotion ??= new FigureLocomotion(_animator, new Crpg.Game.Animation.LocomotionProfile { WalkClipSpeed = walkClipSpeed });
            _locomotion.Apply(speed, transform.lossyScale.y, Time.deltaTime);
        }
    }
}
