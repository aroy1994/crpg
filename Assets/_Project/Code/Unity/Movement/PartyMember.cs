using System.Collections.Generic;
using Crpg.Game.Movement;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.Movement
{
    /// <summary>One party member in the world: walks the NavMesh and shows whether it's selected.</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class PartyMember : MonoBehaviour
    {
        [SerializeField, Tooltip("Party slot: 0 is the main character.")]
        private int slot;

        [SerializeField] private string displayName = "Member";

        [SerializeField, Tooltip("Shown while this member is selected.")]
        private GameObject selectionRing;

        private NavMeshAgent _agent;
        private NavMeshPath _path;

        public int Slot => slot;

        public string DisplayName => displayName;

        /// <summary>Shows the party member's own name (the main character's is chosen in creation).</summary>
        public void SetDisplayName(string value) => displayName = value;

        /// <summary>True while trailing the leader instead of following its own orders.</summary>
        public bool IsFollowingLeader { get; set; }

        /// <summary>Corners of the path from the last order (along the ground), for the feet readout.</summary>
        public IReadOnlyList<GroundPoint> PlannedCorners { get; private set; } = new List<GroundPoint>();

        public NavMeshAgent Agent => _agent != null ? _agent : (_agent = GetComponent<NavMeshAgent>());

        public GroundPoint Ground => new GroundPoint(transform.position.x, transform.position.z);

        /// <summary>True while walking somewhere.</summary>
        public bool IsMoving => Agent.pathPending || (Agent.hasPath && Agent.remainingDistance > Agent.stoppingDistance + 0.05f);

        private void Start()
        {
            // QB-7: a quick turn toward where they're sent (on the spot only when it's well behind them), never a spin.
            TurnInPlace.Ensure(gameObject, Crpg.Game.Animation.TurnSettings.Party);
        }

        public void SetSelected(bool selected)
        {
            if (selectionRing != null)
            {
                selectionRing.SetActive(selected);
            }
        }

        /// <summary>
        /// Walks to the nearest reachable point to <paramref name="destination"/>. Returns false if there's no
        /// NavMesh near it. Records the path length for the on-screen readout.
        /// </summary>
        public bool MoveTo(Vector3 destination, float searchRadius = 2f)
        {
            if (!NavMesh.SamplePosition(destination, out var hit, searchRadius, NavMesh.AllAreas))
            {
                return false;
            }

            _path ??= new NavMeshPath();
            if (!Agent.CalculatePath(hit.position, _path) || _path.status == NavMeshPathStatus.PathInvalid)
            {
                return false;
            }

            ResetPace();
            Agent.SetPath(_path);
            PlannedCorners = ToGround(_path.corners);
            return true;
        }

        /// <summary>
        /// Moves without recording a planned path (used to trail the leader). QB-10: <paramref name="pace"/> is against
        /// the member's own speed (a follower catching up walks a little faster, one closing on the next a little slower).
        /// </summary>
        public void Trail(Vector3 destination, float pace = 1f)
        {
            SetPace(pace);
            // P-1: a member not standing on the NavMesh yet (just placed, or hidden) can't take a destination.
            if (!Agent.isActiveAndEnabled || !Agent.isOnNavMesh)
            {
                return;
            }

            if (NavMesh.SamplePosition(destination, out var hit, 2f, NavMesh.AllAreas))
            {
                Agent.SetDestination(hit.position);
            }
        }

        /// <summary>QB-10: walk at this share of the member's own pace (1 = as built); it's the turning that sets the pace.</summary>
        public void SetPace(float pace)
        {
            var turn = GetComponent<TurnInPlace>();
            if (turn != null)
            {
                turn.PaceScale = Mathf.Clamp(pace, FollowPace.MinPace, FollowPace.MaxCatchUp);
            }
        }

        /// <summary>QB-10: back to the member's own pace (an order of the player's own is walked at it).</summary>
        public void ResetPace() => SetPace(1f);

        /// <summary>Ground path still to walk, as points, starting from where the member stands.</summary>
        public IReadOnlyList<GroundPoint> RemainingCorners()
        {
            var corners = new List<GroundPoint> { Ground };
            if (Agent.hasPath)
            {
                foreach (var corner in Agent.path.corners)
                {
                    corners.Add(new GroundPoint(corner.x, corner.z));
                }
            }

            return corners;
        }

        private static List<GroundPoint> ToGround(Vector3[] corners)
        {
            var points = new List<GroundPoint>(corners.Length);
            foreach (var corner in corners)
            {
                points.Add(new GroundPoint(corner.x, corner.z));
            }

            return points;
        }
    }
}
