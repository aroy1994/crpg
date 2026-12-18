using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.World;
using Crpg.Unity.Art;
using Crpg.Unity.Content;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Crpg.Unity.World
{
    /// <summary>
    /// FF-11: shows the companions who wait at camp out in the valley, where their schedule puts them (Crpg.Game.World.
    /// CompanionLives): a copy of their model standing at the hour's spot, to click and talk to, and to bring back on
    /// the spot. They move only out of the party's sight. Those near enough see what the party does in town (theft) and
    /// react through the usual approval.
    /// </summary>
    public sealed class CompanionLivesDirector : MonoBehaviour
    {
        public const string RootName = "Companion Lives";

        /// <summary>Within this many meters of the party a companion doesn't jump to a new spot (they'd be seen to).</summary>
        public const float SeenWithin = 30f;

        private readonly Dictionary<string, Figure> _figures = new Dictionary<string, Figure>();
        private float _nextCheck;
        private PartyState _party;

        public static CompanionLivesDirector Instance { get; private set; }

        /// <summary>Where each companion out in the valley is now (tests and the journal).</summary>
        public IReadOnlyDictionary<string, CompanionPlace> Places => _figures.ToDictionary(f => f.Key, f => f.Value.Place);

        public GameObject FigureOf(string companionId) => _figures.TryGetValue(companionId, out var f) ? f.Body : null;

        private sealed class Figure
        {
            public GameObject Body;
            public CompanionPlace Place;
        }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            if (_party != null)
            {
                _party.Standing.WatchingCompanions = Enumerable.Empty<string>;
            }
        }

        private void Update()
        {
            if (Time.time < _nextCheck)
            {
                return;
            }

            _nextCheck = Time.time + 1f;
            Refresh(false);
        }

        /// <summary>Checks everyone now (force: move even those in sight; a load or a test).</summary>
        public void Refresh(bool force)
        {
            var party = GameSession.PartyForScene();
            var settings = CompanionLives.Settings(ContentSource.Registry);
            if (party != _party)
            {
                _party = party;
                force = true;
                if (party != null)
                {
                    party.Standing.WatchingCompanions = Watching;
                }
            }

            var here = party != null && SceneManager.GetActiveScene().name == settings.Scene;
            var lives = here ? CompanionLives.InTheValley(party, settings).ToList() : new List<CompanionLifeData>();
            foreach (var gone in _figures.Keys.Where(id => lives.All(l => l.Companion != id)).ToList())
            {
                if (_figures[gone].Body != null)
                {
                    Destroy(_figures[gone].Body);
                }

                _figures.Remove(gone);
            }

            if (here)
            {
                HideTownFigures(party, settings);
            }

            var leader = FindAnyObjectByType<PartyController>()?.Leader;
            foreach (var life in lives)
            {
                if (!_figures.TryGetValue(life.Companion, out var figure))
                {
                    figure = new Figure { Body = Spawn(life) };
                    _figures[life.Companion] = figure;
                    force = true;
                }

                var place = CompanionLives.Now(party, life, settings, party.Clock.Minutes,
                    spot => leader != null && RoutineSpot.Find(spot) is RoutineSpot s ? Vector3.Distance(s.transform.position, leader.transform.position) : (double?)null);
                var inSight = leader != null && figure.Body != null && figure.Body.activeSelf
                    && Vector3.Distance(figure.Body.transform.position, leader.transform.position) < SeenWithin;
                var moved = figure.Place == null || figure.Place.Spot != place.Spot;
                if (moved && inSight && !force && place.Shown)
                {
                    continue; // they stay put while watched, and go on when the party has gone
                }

                figure.Place = place;
                if (figure.Body == null)
                {
                    continue;
                }

                var spot = place.Shown ? RoutineSpot.Find(place.Spot) : null;
                figure.Body.SetActive(spot != null);
                if (spot != null && (moved || force))
                {
                    var at = spot.PointFor(life.Companion.GetHashCode());
                    if (NavMesh.SamplePosition(at, out var hit, 4f, NavMesh.AllAreas))
                    {
                        at = hit.position;
                    }

                    figure.Body.transform.position = at;
                    figure.Body.transform.rotation = Quaternion.Euler(0f, spot.transform.eulerAngles.y + 180f, 0f);
                }
            }
        }

        /// <summary>A companion who has joined (in the party or waiting) is no longer also a townsperson at their old post.</summary>
        private static void HideTownFigures(PartyState party, CompanionLivesSettingsData settings)
        {
            foreach (var life in settings.Companions.Where(l => !string.IsNullOrEmpty(l.TownFigure) && party.FindCompanion(l.Companion) != null))
            {
                foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects().Where(r => r.name == "People" || r.name == "Life"))
                {
                    foreach (var t in root.GetComponentsInChildren<Transform>(false).Where(t => t.name == life.TownFigure && t.GetComponent<Interactable>() != null))
                    {
                        t.gameObject.SetActive(false);
                    }
                }
            }
        }

        /// <summary>Companions out in the valley near enough to the party to see what it does.</summary>
        private IEnumerable<string> Watching()
        {
            var leader = FindAnyObjectByType<PartyController>()?.Leader;
            var range = CompanionLives.Settings(ContentSource.Registry).SeeRange;
            if (leader == null)
            {
                return Enumerable.Empty<string>();
            }

            return _figures.Where(f => f.Value.Body != null && f.Value.Body.activeSelf
                && Vector3.Distance(f.Value.Body.transform.position, leader.transform.position) <= range).Select(f => f.Key).ToList();
        }

        private GameObject Spawn(CompanionLifeData life)
        {
            var companion = ContentSource.Registry.Get<CompanionData>(life.Companion);
            var root = GameObject.Find(RootName) ?? new GameObject(RootName);
            var body = new GameObject(companion.Name);
            body.transform.SetParent(root.transform, false);
            var template = PartyFigures.TemplateOf(life.Companion);
            if (template != null)
            {
                var model = Instantiate(template, body.transform);
                model.name = PartyFigures.FigureName;
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.SetActive(true);
            }
            else
            {
                // No model in this scene: a plain stand-in of a person's size.
                var stand = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(stand.GetComponent<Collider>());
                stand.transform.SetParent(body.transform, false);
                stand.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                stand.transform.localScale = new Vector3(0.5f, 0.9f, 0.5f);
            }

            var box = body.AddComponent<CapsuleCollider>();
            box.isTrigger = true; // clickable, without cutting the NavMesh
            box.center = new Vector3(0f, 0.9f, 0f);
            box.height = 1.8f;
            box.radius = 0.4f;
            body.AddComponent<Interactable>().MakeTalk(companion.ShortName ?? companion.Name, life.Node);
            return body;
        }
    }
}
