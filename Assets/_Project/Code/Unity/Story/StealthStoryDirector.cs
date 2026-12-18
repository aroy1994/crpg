using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Sneaking;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using Crpg.Unity.Exploration;
using Crpg.Unity.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Crpg.Unity.Story
{
    /// <summary>
    /// GG-4: the stealth routes through the story (data: <see cref="StealthSettingsData.Routes"/>). Once a second it
    /// opens the listening spots whose hours have come, counts how long the party has kept after someone it is
    /// following, notices when the party has crept up on a camp unseen, and starts the scene when someone the party
    /// should avoid catches it out. The Yarn each route opens holds its consequence.
    /// </summary>
    public sealed class StealthStoryDirector : MonoBehaviour
    {
        public static StealthStoryDirector Instance { get; private set; }

        private readonly Dictionary<string, Interactable> _spots = new Dictionary<string, Interactable>();
        private readonly Dictionary<string, float> _followed = new Dictionary<string, float>();
        private readonly HashSet<string> _noted = new HashSet<string>();
        private float _next;

        /// <summary>Tests: check every route now rather than on the timer.</summary>
        public void CheckNow()
        {
            _next = 0f;
            Update();
        }

        /// <summary>The listening spot a route has put up (null while it's shut).</summary>
        public Interactable SpotOf(string routeId) => _spots.TryGetValue(routeId, out var spot) && spot != null && spot.gameObject.activeSelf ? spot : null;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (Time.time < _next)
            {
                return;
            }

            _next = Time.time + 1f;
            var exploration = ExplorationController.Instance;
            var party = exploration != null ? exploration.Party : null;
            var watch = WatchDirector.Instance;
            if (party == null || ContentSource.Registry == null)
            {
                return;
            }

            var scene = SceneManager.GetActiveScene().name;
            var combat = FindAnyObjectByType<CombatController>();
            var hour = Crpg.Game.Exploration.TimeOfDay.HourOfDay(party.Clock.Minutes);
            foreach (var route in StealthRules.Settings(ContentSource.Registry).Routes.Where(r => r.Scene == scene))
            {
                var open = Open(route, party, hour);
                if (open && !string.IsNullOrEmpty(route.Quest) && !string.IsNullOrEmpty(route.Journal) && !_noted.Contains(route.Id))
                {
                    // The alternative, shown in the journal once it's open (written once; the quest log keeps it).
                    if (party.Quests.Note(route.Quest, route.Journal) || party.Quests.StatusOf(route.Quest) == Crpg.Game.Story.QuestStatus.Active)
                    {
                        _noted.Add(route.Id);
                    }
                }

                switch (route.Kind)
                {
                    case StealthRouteData.Listen:
                        ShowSpot(route, open);
                        break;
                    case StealthRouteData.Follow:
                        if (open && !party.Flags.GetBool(route.Flag))
                        {
                            Follow(route, party, exploration, watch);
                        }

                        break;
                    case StealthRouteData.Unseen:
                        if (open && !party.Flags.GetBool(route.Flag) && Crept(route, exploration, watch))
                        {
                            party.Flags.Set(route.Flag, true);
                            exploration.Log("You're among them, and nobody has seen you yet.");
                        }

                        break;
                    case StealthRouteData.Avoid:
                        if (open && party.MarkVisible && !party.Flags.GetBool(route.Flag) && (combat == null || !combat.InCombat) && CaughtBy(route, watch))
                        {
                            party.Flags.Set(route.Flag, true);
                            FindAnyObjectByType<Crpg.Unity.Dialogue.DialogueController>()?.StartConversation(route.Node, NameOf(route.Person));
                        }

                        break;
                }
            }
        }

        private static bool Open(StealthRouteData route, PartyState party, double hour) =>
            (route.From == route.To || EncounterRoutines.InSpan(hour, route.From, route.To))
            && route.Requires.All(f => party.Flags.GetBool(f))
            && !route.RequiresNot.Any(f => party.Flags.GetBool(f));

        private void ShowSpot(StealthRouteData route, bool open)
        {
            _spots.TryGetValue(route.Id, out var spot);
            if (spot == null && open)
            {
                var at = RoutineSpot.Find(route.Spot);
                if (at == null)
                {
                    return;
                }

                var offset = route.Offset.Count == 3 ? new Vector3(route.Offset[0], route.Offset[1], route.Offset[2]) : Vector3.zero;
                var go = new GameObject("Stealth " + route.Name);
                go.SetActive(false);
                go.transform.position = at.transform.position + offset + (Vector3.up * 1.2f);
                var box = go.AddComponent<BoxCollider>();
                box.size = new Vector3(1.2f, 1.6f, 1.2f);
                box.isTrigger = true;
                spot = go.AddComponent<Interactable>();
                spot.Configure(InteractableKind.Talk, route.Name, route.Node);
                _spots[route.Id] = spot;
            }

            if (spot != null && spot.gameObject.activeSelf != open)
            {
                spot.gameObject.SetActive(open);
            }
        }

        private void Follow(StealthRouteData route, PartyState party, ExplorationController exploration, WatchDirector watch)
        {
            var person = NamedLife.Everyone.FirstOrDefault(l => l != null && l.Person != null && l.Person.Id == route.Person && l.IsShown);
            var leader = exploration.PartyViews.FirstOrDefault(v => v != null && v.gameObject.activeInHierarchy);
            if (person == null || leader == null)
            {
                return;
            }

            var near = Vector3.Distance(person.transform.position, leader.transform.position) * exploration.FeetPerUnit <= route.Feet;
            var unseen = watch == null || watch.StateOf(person) < AlertState.Searching;
            if (!SneakMode.On || !near || !unseen)
            {
                if (watch != null && watch.StateOf(person) >= AlertState.Searching)
                {
                    _followed[route.Id] = 0f; // they've spotted the tail: start again
                }

                return;
            }

            if (!person.IsWalking)
            {
                return; // keeping close counts only while they're on the move
            }

            _followed.TryGetValue(route.Id, out var seconds);
            seconds += 1f;
            _followed[route.Id] = seconds;
            if (seconds >= route.Seconds)
            {
                party.Flags.Set(route.Flag, true);
                exploration.Log($"You keep to the shadows behind {person.Person.Name} all the way. Now you know where they go.");
            }
        }

        private static bool Crept(StealthRouteData route, ExplorationController exploration, WatchDirector watch)
        {
            if (!SneakMode.On || watch == null)
            {
                return false;
            }

            var marker = FindObjectsByType<EncounterMarker>(FindObjectsSortMode.None).FirstOrDefault(m => m.EncounterId == route.Encounter);
            var leader = exploration.PartyViews.FirstOrDefault(v => v != null && v.gameObject.activeInHierarchy);
            if (marker == null || leader == null)
            {
                return false;
            }

            var figures = marker.GetComponentsInChildren<CombatantView>().Where(v => v.gameObject.activeInHierarchy).ToList();
            return figures.Count > 0
                && figures.Any(f => Vector3.Distance(f.transform.position, leader.transform.position) * exploration.FeetPerUnit <= route.Feet)
                && figures.All(f => watch.StateOf(f) == AlertState.Unaware);
        }

        private static bool CaughtBy(StealthRouteData route, WatchDirector watch)
        {
            var person = NamedLife.Everyone.FirstOrDefault(l => l != null && l.Person != null && l.Person.Id == route.Person && l.IsShown);
            return person != null && watch != null && watch.StateOf(person) == AlertState.Alert;
        }

        private static string NameOf(string personId) =>
            ContentSource.Registry.TryGet<PersonData>(personId, out var person) ? person.Name : personId;
    }
}
