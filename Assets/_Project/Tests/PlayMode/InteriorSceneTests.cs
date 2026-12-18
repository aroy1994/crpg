using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Unity.Content;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>FF-14: every room in the data is in the town: its street door takes the party in, its way out brings them back.</summary>
    public class InteriorSceneTests
    {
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

        [UnityTest]
        public IEnumerator EveryRoom_CanBeWalkedInto_AndOutOf()
        {
            TownLifeSceneTests.TownAt(12);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(1f);
            var set = ContentSource.Registry.Get<InteriorSetData>("interiors.silverdell");
            var party = Object.FindAnyObjectByType<PartyController>();
            var doors = Object.FindObjectsByType<HomeDoor>(FindObjectsSortMode.None);
            var problems = new System.Collections.Generic.List<string>();
            foreach (var room in set.Rooms.Where(r => string.IsNullOrEmpty(r.Locked)))
            {
                var inDoor = doors.FirstOrDefault(d => d.HomeId == room.Id && !d.LeadsOut);
                var outDoor = doors.FirstOrDefault(d => d.HomeId == room.Id && d.LeadsOut);
                var home = Object.FindObjectsByType<HomeInterior>(FindObjectsSortMode.None).FirstOrDefault(h => h.HomeId == room.Id);
                if (inDoor == null || outDoor == null || home == null)
                {
                    problems.Add(room.Id + ": not built");
                    continue;
                }

                // Stand at the door (on the NavMesh), go in.
                if (!NavMesh.SamplePosition(inDoor.transform.position, out var near, 2.5f, NavMesh.AllAreas))
                {
                    problems.Add(room.Id + ": no ground by its door " + inDoor.transform.position);
                    continue;
                }

                foreach (var member in party.Members.Where(m => m.Agent != null && m.Agent.isActiveAndEnabled))
                {
                    member.Agent.Warp(near.position);
                }

                Debug.Log("FF-14 room " + room.Id);

                yield return null;
                inDoor.Use();
                yield return new WaitUntil(() => !inDoor.Busy);
                if (HomeInterior.At(party.Leader.transform.position) != home)
                {
                    problems.Add(room.Id + ": the door didn't take the party in");
                    continue;
                }

                outDoor.Use();
                yield return new WaitUntil(() => !outDoor.Busy);
                if (HomeInterior.At(party.Leader.transform.position) == home)
                {
                    problems.Add(room.Id + ": the way out didn't lead out");
                }
            }

            // The manor's private rooms: a door that won't open.
            Assert.IsTrue(doors.Any(d => d.HomeId == "room.manor-private"), "the private rooms have a (locked) door");
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
    }
}
