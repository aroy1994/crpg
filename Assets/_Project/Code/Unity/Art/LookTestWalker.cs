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
        private float walkClipSpeed = 1.9f;

        [SerializeField, Tooltip("AA-1: the figure's own size against the 1.8 m figure the clips were measured on (see FigureAnimator).")]
        private float strideScale = 1f;

        private NavMeshAgent _agent;
        private Animator _animator;
        private FigureLocomotion _locomotion;

        public NavMeshAgent Agent => _agent != null ? _agent : _agent = GetComponent<NavMeshAgent>();

        public bool Talking { get; set; }

        public float StrideScale
        {
            get => strideScale;
            set => strideScale = Mathf.Max(0.1f, value);
        }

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

            // Z-6: the planner picks walk or run and the playback speed, so the feet keep pace with the ground (small
            // characters, Tobs at 0.6, take quicker steps). Made here, not in Awake: the Animator must be awake first.
            _locomotion ??= new FigureLocomotion(_animator, new Crpg.Game.Animation.LocomotionProfile { WalkClipSpeed = walkClipSpeed });
            _locomotion.Apply(speed, transform.lossyScale.y * strideScale, Time.deltaTime);
            _animator.SetBool(TalkParameter, Talking && speed < 0.1f);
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
