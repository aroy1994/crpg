using System.Collections;
using System.Linq;
using Crpg.Game.Exploration;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// FF-1: the valley lives: wildlife with models is about at its hours and reacts to the party, the wind and the
    /// sun move, leaves fall near trees, mist lies in the morning, and windows light as households come home.
    /// </summary>
    public class NatureSceneTests
    {
        [UnitySetUp]
        public IEnumerator Fresh()
        {
            GameSession.Clear();
            Crpg.Unity.Story.StoryDirector.BanterOn = false;
            NamedLife.Off = true;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Forget()
        {
            Crpg.Unity.Story.StoryDirector.BanterOn = true;
            NamedLife.Off = false;
            GameSession.Clear();
            yield return null;
        }

        private static IEnumerator Open(int hour)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode($"Assets/_Project/Scenes/{SceneNames.Silverdell}.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var party = GameSession.PartyForScene();
            Assert.IsNotNull(party);
            party.Clock.Advance(TimeOfDay.MinutesUntilHour(party.Clock.Minutes, hour));
            yield return new WaitForSeconds(1.2f);
#else
            Assert.Ignore("Runs in the editor only.");
            yield break;
#endif
        }

        private static Animal[] Of(string kind) => Object.FindObjectsByType<Animal>(FindObjectsSortMode.None).Where(a => a.Kind == kind).ToArray();

        private static void LookAt(Vector3 at)
        {
            var rig = Object.FindAnyObjectByType<IsometricCameraRig>();
            rig.SetFollowTarget(null);
            rig.LookAt(at);
        }

        [UnityTest]
        public IEnumerator ByDay_TheBirdsAreOut_AndTheOwlSleeps()
        {
            yield return Open(11);
            Assert.IsNotNull(NatureDirector.Instance, "the valley has its nature director");
            Assert.GreaterOrEqual(Of("crow").Length, 9);
            Assert.GreaterOrEqual(Of("sparrow").Length, 10);
            Assert.AreEqual(2, Of("heron").Length);
            Assert.GreaterOrEqual(Of("squirrel").Length, 6);
            Assert.GreaterOrEqual(Of("fish").Length, 7);
            LookAt(new Vector3(-46f, 0f, -50f));
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(Of("crow").Where(c => Vector3.Distance(c.transform.position, new Vector3(-46f, 0f, -50f)) < 15f).Any(c => c.Shown), "crows on the fields by day");
            LookAt(new Vector3(-22f, 0f, 19f));
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(Of("owl").First(o => Vector3.Distance(Flat(o.transform.position), new Vector3(-22f, 0f, 19f)) < 4f).Shown, "the owl sleeps by day");
        }

        [UnityTest]
        public IEnumerator AtNight_TheOwlIsOut_AndTheCrowsAreGone()
        {
            yield return Open(23);
            LookAt(new Vector3(-22f, 0f, 19f));
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(Of("owl").First(o => Vector3.Distance(Flat(o.transform.position), new Vector3(-22f, 0f, 19f)) < 4f).Shown, "the owl at night");
            Assert.IsFalse(Of("crow").Any(c => c.Shown), "no crows at night");
            Assert.IsTrue(Of("moths").Any(m => m.Shown), "moths about the lamps");
        }

        [UnityTest]
        public IEnumerator Crows_LiftOff_WhenThePartyComes()
        {
            yield return Open(11);
            var crow = Of("crow").Where(c => Vector3.Distance(Flat(c.transform.position), new Vector3(-46f, 0f, -50f)) < 15f).First();
            LookAt(crow.transform.position);
            yield return new WaitForSeconds(1.2f);
            var start = crow.transform.position;
            OpeningSceneTests.Warp(start + new Vector3(1.5f, 0f, 0f));
            var flew = false;
            for (var t = 0f; t < 2f && !flew; t += Time.deltaTime)
            {
                flew = crow.Airborne && crow.transform.position.y > start.y + 0.5f;
                yield return null;
            }

            Assert.IsTrue(flew, "the crow flies up from the party");
        }

        [UnityTest]
        public IEnumerator TheWindBlows_LeavesFall_AndMistLiesInTheMorning()
        {
            yield return Open(7);
            var nature = NatureDirector.Instance;
            Assert.Greater(NatureDirector.WindStrength, 0.05f);
            Assert.Greater(nature.MistNow, 0.2f, "morning mist at seven");
            LookAt(new Vector3(-100f, 0f, -50f));
            yield return new WaitForSeconds(4f);
            Assert.Greater(nature.FallingLeaves, 0, "leaves fall in the Dellwood");
        }

        [UnityTest]
        public IEnumerator TheSun_CrossesTheSky_ThroughTheDay()
        {
            yield return Open(8);
            var sun = RenderSettings.sun != null ? RenderSettings.sun : Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l => l.type == LightType.Directional);
            var morning = sun.transform.eulerAngles;
            var party = GameSession.PartyForScene();
            party.Clock.Advance(TimeOfDay.MinutesUntilHour(party.Clock.Minutes, 16));
            yield return new WaitForSeconds(0.5f);
            var afternoon = sun.transform.eulerAngles;
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(morning.y, afternoon.y)), 20f, "the sun swings round from morning to afternoon");
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
