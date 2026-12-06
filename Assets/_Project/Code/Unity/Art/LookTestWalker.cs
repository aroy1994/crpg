using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.Art
{
    /// <summary>
    /// A-1 art look test: drives a character's Animator from its NavMeshAgent, so the walk animation plays while the
    /// agent moves and the idle when it stops. "Talk" plays the conversation loop while standing.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class LookTestWalker : MonoBehaviour
    {
        public static readonly int SpeedParameter = Animator.StringToHash("Speed");
        public static readonly int TalkParameter = Animator.StringToHash("Talk");

        [SerializeField, Tooltip("Ground speed (m/s) at which the walk clip's feet match the ground at scale 1.")]
        private float walkClipSpeed = 1.35f;

        private NavMeshAgent _agent;
        private Animator _animator;

        public NavMeshAgent Agent => _agent != null ? _agent : _agent = GetComponent<NavMeshAgent>();

        public bool Talking { get; set; }

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _animator = GetComponentInChildren<Animator>();
        }

        private void Update()
        {
            if (_animator == null)
            {
                return;
            }

            var speed = Agent.velocity.magnitude;
            _animator.SetFloat(SpeedParameter, speed);
            _animator.SetBool(TalkParameter, Talking && speed < 0.1f);

            // Small characters (Tobs at 0.6) take quicker steps so their feet don't slide.
            var scale = transform.lossyScale.y;
            _animator.speed = speed > 0.1f ? Mathf.Clamp(speed / (walkClipSpeed * scale), 0.5f, 2.5f) : 1f;
        }

        public void TurnToward(Vector3 point)
        {
            var flat = point - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(flat);
            }
        }
    }
}
