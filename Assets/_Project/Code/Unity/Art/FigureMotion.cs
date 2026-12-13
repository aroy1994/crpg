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
        private float walkClipSpeed = 1.35f;

        private NavMeshAgent _agent;
        private Animator _animator;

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
            _animator.SetFloat(LookTestWalker.SpeedParameter, speed);
            var scale = transform.lossyScale.y;
            _animator.speed = speed > 0.1f ? Mathf.Clamp(speed / (walkClipSpeed * Mathf.Max(0.1f, scale)), 0.5f, 2.5f) : 1f;
        }
    }
}
