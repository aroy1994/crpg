using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// QB-7 "Characters up close", in Silverdell: the Lucky Strike at dusk holds no more than its cap, its people sit on
    /// its seats or stand a pace apart (QB-0's capture had forty in one clump through the tables), and the walkers turn
    /// like people; the feet and the small life run on the figures near the view.
    /// </summary>
    public class CharactersUpCloseSceneTests
    {
        [UnitySetUp]
        public IEnumerator Fresh()
        {
            GameSession.Clear();
            Crpg.Unity.Story.StoryDirector.BanterOn = false;
            NamedLife.RainOverride = false;
            RoutineWalker.RainOverride = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Forget()
        {
            Crpg.Unity.Story.StoryDirector.BanterOn = true;
            NamedLife.RainOverride = null;
            RoutineWalker.RainOverride = null;
            GameSession.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheLuckyStrike_AtDusk_HoldsItsCap_SeatedOrAPaceApart()
        {
            TownLifeSceneTests.TownAt(20);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(1f);

            var book = CrowdPlaces.BookOf(Crpg.Game.World.TownPeople.Tavern);
            Assert.IsNotNull(book, "the Lucky Strike is laid out as a gathering place");
            Assert.That(book.Count, Is.LessThanOrEqualTo(book.Cap), "never more than its cap");
            Assert.That(book.Count, Is.GreaterThan(0), "someone is in of an evening");
            Assert.That(book.Points.Count(p => p.Seat), Is.GreaterThanOrEqualTo(6), "its benches and stools are its seats");

            var spot = RoutineSpot.Find(Crpg.Game.World.TownPeople.Tavern).transform.position;
            var people = new List<(string who, Vector3 at, bool seated)>();
            foreach (var life in Object.FindObjectsByType<NamedLife>(FindObjectsSortMode.None).Where(l => l.IsShown && !l.IsWalking))
            {
                people.Add((life.name, life.transform.position, life.Using != null));
            }

            foreach (var walker in Object.FindObjectsByType<RoutineWalker>(FindObjectsSortMode.None).Where(w => w.IsOut))
            {
                people.Add((walker.name, walker.transform.position, false));
            }

            var inside = people.Where(p => Flat(p.at - spot).magnitude <= 4.5f).ToList();
            Assert.That(inside.Count, Is.LessThanOrEqualTo(book.Cap + 3), "the room holds its cap (and the keeper and staff at their posts)");
            var standing = inside.Where(p => !p.seated).ToList();
            for (var i = 0; i < standing.Count; i++)
            {
                for (var j = i + 1; j < standing.Count; j++)
                {
                    Assert.That(Flat(standing[i].at - standing[j].at).magnitude, Is.GreaterThan(0.6f), $"{standing[i].who} and {standing[j].who} stand in each other");
                }
            }
        }

        [UnityTest]
        public IEnumerator Walkers_TurnLikePeople_AndTheSmallLifeAndFeetRun()
        {
            TownLifeSceneTests.TownAt(12);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(1f);

            Assert.IsNotNull(IdleLifeDirector.Instance, "the small life runs in town");
            Assert.IsNotNull(FootGrounding.Instance, "and the feet with it");
            var leader = Object.FindAnyObjectByType<PartyController>().Leader;
            Assert.IsNotNull(leader.GetComponent<TurnInPlace>(), "the party turns like people");
            var walker = Object.FindObjectsByType<RoutineWalker>(FindObjectsSortMode.None).FirstOrDefault();
            if (walker != null)
            {
                Assert.IsNotNull(walker.GetComponent<TurnInPlace>(), "so do the townsfolk");
            }

            // Send the leader back the way they face: they turn on the spot first, never in one frame.
            var before = leader.transform.eulerAngles.y;
            leader.MoveTo(leader.transform.position - (leader.transform.forward * 4f));
            yield return null;
            yield return null;
            var after = leader.transform.eulerAngles.y;
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(before, after)), Is.LessThan(90f), "no spin round in a frame or two");
            yield return new WaitForSeconds(1.5f);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(leader.transform.eulerAngles.y, before)), Is.GreaterThan(120f), "and then faces the way they go");
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
