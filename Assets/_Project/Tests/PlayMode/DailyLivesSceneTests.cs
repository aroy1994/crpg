using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// EE-3: in Silverdell every scheduled person is found and given their day, and every spot their days name is in
    /// the scene; at midday the smith is at the forge, at night out of sight; rain sends Father Tobin's evening walk in.
    /// </summary>
    public class DailyLivesSceneTests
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

        private static IEnumerator Open(string scene)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode($"Assets/_Project/Scenes/{scene}.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
#else
            Assert.Ignore("Runs in the editor only.");
            yield break;
#endif
        }

        private static NamedLife Life(string person) =>
            Object.FindObjectsByType<NamedLife>(FindObjectsInactive.Include).FirstOrDefault(l => l.Schedule.Person == person);

        [UnityTest]
        public IEnumerator EveryScheduledPerson_IsFound_AndEverySpotIsInTheScene()
        {
            yield return Open(SceneNames.Silverdell);
            var lives = Object.FindObjectsByType<NamedLife>(FindObjectsInactive.Include).Select(l => l.Schedule.Id).ToList();
            foreach (var schedule in ContentSource.Registry.OfType<ScheduleData>())
            {
                Assert.That(lives, Does.Contain(schedule.Id), schedule.Person + " isn't in Silverdell's People");
                foreach (var spot in schedule.Slots.SelectMany(s => s.Spots).Append(schedule.Shelter).Where(s => s != null && s != ScheduleData.Post).Distinct())
                {
                    Assert.That(RoutineSpot.Find(spot), Is.Not.Null, $"{schedule.Id}: no spot {spot}");
                }
            }
        }

        [UnityTest]
        public IEnumerator TheSmith_WorksAtMidday_AndIsOutOfSightAtNight()
        {
            var party = TownLifeSceneTests.TownAt(14);
            yield return Open(SceneNames.Silverdell);
            yield return new WaitForSeconds(0.2f);
            var smith = Life("Ironvein Smithy");
            Assert.That(smith, Is.Not.Null);
            Assert.That(smith.IsShown, Is.True, "at the forge in the afternoon");
            Assert.That(Vector3.Distance(smith.transform.position, smith.Post), Is.LessThan(0.5f));

            party.Clock.Advance(Crpg.Game.Exploration.TimeOfDay.MinutesUntilHour(party.Clock.Minutes, 1));
            yield return Open(SceneNames.Silverdell);
            yield return new WaitForSeconds(0.2f);
            smith = Life("Ironvein Smithy");
            Assert.That(smith.Step.Activity, Is.EqualTo(ScheduleData.Sleep));
            Assert.That(smith.IsShown, Is.False, "asleep at home");
            Assert.That(smith.GetComponentsInChildren<Collider>().All(c => !c.enabled), Is.True, "no click target while indoors");
        }

        [UnityTest]
        public IEnumerator Rain_SendsFatherTobinsEveningWalkToShelter()
        {
            var party = TownLifeSceneTests.TownAt(18);
            party.Clock.Advance(30);
            NamedLife.RainOverride = true;
            yield return Open(SceneNames.Silverdell);
            yield return new WaitForSeconds(0.2f);
            var tobin = Life("Father Tobin");
            Assert.That(tobin.Step.Sheltering, Is.True);
            var shelter = RoutineSpot.Find(tobin.Schedule.Shelter).transform.position;
            Assert.That(Vector3.Distance(Flat(tobin.transform.position), Flat(shelter)), Is.LessThan(4f), "in the porch");
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
