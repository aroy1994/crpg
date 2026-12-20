using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Exploration;
using Crpg.Game.Movement;
using Crpg.Game.Sneaking;
using Crpg.Rules.Checks;
using Crpg.Rules.Statistics;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using Crpg.Unity.World;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.Exploration
{
    /// <summary>
    /// GG-0: the watchers outside a fight. Every enemy figure and every townsperson near the party looks about a few
    /// times a second (spread out); what it senses of each party figure (<see cref="Senses"/>) becomes a sign by the
    /// Stealth rules (<see cref="StealthChecks"/>), and the strongest sign moves its awareness (<see cref="Watcher"/>).
    /// A watcher turns toward what it heard, says a line and makes a soft sound as it changes; an enemy that becomes
    /// alert starts the fight (the combat controller asks <see cref="Spotted"/>). The logic lives in the plain C#
    /// classes; this only gathers positions, light, ground and weather.
    /// </summary>
    public sealed class WatchDirector : MonoBehaviour
    {
        private readonly Dictionary<Object, Entry> _watchers = new Dictionary<Object, Entry>();
        private readonly StealthChecks _checks = new StealthChecks();
        private CombatController _combat;
        private ExplorationController _exploration;
        private StealthSettingsData _settings;
        private StatisticValue _townsfolkPerception;

        // QB-13: the party gathered each frame, kept so exploring makes no garbage here.
        private readonly List<CombatantView> _party = new List<CombatantView>();

        public static WatchDirector Instance { get; private set; }

        /// <summary>Tests: what the party is doing as it moves (null: from its speed and activities).</summary>
        public static Gait? GaitOverride { get; set; }

        /// <summary>A watcher's state changed (the watcher object: a CombatantView or a NamedLife, old, new).</summary>
        public event System.Action<Object, AlertState, AlertState> Changed;

        private sealed class Entry
        {
            public Watcher Watcher;
            public float NextLook;
            public Object Who;

            /// <summary>The party figure it last spotted (whom it calls out).</summary>
            public CombatantView Spotted;

            /// <summary>Where an enemy figure stood before it went to look (it goes back when it gives up).</summary>
            public Vector3? Post;

            public Quaternion PostTurn;

            /// <summary>GG-2: what its routine has it doing now, and whether it is asleep.</summary>
            public RoutineActivity Activity;

            public bool Asleep;

            /// <summary>Woken this night: it stays up until its routine changes.</summary>
            public bool Woken;

            public int PatrolLeg;
        }

        /// <summary>GG-2: whether a figure is asleep (the awareness marks show it).</summary>
        public bool IsAsleep(Object who) => who != null && _watchers.TryGetValue(who, out var entry) && entry.Asleep;

        /// <summary>GG-2: what a figure's routine has it doing.</summary>
        public RoutineActivity ActivityOf(Object who) => who != null && _watchers.TryGetValue(who, out var entry) ? entry.Activity : RoutineActivity.Stand;

        /// <summary>Tests: run every routine now rather than on its own timer.</summary>
        public void RoutinesNow()
        {
            _nextRoutine = 0f;
            Routines();
        }

        private float _nextRoutine;

        /// <summary>
        /// GG-2: moves each encounter's figures through its day (patrols, meals at the fire, a watch and sleep at night),
        /// by the party's clock. Only unaware figures keep their routine; a figure that is looking about does that.
        /// </summary>
        private void Routines()
        {
            if (Time.time < _nextRoutine)
            {
                return;
            }

            _nextRoutine = Time.time + 1f;
            var hour = _exploration.Party != null ? TimeOfDay.HourOfDay(_exploration.Party.Clock.Minutes) : 12.0;
            var feetPerUnit = _exploration.FeetPerUnit;
            foreach (var marker in FindObjectsByType<EncounterMarker>(FindObjectsSortMode.None))
            {
                if (marker.Dormant || !ContentSource.Registry.TryGet<EncounterData>(marker.EncounterId, out var data) || data.Routine == null)
                {
                    continue;
                }

                var figures = marker.GetComponentsInChildren<CombatantView>().Where(v => v.Combatant != null && v.Combatant.CanFight).ToList();
                for (var i = 0; i < figures.Count; i++)
                {
                    var view = figures[i];
                    var entry = Get(view);
                    var activity = EncounterRoutines.At(data.Routine, i, hour);
                    if (activity != entry.Activity)
                    {
                        entry.Woken = false;
                        entry.PatrolLeg = 0;
                    }

                    entry.Activity = activity;
                    var asleep = activity == RoutineActivity.Sleep && !entry.Woken && entry.Watcher.State == AlertState.Unaware;
                    if (asleep != entry.Asleep)
                    {
                        entry.Asleep = asleep;
                        _checks.Forget(view);
                    }

                    if (entry.Watcher.State != AlertState.Unaware || !view.Agent.isActiveAndEnabled || !view.Agent.isOnNavMesh)
                    {
                        continue;
                    }

                    var to = RoutineSpot(marker, data.Routine, entry, i, figures.Count, view);
                    if (to.HasValue && NavMesh.SamplePosition(to.Value, out var hit, 2f, NavMesh.AllAreas)
                        && (!view.Agent.hasPath || (view.Agent.destination - hit.position).sqrMagnitude > 0.5f))
                    {
                        if (activity == RoutineActivity.Patrol && (view.transform.position - hit.position).sqrMagnitude < 1f)
                        {
                            entry.PatrolLeg++;
                            continue;
                        }

                        view.Agent.SetDestination(hit.position);
                    }
                }
            }
        }

        private static Vector3 MarkerPoint(EncounterMarker marker, float[] offset) =>
            marker.transform.TransformPoint(new Vector3(offset[0], 0f, offset[1]));

        private static Vector3? RoutineSpot(EncounterMarker marker, EncounterRoutineData routine, Entry entry, int index, int count, CombatantView view)
        {
            if (!entry.Post.HasValue)
            {
                entry.Post = view.transform.position;
                entry.PostTurn = view.transform.rotation;
            }

            switch (entry.Activity)
            {
                case RoutineActivity.Patrol:
                    return MarkerPoint(marker, routine.Patrol[entry.PatrolLeg % routine.Patrol.Count]);
                case RoutineActivity.Eat:
                case RoutineActivity.Sleep:
                    if (routine.Fire == null)
                    {
                        return entry.Post;
                    }

                    // Round the fire, each in its own place.
                    var angle = (index * 2f * Mathf.PI) / Mathf.Max(1, count);
                    var ring = entry.Activity == RoutineActivity.Sleep ? 2.2f : 1.5f;
                    return MarkerPoint(marker, routine.Fire) + new Vector3(Mathf.Cos(angle) * ring, 0f, Mathf.Sin(angle) * ring);
                case RoutineActivity.Wander:
                    if (view.Agent.hasPath && view.Agent.remainingDistance > 0.3f)
                    {
                        return null;
                    }

                    var drift = Random.insideUnitCircle * routine.WanderMetres;
                    return entry.Post.Value + new Vector3(drift.x, 0f, drift.y);
                default:
                    return entry.Post;
            }
        }

        public StealthSettingsData Settings => _settings ??= StealthRules.Settings(ContentSource.Registry);

        public static WatchDirector Ensure(GameObject host)
        {
            if (host.GetComponent<SensesDebugOverlay>() == null)
            {
                host.AddComponent<SensesDebugOverlay>();
            }

            if (host.GetComponent<Crpg.Unity.Story.StealthStoryDirector>() == null)
            {
                host.AddComponent<Crpg.Unity.Story.StealthStoryDirector>(); // GG-4
            }

            return host.GetComponent<WatchDirector>() ?? host.AddComponent<WatchDirector>();
        }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>A watcher's awareness (Unaware for anything not watching).</summary>
        public AlertState StateOf(Object who) => who != null && _watchers.TryGetValue(who, out var entry) ? entry.Watcher.State : AlertState.Unaware;

        /// <summary>The watcher behind a figure, made on first ask (tests, the overlay, sleepers).</summary>
        public Watcher WatcherOf(Object who) => Get(who).Watcher;

        /// <summary>For the combat controller: the enemy has seen this party member and is alert.</summary>
        public bool Spotted(CombatantView enemy, CombatantView member)
        {
            return enemy != null && _watchers.TryGetValue(enemy, out var entry) && entry.Watcher.State == AlertState.Alert;
        }

        /// <summary>
        /// A fight is over: the survivors who were alert, and every watcher within earshot of it, heard it and come to
        /// look (searching, with the fight as their clue). The rolls start afresh.
        /// </summary>
        public void FightOver()
        {
            _checks.Clear();
            _exploration ??= ExplorationController.Instance;
            _combat ??= FindAnyObjectByType<CombatController>();
            var leader = _exploration != null ? _exploration.PartyViews.FirstOrDefault(v => v != null && v.gameObject.activeInHierarchy) : null;
            if (leader == null || _combat == null)
            {
                return;
            }

            var reach = (float)Settings.FightHeardFeet / _exploration.FeetPerUnit;
            var clue = Feet(leader.transform.position);
            foreach (var entry in _watchers.Values.ToList())
            {
                var who = entry.Who as Component;
                if (who == null || !who.gameObject.activeInHierarchy || (entry.Who is CombatantView view && (view.Combatant == null || !view.Combatant.CanFight)))
                {
                    continue;
                }

                if (entry.Watcher.State == AlertState.Alert || (who.transform.position - leader.transform.position).sqrMagnitude <= reach * reach)
                {
                    entry.Watcher.Force(AlertState.Searching, Time.time, clue);
                }
            }
        }

        /// <summary>
        /// GG-3: whether <paramref name="eyes"/> can see what happens at <paramref name="at"/> right now by the GG-0 senses
        /// (in its view, near enough for the light and weather, in line of sight). No roll: seeing it is one thing,
        /// noticing a careful hand is the Thievery check's business.
        /// </summary>
        public bool CanSee(Transform eyes, Vector3 at)
        {
            _combat ??= FindAnyObjectByType<CombatController>();
            _exploration ??= ExplorationController.Instance;
            if (eyes == null || _combat == null || _exploration == null)
            {
                return false;
            }

            var entry = Get(eyes.GetComponent<CombatantView>() as Object ?? eyes.GetComponentInParent<NamedLife>() as Object ?? eyes);
            var input = new SenseInput
            {
                Watcher = Feet(eyes.position),
                FacingX = eyes.forward.x,
                FacingZ = eyes.forward.z,
                Wary = entry.Watcher.Wary(Time.time),
                Vision = Vision.Normal,
                Figure = Feet(at),
                FigureLight = _exploration.LightAt(at),
                LineOfSight = true, // the caller has checked the line (walls and stalls)
                Gait = Gait.Still,
                StepScale = 1f,
                Weather = Crpg.Game.World.WeatherRules.Now(_exploration.Party, UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, Crpg.Game.World.WeatherRules.Settings(ContentSource.Registry)),
                Sheltered = Sheltered(eyes.position),
            };
            return Senses.Sense(input, Settings) == Sensed.Seen;
        }

        /// <summary>
        /// GG-3: who sees a theft at <paramref name="at"/>: of those near with a clear line, the nearest who can see the
        /// spot and, for a small thing (Palm an Object: light Bulk or less), whose Perception DC the thief's Thievery
        /// check doesn't beat. A bigger thing can't be hidden from anyone who sees it taken.
        /// </summary>
        public Transform TheftWitness(Vector3 at, float radius, Transform thief, StatisticValue thievery, bool small)
        {
            var dc = 10 + Settings.TownsfolkPerception;
            bool? palmed = null;
            foreach (var candidate in Crpg.Unity.World.TheftWatch.Candidates(at, radius, thief))
            {
                if (!CanSee(candidate, at))
                {
                    continue;
                }

                if (!small || thievery == null)
                {
                    return candidate;
                }

                // One Palm an Object check, compared with every onlooker's Perception DC (townsfolk all share one).
                palmed ??= Crpg.Rules.Checks.Check.Resolve(_exploration.Roller.Roll(20), thievery.Breakdown.Applied.ToList(), dc).Degree.IsSuccess();
                if (!palmed.Value)
                {
                    return candidate;
                }
            }

            return null;
        }

        /// <summary>GG-3: the Perception DCs of everyone who can see <paramref name="at"/> now, but <paramref name="except"/>.</summary>
        public List<int> OnlookerDcs(Vector3 at, float radius, Transform thief, Transform except) =>
            Crpg.Unity.World.TheftWatch.Candidates(at, radius, thief).Where(c => c != except && CanSee(c, at)).Select(_ => 10 + Settings.TownsfolkPerception).ToList();

        /// <summary>Everyone back to unaware (a fight ended, a new area).</summary>
        public void ResetAll()
        {
            foreach (var entry in _watchers.Values)
            {
                entry.Watcher.Reset();
            }

            _checks.Clear();
        }

        private Entry Get(Object who)
        {
            if (!_watchers.TryGetValue(who, out var entry))
            {
                entry = new Entry { Watcher = new Watcher(Settings), Who = who, NextLook = Time.time + Random.Range(0f, (float)Settings.LookSeconds) };
                var captured = entry;
                entry.Watcher.Changed += (from, to) => OnChanged(captured, from, to);
                _watchers[who] = entry;
            }

            return entry;
        }

        private void Update()
        {
            _combat ??= FindAnyObjectByType<CombatController>();
            _exploration ??= ExplorationController.Instance;
            if (_combat == null || _exploration == null || _combat.InCombat)
            {
                return;
            }

            var party = _party;
            party.Clear();
            foreach (var v in _exploration.PartyViews)
            {
                if (v != null && v.Combatant != null && v.gameObject.activeInHierarchy && !v.Combatant.Creature.IsDead)
                {
                    party.Add(v);
                }
            }

            if (party.Count == 0)
            {
                return;
            }

            Routines();
            var now = Time.time;
            foreach (var enemy in _combat.Views)
            {
                if (enemy == null || enemy.Side != CombatSide.Enemies || enemy.Combatant == null || !enemy.gameObject.activeInHierarchy || !enemy.Combatant.CanFight)
                {
                    continue;
                }

                var entry = Get(enemy);
                if (now < entry.NextLook)
                {
                    continue;
                }

                entry.NextLook = now + ((float)Settings.LookSeconds * Random.Range(0.85f, 1.15f));
                Look(entry, enemy.transform, _exploration.VisionOf(enemy), enemy.Combatant.Creature.GetStatistic(StandardStatistics.Perception), party, now);
            }

            var reach = (float)Settings.TownsfolkWatchFeet / _exploration.FeetPerUnit;
            var leader = party[0].transform.position;
            var sneaking = SneakMode.On || AnySneaking(party);
            foreach (var person in NamedLife.Everyone)
            {
                if (person == null || !person.isActiveAndEnabled || !person.IsShown || (person.transform.position - leader).sqrMagnitude > reach * reach)
                {
                    continue;
                }

                var entry = Get(person);
                if (now < entry.NextLook)
                {
                    continue;
                }

                entry.NextLook = now + ((float)Settings.LookSeconds * 2f * Random.Range(0.85f, 1.15f));
                if (!StealthRules.TownsfolkWatch(sneaking, person.Person?.Id, Settings))
                {
                    // H-16: nobody is hiding, so there's nothing to notice; anything they were wondering about fades.
                    entry.Watcher.Look(now, Sign.None, null);
                    continue;
                }

                _townsfolkPerception ??= StealthChecks.Flat(StandardStatistics.Perception, Settings.TownsfolkPerception);
                Look(entry, person.transform, Vision.Normal, _townsfolkPerception, party, now);
            }
        }

        private bool AnySneaking(List<CombatantView> party)
        {
            foreach (var f in party)
            {
                if (GaitOf(f, _exploration.MemberOf(f)) == Gait.Sneak)
                {
                    return true;
                }
            }

            return false;
        }

        private void Look(Entry entry, Transform eyes, Vision vision, StatisticValue perception, List<CombatantView> party, double now)
        {
            var best = Sign.None;
            CombatantView bestFigure = null;
            var weather = Crpg.Game.World.WeatherRules.Now(_exploration.Party, UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, Crpg.Game.World.WeatherRules.Settings(ContentSource.Registry));
            var sheltered = Sheltered(eyes.position);
            if (entry.Asleep)
            {
                // GG-2: a sleeper only hears; if a sound wakes it, it gets up wondering what it heard.
                foreach (var figure in party)
                {
                    var input = InputFor(entry, eyes, vision, figure, weather, sheltered, now);
                    if (_checks.Wakes(entry.Who, figure, input, Settings, perception, figure.Combatant.Creature.GetStatistic(Stealth.StealthId), StepOf(figure), _exploration.Roller))
                    {
                        entry.Asleep = false;
                        entry.Woken = true;
                        _checks.Forget(entry.Who);
                        entry.Watcher.Look(now, Sign.Heard, Feet(figure.transform.position));
                        break;
                    }
                }

                return;
            }

            foreach (var figure in party)
            {
                var input = InputFor(entry, eyes, vision, figure, weather, sheltered, now);
                var stealth = figure.Combatant.Creature.GetStatistic(Stealth.StealthId);
                var sign = _checks.Judge(entry.Who, figure, input, Settings, perception, stealth, StepOf(figure), _exploration.Roller);
                if (sign > best)
                {
                    best = sign;
                    bestFigure = figure;
                }
            }

            if (best == Sign.Spotted)
            {
                entry.Spotted = bestFigure;
            }

            entry.Watcher.Look(now, best, bestFigure != null ? Feet(bestFigure.transform.position) : (GroundPoint?)null);
            if (entry.Watcher.State == AlertState.Suspicious)
            {
                TurnToward(eyes, entry.Watcher.Clue);
            }
            else if (entry.Watcher.State == AlertState.Searching)
            {
                TurnToward(eyes, entry.Watcher.Clue);
                GoLook(entry);
            }
        }

        private SenseInput InputFor(Entry entry, Transform eyes, Vision vision, CombatantView figure, Crpg.Game.World.WeatherKind weather, bool sheltered, double now)
        {
            var at = figure.transform.position;
            var area = _exploration.AreaAt(at);
            var member = _exploration.MemberOf(figure);
            var creature = figure.Combatant.Creature;
            var armor = (creature as Crpg.Rules.Creatures.Character)?.Armor?.ProficiencyKey;
            return new SenseInput
            {
                Watcher = Feet(eyes.position),
                FacingX = eyes.forward.x,
                FacingZ = eyes.forward.z,
                Wary = entry.Watcher.Wary(now),
                Vision = vision,
                Figure = Feet(at),
                FigureLight = _exploration.LightAt(at),
                LineOfSight = _combat.Terrain.HasLineOfSight(_combat.Terrain.ToFeet(eyes.position), _combat.Terrain.ToFeet(at)),
                Surface = SurfacePatch.At(at) ?? Crpg.Game.Audio.Footsteps.SurfaceOf(area),
                Gait = GaitOf(figure, member),
                StepScale = Crpg.Game.Audio.Footsteps.GearScale(creature.Size, armor),
                Weather = weather,
                Sheltered = sheltered,
            };
        }

        /// <summary>Sneaking, running, walking or standing still: from the sneak mode and Avoid Notice, else from its speed.</summary>
        private Gait GaitOf(CombatantView figure, Crpg.Game.Party.PartyMember member)
        {
            if (GaitOverride.HasValue)
            {
                return GaitOverride.Value;
            }

            if (member != null)
            {
                var activity = ExplorationActivities.Effective(member);
                if (activity == ExplorationActivity.AvoidNotice || activity == ExplorationActivity.FollowTheExpert)
                {
                    return Gait.Sneak;
                }
            }

            var agent = figure.GetComponent<NavMeshAgent>();
            var speed = agent != null && agent.isActiveAndEnabled ? agent.velocity.magnitude : 0f;
            return speed < 0.15f ? Gait.Still : speed > Crpg.Game.Audio.Footsteps.RunAbove ? Gait.Run : Gait.Walk;
        }

        /// <summary>How far this party figure's steps carry right now, in feet (the debug overlay).</summary>
        public float HearingFeetOf(CombatantView figure)
        {
            if (_exploration == null || _combat == null || figure == null || figure.Combatant == null)
            {
                return 0f;
            }

            var weather = Crpg.Game.World.WeatherRules.Now(_exploration.Party, UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, Crpg.Game.World.WeatherRules.Settings(ContentSource.Registry));
            var input = InputFor(Get(figure), figure.transform, Vision.Normal, figure, weather, Sheltered(figure.transform.position), Time.time);
            return (float)Senses.HearingRange(input, Settings);
        }

        /// <summary>Which stretch of sneaking the figure is on: a new roll each time it has moved about one Sneak (half its Speed).</summary>
        private int StepOf(CombatantView figure)
        {
            var feet = Feet(figure.transform.position);
            var stride = Mathf.Max(5f, figure.Combatant.Creature.Speed / 2f);
            return Mathf.FloorToInt(feet.X / stride) * 7919 + Mathf.FloorToInt(feet.Z / stride);
        }

        private bool Sheltered(Vector3 at)
        {
            var area = _exploration.AreaAt(at);
            return (area != null && Crpg.Game.World.CombatWorld.Settings(ContentSource.Registry).ShelteredAreas.Contains(area.Id)) || HomeInterior.At(at) != null;
        }

        private GroundPoint Feet(Vector3 at) => _combat.Terrain.ToFeet(at);

        /// <summary>A world point in the rules' feet (tests).</summary>
        public GroundPoint FeetAt(Vector3 at) => Feet(at);

        private void TurnToward(Transform eyes, GroundPoint? clue)
        {
            if (!clue.HasValue)
            {
                return;
            }

            var target = _combat.Terrain.ToWorld(clue.Value);
            var flat = new Vector3(target.x - eyes.position.x, 0f, target.z - eyes.position.z);
            if (flat.sqrMagnitude > 0.01f)
            {
                eyes.rotation = Quaternion.RotateTowards(eyes.rotation, Quaternion.LookRotation(flat), 360f * (float)Settings.LookSeconds);
            }
        }

        /// <summary>GG-2: an enemy figure that is searching walks toward its clue (stopping a little short).</summary>
        private void GoLook(Entry entry)
        {
            if (!(entry.Who is CombatantView view) || !entry.Watcher.Clue.HasValue || !view.Agent.isActiveAndEnabled || !view.Agent.isOnNavMesh)
            {
                return;
            }

            if (!entry.Post.HasValue)
            {
                entry.Post = view.transform.position;
                entry.PostTurn = view.transform.rotation;
            }

            var target = _combat.Terrain.ToWorld(entry.Watcher.Clue.Value);
            var away = view.transform.position - target;
            away.y = 0f;
            var stop = target + (away.sqrMagnitude > 0.01f ? away.normalized * 1.2f : Vector3.zero);
            if (!view.Agent.hasPath || (view.Agent.destination - stop).sqrMagnitude > 1f)
            {
                view.Agent.SetDestination(stop);
            }
        }

        /// <summary>GG-2: a figure that gave up its search walks back to where it stood.</summary>
        private static void GoBack(Entry entry)
        {
            // A figure with a routine picks it up again on the next routine pass; the rest go back to where they stood.
            if (entry.Who is CombatantView view && entry.Post.HasValue && entry.Activity == RoutineActivity.Stand && view.Agent.isActiveAndEnabled && view.Agent.isOnNavMesh)
            {
                view.Agent.SetDestination(entry.Post.Value);
            }
        }

        private void OnChanged(Entry entry, AlertState from, AlertState to)
        {
            Changed?.Invoke(entry.Who, from, to);
            if (to == AlertState.Unaware && from == AlertState.Searching)
            {
                GoBack(entry);
            }

            var speaker = (entry.Who as Component)?.transform;
            if (speaker == null)
            {
                return;
            }

            var lines = to == AlertState.Suspicious ? Settings.SuspiciousLines
                : to == AlertState.Searching ? Settings.SearchingLines
                : to == AlertState.Alert ? Settings.AlertLines
                : from == AlertState.Searching ? Settings.GiveUpLines
                : null;
            if (lines != null && lines.Count > 0)
            {
                AmbientBarks.SayOver(speaker, lines[Random.Range(0, lines.Count)]);
            }

            // GG-1: a figure that starts searching or is alerted calls out; its fellows nearby hear it.
            if (to >= AlertState.Searching && entry.Who is CombatantView caller)
            {
                CallFriends(caller, entry.Watcher.Clue);
            }

            var cue = to == AlertState.Alert ? Settings.AlertCue : to == AlertState.Suspicious || to == AlertState.Searching ? Settings.SuspiciousCue : null;
            if (!string.IsNullOrEmpty(cue))
            {
                Crpg.Unity.Audio.AudioDirector.Play(cue, speaker.position);
            }
        }

        private void CallFriends(CombatantView caller, GroundPoint? clue)
        {
            var marker = caller.GetComponentInParent<EncounterMarker>();
            if (marker == null || _exploration == null)
            {
                return;
            }

            var reach = (float)Settings.CallFriendsFeet / _exploration.FeetPerUnit;
            foreach (var friend in marker.GetComponentsInChildren<CombatantView>())
            {
                if (friend != caller && friend.gameObject.activeInHierarchy && friend.Combatant != null
                    && (friend.transform.position - caller.transform.position).sqrMagnitude <= reach * reach)
                {
                    Get(friend).Watcher.Look(Time.time, Sign.Heard, clue ?? Feet(caller.transform.position));
                }
            }
        }

        /// <summary>Everyone watching, with their state (the overlays).</summary>
        public IEnumerable<(Transform who, AlertState state, bool wary)> Watching()
        {
            var now = Time.time;
            foreach (var entry in _watchers.Values)
            {
                var component = entry.Who as Component;
                if (component != null && component.gameObject.activeInHierarchy)
                {
                    yield return (component.transform, entry.Watcher.State, entry.Watcher.Wary(now));
                }
            }
        }
    }
}
