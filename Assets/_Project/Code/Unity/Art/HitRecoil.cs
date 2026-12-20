using Crpg.Game.Animation;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.Art
{
    /// <summary>
    /// QB-10: the part of a flinch the clip can't know: which way the blow came from and how hard it was. With only two
    /// flinch clips, every blow looked the same whether it came from the front or the side, scratched or nearly felled
    /// the creature. After the clip has posed the body, this bends the back away from the attacker by the blow's weight
    /// (<see cref="HitReaction"/>), and on a critical hit knocks the whole figure back a short step and lets it recover.
    /// Only the figure moves: the creature's place in the fight never does.
    /// </summary>
    [DefaultExecutionOrder(206)]
    public sealed class HitRecoil : MonoBehaviour
    {
        private readonly HitReactionSettings _settings = HitReactionSettings.Default;
        private Animator _animator;
        private Renderer _skin;
        private Transform _spine;
        private Transform _chest;
        private bool _canShift;
        private float _hitAt = float.NegativeInfinity;
        private float _weight;
        private bool _stagger;
        private Vector3 _push;
        private Vector3 _applied;

        /// <summary>For tests: the lean now (degrees) and the knock-back now (meters).</summary>
        public float LeanNow { get; private set; }

        public float ShiftNow { get; private set; }

        /// <summary>For tests: the way the last blow pushed the body (flat, world).</summary>
        public Vector3 Push => _push;

        public static HitRecoil For(Animator animator)
        {
            if (animator == null || !animator.isHuman)
            {
                return null;
            }

            var recoil = animator.GetComponent<HitRecoil>();
            return recoil != null ? recoil : animator.gameObject.AddComponent<HitRecoil>();
        }

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _skin = GetComponentInChildren<SkinnedMeshRenderer>();
            _spine = _animator != null ? _animator.GetBoneTransform(HumanBodyBones.Spine) : null;
            _chest = _animator != null ? _animator.GetBoneTransform(HumanBodyBones.Chest) : null;
            // A figure that is itself the walker (no separate body under it) only leans: moving it would move the creature.
            _canShift = GetComponent<NavMeshAgent>() == null && GetComponent<Crpg.Unity.Combat.CombatantView>() == null;
        }

        /// <summary>A blow from <paramref name="from"/> (world) of this weight; a stagger knocks the figure back too.</summary>
        public void Hit(Vector3 from, float weight, bool stagger)
        {
            var body = transform.position;
            var (right, forward) = HitReaction.PushDirection(transform.eulerAngles.y, body.x, body.z, from.x, from.z);
            var flatRight = Flat(transform.right);
            var flatForward = Flat(transform.forward);
            _push = (flatRight * right) + (flatForward * forward);
            if (_push.sqrMagnitude < 0.01f)
            {
                _push = -flatForward; // no direction to read (the same spot): pushed straight back
            }

            _push.Normalize();
            _hitAt = Time.time;
            _weight = weight;
            _stagger = stagger;
        }

        private void LateUpdate()
        {
            var t = Time.time - _hitAt;
            var active = t >= 0f && t <= HitReaction.Duration(_stagger, _settings);
            LeanNow = active ? HitReaction.LeanDegrees(t, _weight, _settings) : 0f;
            ShiftNow = active && _stagger ? HitReaction.StaggerOffset(t, _settings) : 0f;

            // A culled Animator doesn't pose the bones again: bending them then would add up frame on frame.
            var posed = _animator != null && _animator.isActiveAndEnabled && (_skin == null || _skin.isVisible);
            if (posed && LeanNow > 0.01f)
            {
                // Tilted toward the push: the top of the body goes the way the blow sends it.
                var axis = Vector3.Cross(Vector3.up, _push);
                if (_spine != null)
                {
                    _spine.rotation = Quaternion.AngleAxis(LeanNow * 0.4f, axis) * _spine.rotation;
                }

                if (_chest != null)
                {
                    _chest.rotation = Quaternion.AngleAxis(LeanNow * (_spine != null ? 0.6f : 1f), axis) * _chest.rotation;
                }
            }

            if (!_canShift)
            {
                return;
            }

            // Added to (and taken off) the figure's place, so it sits on top of anything else that places it.
            var shift = _push * ShiftNow;
            if (shift != _applied)
            {
                var parent = transform.parent;
                var delta = shift - _applied;
                transform.localPosition += parent != null ? parent.InverseTransformVector(delta) : delta;
                _applied = shift;
            }
        }

        private void OnDisable()
        {
            if (_applied != Vector3.zero)
            {
                var parent = transform.parent;
                transform.localPosition -= parent != null ? parent.InverseTransformVector(_applied) : _applied;
                _applied = Vector3.zero;
            }
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.zero;
        }
    }
}
