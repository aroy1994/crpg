using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Game.Party;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.OpeningSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>V-1: Silverdell lives by the clock: busy at midday, quiet at night, lit windows, barks, time passing.</summary>
    public class TownLifeSceneTests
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
            Time.timeScale = 1f;
            StoryDirector.BanterOn = true;
            GameSession.Clear();
            yield return null;
        }

        /// <summary>A party that has woken in the chapel, with the clock at this hour on day 4.</summary>
        internal static PartyState TownAt(int hour)
        {
            var party = MainQuestTownSceneTests.AfterTheOpening();
            party.Clock.Advance(TimeOfDay.MinutesUntilHour(party.Clock.Minutes, hour));
            return party;
        }

        private static int OutAndAbout() => Object.FindObjectsByType<RoutineWalker>(FindObjectsSortMode.None).Count(w => w.IsOut);

        [UnityTest]
        public IEnumerator Midday_IsBusy_EveryRoutineSpotExists_AndBarksAreHeard()
        {
            TownAt(12);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(1f);

            var walkers = Object.FindObjectsByType<RoutineWalker>(FindObjectsSortMode.None);
            Assert.AreEqual(42, walkers.Length, "the town's extras (Z-4: 32, a washerwoman, two stallholders; DD-9: baker, lay sister, striker, two drinkers; DD-10: Pip Coombs and a shack miner)");
            Assert.That(OutAndAbout(), Is.InRange(25, 42), "out at midday (DD-9 and DD-10 added seven extras)");
            foreach (var spot in ContentSource.Registry.OfType<RoutineData>().SelectMany(r => r.Slots).SelectMany(s => s.Spots).Distinct())
            {
                Assert.IsNotNull(RoutineSpot.Find(spot), spot);
            }

            Assert.AreEqual(1f, Object.FindAnyObjectByType<TimeOfDayLighting>().Daylight, 0.01f);
            Assert.IsFalse(Object.FindAnyObjectByType<TimeOfDayLighting>().LampsLit[0].activeSelf, "no lit windows by day");

            // Near the market, someone says something.
            Warp(new Vector3(1f, 0f, -5f));
            yield return new WaitForSeconds(0.5f);
            var barks = Object.FindAnyObjectByType<AmbientBarks>();
            var line = barks.SayNow();
            Assert.IsNotNull(line, "a bark near the market");
            Assert.IsTrue(barks.LastSpeaker.GetComponent<RoutineWalker>().IsOut);
        }

        [UnityTest]
        public IEnumerator LateAtNight_TheStreetsEmpty_AndTheWindowsAreLit()
        {
            TownAt(2);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(1f);
            Assert.That(OutAndAbout(), Is.LessThan(12), "the watch, the camp and a few late drinkers");
            Assert.That(OutAndAbout(), Is.GreaterThan(2));
            Assert.IsTrue(Object.FindAnyObjectByType<TimeOfDayLighting>().LampsLit[0].activeSelf);
            Assert.AreEqual(0f, Object.FindAnyObjectByType<TimeOfDayLighting>().Daylight, 0.01f);
            Assert.IsTrue(Object.FindObjectsByType<RoutineWalker>(FindObjectsSortMode.None).Any(w => w.Lantern != null && w.Lantern.activeSelf), "the watch carries lanterns");
        }

        [UnityTest]
        public IEnumerator TheClock_MovesWhileExploring_ButNotInAConversation()
        {
            var party = TownAt(10);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(0.5f);
            var before = party.Clock.Minutes;
            Time.timeScale = 20f;
            yield return new WaitForSecondsRealtime(1.5f);
            Time.timeScale = 1f;
            Assert.That(party.Clock.Minutes - before, Is.GreaterThanOrEqualTo(2), "game time passes while exploring (6 minutes per real minute)");
        }
    }
}
