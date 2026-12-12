using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.World
{
    /// <summary>
    /// T-2: an ambient townsperson walking a round of stops, pausing at each (the town's background life). Pure
    /// decoration: no dialogue, no part in combat. Animation comes from the walker on the same object.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class TownsfolkRound : MonoBehaviour
    {
        [SerializeField] private Vector3[] stops = new Vector3[0];
        [SerializeField, Tooltip("Seconds spent at each stop.")] private float pause = 4f;
        [SerializeField] private float walkSpeed = 1.3f;

        private NavMeshAgent _agent;
        private int _next;
        private float _waitUntil;

        private void Start()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.speed = walkSpeed;
            // A low priority, so the party never has to step around a passer-by: townsfolk give way.
            _agent.avoidancePriority = 90;
            _next = stops.Length > 1 ? 1 : 0;
            _waitUntil = Time.time + (pause * Random.value);
        }

        private void Update()
        {
            if (stops.Length < 2 || _agent == null || !_agent.isOnNavMesh || Time.time < _waitUntil)
            {
                return;
            }

            if (!_agent.hasPath && !_agent.pathPending)
            {
                _agent.SetDestination(stops[_next]);
                return;
            }

            if (!_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + 0.2f)
            {
                _agent.ResetPath();
                _next = (_next + 1) % stops.Length;
                _waitUntil = Time.time + pause;
            }
        }
    }
}
