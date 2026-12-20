using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Unity.Art;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Crpg.Unity.World
{
    /// <summary>
    /// EE-3: a named townsperson living their day (<see cref="ScheduleData"/>): up at their door, at work at their post
    /// (where the scene put them: their shop, their door), a midday meal, the tavern or a walk at evening, home and asleep
    /// out of sight. The plan is plain C# (<see cref="DailyLife"/>, with the rain, the night and the story); this walks the
    /// figure there. Added to the scene's people when a scene loads; on load everyone starts where the hour puts them.
    /// Nothing changes during a fight, a conversation, a story scene or the Night Before. With no game running (the
    /// editor, scene tests without a party) everyone stays at their post.
    /// </summary>
    public sealed partial class NamedLife : MonoBehaviour
    {
        public const float GreetRange = 3.5f;

        /// <summary>FF-A: set when a townsperson sees the Mark.</summary>
        public const string MarkSeenFlag = "flag.mark-seen";

        private static readonly Dictionary<string, ScheduleData> NoSchedules = new Dictionary<string, ScheduleData>();

        private ScheduleData _schedule;
        private Vector3 _post;
        private Quaternion _postTurn;
        private NavMeshAgent _agent;
        private NavMeshObstacle _obstacle;
        private Light _lantern;
        private int _seed;
        private string _goingTo;
        private bool _walking;
        private bool _shown = true;
        private bool _greeted;
        private float _nextCheck;
        private float _checkedAt = -1f;
        private float _nextWander;

        public ScheduleData Schedule => _schedule;

        /// <summary>FF-2: who they are (null for a figure with a schedule but no person entry).</summary>
        public PersonData Person => _person;

        /// <summary>What they're doing now (null before the first check).</summary>
        public LifeStep Step { get; private set; }

        public bool IsShown => _shown;

        public bool IsWalking => _walking;

        /// <summary>The last thing said to the party (for tests).</summary>
        public string LastSaid { get; private set; }

        public Vector3 Post => _post;

        /// <summary>Forced rain for tests (null: the weather decides).</summary>
        public static bool? RainOverride { get; set; }

        /// <summary>Tests turn the lives off to keep people at their posts.</summary>
        public static bool Off { get; set; }

        private static long Clock => GameSession.PartyForScene()?.Clock.Minutes ?? RoutineWalker.NoClockMinutes;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach(scene);

        /// <summary>Gives each person in the scene with a schedule their day (once).</summary>
        public static int Attach(Scene scene)
        {
            var schedules = ContentSource.Registry?.OfType<ScheduleData>().ToDictionary(s => s.Person) ?? NoSchedules;
            if (schedules.Count == 0 || !scene.IsValid())
            {
                return 0;
            }

            var attached = 0;
            // FF-2: the named townsfolk of "Life" (once nameless extras) live their days too.
            foreach (var root in scene.GetRootGameObjects().Where(r => r.name == "People" || r.name == "Life"))
            {
                foreach (var person in root.GetComponentsInChildren<Interactable>(true))
                {
                    if (schedules.TryGetValue(person.gameObject.name, out var schedule) && person.GetComponent<NamedLife>() == null)
                    {
                        var life = person.gameObject.AddComponent<NamedLife>();
                        life._schedule = schedule;
                        life._person = PeopleBook.Find(person.gameObject.name);
                        attached++;
                    }
                }
            }

            return attached;
        }

        private void Start()
        {
            _post = transform.position;
            _postTurn = transform.rotation;
            _seed = Mathf.Abs(_schedule?.Id.GetHashCode() ?? 0);
            _obstacle = GetComponent<NavMeshObstacle>();
            Choose(true);
        }

        private void Update()
        {
            if (_schedule == null)
            {
                return;
            }

            if (Time.time >= _nextCheck || _checkedAt < LifeCadence.WokenAt)
            {
                _checkedAt = Time.time;
                _nextCheck = LifeCadence.Next(transform.position);
                // FF-2: a fight is the one busy time that still moves people: those near it go indoors.
                if (!Busy() || FightNear())
                {
                    Choose(false);
                }

                if (!Busy())
                {
                    Mingle();
                }
            }

            TickUse();
            WalkWhenUp();
            if (_walking && _agent != null && _agent.isOnNavMesh && !_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + 0.3f)
            {
                Arrive();
            }
            else if (!_walking && _shown && Step != null && Step.Spots.Count > 1 && Time.time >= _nextWander && !Busy())
            {
                // A walk on the green, a round of the camp: on to another of the slot's spots now and then.
                _nextWander = Time.time + Random.Range(12f, 25f);
                WalkTo(Step.Spots[Random.Range(0, Step.Spots.Count)]);
            }

            React();
        }

        // Busy() and the party leader are asked by every person every frame; scene searches are slow, so each is found
        // once a frame and shared.
        private static int _busyFrame = -1;
        private static bool _busy;
        private static int _leaderFrame = -1;
        private static Transform _leader;

        /// <summary>A fight, a conversation, a story scene, the Night Before: everyone stays as they are.</summary>
        private static bool Busy()
        {
            if (_busyFrame != Time.frameCount)
            {
                _busyFrame = Time.frameCount;
                _busy = FindBusy();
            }

            return _busy;
        }

        private static Transform Leader()
        {
            if (_leaderFrame != Time.frameCount)
            {
                _leaderFrame = Time.frameCount;
                var leader = FindAnyObjectByType<Crpg.Unity.Movement.PartyController>()?.Leader;
                _leader = leader != null ? leader.transform : null;
            }

            return _leader;
        }

        private static bool FindBusy()
        {
            if (Off || Crpg.Unity.Dialogue.DialogueController.IsAnyOpen || Story.Stage.PendingTravel != null || Story.Stage.FadeAmount > 0.01f)
            {
                return true;
            }

            var night = Story.NightBeforeDirector.Instance;
            if (night != null && night.Roster != null)
            {
                return true;
            }

            var combat = FindAnyObjectByType<CombatController>();
            return combat != null && combat.InCombat;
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

        /// <summary>Picks up what the hour asks; something new sends them off (or puts them there on load).</summary>
        private void Choose(bool onLoad)
        {
            var party = GameSession.PartyForScene();
            if (party == null || Off)
            {
                // No game running (the editor, scene tests without a party): everyone at their post, as built.
                return;
            }

            var context = new Crpg.Game.World.PeopleContext
            {
                Raining = Raining(), FlagSet = f => party != null && party.Flags.GetBool(f), FightNear = FightNear(),
                Events = TownStateDirector.EventsOn,
            };
            var step = SentHome(Crpg.Game.World.TownPeople.Now(_person, _schedule, Clock, context, PeopleBook.Settings));
            if (step == null)
            {
                return;
            }

            var changed = Step == null || Step.Spot != step.Spot || Step.Indoors != step.Indoors || Step.Activity != step.Activity;
            Step = step;
            SetLantern(step.Lantern);
            if (!changed && !onLoad)
            {
                return;
            }

            if (onLoad || !Visible())
            {
                // Out of the party's sight (or just arrived in the scene): they're simply there.
                Place(step.Spot);
                Show(!Hidden);
                return;
            }

            Show(true);
            WalkTo(step.Spot);
        }

        /// <summary>Near enough to the party to be watched walking.</summary>
        private bool Visible()
        {
            var leader = Leader();
            return leader != null && Vector3.Distance(leader.position, transform.position) < 30f;
        }

        /// <summary>FF-A: the place, or a free spot to use near it (a bench, the anvil).</summary>
        private Vector3 PointOf(string spotId) => CrowdPoint(spotId) ?? UsePoint(spotId, PlaceOf(spotId));

        private Vector3 PlaceOf(string spotId)
        {
            if (spotId == ScheduleData.Post)
            {
                return _post;
            }

            var spot = RoutineSpot.Find(spotId);
            if (spot == null)
            {
                return _post;
            }

            // Only somewhere the party can walk up to them: a point cut off from the post (an island of navmesh on a
            // table, a corner behind a cart) keeps them at their post instead.
            var point = spot.PointFor(_seed);
            if (NavMesh.SamplePosition(point, out var there, 3f, NavMesh.AllAreas) && NavMesh.SamplePosition(_post, out var home, 3f, NavMesh.AllAreas))
            {
                var path = new NavMeshPath();
                if (NavMesh.CalculatePath(home.position, there.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
                {
                    return point;
                }

                return _post;
            }

            return point;
        }

        private void Place(string spotId)
        {
            StopWalking();
            _walkAfter = null;
            var at = PointOf(spotId);
            if (at == _post)
            {
                spotId = ScheduleData.Post;
            }

            if (spotId != ScheduleData.Post && NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas))
            {
                at = hit.position + (Vector3.up * (_post.y - FeetHeight()));
            }

            transform.position = spotId == ScheduleData.Post ? _post : at;
            transform.rotation = spotId == ScheduleData.Post ? _postTurn : _faceYaw != null ? Quaternion.Euler(0f, _faceYaw.Value, 0f) : Quaternion.Euler(0f, (_seed * 47) % 360, 0f);
            _faceYaw = null;
            _goingTo = spotId;
            SettleIntoUse(true);
        }

        /// <summary>The ground under the post (the capsule's centre stands a metre up).</summary>
        private float FeetHeight() => NavMesh.SamplePosition(_post, out var hit, 3f, NavMesh.AllAreas) ? hit.position.y : _post.y - 1f;

        private void WalkTo(string spotId)
        {
            if (StandUpFirst(spotId))
            {
                return;
            }

            var at = PointOf(spotId);
            if (!NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas))
            {
                Place(spotId);
                Show(!Hidden);
                return;
            }

            if (_agent == null)
            {
                // People stand still with an obstacle; to walk they need an agent (and the figure its walk).
                if (!TryGetComponent(out _agent))
                {
                    _agent = gameObject.AddComponent<NavMeshAgent>();
                }

                _agent.enabled = false;
                _agent.speed = 1.3f;
                _agent.radius = 0.3f;
                _agent.height = 1.8f;
                _agent.baseOffset = _post.y - FeetHeight();
                _agent.avoidancePriority = 70 + (_seed % 20);
                // QB-7: they turn like a person (on the spot first when the way is behind them), never spin.
                Movement.TurnInPlace.Ensure(gameObject, Crpg.Game.Animation.TurnSettings.Townsfolk);
                var figure = transform.Find("Figure");
                if (figure != null && figure.GetComponent<FigureMotion>() == null && figure.GetComponent<FigureAnimator>() == null)
                {
                    figure.gameObject.AddComponent<FigureMotion>();
                }
            }

            if (_obstacle != null)
            {
                _obstacle.enabled = false;
            }

            _agent.enabled = true;
            if (!_agent.isOnNavMesh)
            {
                _agent.enabled = false;
                Place(spotId);
                Show(!Hidden);
                return;
            }

            _agent.SetDestination(hit.position);
            _goingTo = spotId;
            _walking = true;
        }

        private void Arrive()
        {
            StopWalking();
            if (_goingTo == ScheduleData.Post)
            {
                transform.rotation = _postTurn;
            }

            if (Hidden)
            {
                Show(false);
            }

            SettleIntoUse(false);
        }

        private void StopWalking()
        {
            _walking = false;
            if (_agent != null && _agent.enabled)
            {
                if (_agent.isOnNavMesh)
                {
                    _agent.ResetPath();
                }

                _agent.enabled = false;
            }

            if (_obstacle != null)
            {
                _obstacle.enabled = _shown;
            }
        }

        /// <summary>
        /// QB-10: a body coming out of hiding is posed before it's drawn. Its Animator culls while the body is hidden, so
        /// the first frame shown was the last pose it had, or the bind pose (arms out) for one never posed yet.
        /// </summary>
        private void PoseNow()
        {
            var animator = FigureAnimator();
            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null)
            {
                return;
            }

            var culling = animator.cullingMode;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Update(0f);
            animator.cullingMode = culling;
        }

        /// <summary>Indoors: no body, no click target.</summary>
        private void Show(bool shown)
        {
            if (_shown == shown)
            {
                return;
            }

            _shown = shown;
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                if (_lantern == null || !renderer.transform.IsChildOf(_lantern.transform))
                {
                    renderer.enabled = shown;
                }
            }

            foreach (var collider in GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = shown;
            }

            if (_obstacle != null)
            {
                _obstacle.enabled = shown && !_walking;
            }

            if (shown)
            {
                PoseNow();
            }

            if (!shown)
            {
                SetLantern(false);
                ReleaseUse();
            }
        }

        /// <summary>
        /// QA 0.1.10 H-14: the lantern's strength. It was 1.2, a hand's breadth from the carrier's coat (0.35 m out), so a
        /// pale robe under it lit far past white and bloomed (Father Tobin glowing as he spoke). The project's rule is no
        /// glow: the carrier may catch at most <see cref="LanternMaxOnCarrier"/> of light, which keeps a white robe under
        /// the bloom threshold (about 0.95 in the area looks).
        /// </summary>
        public const float LanternIntensity = 0.4f;

        public const float LanternRange = 4f;

        /// <summary>Held out ahead and to the side, at hip height, from the body's middle (its pivot is a metre up), in meters.</summary>
        public static readonly Vector3 LanternOffset = new Vector3(0.35f, -0.3f, 0.8f);

        /// <summary>
        /// The most light the lantern may put on its carrier: intensity over the squared distance from the light to the
        /// near side of the body (<see cref="CarrierHalfDepth"/> in from its middle). Tests hold the lantern to it.
        /// </summary>
        public const float LanternMaxOnCarrier = 1f;

        /// <summary>How far a body's front, back and sides are from its middle, for <see cref="LanternMaxOnCarrier"/>.</summary>
        public const float CarrierHalfDepth = 0.2f;

        /// <summary>The light the lantern puts on its carrier's nearest side (see <see cref="LanternMaxOnCarrier"/>).</summary>
        public static float LightOnCarrier(float intensity, Vector3 offsetFromMiddle)
        {
            var away = Mathf.Max(0.05f, new Vector2(offsetFromMiddle.x, offsetFromMiddle.z).magnitude - CarrierHalfDepth);
            return intensity / (away * away);
        }

        /// <summary>The lantern, or null before it's first lit (tests look at it).</summary>
        public Light Lantern => _lantern;

        /// <summary>
        /// Out at night: a small warm light in hand. QA 0.1.10 H-14: only out of doors in their own place. Someone with
        /// a Silverdell day put inside another scene (Father Tobin in the chapel, where the player wakes) is indoors there,
        /// whatever the hour; he carried his evening lantern through the wake-up talk until the next check put it out.
        /// </summary>
        private void SetLantern(bool on)
        {
            on &= _shown && AtHome();
            if (_lantern == null)
            {
                if (!on)
                {
                    return;
                }

                var go = new GameObject("Lantern (EE-3)");
                go.transform.SetParent(transform, false);
                // In meters from the body, whatever the body's own scale (a person's capsule is drawn in by 0.8).
                go.transform.position = transform.position + (transform.rotation * LanternOffset);
                _lantern = go.AddComponent<Light>();
                _lantern.type = LightType.Point;
                _lantern.range = LanternRange;
                _lantern.intensity = LanternIntensity;
                _lantern.color = new Color(1f, 0.72f, 0.4f);
                _lantern.shadows = LightShadows.None;
            }

            _lantern.enabled = on;
        }

        /// <summary>True in the scene their day is set in (or when no scene is given for them).</summary>
        private bool AtHome() =>
            _person == null || string.IsNullOrEmpty(_person.Scene) || string.Equals(_person.Scene, gameObject.scene.name, System.StringComparison.Ordinal);

        /// <summary>The party close by: they turn to it and say a word for the hour (or a wary one after a seen theft).</summary>
        private void React()
        {
            if (!_shown || _walking || _greeted || Busy())
            {
                return;
            }

            var leader = Leader();
            if (leader == null)
            {
                return;
            }

            var toParty = leader.position - transform.position;
            toParty.y = 0f;
            if (toParty.sqrMagnitude > GreetRange * GreetRange)
            {
                return;
            }

            _greeted = true;
            // PT-2 (item 7): the greeting turns them to the party smoothly (and the party to them), not in one snap.

            var reaction = DailyLife.ReactionTo(GameSession.PartyForScene(), gameObject.scene.name);
            var lines = DailyLife.LinesFor(reaction, Clock);
            // FF-2: who they are colours it: standing, what they remember, the Mark, the valley sold to Blackwood.
            var greeting = _person == null ? Crpg.Game.World.Greeting.Polite
                : Crpg.Game.World.PeopleReactions.GreetingFor(_person, GameSession.PartyForScene(), PeopleBook.Settings);
            Greeting = greeting;
            if (reaction == PartyReaction.Greet && greeting != Crpg.Game.World.Greeting.Polite)
            {
                lines = Crpg.Game.World.PeopleReactions.Lines(greeting);
                // FF-7: settings' words for the wary, and a person's own words for the deed they remember.
                if (greeting == Crpg.Game.World.Greeting.Wary && PeopleBook.Settings.WaryLines.Count > 0)
                {
                    lines = PeopleBook.Settings.WaryLines;
                }
                else if (greeting == Crpg.Game.World.Greeting.Warm || greeting == Crpg.Game.World.Greeting.Cold)
                {
                    lines = Crpg.Game.World.PeopleReactions.DeedLines(_person, GameSession.PartyForScene(), PeopleBook.Settings) ?? lines;
                }
            }

            LastSaid = lines[Mathf.Abs(_seed + (int)Time.time) % lines.Count];
            FindAnyObjectByType<AmbientBarks>()?.SayToParty(transform, LastSaid);
            if (greeting == Crpg.Game.World.Greeting.Fearful)
            {
                // FF-A: the Mark has been seen; the street talks of it from now on.
                GameSession.PartyForScene()?.Flags.Set(MarkSeenFlag, true);
                StepAwayFrom(leader.position);
            }
        }
    }
}
