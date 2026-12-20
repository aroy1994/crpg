using Crpg.Game.Animation;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.Movement
{
    /// <summary>
    /// QB-7: a walker turns like a person (<see cref="TurnPlanner"/>). The NavMeshAgent no longer turns the body itself:
    /// this does, toward the next corner of the path, at a person's pace; a path that sets off behind them is turned to on
    /// the spot first (the legs step through the turn, see <see cref="StepSpeed"/>) and then walked. Nothing spins round
    /// with idle legs. A conversation's held facing (<see cref="Dialogue.ConversationFacing"/>) and a fight are left alone.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TurnInPlace : MonoBehaviour
    {
        private NavMeshAgent _agent;
        private float _baseSpeed = -1f;
        private float _setSpeed = -1f;
        private bool _owns;

        public TurnSettings Settings { get; set; } = TurnSettings.Townsfolk;

        /// <summary>While turning on the spot: the pace the legs step at (m/s); 0 otherwise. The figure drivers read it.</summary>
        public float StepSpeed { get; private set; }

        /// <summary>True while turning on the spot before setting off (for tests).</summary>
        public bool TurningOnTheSpot { get; private set; }

        /// <summary>
        /// QB-10: a share of the walker's pace set by whoever leads them (a party follower catching up or easing off),
        /// applied here because this is what sets the agent's speed each frame.
        /// </summary>
        public float PaceScale { get; set; } = 1f;

        /// <summary>Puts one on a walker (once) with these settings.</summary>
        public static TurnInPlace Ensure(GameObject walker, TurnSettings settings)
        {
            if (walker == null)
            {
                return null;
            }

            var turn = walker.GetComponent<TurnInPlace>();
            if (turn == null)
            {
                turn = walker.AddComponent<TurnInPlace>();
            }

            turn.Settings = settings ?? TurnSettings.Townsfolk;
            return turn;
        }

        /// <summary>The stepping pace for a figure whose walker is on <paramref name="agent"/>'s object (0 when none).</summary>
        public static float StepFor(NavMeshAgent agent)
        {
            if (agent == null)
            {
                return 0f;
            }

            var turn = agent.GetComponent<TurnInPlace>();
            return turn != null && turn.isActiveAndEnabled ? turn.StepSpeed : 0f;
        }

        private void OnDisable() => Release();

        private void Update()
        {
            StepSpeed = 0f;
            TurningOnTheSpot = false;
            _agent ??= GetComponent<NavMeshAgent>();
            if (_agent == null || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh || InFight())
            {
                Release();
                return;
            }

            if (!_owns)
            {
                _owns = true;
                _agent.updateRotation = false;
                _baseSpeed = _agent.speed;
                _setSpeed = _agent.speed;
            }

            if (!Mathf.Approximately(_agent.speed, _setSpeed))
            {
                // Someone else set the pace (a child breaking into a run): that's the pace now.
                _baseSpeed = _agent.speed;
            }

            var scale = 1f;
            if (!_agent.isStopped && _agent.hasPath && !_agent.pathPending && _agent.remainingDistance > _agent.stoppingDistance + 0.05f
                && !Dialogue.ConversationFacing.IsTurning(transform))
            {
                var to = _agent.steeringTarget - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.0025f)
                {
                    var step = TurnPlanner.Step(transform.eulerAngles.y, Quaternion.LookRotation(to).eulerAngles.y, Time.deltaTime, Settings);
                    transform.rotation = Quaternion.Euler(0f, step.Yaw, 0f);
                    scale = step.SpeedScale;
                    TurningOnTheSpot = step.InPlace;
                    StepSpeed = step.InPlace ? Settings.StepSpeed : 0f;
                }
            }

            _setSpeed = _baseSpeed * scale * PaceScale;
            _agent.speed = _setSpeed;
        }

        /// <summary>In a fight the combat code moves and faces bodies as it always has.</summary>
        private static bool InFight()
        {
            // Asked by every walker every frame: looked up once a frame and shared.
            if (_fightFrame != Time.frameCount)
            {
                _fightFrame = Time.frameCount;
                var combat = FindAnyObjectByType<Combat.CombatController>();
                _fight = combat != null && combat.InCombat;
            }

            return _fight;
        }

        private static int _fightFrame = -1;
        private static bool _fight;

        /// <summary>Hands turning and pace back to the agent.</summary>
        private void Release()
        {
            if (!_owns)
            {
                return;
            }

            _owns = false;
            if (_agent != null)
            {
                _agent.updateRotation = true;
                if (_baseSpeed >= 0f && Mathf.Approximately(_agent.speed, _setSpeed))
                {
                    _agent.speed = _baseSpeed;
                }
            }
        }
    }
}
