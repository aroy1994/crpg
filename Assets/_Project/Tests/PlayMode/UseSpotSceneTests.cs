using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// FF-A: Silverdell's use spots are all in the scene and walkable from the road in; over a day at least 30 people
    /// sit, work, lean or kneel somewhere; no two ever share a spot; the smith works his anvil.
    /// </summary>
    public class UseSpotSceneTests
    {
        [UnitySetUp]
        public IEnumerator Fresh()
        {
            GameSession.Clear();
            Crpg.Unity.Story.StoryDirector.BanterOn = false;
            NamedLife.RainOverride = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Forget()
        {
            Crpg.Unity.Story.StoryDirector.BanterOn = true;
            NamedLife.RainOverride = null;
            GameSession.Clear();
            yield return null;
        }

        private static NamedLife[] Lives() => Object.FindObjectsByType<NamedLife>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        [UnityTest]
        public IEnumerator EveryUseSpot_IsInTheScene_AndReachable()
        {
            TownLifeSceneTests.TownAt(11);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            var leader = Object.FindAnyObjectByType<Crpg.Unity.Movement.PartyController>().Leader.transform.position;
            Assert.That(NavMesh.SamplePosition(leader, out var from, 3f, NavMesh.AllAreas), Is.True);
            var problems = new List<string>();
            foreach (var data in ContentSource.Registry.OfType<UseSpotSetData>().Where(s => s.Scene == SceneNames.Silverdell).SelectMany(s => s.Spots))
            {
                var spot = UseSpot.Find(data.Id);
                if (spot == null)
                {
                    problems.Add(data.Id + ": not in the scene");
                    continue;
                }

                var path = new NavMeshPath();
                if (!NavMesh.SamplePosition(spot.transform.position, out var to, 1f, NavMesh.AllAreas)
                    || !NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                {
                    problems.Add($"{data.Id} at {spot.transform.position}: can't be walked to");
                }
            }

            Assert.That(problems, Is.Empty);
        }

        [UnityTest]
        public IEnumerator OverADay_ThirtyPeopleSitWorkOrLean_AndNoTwoShareASpot()
        {
            var busy = new HashSet<string>();
            foreach (var hour in new[] { 8, 10, 12, 15, 17, 19, 21 })
            {
                GameSession.Clear();
                TownLifeSceneTests.TownAt(hour);
                yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
                yield return new WaitForSeconds(1.5f);
                var lives = Lives().Where(l => l.Person != null).ToList();
                var using_ = lives.Where(l => l.Using != null).ToList();
                var shared = using_.GroupBy(l => l.Using).Where(g => g.Count() > 1).Select(g => g.Key.Id).ToList();
                Assert.That(shared, Is.Empty, $"two people on one spot at {hour}:00");
                foreach (var life in using_)
                {
                    Assert.That(life.Using.Occupant, Is.EqualTo(life), life.Person.Id);
                }

                foreach (var life in lives.Where(l => l.IsShown && (l.Using != null || l.Playing != "idle")))
                {
                    busy.Add(life.Person.Id);
                }
            }

            Assert.That(busy.Count, Is.GreaterThanOrEqualTo(30), "people sitting, working, leaning or kneeling over the day: " + string.Join(", ", busy));
        }

        [UnityTest]
        public IEnumerator TheSmith_WorksHisAnvil()
        {
            TownLifeSceneTests.TownAt(10);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(1f);
            var smith = Lives().First(l => l.Person != null && l.Person.Id == "person.durgan-ironvein");
            Assert.That(smith.Using, Is.Not.Null, "at work at ten");
            Assert.That(smith.Using.Kind, Is.EqualTo(UseKinds.Anvil));
            Assert.That(smith.Playing, Is.EqualTo("strike").Or.EqualTo("Life_Work_Hammer"), "the hammering clip, or its stand-in when the clips aren't imported");
        }
    }
}
