using System.Collections;
using System.Linq;
using Crpg.Game.Sneaking;
using Crpg.Unity.Exploration;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// H-16 (owner): in Silverdell by day, townsfolk don't raise the stealth alarm at a hero walking openly in front of
    /// them; once the party sneaks, they watch again by the GG-0 rules.
    /// </summary>
    public class TownCalmSceneTests
    {
        [UnityTearDown]
        public IEnumerator Clean()
        {
            SneakMode.On = false;
            WatchDirector.GaitOverride = null;
            NamedLife.Off = false;
            GameSession.Clear();
            yield return null;
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator Townsfolk_ByDay_LetAWalkingHeroBe_ButWatchASneakingOne()
        {
            GameSession.Clear();
            var party = TownLifeSceneTests.TownAt(10);
            party.WeatherOverride = Crpg.Game.World.WeatherKind.Clear;
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(1f);
            var settings = WatchDirector.Instance.Settings;
            var person = Object.FindObjectsByType<NamedLife>(FindObjectsSortMode.None)
                .Where(l => l.IsShown && l.Person != null && !StealthRules.TownsfolkWatch(false, l.Person.Id, settings))
                .OrderBy(l => l.name).FirstOrDefault();
            Assert.IsNotNull(person, "townsfolk about at ten");
            NamedLife.Off = true; // they stand still for the test
            ExplorationController.Instance.Roller = new ExplorationSceneTests.FixedDice(1);

            // Walking about two strides in front of them, in their view, in daylight.
            SneakMode.On = false;
            WatchDirector.GaitOverride = Gait.Walk;
            Assert.IsTrue(NavMesh.SamplePosition(person.transform.position + (person.transform.forward * 2f), out var hit, 2f, NavMesh.AllAreas));
            OpeningSceneTests.Warp(hit.position);
            Physics.SyncTransforms();
            yield return new WaitForSeconds(3f);
            var alarmed = NamedLife.Everyone.Where(l => l != null && l.IsShown && l.Person != null && !StealthRules.TownsfolkWatch(false, l.Person.Id, settings))
                .Where(l => WatchDirector.Instance.StateOf(l) != AlertState.Unaware).Select(l => l.name).ToList();
            CollectionAssert.IsEmpty(alarmed, "nobody is suspicious of a hero just walking by");

            // Sneaking with a bad roll in front of them: now they notice.
            SneakMode.On = true;
            WatchDirector.GaitOverride = Gait.Sneak;
            yield return new WaitForSeconds(3f);
            Assert.AreNotEqual(AlertState.Unaware, WatchDirector.Instance.StateOf(person), "a sneak in plain view is noticed");
        }
    }
}
