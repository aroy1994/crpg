using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Exploration;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using UnityEngine;

namespace Crpg.Unity.Exploration
{
    /// <summary>
    /// Connects the scene to the exploration rules (M7): which area and light the party is in, held torches, secret
    /// checks for hidden things, traps going off, locks, resting (with interruptions), and the exploration activities'
    /// effects when a fight starts (initiative, Defend, and how light conceals targets).
    /// </summary>
    public sealed class ExplorationController : MonoBehaviour
    {
        public const string SettingsId = "settings.exploration";

        /// <summary>How far (feet) an enemy can be and still be aware of a resting party; within it, Perception against Stealth decides (B-3).</summary>
        public const float HostileAwareFeet = 60f;

        /// <summary>How close (feet) someone must be to work a lock or a door.</summary>
        public const float ReachFeet = 10f;

        private const float TickSeconds = 0.2f;
        private const int RecentLines = 6;

        [SerializeField]
        private CombatController combat;

        private readonly List<string> _recent = new List<string>();
        private readonly Dictionary<CombatantView, Light> _heldLights = new Dictionary<CombatantView, Light>();
        private float _nextTick;
        private Light _sun;
        private float _sunIntensity;
        private Color _sky;
        private Color _equator;
        private Color _ground;
        private float _brightness = 1f;

        /// <summary>U-3: scene light kept in darkness (was 0.06, which left mines and the Breach unreadable).</summary>
        public const float DarknessBrightness = 0.6f;

        /// <summary>U-3: scene light kept in dim places (was 0.45).</summary>
        public const float DimBrightness = 0.82f;

        public static ExplorationController Instance => _instance != null ? _instance : _instance = FindAnyObjectByType<ExplorationController>();

        private static ExplorationController _instance;

        public CombatController Combat => combat;

        public ContentRegistry Registry => ContentSource.Registry;

        public PartyState Party => combat != null && combat.Party != null ? combat.Party : GameSession.PartyForScene();

        public ExplorationSettingsData Settings =>
            Registry.TryGet<SettingsData>(SettingsId, out var settings) && settings.Exploration != null ? settings.Exploration : new ExplorationSettingsData();

        /// <summary>Dice for checks out of combat; tests swap in scripted dice.</summary>
        public IDiceRoller Roller { get; set; } = new RandomDiceRoller();

        public IReadOnlyList<string> Recent => _recent;

        public event Action<string> Logged;

        /// <summary>Something was opened and its contents put in the loot pile: the UI opens the loot window.</summary>
        public event Action LootReady;

        /// <summary>DD-4: the exploration panel asks to search a world object's container (the UI walks over and opens it).</summary>
        public event Action<Searchable> SearchRequested;

        public ExplorationTarget Selected { get; private set; }

        public AreaData CurrentArea { get; private set; }

        /// <summary>The light where the party leader stands.</summary>
        public LightLevel PartyLight { get; private set; } = LightLevel.Bright;

        /// <summary>The place's own light where the leader stands, not counting carried lights (it sets how dark the scene looks).</summary>
        public LightLevel PlaceLight { get; private set; } = LightLevel.Bright;

        public float FeetPerUnit => combat != null ? combat.Feet.FeetPerUnit : Crpg.Game.Movement.FeetConversion.DefaultFeetPerUnit;

        // ---- Where the party is ----

        public IEnumerable<CombatantView> PartyViews => combat == null
            ? Enumerable.Empty<CombatantView>()
            : combat.Views.Where(v => v.Side == CombatSide.Party && v.gameObject.activeInHierarchy && v.Combatant != null && !v.Combatant.Creature.IsDead);

        public PartyMember MemberOf(CombatantView view) => combat.MemberOf(view);

        public AreaData AreaAt(Vector3 point)
        {
            // QB-13: the smallest zone around the point (the first of equals), without LINQ's garbage on every call.
            AreaZone zone = null;
            foreach (var z in FindObjectsByType<AreaZone>(FindObjectsInactive.Exclude))
            {
                if (z.Contains(point) && (zone == null || z.Volume < zone.Volume))
                {
                    zone = z;
                }
            }

            return zone != null && Registry.TryGet<AreaData>(zone.AreaId, out var area) ? area : null;
        }

        /// <summary>The light at a point: the smallest light zone there, else the area's light, raised by held lights.</summary>
        public LightLevel LightAt(Vector3 point) => LightAt(point, true);

        /// <summary>The light at a point, with or without the light the party carries.</summary>
        public LightLevel LightAt(Vector3 point, bool withHeldLights)
        {
            LightZone zone = null;
            foreach (var z in FindObjectsByType<LightZone>(FindObjectsInactive.Exclude))
            {
                if (z.Contains(point) && (zone == null || z.Volume < zone.Volume))
                {
                    zone = z;
                }
            }

            // Z-4 (D5): outdoors, a bright area is dim by night; a lamp's or fire's light zone still says its own.
            var ambient = zone != null ? Lighting.Parse(zone.Light) : Lighting.Ambient(AreaAt(point), ClockMinutes, Settings.NightIsDim);
            var sources = new List<LightSource>();
            foreach (var view in withHeldLights ? PartyViews : Enumerable.Empty<CombatantView>())
            {
                var member = MemberOf(view);
                var held = member == null ? null : Lighting.HeldLight(member);
                if (held != null)
                {
                    var feet = Vector3.Distance(Flat(view.transform.position), Flat(point)) * FeetPerUnit;
                    sources.Add(new LightSource(feet, held.LightBrightFeet, held.LightDimFeet));
                }
            }

            return Lighting.At(ambient, sources);
        }

        /// <summary>Who carries a light, for the HUD's light indicator.</summary>
        public IEnumerable<string> LightBearers => PartyViews.Select(MemberOf).Where(m => m != null && Lighting.HeldLight(m) != null).Select(m => m.Name);

        /// <summary>B-1: the readout line, the place's own light and the carried lights separately ("Darkness · Wren carries a torch").</summary>
        public string LightReadout => Lighting.Describe(PlaceLight, PartyViews.Select(MemberOf).Where(m => m != null && Lighting.HeldLight(m) != null).Select(m => (m.Name, Lighting.HeldLight(m).Name)), NightLight);

        /// <summary>
        /// Z-4 (D5): true while the place's light is the open night sky's (dim, outdoors, after nightfall). The look of
        /// night comes from TimeOfDayLighting, so the scene isn't darkened a second time for this dim light.
        /// </summary>
        public bool NightLight { get; private set; }

        /// <summary>GG-0: fights start when a watcher becomes alert (false: the older rule, a Perception roll on sight).</summary>
        public static bool UseWatchers { get; set; } = true;

        private long ClockMinutes => Party != null ? Party.Clock.Minutes : World.RoutineWalker.NoClockMinutes;

        public bool HostilesAware()
        {
            // A sleeping party isn't sneaking: any enemy that can see toward the camp and would notice someone there.
            var party = PartyViews.Where(v => v.Combatant != null).ToList();
            return combat.Views.Any(v => v.Side == CombatSide.Enemies && v.gameObject.activeInHierarchy && v.Combatant != null && !v.Combatant.Creature.IsDead
                && party.Any(p => Vector3.Distance(p.transform.position, v.transform.position) * FeetPerUnit <= HostileAwareFeet
                    && combat.Terrain.HasLineOfSight(combat.Terrain.ToFeet(v.transform.position), combat.Terrain.ToFeet(p.transform.position))
                    && Notices(v, p, avoidingNotice: false)));
        }

        private readonly Noticing _noticing = new Noticing();

        /// <summary>Perception against Stealth for one enemy and one party figure (see <see cref="Noticing"/>).</summary>
        private bool Notices(CombatantView enemy, CombatantView member, bool avoidingNotice)
        {
            var hidden = Lighting.Perceive(VisionOf(enemy), LightAt(member.transform.position)) == Visibility.Hidden;
            return _noticing.Notices(enemy.Combatant, member.Combatant, avoidingNotice, hidden, Roller);
        }

        private bool Notices(Combatant enemy, Combatant member)
        {
            var enemyView = combat.Views.FirstOrDefault(v => v.Combatant == enemy);
            var memberView = combat.Views.FirstOrDefault(v => v.Combatant == member);
            if (enemyView == null || memberView == null)
            {
                return true;
            }

            // GG-0: the watchers decide (senses, then Stealth against Perception); a fight starts once one is alert.
            if (UseWatchers && WatchDirector.Instance != null)
            {
                return WatchDirector.Instance.Spotted(enemyView, memberView);
            }

            var partyMember = MemberOf(memberView);
            var activity = partyMember != null ? ExplorationActivities.Effective(partyMember) : ExplorationActivity.None;
            return Notices(enemyView, memberView, activity == ExplorationActivity.AvoidNotice || activity == ExplorationActivity.FollowTheExpert);
        }

        // ---- Unity ----

        private void Awake()
        {
            _instance = this;
            if (combat == null)
            {
                combat = FindAnyObjectByType<CombatController>();
            }

            if (combat != null)
            {
                combat.Notices = Notices;
            }
        }

        private void Start()
        {
            // DD-4: the world's pickups and containers take their contents and state from the party's ledger.
            foreach (var thing in FindObjectsByType<WorldObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                thing.Bind(Party, Registry);
            }

            // DD-10: the animals (placeholders only with the developer switch on, until their models come).
            Crpg.Unity.World.AnimalLife.Spawn(ContentSource.Registry, UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);

            // DD-8: the weather outdoors.
            if (GetComponent<Crpg.Unity.World.WeatherDirector>() == null)
            {
                gameObject.AddComponent<Crpg.Unity.World.WeatherDirector>();
            }

            // FF-1: the sun's path, the moon, the wind, cloud shadows, falling leaves, mist and frost, under open sky.
            if (Crpg.Game.World.WeatherRules.Settings(ContentSource.Registry).OutdoorScenes.Contains(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name))
            {
                Crpg.Unity.World.NatureDirector.Ensure(gameObject);
            }

            // DD-6: examine lines hang on their objects.
            foreach (var id in Examinable.BindAll(Registry))
            {
                Debug.LogWarning("DD-6: no object for examine line " + id);
            }

            // DD-5: owners robbed unseen earlier find out now (one note each; some always hold it against the party).
            if (Party != null && Registry != null)
            {
                foreach (var owner in Crpg.Game.Theft.TheftRules.NoticeLater(Party, Registry))
                {
                    Log($"{Party.Standing.NoteName(owner)} has noticed something missing.");
                }
            }

            // DD-3: bodies saved with this scene lie where they fell (their figures aren't saved: a covered shape stands in).
            foreach (var body in GameSession.Bodies.All)
            {
                Searchable.ForBody(body, null);
            }

            _sun = FindObjectsByType<Light>(FindObjectsInactive.Exclude).FirstOrDefault(l => l.type == LightType.Directional);
            _sunIntensity = _sun != null ? _sun.intensity : 1f;
            _sky = RenderSettings.ambientSkyColor;
            _equator = RenderSettings.ambientEquatorColor;
            _ground = RenderSettings.ambientGroundColor;
            if (combat != null)
            {
                combat.CombatStarted += OnCombatStarted;
            }

            // GG-0: enemies and townsfolk look about outside a fight; after a fight, everyone calms again.
            WatchDirector.Ensure(gameObject);
            if (combat != null)
            {
                combat.CombatEnded += _ => WatchDirector.Instance?.FightOver();
            }

            foreach (var spot in FindObjectsByType<HiddenSpot>(FindObjectsInactive.Exclude))
            {
                spot.Prepare(Registry);
            }
        }

        private void OnDestroy()
        {
            if (combat != null)
            {
                combat.CombatStarted -= OnCombatStarted;
            }

            _afflictions?.Dispose();
            RestoreLighting();
        }

        private PartyAfflictions _afflictions;
        private bool _wasInCombat;

        /// <summary>Keeps the party's poisons and diseases moving with the party clock, and lets round-long ones finish after a fight.</summary>
        private void UpdateAfflictions()
        {
            var party = Party;
            if (_afflictions?.Party != party)
            {
                _afflictions?.Dispose();
                _afflictions = party != null ? new PartyAfflictions(party, Roller, AfflictionLog) : null;
            }

            var inCombat = combat != null && combat.InCombat;
            if (_wasInCombat && !inCombat && party != null)
            {
                PartyAfflictions.SettleShortOnes(party);
            }

            _wasInCombat = inCombat;
        }

        private void AfflictionLog(string line)
        {
            if (combat != null && combat.InCombat)
            {
                combat.Encounter.Log.Add(line);
            }
            else
            {
                Log(line);
            }
        }

        private void Update()
        {
            UpdateLighting();
            UpdateAfflictions();
            FlowClock();
            // GG-1: the sneak key (X by default) toggles sneaking out of a fight.
            if (combat != null && !combat.InCombat && Crpg.Unity.Settings.GameInput.Pressed(Crpg.Unity.Settings.GameInput.Sneak))
            {
                ToggleSneak();
            }

            PaceForSneaking();
            if (combat == null || combat.InCombat || Time.time < _nextTick)
            {
                return;
            }

            _nextTick = Time.time + TickSeconds;
            Tick();
        }

        private readonly Dictionary<UnityEngine.AI.NavMeshAgent, float> _walkSpeeds = new Dictionary<UnityEngine.AI.NavMeshAgent, float>();

        /// <summary>GG-1: sneaking figures walk at half speed outside a fight (their own speed again in one).</summary>
        private void PaceForSneaking()
        {
            var scale = Crpg.Game.Sneaking.SneakMode.On && combat != null && !combat.InCombat
                ? (float)Crpg.Game.Sneaking.StealthRules.Settings(Registry).SneakSpeedScale
                : 1f;
            foreach (var view in PartyViews)
            {
                var agent = view != null ? view.Agent : null;
                if (agent == null)
                {
                    continue;
                }

                if (!_walkSpeeds.TryGetValue(agent, out var walk))
                {
                    walk = agent.speed;
                    _walkSpeeds[agent] = walk;
                }

                agent.speed = walk * scale;
            }
        }

        /// <summary>GG-1: starts or stops sneaking (the key and the HUD button).</summary>
        public void ToggleSneak()
        {
            Crpg.Game.Sneaking.SneakMode.On = !Crpg.Game.Sneaking.SneakMode.On;
            Log(Crpg.Game.Sneaking.SneakMode.On ? "The party moves quietly, keeping low." : "The party stops sneaking.");
        }

        /// <summary>One look around: area, light, secret checks and traps. Public so tests can run it on demand.</summary>
        public void Tick()
        {
            var views = PartyViews.ToList();
            if (views.Count == 0)
            {
                return;
            }

            var leader = views[0].transform.position;
            CurrentArea = AreaAt(leader);
            PartyLight = LightAt(leader);
            PlaceLight = LightAt(leader, false);
            NightLight = PlaceLight == LightLevel.Dim && Settings.NightIsDim && Lighting.IsNightOutdoors(CurrentArea, ClockMinutes);
            if (PlaceLight == LightLevel.Darkness && PartyLight == LightLevel.Darkness)
            {
                // Z-1 (R5-5): the first time the party stands in the dark with no light of its own.
                Crpg.Game.Story.HintEvents.Raise(Crpg.Data.HintData.Darkness);
            }
            foreach (var spot in FindObjectsByType<HiddenSpot>(FindObjectsInactive.Exclude))
            {
                Look(spot.Prepare(Registry), spot, views);
            }
        }

        // ---- Hidden things and traps ----

        private void Look(HiddenThing thing, HiddenSpot spot, List<CombatantView> views)
        {
            var rangeFeet = Settings.SearchRangeFeet;
            var spotLight = LightAt(spot.transform.position);
            foreach (var view in views)
            {
                var member = MemberOf(view);
                if (member == null)
                {
                    continue;
                }

                var feet = Vector3.Distance(Flat(view.transform.position), Flat(spot.transform.position)) * FeetPerUnit;
                if (thing.Kind == HiddenKind.Trap && spot.GetComponentInParent<LockedContainer>() == null && thing.Trap?.TriggerKind == TrapData.TriggerEnter
                    && !thing.Disabled && !thing.Found && feet <= spot.TriggerRadiusFeet)
                {
                    // An unnoticed trap goes off; a found one the party steps around.
                    Spring(spot, member);
                    continue;
                }

                if (feet > rangeFeet)
                {
                    continue;
                }

                var sensed = HiddenThings.SenseMagic(member, thing);
                if (sensed != null)
                {
                    Log(sensed);
                }

                if (HiddenThings.GetsCheck(member, thing, Lighting.VisionOf(member, Registry), spotLight))
                {
                    var found = HiddenThings.SecretCheck(member, thing, Roller);
                    if (found != null)
                    {
                        Log(found);
                        spot.Show();
                        if (thing.Kind == HiddenKind.Trap)
                        {
                            Crpg.Game.Story.HintEvents.Raise(HintData.TrapFound);
                        }

                        SetFlag(spot.SetFlagWhenFound);
                    }
                }
            }
        }

        private void Spring(HiddenSpot spot, PartyMember victim)
        {
            foreach (var line in HiddenThings.Spring(spot.Thing, victim.Name, victim.Character, Roller))
            {
                Log(line);
            }

            // These simple traps don't reset by themselves (GM Core): once sprung, they're spent.
            spot.Thing.Disabled = true;
            spot.Show();
        }

        // ---- Clicking things ----

        public void Select(ExplorationTarget target) => Selected = target;

        public void ClearSelection() => Selected = null;

        /// <summary>What the party can do with a target right now: a label and the action, for the HUD's buttons.</summary>
        public IReadOnlyList<(string label, Action act)> Options(ExplorationTarget target)
        {
            var options = new List<(string, Action)>();
            var party = Party;
            if (!InReach(target))
            {
                return options;
            }

            if (target is LockedContainer box)
            {
                var lockState = box.Lock;
                if (!lockState.IsOpen)
                {
                    Crpg.Game.Story.HintEvents.Raise(HintData.LockedDoor);
                    var holder = Locks.KeyHolder(party, lockState);
                    if (holder != null)
                    {
                        options.Add(($"Use the key ({holder.Name})", () => Work(box, holder, () => Locks.UseKey(party, lockState, Registry))));
                    }

                    var settings = Settings;
                    var picker = Locks.BestPicker(party, lockState, settings);
                    if (picker != null)
                    {
                        options.Add(($"Pick the Lock ({picker.Name}, Thievery {Signed(picker.Character.GetStatistic(Locks.ThieveryId).Modifier)})",
                            () => Work(box, picker, () => Locks.PickALock(picker, lockState, settings, Roller))));
                    }

                    // A-2: a party member with knock prepared or known (or on a scroll, wand or staff) can cast it here.
                    var knocker = Locks.BestKnocker(party, lockState);
                    if (knocker != null)
                    {
                        options.Add(($"Cast Knock ({knocker.Name}, +4 to open it and a Thievery check now)",
                            () => Work(box, knocker, () => Locks.CastKnock(knocker, lockState, settings, Roller), touches: false)));
                    }

                    // Broken picks: swap in spares, or spend 10 minutes Repairing them.
                    foreach (var member in party.Members.Where(m => m.BrokenPicks && !m.Character.IsDead))
                    {
                        var who = member;
                        if (Locks.ReplacementPicksFor(who, settings) != null)
                        {
                            options.Add(($"Swap in replacement picks ({who.Name})", () => Log(Locks.ReplacePicks(who, settings))));
                        }

                        if (Locks.WhyCantRepairPicks(who, settings) == null)
                        {
                            options.Add(($"Repair the picks ({who.Name}, Crafting, {settings.RepairMinutes} min)", () =>
                            {
                                party.Clock.Advance(settings.RepairMinutes);
                                Log(Locks.RepairPicks(who, settings, Roller));
                            }));
                        }
                    }

                    var forcer = Locks.BestForcer(party, settings);
                    if (forcer != null)
                    {
                        options.Add(($"Force Open ({forcer.Name}, Athletics)", () => Work(box, forcer, () => Locks.ForceOpen(forcer, lockState, settings, Roller))));
                    }
                }
                else if (box.GetComponent<Searchable>() is Searchable searchable)
                {
                    // DD-4: a world object's container opens its own search window.
                    options.Add(("Search it", () => SearchRequested?.Invoke(searchable)));
                }
                else if (!box.Emptied)
                {
                    options.Add(("Take the contents", () => TakeContents(box)));
                }

                if (box.Trap != null)
                {
                    AddDisable(options, box.Trap);
                }
            }
            else if (target is HiddenSpot spot && spot.Thing != null && spot.Thing.Found)
            {
                switch (spot.Kind)
                {
                    case HiddenKind.Trap:
                        AddDisable(options, spot);
                        break;
                    case HiddenKind.SecretDoor when !spot.Opened:
                        options.Add(("Open the secret door", () => OpenDoor(spot)));
                        break;
                    case HiddenKind.Cache when !spot.Emptied:
                        options.Add(("Take what's hidden here", () => TakeCache(spot)));
                        break;
                }
            }

            return options;
        }

        /// <summary>Why nothing can be done with the target (too far, nothing left), for the HUD.</summary>
        public string Status(ExplorationTarget target)
        {
            if (!InReach(target))
            {
                return "Move closer.";
            }

            if (target is LockedContainer box)
            {
                var state = box.Lock;
                return state.IsOpen ? (box.Emptied ? "Open and empty." : "Open.")
                    : $"Locked ({state.Grade} lock{(state.Progress > 0 ? $", {state.Progress} of {Locks.GradeOf(state, Settings).Successes} picked" : string.Empty)}{(state.Jammed ? ", jammed" : string.Empty)}{(state.Knocked ? ", knock cast on it: +4 to open" : string.Empty)}).";
            }

            if (target is HiddenSpot spot && spot.Thing != null)
            {
                return spot.Kind == HiddenKind.Trap && spot.Thing.Disabled ? "Disabled." : spot.Opened || spot.Emptied ? "Nothing more to do." : string.Empty;
            }

            return string.Empty;
        }

        public bool InReach(ExplorationTarget target)
        {
            return target != null && PartyViews.Any(v => Vector3.Distance(Flat(v.transform.position), Flat(target.transform.position)) * FeetPerUnit <= ReachFeet);
        }

        private void AddDisable(List<(string, Action)> options, HiddenSpot trap)
        {
            var thing = trap.Thing;
            if (thing?.Trap == null || !thing.Found || thing.Disabled)
            {
                return;
            }

            var disabler = HiddenThings.BestDisabler(Party, thing);
            if (disabler == null)
            {
                options.Add(($"Disable the {thing.Trap.Name} (nobody is skilled enough)", null));
                return;
            }

            options.Add(($"Disable the {thing.Trap.Name} ({disabler.Name})", () =>
            {
                foreach (var line in HiddenThings.Disable(disabler, thing, Roller))
                {
                    Log(line);
                }

                trap.Show();
            }));
        }

        /// <summary>
        /// Works a lock: an interact trap on it goes off on whoever touches it first (unless disabled). Knock is cast
        /// from up to 30 feet away, so it doesn't touch the lock (<paramref name="touches"/> false).
        /// </summary>
        private void Work(LockedContainer box, PartyMember member, Func<string> attempt, bool touches = true)
        {
            var trap = box.Trap?.Thing;
            if (touches && trap != null && !trap.Disabled)
            {
                Spring(box.Trap, member);
            }

            Log(attempt());
            // BB-3: the lock answers either way: it rattles while it holds and clicks as it gives.
            Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.Lock, box.transform.position);
            if (box.Lock.IsOpen)
            {
                if (box.Lid != null)
                {
                    box.Lid.SetActive(true);
                }

                SetFlag(box.SetFlagWhenOpened);
                box.RaiseUnlocked();
            }
        }

        private void TakeContents(LockedContainer box)
        {
            Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.Chest, box.transform.position); // BB-3
            Give(box.ItemIds, box.Copper, box.DisplayName);
            box.Emptied = true;
        }

        private void TakeCache(HiddenSpot spot)
        {
            Give(spot.ItemIds, spot.Copper, spot.DisplayName);
            spot.Emptied = true;
            spot.Show();
        }

        private void OpenDoor(HiddenSpot spot)
        {
            spot.Opened = true;
            spot.Show();
            Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.Foley.DoorCue(spot.DisplayName + " " + spot.name, false, Crpg.Game.Audio.AudioIds.DoorOpen), spot.transform.position); // BB-3, QB-9
            Log($"The {spot.DisplayName} swings open.");
        }

        private void Give(IEnumerable<string> itemIds, int copper, string from)
        {
            // DD-3: each container opens its own pile (never a body's, which may be the one last shown).
            GameSession.OpenPile(new LootPile(), from);
            var loot = GameSession.Loot;
            foreach (var id in itemIds)
            {
                if (Registry.TryGet<ItemData>(id, out var item))
                {
                    loot.Add(new InventoryItem(item));
                }
            }

            if (copper > 0)
            {
                loot.AddCopper(copper);
            }

            Log($"The party finds something in the {from}.");
            Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.Loot); // BB-3
            LootReady?.Invoke();
        }

        // ---- Resting ----

        public string WhyCantRest => Resting.WhyCantRest(CurrentArea, HostilesAware(), combat != null && combat.InCombat);

        public RestOutcome Rest()
        {
            var outcome = Resting.Rest(Party, CurrentArea, HostilesAware(), combat.InCombat, Roller);
            if (outcome.WhyNot != null)
            {
                Log(outcome.WhyNot);
                return outcome;
            }

            foreach (var line in outcome.Lines)
            {
                Log(line);
            }

            // FF-12: after a camp scene, breakfast from the pot if the party chose to cook (an interrupted night has none).
            if (Crpg.Game.World.CampScene.Current != null)
            {
                var ate = outcome.Completed ? Crpg.Game.World.CampScene.Woke(Party) : 0;
                Crpg.Game.World.CampScene.End();
                if (ate > 0)
                {
                    Log(ate == 1 ? "One of you eats a hot breakfast from the pot." : $"{ate} of you eat a hot breakfast from the pot.");
                }
            }

            if (outcome.InterruptedBy != null)
            {
                var marker = FindObjectsByType<EncounterMarker>(FindObjectsInactive.Exclude).FirstOrDefault(m => m.Dormant && m.EncounterId == outcome.InterruptedBy);
                if (marker != null)
                {
                    marker.Wake();
                    combat.StartCombat("Ambush! Something found the party while they rested.", marker);
                }
            }

            return outcome;
        }

        // ---- Combat ----

        private void OnCombatStarted()
        {
            var encounter = combat.Encounter;
            var party = Party;
            if (encounter == null || party == null)
            {
                return;
            }

            ExplorationActivities.PrepareInitiative(party, encounter.Combatants);
            encounter.BeforeFirstTurn = e => ExplorationActivities.RaiseDefendingShields(party, e.Combatants).Concat(ExplorationActivities.ApplyAvoidNotice(party, e)).ToList();
            _noticing.Clear();
            encounter.SightFlatCheckDc = (actor, target) => combat.Stepper.OnMainThreadNow(() => SightDc(actor, target));
            FightWeather(encounter, party);
        }

        /// <summary>FF-16: the weather outside counts in the fight (none under a roof); rain and wind put out torches.</summary>
        private void FightWeather(Crpg.Game.Combat.Encounter encounter, PartyState party)
        {
            var settings = encounter.Weather.Settings;
            var leader = FindAnyObjectByType<Crpg.Unity.Movement.PartyController>()?.Leader;
            var area = leader != null ? AreaAt(leader.transform.position) : null;
            // The rules' weather for this scene (the screen's rain fades in and out; the fight goes by the day's weather).
            encounter.Weather.Kind = Crpg.Game.World.WeatherRules.Now(party, UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, Crpg.Game.World.WeatherRules.Settings(Registry));
            encounter.Weather.StrongWind = Crpg.Unity.World.NatureDirector.WindStrength >= settings.StrongWindFrom;
            // Indoor scenes already have no weather (the rules give them clear skies); under a roof in an outdoor scene
            // (a shop, a home) or in a listed area there is none either.
            encounter.Weather.Sheltered = (area != null && settings.ShelteredAreas.Contains(area.Id))
                || (leader != null && Crpg.Unity.World.HomeInterior.At(leader.transform.position) != null);
            if (encounter.Weather.Describe() is string said)
            {
                encounter.Log.Add($"The weather: {said}.");
            }

            if (!encounter.Weather.DousesHandheldFlames)
            {
                return;
            }

            foreach (var member in party.Members)
            {
                var held = new[] { member.Inventory.Equipment.OffHand, member.Inventory.Equipment.MainHand }
                    .FirstOrDefault(i => i?.Item != null && i.Item.LightBrightFeet > 0 && i.Item.Id != null && i.Item.Id.Contains("torch"));
                if (held != null && member.Inventory.TryUnequip(held))
                {
                    encounter.Log.Add(encounter.Weather.Kind == Crpg.Game.World.WeatherKind.Rain ? $"The rain puts out {member.Name}'s torch." : $"The wind snuffs out {member.Name}'s torch.");
                }
            }
        }

        /// <summary>The flat check to target a creature because of the light it stands in and the actor's vision.</summary>
        public int SightDc(Combatant actor, Combatant target)
        {
            var targetView = combat.Views.FirstOrDefault(v => v.Combatant == target);
            var actorView = combat.Views.FirstOrDefault(v => v.Combatant == actor);
            if (targetView == null || actorView == null)
            {
                return 0;
            }

            return Lighting.FlatCheckDc(Lighting.Perceive(VisionOf(actorView), LightAt(targetView.transform.position)));
        }

        public Vision VisionOf(CombatantView view)
        {
            var member = view.Side == CombatSide.Party ? MemberOf(view) : null;
            if (member != null)
            {
                return Lighting.VisionOf(member, Registry);
            }

            if (Registry.TryGet<CreatureData>(view.ContentId, out var creature))
            {
                if (creature.Senses.Any(s => s.Contains("darkvision")))
                {
                    return Vision.Darkvision;
                }

                if (creature.Senses.Any(s => s.Contains("low-light")))
                {
                    return Vision.LowLight;
                }
            }

            return Vision.Normal;
        }

        // ---- V-1: the clock moves while exploring ----

        private double _clockCarry;

        /// <summary>
        /// While the party explores (no fight, conversation or menu, the game not paused), game time passes at the
        /// settings' rate, so the town's day turns: routines, lit windows and the light follow the clock.
        /// </summary>
        private void FlowClock()
        {
            var party = Party;
            var rate = Settings.ClockMinutesPerRealMinute;
            if (party == null || rate <= 0 || Time.timeScale <= 0f || (combat != null && combat.InCombat)
                || Crpg.Unity.Dialogue.DialogueController.IsAnyOpen || Crpg.Unity.Interface.UiPointer.IsMenuOpen())
            {
                return;
            }

            _clockCarry += Time.deltaTime / 60.0 * rate;
            if (_clockCarry >= 1)
            {
                var minutes = (int)_clockCarry;
                _clockCarry -= minutes;
                party.Clock.Advance(minutes);
            }
        }

        /// <summary>
        /// V-1: the scene's light before darkness dims it. Time-of-day lighting sets it as the day turns; without one,
        /// it stays as the scene was built.
        /// </summary>
        public void SetBaseLighting(float sunIntensity, Color sky, Color equator, Color ground)
        {
            _sunIntensity = sunIntensity;
            _sky = sky;
            _equator = equator;
            _ground = ground;
        }

        // ---- Light in the scene ----

        /// <summary>Puts a point light on each figure holding a light source, and darkens the scene in the dark.</summary>
        private void UpdateLighting()
        {
            foreach (var view in combat != null ? combat.Views : (IReadOnlyList<CombatantView>)new CombatantView[0])
            {
                if (view.Side != CombatSide.Party)
                {
                    continue;
                }

                var member = view.Combatant != null ? MemberOf(view) : null;
                var held = member == null || view.Combatant.Creature.IsDead ? null : Lighting.HeldLight(member);
                if (!_heldLights.TryGetValue(view, out var light))
                {
                    if (held == null)
                    {
                        continue;
                    }

                    light = new GameObject("Held Light").AddComponent<Light>();
                    light.transform.SetParent(view.transform, false);
                    light.transform.localPosition = new Vector3(0.35f, 1.6f, 0.2f);
                    light.type = LightType.Point;
                    light.color = new Color(1f, 0.72f, 0.4f);
                    light.shadows = LightShadows.Soft;
                    _heldLights[view] = light;
                }

                light.enabled = held != null && view.gameObject.activeInHierarchy;
                if (held != null)
                {
                    // The point light reaches the end of the dim light; flicker a little, like a flame.
                    light.range = held.LightDimFeet / FeetPerUnit;
                    light.intensity = 2.2f + (0.25f * Mathf.PerlinNoise(Time.time * 3f, (view.name.GetHashCode() % 100) * 0.1f));
                }
            }

            // U-3: how far the scene's own light falls in dim places and darkness. It's for mood only (the rules' light
            // levels come from the light zones), so it stops where characters, exits and enemies still read clearly.
            var target = PlaceLight == LightLevel.Darkness ? DarknessBrightness : PlaceLight == LightLevel.Dim && !NightLight ? DimBrightness : 1f;
            _brightness = Mathf.MoveTowards(_brightness, target, Time.deltaTime * 1.5f);
            if (_sun != null)
            {
                // DD-8: cloud, rain and fog take some of the sun.
                _sun.intensity = _sunIntensity * _brightness * Crpg.Unity.World.WeatherDirector.SunFactor;
            }

            var ambient = _brightness * Crpg.Unity.World.WeatherDirector.AmbientFactor;
            RenderSettings.ambientSkyColor = Crpg.Unity.World.WeatherDirector.Grey(_sky) * ambient;
            RenderSettings.ambientEquatorColor = Crpg.Unity.World.WeatherDirector.Grey(_equator) * ambient;
            RenderSettings.ambientGroundColor = Crpg.Unity.World.WeatherDirector.Grey(_ground) * ambient;
        }

        private void RestoreLighting()
        {
            if (_sun != null)
            {
                _sun.intensity = _sunIntensity;
            }

            RenderSettings.ambientSkyColor = _sky;
            RenderSettings.ambientEquatorColor = _equator;
            RenderSettings.ambientGroundColor = _ground;
        }

        private void SetFlag(string flagId)
        {
            if (!string.IsNullOrEmpty(flagId))
            {
                Party.Flags.Set(flagId, true);
            }
        }

        /// <summary>A line in the exploration log (FF-15: the town's events speak here too).</summary>
        public void Log(string line)
        {
            if (string.IsNullOrEmpty(line))
            {
                return;
            }

            _recent.Add(Crpg.Game.Text.Sentences.Start(line));
            if (_recent.Count > RecentLines)
            {
                _recent.RemoveAt(0);
            }

            Debug.Log($"[Exploration] {line}");
            Logged?.Invoke(line);
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private static string Signed(int value) => value >= 0 ? $"+{value}" : value.ToString();
    }
}
