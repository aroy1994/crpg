using UnityEngine;

namespace Crpg.Unity.Art
{
    /// <summary>
    /// FF-A: plays a figure's life clips (sit down then sit, lie down then sleep, lean, work) on the shared humanoid
    /// controller. The clips are plain states with no switches (<see cref="HumanoidAnimatorParameters.LifeStatePrefix"/>),
    /// so this cross-fades into the "enter" state, on to the "idle" state once the enter clip is nearly done, and back
    /// to standing (or through an "exit" clip) when told to stop. A state the controller doesn't have is skipped, and
    /// <see cref="CanPlay"/> says whether there's anything to play at all, so callers keep their stand-ins until the
    /// clips are imported (they're laptop-only).
    /// </summary>
    public sealed class LifeClipPlayer
    {
        private const float EnterDone = 0.85f;

        private readonly Animator _animator;
        private int _enter;
        private int _idle;
        private bool _entering;

        public LifeClipPlayer(Animator animator) => _animator = animator;

        /// <summary>The idle state playing (or about to), or null.</summary>
        public string Idle { get; private set; }

        public bool Active => Idle != null;

        /// <summary>True when the controller has this state.</summary>
        public bool CanPlay(string state) =>
            !string.IsNullOrEmpty(state) && _animator != null && _animator.isActiveAndEnabled && _animator.runtimeAnimatorController != null
            && _animator.HasState(0, Animator.StringToHash(state));

        /// <summary>Starts (or keeps) a pose: the enter clip if the controller has it, then the idle one.</summary>
        public bool Play(string enter, string idle, float fade = 0.3f)
        {
            if (!CanPlay(idle))
            {
                Stop();
                return false;
            }

            if (Idle == idle)
            {
                return true;
            }

            Idle = idle;
            _idle = Animator.StringToHash(idle);
            _entering = CanPlay(enter);
            _enter = _entering ? Animator.StringToHash(enter) : 0;
            if (fade <= 0f && !_entering)
            {
                // QB-10: put straight into the pose (out of sight, or a loaded game): at a random point of its loop, so a
                // room of people seated at once doesn't breathe and sip in step.
                _animator.Play(_idle, 0, Random.value);
                return true;
            }

            _animator.CrossFadeInFixedTime(_entering ? _enter : _idle, fade, 0);
            return true;
        }

        /// <summary>Every frame while active: from the enter clip on to the idle, and back into it after a one-off.</summary>
        public void Tick()
        {
            if (!Active || _animator == null || !_animator.isActiveAndEnabled || _animator.IsInTransition(0))
            {
                return;
            }

            var now = _animator.GetCurrentAnimatorStateInfo(0);
            if (_entering && now.shortNameHash == _enter)
            {
                if (now.normalizedTime >= EnterDone)
                {
                    _entering = false;
                    // QB-7: a longer blend from sitting down into sitting, so the settle doesn't pop.
                    _animator.CrossFadeInFixedTime(_idle, 0.35f, 0);
                }

                return;
            }

            if (now.shortNameHash != _idle)
            {
                // A swing, a flinch or the enter clip ran out to standing: settle back in.
                _entering = false;
                _animator.CrossFadeInFixedTime(_idle, 0.3f, 0);
            }
        }

        /// <summary>Back to standing: through the exit clip when the controller has one (it ends standing by itself).</summary>
        public void Stop(string exit = null, float fade = 0.3f)
        {
            if (!Active)
            {
                return;
            }

            Idle = null;
            _entering = false;
            if (_animator == null || !_animator.isActiveAndEnabled)
            {
                return;
            }

            _exiting = CanPlay(exit) ? Animator.StringToHash(exit) : 0;
            _exitAskedAt = Time.time;
            _animator.CrossFadeInFixedTime(_exiting != 0 ? exit : HumanoidAnimatorParameters.LocomotionState, fade, 0);
        }

        private int _exiting;
        private float _exitAskedAt;

        /// <summary>
        /// QB-7: true while the exit clip (getting up) is still blending in or playing, so the body stands before it walks
        /// off instead of gliding away seated.
        /// </summary>
        public bool GettingUp
        {
            get
            {
                if (_exiting == 0 || Active || _animator == null || !_animator.isActiveAndEnabled)
                {
                    return false;
                }

                // The cross-fade only starts on the animator's next update.
                if (Time.time - _exitAskedAt < 0.15f || (_animator.IsInTransition(0) && _animator.GetNextAnimatorStateInfo(0).shortNameHash == _exiting))
                {
                    return true;
                }

                var now = _animator.GetCurrentAnimatorStateInfo(0);
                if (now.shortNameHash == _exiting && now.normalizedTime < EnterDone)
                {
                    return true;
                }

                _exiting = 0;
                return false;
            }
        }
    }
}
