using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Unity.Content;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// H-15: the chapel's altars, candles and tithe box show their name under the pointer and can be clicked, also
    /// with the hero standing right in front of one (between it and the camera), as a player who walked up to it is.
    /// </summary>
    public class ChapelSpotsSceneTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            StoryDirector.BanterOn = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            StoryDirector.BanterOn = true;
            GameSession.Clear();
            yield return null;
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator EveryChapelSpot_IsPickedUnderThePointer_EvenWithTheHeroInFront()
        {
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Chapel, "chapel.door");
            yield return new WaitForSeconds(0.5f);
            var camera = Camera.main;
            Assert.IsNotNull(camera, "the game camera");
            var look = camera.transform.forward;
            var spots = Object.FindObjectsByType<ActivitySpot>(FindObjectsSortMode.None).ToDictionary(s => s.Id);
            foreach (var data in ContentSource.Registry.Get<ActivitySetData>("activities.chapel").Spots)
            {
                Assert.IsTrue(spots.TryGetValue(data.Id, out var spot), data.Id + " is in the chapel");
                var interactable = spot.GetComponent<Interactable>();
                var box = spot.GetComponent<Collider>().bounds;
                var center = new Vector3(box.center.x, box.min.y + 0.3f, box.center.z); // low, so the hero's body is in the way

                // The hero stands on the floor just in front of it, on the camera's side.
                var front = center - new Vector3(look.x, 0f, look.z).normalized * 0.9f;
                Assert.IsTrue(NavMesh.SamplePosition(new Vector3(front.x, 0f, front.z), out var floor, 1.5f, NavMesh.AllAreas), data.Id);
                OpeningSceneTests.Warp(floor.position);
                yield return null;
                Physics.SyncTransforms();

                var ray = new Ray(center - (look * 30f), look);
                Assert.IsTrue(Physics.Raycast(ray, out var first, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide), data.Id);
                var heroInFront = first.collider.GetComponentInParent<PartyMember>() != null;
                Assert.IsTrue(WorldPick.Raycast(ray, out var hit, usablePastParty: true), data.Id + ": the ray hits something");
                Assert.AreSame(interactable, hit.collider.GetComponentInParent<Interactable>(), $"{data.Id}: the pointer finds {hit.collider.name} instead (hero in front: {heroInFront})");
                Assert.IsFalse(string.IsNullOrWhiteSpace(interactable.HoverText), data.Id + " has a name to show");
            }
        }
    }
}
