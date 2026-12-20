using Crpg.Game.Animation;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// QB-10 (a QB-7 leftover): keeps a seated body on its seat (<see cref="SeatPlacement"/>). It sits on the figure's
    /// Animator and, after the clip has posed the body, shifts the figure (never the person's own place, their obstacle
    /// or click target) so the hips are over the seat: gradually as they sit down, fully while seated, and back out as
    /// they get up, at a walking pace so it never shows as a jump.
    /// </summary>
    [DefaultExecutionOrder(205)]
    public sealed class SeatFit : MonoBehaviour
    {
        private Animator _animator;
        private Transform _hips;
        private Vector3 _restLocal;
        private Vector3 _offset;
        private bool _seated;
        private Vector3 _seat;
        private int _enter;
        private int _idle;
        private int _exit;
        private bool _snap;
        private Transform _person;
        private Vector3 _lastPersonAt;

        /// <summary>For tests: the shift applied now (world meters, flat).</summary>
        public Vector3 Offset => _offset;

        /// <summary>For tests: how far into sitting the body was last frame (0 standing, 1 seated).</summary>
        public float SitWeight { get; private set; }

        /// <summary>For tests: fully seated, with the hips drawn all the way over the seat (not still sitting down).</summary>
        public bool Settled { get; private set; }

        /// <summary>For tests: the seat being sat on, or null.</summary>
        public Vector3? Seat => _seated ? _seat : (Vector3?)null;

        /// <summary>The fit on this figure's Animator, made on first use; null when the Animator is the person itself.</summary>
        public static SeatFit For(Animator animator, Transform person)
        {
            if (animator == null || animator.transform == person || !animator.isHuman)
            {
                return null;
            }

            var fit = animator.GetComponent<SeatFit>();
            fit = fit != null ? fit : animator.gameObject.AddComponent<SeatFit>();
            fit._person = person;
            return fit;
        }

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _hips = _animator != null && _animator.isHuman ? _animator.GetBoneTransform(HumanBodyBones.Hips) : null;
            _restLocal = transform.localPosition;
        }

        /// <summary>Sit on this seat with these states (sitting down, seated, getting up; any may be null).</summary>
        /// <param name="snap">Seated already (put there out of sight): on the seat at once, no easing.</param>
        public void Sit(Vector3 seat, string enter, string idle, string exit, bool snap = false)
        {
            _snap = snap;
            _seated = true;
            _seat = seat;
            _enter = Hash(enter);
            _idle = Hash(idle);
            _exit = Hash(exit);
        }

        /// <summary>Off the seat: the shift eases back to nothing.</summary>
        public void Stand() => _seated = false;

        private void LateUpdate()
        {
            if (_animator == null || _hips == null)
            {
                return;
            }

            var target = Vector3.zero;
            SitWeight = 0f;
            if (_seated && _animator.isActiveAndEnabled)
            {
                var weight = Weight();
                SitWeight = weight;
                if (weight > 0f)
                {
                    // Where the hips would be without this frame's shift (the transform still carries the last one).
                    var hips = _hips.position - _offset;
                    var (x, z) = SeatPlacement.HipShift(hips.x, hips.z, _seat.x, _seat.z, weight);
                    target = new Vector3(x, 0f, z);
                }
            }

            _offset = _snap && _seated ? target : Vector3.MoveTowards(_offset, target, SeatPlacement.ShiftRate * Time.deltaTime);
            // Run C: the person may still be sliding the last step onto the stand point (up to 0.6 s) after the hips
            // have caught up with the seat; settled means both have stopped.
            var personAt = _person != null ? _person.position : Vector3.zero;
            var still = (personAt - _lastPersonAt).sqrMagnitude < 1e-6f;
            _lastPersonAt = personAt;
            Settled = _seated && still && SitWeight >= 0.999f && (_offset - target).sqrMagnitude < 0.0001f;
            if (_snap && target != Vector3.zero)
            {
                _snap = false;
            }

            var parent = transform.parent;
            transform.localPosition = _restLocal + (parent != null ? parent.InverseTransformVector(_offset) : _offset);
        }

        /// <summary>How far into sitting the body is, from the state playing (or being blended to).</summary>
        private float Weight()
        {
            var info = _animator.IsInTransition(0) ? _animator.GetNextAnimatorStateInfo(0) : _animator.GetCurrentAnimatorStateInfo(0);
            var hash = info.shortNameHash;
            return SeatPlacement.SitWeight(hash == _enter && _enter != 0, hash == _idle && _idle != 0, hash == _exit && _exit != 0, info.normalizedTime);
        }

        private static int Hash(string state) => string.IsNullOrEmpty(state) ? 0 : Animator.StringToHash(state);
    }
}
