using Crpg.Game.Animation;
using UnityEngine;

namespace Crpg.Unity.Art
{
    /// <summary>
    /// Z-6: hands a figure's ground speed to its Animator. <see cref="LocomotionPlanner"/> decides the gait and how
    /// fast to play it; this only writes the answers. Works with the shared humanoid controller (idle, walk and run)
    /// and with the older idle-walk controllers, which have no run and take their pace from the whole animator's speed.
    /// </summary>
    public sealed class FigureLocomotion
    {
        // How quickly the blend follows a change of gait (per second): about a fifth of a second to settle.
        private const float BlendRate = 9f;

        private readonly Animator _animator;
        private readonly LocomotionProfile _profile;
        private readonly bool _hasSpeed;
        private readonly bool _hasGait;
        private readonly bool _hasMoveRate;
        private float _blend;

        public FigureLocomotion(Animator animator, LocomotionProfile profile = null)
        {
            _animator = animator;
            _hasSpeed = HumanoidAnimatorParameters.Has(animator, HumanoidAnimatorParameters.Speed);
            _hasGait = HumanoidAnimatorParameters.Has(animator, HumanoidAnimatorParameters.Gait);
            _hasMoveRate = HumanoidAnimatorParameters.Has(animator, HumanoidAnimatorParameters.MoveRate);
            _profile = profile ?? LocomotionProfile.Default;
            if (!_hasGait)
            {
                // An older controller with only a walk: keep its pace, never ask for a run.
                var walkOnly = LocomotionProfile.WalkOnly;
                walkOnly.WalkClipSpeed = _profile.WalkClipSpeed;
                _profile = walkOnly;
            }
        }

        public Gait Gait { get; private set; }

        public LocomotionPlan Plan { get; private set; }

        /// <summary>Call once a frame with the figure's speed over the ground (m/s) and its size.</summary>
        public void Apply(float groundSpeed, float figureScale, float deltaTime)
        {
            if (_animator == null || !_hasSpeed)
            {
                return;
            }

            Plan = LocomotionPlanner.Plan(groundSpeed, figureScale, Gait, _profile);
            Gait = Plan.Gait;
            _animator.SetFloat(HumanoidAnimatorParameters.SpeedHash, groundSpeed);
            if (_hasGait)
            {
                _blend = Mathf.Lerp(_blend, Plan.Blend, 1f - Mathf.Exp(-BlendRate * deltaTime));
                _animator.SetFloat(HumanoidAnimatorParameters.GaitHash, _blend);
            }

            if (_hasMoveRate)
            {
                _animator.SetFloat(HumanoidAnimatorParameters.MoveRateHash, Plan.PlaybackSpeed);
            }
            else
            {
                _animator.speed = Plan.PlaybackSpeed;
            }
        }
    }
}
