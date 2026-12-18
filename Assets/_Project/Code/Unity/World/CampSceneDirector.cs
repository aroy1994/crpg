using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Animation;
using Crpg.Game.World;
using Crpg.Unity.Content;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Exploration;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.World
{
    /// <summary>
    /// FF-12: the rest as a short scene. The party gathers at the nearest fire (a camp fire, the inn's hearth, the
    /// Company's fire) or lights its own, sits in a ring facing it, and the camp node (settings.camp) runs: the meal,
    /// the watch, wounds, tonight's camp conversation. When the scene ends with sleep the usual rest follows (its fade,
    /// the clock, dreams after); walking away ends it with no rest.
    /// </summary>
    public sealed class CampSceneDirector : MonoBehaviour
    {
        public const string FireName = "Camp Fire (lit by the party)";

        private Action _sleep;
        private bool _running;
        private GameObject _litFire;
        private readonly List<PartyMember> _seated = new List<PartyMember>();

        public static CampSceneDirector Instance { get; private set; }

        /// <summary>Players who'd rather just rest (and tests of the rest itself) skip the scene.</summary>
        public static bool Skip { get; set; }

        public bool Running => _running;

        /// <summary>Where the party gathered (tests and screenshots).</summary>
        public Vector3 FireAt { get; private set; }

        /// <summary>The middle of the ring the party sits in (the floor nearest the fire).</summary>
        public Vector3 RingAt { get; private set; }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>Starts the scene; <paramref name="sleep"/> runs the rest once the party goes to sleep. False if it can't run here.</summary>
        public bool Begin(Action sleep)
        {
            var party = GameSession.PartyForScene();
            var exploration = FindAnyObjectByType<ExplorationController>();
            var dialogue = FindAnyObjectByType<DialogueController>();
            var controller = FindAnyObjectByType<PartyController>();
            if (Skip || _running || party == null || exploration == null || dialogue == null || controller == null || controller.Leader == null)
            {
                return false;
            }

            var settings = CampScene.Settings(ContentSource.Registry);
            var night = CampScene.Begin(party, exploration.CurrentArea?.Id);
            _sleep = sleep;
            _running = true;
            Gather(controller, settings, settings.PlaceFor(exploration.CurrentArea?.Id), night);
            dialogue.StartConversation(settings.Node, string.Empty);
            return true;
        }

        private void Update()
        {
            if (!_running || DialogueController.IsAnyOpen)
            {
                return;
            }

            // The scene is over.
            _running = false;
            foreach (var member in _seated.Where(m => m != null))
            {
                SetPose(member, StoryPose.Standing);
            }

            _seated.Clear();
            var sleep = CampScene.Current != null && CampScene.Current.Sleep;
            if (sleep)
            {
                _sleep?.Invoke();
            }
            else
            {
                CampScene.End();
            }

            if (_litFire != null)
            {
                // It burns through the night's fade, then it's gone (no fire is left lit behind the party).
                Destroy(_litFire, sleep ? 8f : 0f);
                _litFire = null;
            }
        }

        private void Gather(PartyController controller, Crpg.Data.CampSettingsData settings, Crpg.Data.CampPlaceData place, Crpg.Game.World.CampNight night)
        {
            var leader = controller.Leader.transform.position;
            var fire = FindObjectsByType<Light>(FindObjectsInactive.Exclude)
                .Where(l => l.name.IndexOf("Fire", StringComparison.OrdinalIgnoreCase) >= 0 || l.name.IndexOf("Hearth", StringComparison.OrdinalIgnoreCase) >= 0)
                .Select(l => l.transform.position)
                .Where(p => Vector3.Distance(Flat(p), Flat(leader)) <= settings.FireRange)
                .OrderBy(p => Vector3.Distance(p, leader))
                .Cast<Vector3?>()
                .FirstOrDefault();
            if (fire == null)
            {
                var at = leader + controller.Leader.transform.forward * 2f;
                if (NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas))
                {
                    at = hit.position;
                }

                fire = at;
                if (place.LightsFire)
                {
                    _litFire = LightFire(at);
                }
            }

            FireAt = fire.Value;
            // A hearth sits in a wall: the ring is drawn from the floor nearest it, and a seat stops short of a wall
            // rather than landing in the street on the other side.
            var floor = NavMesh.SamplePosition(FireAt, out var near, 4f, NavMesh.AllAreas) ? near.position : FireAt;
            RingAt = floor;
            var members = controller.Members.Where(m => m != null && m.isActiveAndEnabled).ToList();
            for (var i = 0; i < members.Count; i++)
            {
                var angle = (i / (float)Math.Max(1, members.Count)) * Mathf.PI * 2f + 0.6f;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var seat = floor + direction * (float)settings.RingRadius;
                if (NavMesh.Raycast(floor, seat, out var wall, NavMesh.AllAreas))
                {
                    seat = wall.position - direction * 0.3f;
                }
                else if (NavMesh.SamplePosition(seat, out var hit, 1f, NavMesh.AllAreas))
                {
                    seat = hit.position;
                }

                var member = members[i];
                if (member.Agent != null && member.Agent.isOnNavMesh)
                {
                    member.Agent.Warp(seat);
                    member.Agent.ResetPath();
                }
                else
                {
                    member.transform.position = seat;
                }

                var look = Flat(FireAt) - Flat(seat);
                if (look.sqrMagnitude > 0.01f)
                {
                    member.transform.rotation = Quaternion.LookRotation(look);
                }

                SetPose(member, StoryPose.Kneeling);
                _seated.Add(member);
            }
        }

        /// <summary>A small fire the party lights where there's none: the ring model if this scene has it, a warm light and smoke.</summary>
        private static GameObject LightFire(Vector3 at)
        {
            var root = new GameObject(FireName);
            root.transform.position = at;
            var model = Resources.Load<GameObject>("Camp/Campfire");
            if (model != null)
            {
                Instantiate(model, root.transform).transform.localPosition = Vector3.zero;
            }

            var light = new GameObject("Fire").AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.58f, 0.28f);
            light.range = 9f;
            light.intensity = 2.2f;
            return root;
        }

        private static void SetPose(PartyMember member, StoryPose pose)
        {
            var figure = member.GetComponentInChildren<Crpg.Unity.Art.FigureAnimator>();
            if (figure != null)
            {
                figure.SetPose(pose);
            }
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
