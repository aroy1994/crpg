using System.Collections.Generic;
using Crpg.Unity.Art;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.Story
{
    /// <summary>
    /// PT-2 (item 9): a person in a story scene walks a set path (Coombs leading the runner into the mine): through
    /// the children of a path marker in order, on the NavMesh at a steady walk, so their legs move as anyone's do.
    /// Optionally they're gone at the end (into the dark of a mine mouth). Started from Yarn with <c>npc_walk</c>;
    /// the conversation doesn't wait for it.
    /// </summary>
    public sealed class StoryWalker : MonoBehaviour
    {
        public const float WalkSpeed = 1.4f;

        /// <summary>A point counts as reached this close (meters); the last one may be just past the NavMesh's edge.</summary>
        public const float Reach = 0.6f;

        private readonly List<Vector3> _points = new List<Vector3>();
        private int _next;
        private bool _hideAtEnd;
        private NavMeshAgent _agent;
        private FigureLocomotion _legs;
        private float _pointStarted;

        /// <summary>True while walking.</summary>
        public bool Walking => _next < _points.Count;

        /// <summary>Sends <paramref name="body"/> along the path (replacing any walk under way).</summary>
        public static StoryWalker Walk(GameObject body, Transform path, bool hideAtEnd)
        {
            if (body == null || path == null)
            {
                return null;
            }

            // Not "??": a missing component is Unity's fake null, which "??" doesn't see.
            if (!body.TryGetComponent<StoryWalker>(out var walker))
            {
                walker = body.AddComponent<StoryWalker>();
            }

            walker._points.Clear();
            foreach (Transform point in path)
            {
                walker._points.Add(point.position);
            }

            if (walker._points.Count == 0)
            {
                walker._points.Add(path.position);
            }

            walker._hideAtEnd = hideAtEnd;
            walker.Begin();
            return walker;
        }

        private void Begin()
        {
            // Standing still, a person carves the NavMesh so the party walks round them; walking, they're an agent.
            var obstacle = GetComponent<NavMeshObstacle>();
            if (obstacle != null)
            {
                obstacle.enabled = false;
            }

            if (!NavMesh.SamplePosition(transform.position, out var ground, 3f, NavMesh.AllAreas))
            {
                // Nowhere to walk: just go (or stay).
                _next = _points.Count;
                Arrived();
                return;
            }

            if (!TryGetComponent(out _agent))
            {
                _agent = gameObject.AddComponent<NavMeshAgent>();
            }

            _agent.enabled = false;
            _agent.baseOffset = transform.position.y - ground.position.y;
            _agent.speed = WalkSpeed;
            _agent.angularSpeed = 300f;
            _agent.acceleration = 6f;
            _agent.radius = 0.35f;
            _agent.height = 1.8f;
            _agent.stoppingDistance = 0.1f;
            _agent.enabled = true;
            var animator = GetComponentInChildren<Animator>();
            // A figure with its own animator driver walks from the agent's speed already.
            _legs = animator != null && GetComponentInChildren<FigureAnimator>() == null ? new FigureLocomotion(animator) : null;
            _next = 0;
            Head();
        }

        private void Head()
        {
            while (Walking)
            {
                if (NavMesh.SamplePosition(_points[_next], out var hit, 2f, NavMesh.AllAreas) && _agent.isOnNavMesh && _agent.SetDestination(hit.position))
                {
                    _pointStarted = Time.time;
                    return;
                }

                _next++;
            }

            Arrived();
        }

        private void Update()
        {
            if (_agent == null || !_agent.enabled)
            {
                return;
            }

            _legs?.Apply(_agent.velocity.magnitude, transform.lossyScale.y, Time.deltaTime);
            if (!Walking || _agent.pathPending)
            {
                return;
            }

            var flat = _points[_next] - transform.position;
            flat.y = 0f;
            var stuck = Time.time - _pointStarted > 1f && _agent.velocity.sqrMagnitude < 0.01f;
            if (flat.magnitude <= Reach || (_agent.remainingDistance <= _agent.stoppingDistance + 0.05f) || stuck)
            {
                _next++;
                Head();
            }
        }

        private void Arrived()
        {
            if (_agent != null)
            {
                _legs?.Apply(0f, transform.lossyScale.y, 1f);
                _agent.enabled = false;
            }

            if (_hideAtEnd)
            {
                gameObject.SetActive(false);
                return;
            }

            var obstacle = GetComponent<NavMeshObstacle>();
            if (obstacle != null)
            {
                obstacle.enabled = true;
            }
        }
    }
}
