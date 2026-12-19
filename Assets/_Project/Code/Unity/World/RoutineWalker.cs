using System.Collections.Generic;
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
        [SerializeField, Tooltip("DD-9: shown while the slot's task is carry or sweep (a loaf basket, a broom).")] private GameObject carried;

        private Animator _animator;
        private float _nextStrike;
        private float _nextCall;

        // EE-3: everyone out and about, for greetings in passing; the rain's stand-in slots, made once per slot.
        private static readonly List<RoutineWalker> Out = new List<RoutineWalker>();
        private readonly Dictionary<RoutineSlotData, RoutineSlotData> _rainSlots = new Dictionary<RoutineSlotData, RoutineSlotData>();
        private float _nextGreet;
        private float _nextHaggle;

        /// <summary>EE-3: forced rain for tests (null: the weather decides).</summary>
        public static bool? RainOverride { get; set; }

        /// <summary>EE-3: the last word said to someone passing in the street, and when (for tests).</summary>
        public string LastGreeting { get; private set; }

        /// <summary>EE-3: the last thing a shopper said at a stall (for tests).</summary>
        public string LastHaggle { get; private set; }

        private static readonly string[] Haggles = { "How much for that?", "Two coppers? For that?", "I'll take three.", "Is it fresh?", "Put it by for me." };

        private void OnEnable() => Out.Add(this);

        private void OnDisable()
        {
            Out.Remove(this);
            CrowdPlaces.Release(this);
        }

        // QB-7: a place of their own at a gathering (the Lucky Strike), or home when it was full; the way to face there.
        private bool _crowdHome;
        private float? _crowdYaw;
        private float? _faceYaw;
        private bool _inCrowd;
        private float _nextNeighbourCheck;
        private bool _hasNeighbour;

        /// <summary>
        /// QB-7: at a gathering place, a patch of floor of their own (they stand: the named townsfolk take the seats), or
        /// home when it and its overflow are full. Null elsewhere (a point within the spot, as before).
        /// </summary>
        private Vector3? CrowdPoint(string spotId)
        {
            _crowdHome = false;
            _inCrowd = false;
            _crowdYaw = null;
            CrowdPlaces.Release(this);
            var place = CrowdPlaces.Claim(this, spotId, seed, wantsSeat: false);
            if (place == null)
            {
                return null;
            }

            _crowdHome = place.Value.Home;
            _inCrowd = !place.Value.Home;
            _crowdYaw = place.Value.Yaw;
            return place.Value.Point;
        }

        private static bool Raining()
        {
            if (RainOverride.HasValue)
            {
                return RainOverride.Value;
            }

            var weather = FindAnyObjectByType<WeatherDirector>();
            return weather != null && weather.Showing == Crpg.Game.World.WeatherKind.Rain;
        }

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

        public GameObject Carried { get => carried; set => carried = value; }

        /// <summary>DD-9: the task being done now (null: none, or walking to it).</summary>
        public string DoingTask => _shown && _slot != null && (_arrived || _slot.Task == "carry") ? _slot.Task : null;

        /// <summary>DD-9: the last thing this person cried out (for tests).</summary>
        public string LastCall { get; private set; }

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
            // QB-7: they turn like a person (on the spot first when the way is behind them), never spin.
            Movement.TurnInPlace.Ensure(gameObject, Crpg.Game.Animation.TurnSettings.Townsfolk);
            _animator = GetComponentInChildren<Animator>();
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
                _nextCheck = LifeCadence.Next(transform.position);
                Choose(false);
                if (lantern != null)
                {
                    lantern.SetActive(_shown && _slot != null && _slot.Lantern && TimeOfDay.LampsLit(Clock));
                }

                if (carried != null)
                {
                    carried.SetActive(_shown && _slot != null && (_slot.Task == "carry" || _slot.Task == "sweep"));
                }
            }

            DoTask();
            if (_faceYaw != null && _arrived && !Crpg.Unity.Dialogue.ConversationFacing.IsTurning(transform))
            {
                // QB-7: standing in a gathering they turn to a neighbour or the room, smoothly.
                var yaw = Crpg.Game.Movement.Facing.Step(transform.eulerAngles.y, _faceYaw.Value, Time.deltaTime);
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                if (Mathf.Abs(Crpg.Game.Movement.Facing.Delta(yaw, _faceYaw.Value)) <= Crpg.Game.Movement.Facing.Settled)
                {
                    _faceYaw = null;
                }
            }

            Greet();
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

        /// <summary>EE-3: two townsfolk passing in the street exchange a word (heard when the party is near).</summary>
        private void Greet()
        {
            if (!_shown || Time.time < _nextGreet || _agent == null || !_agent.hasPath)
            {
                return;
            }

            foreach (var other in Out)
            {
                if (other == this || !other._shown || (other.transform.position - transform.position).sqrMagnitude > 2.2f * 2.2f)
                {
                    continue;
                }

                _nextGreet = Time.time + Random.Range(35f, 60f);
                other._nextGreet = _nextGreet;
                var lines = DailyLife.PassingLines(Clock);
                LastGreeting = lines[Random.Range(0, lines.Count)];
                SayIfHeard(LastGreeting);
                return;
            }
        }

        private void SayIfHeard(string line)
        {
            var leader = FindAnyObjectByType<Crpg.Unity.Movement.PartyController>()?.Leader;
            if (leader != null && Vector3.Distance(leader.transform.position, transform.position) <= AmbientBarks.HearingRange)
            {
                FindAnyObjectByType<AmbientBarks>()?.Say(transform, line);
            }
        }

        /// <summary>DD-9: the visible part of the job, done while at the spot.</summary>
        private void DoTask()
        {
            var task = DoingTask;
            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                SetBool(Crpg.Unity.Art.HumanoidAnimatorParameters.Kneel, task == "kneel");
                // QB-7: in a crowd only someone with a neighbour to talk to talks (not a whole room gesturing at nobody).
                SetBool(Crpg.Unity.Art.HumanoidAnimatorParameters.Talk, (task == "talk" && (!_inCrowd || HasNeighbour())) || task == "buy" || (task == "call" && Time.time < _nextCall - 6f));
            }

            // EE-3: a shopper at a stall faces the nearest seller and haggles now and then.
            // Playtest #3: not while the hero is talking (it would snap a shopper spoken to back to the stall).
            if (task == "buy" && Time.time >= _nextHaggle && !Crpg.Unity.Dialogue.DialogueController.IsAnyOpen)
            {
                _nextHaggle = Time.time + Random.Range(10f, 20f);
                var seller = Out.Where(o => o != this && o._shown && o.DoingTask == "call")
                    .OrderBy(o => (o.transform.position - transform.position).sqrMagnitude).FirstOrDefault();
                if (seller != null && (seller.transform.position - transform.position).sqrMagnitude < 6f * 6f)
                {
                    var look = seller.transform.position - transform.position;
                    look.y = 0f;
                    if (look.sqrMagnitude > 0.01f)
                    {
                        transform.rotation = Quaternion.LookRotation(look);
                    }

                    LastHaggle = Haggles[Random.Range(0, Haggles.Length)];
                    SayIfHeard(LastHaggle);
                }
            }

            if (task == "hammer" && Time.time >= _nextStrike)
            {
                // No smithing clip in the project: an in-place overhead strike stands in, with the ring of metal.
                _nextStrike = Time.time + Random.Range(1.6f, 2.4f);
                if (_animator != null && HasParameter(Crpg.Unity.Art.HumanoidAnimatorParameters.AttackGreat))
                {
                    _animator.SetTrigger(Crpg.Unity.Art.HumanoidAnimatorParameters.AttackGreat);
                }

                Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.WeaponHit, transform.position, 0.35f);
            }

            if (task == "call" && Time.time >= _nextCall && _slot.Calls.Count > 0)
            {
                _nextCall = Time.time + Random.Range(14f, 26f);
                LastCall = _slot.Calls[Random.Range(0, _slot.Calls.Count)];
                var party = FindAnyObjectByType<Crpg.Unity.Movement.PartyController>()?.Leader;
                if (party != null && Vector3.Distance(party.transform.position, transform.position) <= AmbientBarks.HearingRange * 1.5f)
                {
                    FindAnyObjectByType<AmbientBarks>()?.Say(transform, LastCall);
                }
            }
        }

        /// <summary>QB-7: someone (a walker or a townsperson) stands within a couple of paces; looked at once a second.</summary>
        private bool HasNeighbour()
        {
            if (Time.time < _nextNeighbourCheck)
            {
                return _hasNeighbour;
            }

            _nextNeighbourCheck = Time.time + 1f;
            var here = transform.position;
            _hasNeighbour = Out.Exists(o => o != this && o._shown && (o.transform.position - here).sqrMagnitude < 2.2f * 2.2f)
                || NamedLife.Everyone.Any(n => n != null && n.IsShown && (n.transform.position - here).sqrMagnitude < 2.2f * 2.2f);
            return _hasNeighbour;
        }

        private void SetBool(string name, bool on)
        {
            if (HasParameter(name) && _animator.GetBool(name) != on)
            {
                _animator.SetBool(name, on);
            }
        }

        private bool HasParameter(string name) => _animator != null && System.Array.Exists(_animator.parameters, p => p.name == name);

        /// <summary>Picks up the slot for the hour; a new slot sends the person off (or puts them there on load).</summary>
        private void Choose(bool onLoad)
        {
            var slot = Routines.SlotAt(_routine, Clock);
            if (slot != null && Raining())
            {
                // EE-3: wanderers go in out of the rain (to the slot's shelter, or home); work goes on.
                if (!_rainSlots.TryGetValue(slot, out var dry))
                {
                    dry = DailyLife.RoutineInRain(slot);
                    _rainSlots[slot] = dry;
                }

                slot = dry;
            }

            if (slot == _slot && !onLoad)
            {
                return;
            }

            _slot = slot;
            _spotIndex = slot == null ? 0 : Mathf.Abs(seed) % slot.Spots.Count;
            if (slot == null)
            {
                CrowdPlaces.Release(this);
                Show(false);
                return;
            }

            if (onLoad)
            {
                // Already there when the scene opens: at home means indoors, otherwise standing at the spot.
                var spot = RoutineSpot.Find(slot.Spots[_spotIndex]);
                var crowd = slot.Activity != RoutineData.Home ? CrowdPoint(slot.Spots[_spotIndex]) : null;
                if (spot != null && NavMesh.SamplePosition(crowd ?? spot.PointFor(seed), out var hit, 3f, NavMesh.AllAreas))
                {
                    _agent.Warp(hit.position);
                    transform.rotation = Quaternion.Euler(0f, _crowdYaw ?? (seed * 47) % 360, 0f);
                }

                _arrived = true;
                _waitUntil = Time.time + Random.Range(0f, 6f);
                Show(slot.Activity != RoutineData.Home && !_crowdHome);
                return;
            }

            Show(true);
            // EE-3: children at play run.
            _agent.speed = slot.Task == "play" ? walkSpeed * 2f : walkSpeed;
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
            var point = CrowdPoint(_slot.Spots[_spotIndex]) ?? spot.PointFor(_slot.Activity == RoutineData.Work || firstOfSlot ? seed : seed + Mathf.RoundToInt(Time.time));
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
            _faceYaw = _crowdYaw;
            _waitUntil = Time.time + (_slot.Task == "play" ? Random.Range(0.5f, 2f)
                : _slot.Activity == RoutineData.Patrol || _slot.Task == "sweep" ? Random.Range(2f, 5f) : Random.Range(5f, 14f));
            if (_slot.Activity == RoutineData.Home || _crowdHome)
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
