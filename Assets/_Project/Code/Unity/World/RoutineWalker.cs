using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.World
{
    /// <summary>
    /// V-1: a townsperson living a routine (data, <c>routine.*</c>) on the party clock: working at a stall, wandering
    /// the market, walking the watch with a lantern, or at home out of sight. The schedule logic is plain C#
    /// (<see cref="Routines"/>); this only moves the figure. On a scene load everyone starts where the hour puts them.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class RoutineWalker : MonoBehaviour
    {
        /// <summary>The hour used when no game is running (the editor, scene tests without a party): midday.</summary>
        public const long NoClockMinutes = 12 * 60;

        [SerializeField] private string routineId;
        [SerializeField] private int seed;
        [SerializeField] private float walkSpeed = 1.3f;
        [SerializeField, Tooltip("Shown while the slot carries a lantern and the lamps are lit.")] private GameObject lantern;

        private NavMeshAgent _agent;
        private RoutineData _routine;
        private RoutineSlotData _slot;
        private int _spotIndex;
        private float _waitUntil;
        private float _nextCheck;
        private bool _arrived;
        private bool _shown = true;

        public string RoutineId { get => routineId; set => routineId = value; }

        public int Seed { get => seed; set => seed = value; }

        public GameObject Lantern { get => lantern; set => lantern = value; }

        /// <summary>Out and visible (not at home): barks pick from these.</summary>
        public bool IsOut => _shown;

        public RoutineSlotData Slot => _slot;

        private static long Clock => GameSession.PartyForScene()?.Clock.Minutes ?? NoClockMinutes;

        private void Start()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.speed = walkSpeed;
            // Townsfolk give way: the party never has to step around a passer-by.
            _agent.avoidancePriority = 80 + (seed % 19);
            ContentSource.Registry?.TryGet(routineId, out _routine);
            Choose(true);
        }

        private void Update()
        {
            if (_routine == null || _agent == null)
            {
                return;
            }

            if (Time.time >= _nextCheck)
            {
                _nextCheck = Time.time + 1f;
                Choose(false);
                if (lantern != null)
                {
                    lantern.SetActive(_shown && _slot != null && _slot.Lantern && TimeOfDay.LampsLit(Clock));
                }
            }

            if (_slot == null || !_agent.isOnNavMesh || _agent.pathPending)
            {
                return;
            }

            if (!_arrived && _agent.hasPath && _agent.remainingDistance <= _agent.stoppingDistance + 0.3f)
            {
                Arrive();
            }
            else if (_arrived && Time.time >= _waitUntil && _slot.Activity != RoutineData.Home && _slot.Activity != RoutineData.Work)
            {
                _spotIndex = _slot.Activity == RoutineData.Patrol ? (_spotIndex + 1) % _slot.Spots.Count : Random.Range(0, _slot.Spots.Count);
                GoTo(false);
            }
        }

        /// <summary>Picks up the slot for the hour; a new slot sends the person off (or puts them there on load).</summary>
        private void Choose(bool onLoad)
        {
            var slot = Routines.SlotAt(_routine, Clock);
            if (slot == _slot && !onLoad)
            {
                return;
            }

            _slot = slot;
            _spotIndex = slot == null ? 0 : Mathf.Abs(seed) % slot.Spots.Count;
            if (slot == null)
            {
                Show(false);
                return;
            }

            if (onLoad)
            {
                // Already there when the scene opens: at home means indoors, otherwise standing at the spot.
                var spot = RoutineSpot.Find(slot.Spots[_spotIndex]);
                if (spot != null && NavMesh.SamplePosition(spot.PointFor(seed), out var hit, 3f, NavMesh.AllAreas))
                {
                    _agent.Warp(hit.position);
                    transform.rotation = Quaternion.Euler(0f, (seed * 47) % 360, 0f);
                }

                _arrived = true;
                _waitUntil = Time.time + Random.Range(0f, 6f);
                Show(slot.Activity != RoutineData.Home);
                return;
            }

            Show(true);
            GoTo(true);
        }

        private void GoTo(bool firstOfSlot)
        {
            var spot = RoutineSpot.Find(_slot.Spots[_spotIndex]);
            if (spot == null || !_agent.isOnNavMesh)
            {
                return;
            }

            // Working spots are the same point each time; wandering picks a new point within the spot.
            var point = spot.PointFor(_slot.Activity == RoutineData.Work || firstOfSlot ? seed : seed + Mathf.RoundToInt(Time.time));
            if (NavMesh.SamplePosition(point, out var hit, 3f, NavMesh.AllAreas))
            {
                _agent.SetDestination(hit.position);
                _arrived = false;
            }
        }

        private void Arrive()
        {
            _arrived = true;
            _agent.ResetPath();
            _waitUntil = Time.time + (_slot.Activity == RoutineData.Patrol ? Random.Range(2f, 5f) : Random.Range(5f, 14f));
            if (_slot.Activity == RoutineData.Home)
            {
                Show(false);
            }
        }

        /// <summary>Indoors: no body, no click target.</summary>
        private void Show(bool shown)
        {
            if (_shown == shown)
            {
                return;
            }

            _shown = shown;
            foreach (var renderer in GetComponentsInChildren<Renderer>(true).Where(r => lantern == null || !r.transform.IsChildOf(lantern.transform)))
            {
                renderer.enabled = shown;
            }

            foreach (var collider in GetComponents<Collider>())
            {
                collider.enabled = shown;
            }
        }
    }
}
