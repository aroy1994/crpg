using System.Collections;
using System.Linq;
using Crpg.Unity.Exploration;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// FF-0: Silverdell is the Dell valley: every part of it can be walked to from the chapel with no loading screen, each
    /// part is its own area, the valley is about three times the old town, and only the parts near the camera are drawn.
    /// </summary>
    public class DellValleySceneTests
    {
        /// <summary>Somewhere in each part of the valley, its area, and what stands there.</summary>
        private static readonly (string place, Vector3 at, string area)[] Places =
        {
            ("the graveyard", new Vector3(-20f, 0f, 44f), "area.dell-graveyard"),
            ("the north footbridge's far bank", new Vector3(-30f, 0f, 62.5f), "area.silverrun"),
            ("the washing place", new Vector3(-90f, 0f, 42f), "area.dellwood"),
            ("the Hoar Stone", new Vector3(-100.5f, 0f, 16f), "area.dellwood"),
            ("the charcoal hearth", new Vector3(-96f, 0f, -24f), "area.dellwood"),
            ("Reed's Hollow", new Vector3(-101f, 0f, -80f), "area.dellwood"),
            ("the orchard", new Vector3(-48f, 0f, -80f), "area.dell-fields"),
            ("the strips", new Vector3(-44f, 0f, -50f), "area.dell-fields"),
            ("the milestone", new Vector3(1.5f, 0f, -50f), "area.silverdell-outskirts"),
            ("Brindle's farmstead", new Vector3(10f, 0f, -62f), "area.silverdell-outskirts"),
            ("the tailings ponds' board", new Vector3(64f, 0f, 41f), "area.mine-hill"),
            ("the spoil heaps", new Vector3(73.5f, 0f, 16.5f), "area.mine-hill"),
            ("the old lead workings", new Vector3(85f, 0f, 30f), "area.mine-hill"),
        };

        [UnitySetUp]
        public IEnumerator Fresh()
        {
            GameSession.Clear();
            Crpg.Unity.Story.StoryDirector.BanterOn = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Forget()
        {
            Crpg.Unity.Story.StoryDirector.BanterOn = true;
            GameSession.Clear();
            yield return null;
        }

        private static IEnumerator Open()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode($"Assets/_Project/Scenes/{SceneNames.Silverdell}.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
#else
            Assert.Ignore("Runs in the editor only.");
            yield break;
#endif
        }

        private static Vector3 OnTheGround(Vector3 at, string place)
        {
            // The valley has height: find the ground under the point first (the hills stand 10 m and more).
            // The lowest thing under the point is the ground (not a hedge's or a spoil heap's top).
            var hits = Physics.RaycastAll(at + (Vector3.up * 60f), Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore);
            if (hits.Length > 0)
            {
                at.y = hits.Min(h => h.point.y);
            }

            Assert.IsTrue(NavMesh.SamplePosition(at, out var hit, 6f, NavMesh.AllAreas), $"no walkable ground near {place} {at}");
            return hit.position;
        }

        [UnityTest]
        public IEnumerator EveryPart_IsWalkableFromTheChapel_WithNoLoadingScreen()
        {
            yield return Open();
            var chapel = OnTheGround(new Vector3(-22f, 0f, 16.5f), "the chapel door");
            var longest = 0f;
            foreach (var (place, at, _) in Places)
            {
                var there = OnTheGround(at, place);
                var path = new NavMeshPath();
                Assert.IsTrue(NavMesh.CalculatePath(chapel, there, NavMesh.AllAreas, path), $"no path to {place}");
                Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, $"the path to {place} is cut off");
                longest = Mathf.Max(longest, Length(path));
            }

            // End to end: Reed's Hollow to the old lead workings.
            var walk = new NavMeshPath();
            NavMesh.CalculatePath(OnTheGround(Places[5].at, "Reed's Hollow"), OnTheGround(Places[12].at, "the old workings"), NavMesh.AllAreas, walk);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, walk.status, "the valley can't be walked end to end");
            Debug.Log($"FF-0: the longest walk from the chapel is {longest:0} m; Reed's Hollow to the old workings is {Length(walk):0} m.");
        }

        [UnityTest]
        public IEnumerator EachPart_IsItsOwnArea()
        {
            yield return Open();
            var exploration = ExplorationController.Instance;
            Assert.IsNotNull(exploration);
            foreach (var (place, at, area) in Places)
            {
                var ground = OnTheGround(at, place);
                Assert.AreEqual(area, exploration.AreaAt(ground + Vector3.up)?.Id, $"{place} is in the wrong area");
            }
        }

        [UnityTest]
        public IEnumerator TheValley_IsAboutThreeTimesTheOldTown()
        {
            yield return Open();
            var rig = Object.FindAnyObjectByType<IsometricCameraRig>();
            var bounds = new UnityEditorBounds(rig).Pan;
            var oldTown = 120f * 80f;
            Assert.That(bounds.width * bounds.height, Is.GreaterThanOrEqualTo(oldTown * 3f), "the valley should be about three times the old town");
        }

        [UnityTest]
        public IEnumerator OnlyThePartsNearTheCamera_AreDrawn()
        {
            yield return Open();
            var streamer = ValleyStreamer.Instance;
            Assert.IsNotNull(streamer, "the valley has a streamer");
            var rig = Object.FindAnyObjectByType<IsometricCameraRig>();
            ValleySection Part(string id) => streamer.Sections.First(s => s.Id == id);

            rig.LookAt(new Vector3(80f, 0f, 20f));
            streamer.Refresh();
            Assert.IsTrue(Part("valley.mine-hill").Shown, "the mine hill is drawn when the camera is on it");
            Assert.IsFalse(Part("valley.dellwood").Shown, "the Dellwood, across the valley, isn't");

            rig.LookAt(new Vector3(-100f, 0f, -20f));
            streamer.Refresh();
            Assert.IsTrue(Part("valley.dellwood").Shown, "the Dellwood is drawn when the camera is in it");
            Assert.IsFalse(Part("valley.mine-hill").Shown, "the mine hill isn't");
            Assert.That(Part("valley.dellwood").GetComponentsInChildren<Collider>().Length, Is.GreaterThan(0), "its trees still stand when not drawn");
            yield return null;
        }

        /// <summary>
        /// PT-3 #4 (owner playtest, 19 Dec): the mill and the Dell footbridge had ended up in one spot. Now the mill stands
        /// on its own race, its wheel dipping in the race's water, well away from the footbridge, which still spans the
        /// river and carries the party across; the mill yard, the green and the Diggings are all still in reach.
        /// </summary>
        [UnityTest]
        public IEnumerator TheMill_IsOnItsOwnRace_AndTheFootbridge_StillCarriesTheParty()
        {
            yield return Open();
            var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Transform Named(string name, string parent = null) =>
                all.First(t => t.name == name && (parent == null || (t.parent != null && t.parent.name == parent)));
            Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
            float Lowest(Vector3 at) => Physics.RaycastAll(at + (Vector3.up * 60f), Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore).Min(h => h.point.y);
            float WaterAt(string ribbon, Vector3 at)
            {
                var water = Named(ribbon).GetComponent<MeshFilter>().sharedMesh.vertices.Select(v => Named(ribbon).TransformPoint(v));
                return water.OrderBy(v => Vector2.Distance(Flat(v), Flat(at))).First().y;
            }

            var mill = Named("Mill", "Environment");
            var wheel = Named("Mill Wheel");
            var deck = Named("Dell footbridge Deck");
            Assert.That(Vector2.Distance(Flat(mill.position), Flat(deck.position)), Is.GreaterThanOrEqualTo(15f), "the mill and the footbridge are apart");
            Assert.That(Vector2.Distance(Flat(wheel.position), Flat(deck.position)), Is.GreaterThanOrEqualTo(15f), "the wheel and the footbridge are apart");

            // The footbridge spans the river: water under its middle, the banks under its ends.
            var half = deck.forward * (deck.localScale.z / 2f);
            Assert.That(Lowest(deck.position), Is.LessThan(deck.position.y - 1f), "the river's bed is under the bridge's middle");
            foreach (var end in new[] { deck.position + half, deck.position - half })
            {
                Assert.That(Lowest(end), Is.GreaterThan(deck.position.y - 0.6f), $"the bridge's end at {end} rests on the bank");
            }

            // The party crosses on it: bank to bank by the bridge, not round by the wood bridge 44 m downstream.
            var east = OnTheGround(deck.position + (half * 1.6f), "the footbridge's east bank");
            var west = OnTheGround(deck.position - (half * 1.6f), "the footbridge's west bank");
            if (east.x < west.x)
            {
                (east, west) = (west, east);
            }

            var crossing = new NavMeshPath();
            Assert.IsTrue(NavMesh.CalculatePath(east, west, NavMesh.AllAreas, crossing), "no way across the footbridge");
            Assert.AreEqual(NavMeshPathStatus.PathComplete, crossing.status, "the footbridge doesn't carry the party");
            Assert.That(Length(crossing), Is.LessThan(Vector3.Distance(east, west) * 1.4f), "the way across goes over the footbridge");

            // The wheel dips into the race's water, which stands at the river's level, down in its cut below the yard.
            var race = WaterAt("Mill Race Water", wheel.position);
            var wheelBounds = wheel.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            Assert.That(race - wheelBounds.min.y, Is.InRange(0.05f, 0.8f), "the wheel's paddles dip into the race");
            Assert.That(Mathf.Abs(race - WaterAt("Silverrun Water", deck.position)), Is.LessThan(0.15f), "the race is level with the river");
            Assert.That(Lowest(wheel.position + new Vector3(0f, 0f, 3.5f)), Is.LessThan(race), "the race's bed is under its water");
            Assert.That(Lowest(mill.position + new Vector3(1f, 0f, -5f)) - race, Is.GreaterThan(0.6f), "the race's water lies below the yard");
            Assert.IsFalse(NavMesh.SamplePosition(new Vector3(wheel.position.x, race, wheel.position.z - 3.5f), out _, 0.6f, NavMesh.AllAreas), "the race can't be waded");

            // Nothing cut off: the mill yard, the green, the Diggings and the Dellwood beyond the bridge, from the chapel.
            var chapel = OnTheGround(new Vector3(-22f, 0f, 16.5f), "the chapel door");
            foreach (var (place, at) in new[]
            {
                ("the mill door", new Vector3(-66.5f, 0f, -23.6f)), ("the village green", new Vector3(-25.5f, 0f, -8.5f)), // the green's open east end (the tithe barn now stands below the green, by the race; QB-4)
                ("the Diggings", new Vector3(24f, 0f, -9f)), ("the far side of the footbridge", west),
            })
            {
                var path = new NavMeshPath();
                Assert.IsTrue(NavMesh.CalculatePath(chapel, OnTheGround(at, place), NavMesh.AllAreas, path), $"no path to {place}");
                Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, $"the path to {place} is cut off");
            }
        }

        private static float Length(NavMeshPath path)
        {
            var length = 0f;
            for (var i = 1; i < path.corners.Length; i++)
            {
                length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            }

            return length;
        }

        /// <summary>The camera's pan bounds (the map's rectangle).</summary>
        private readonly struct UnityEditorBounds
        {
            public UnityEditorBounds(IsometricCameraRig rig)
            {
                Pan = (Rect)typeof(IsometricCameraRig).GetField("panBounds", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(rig);
            }

            public Rect Pan { get; }
        }
    }
}
