using System.Collections;
using Crpg.Game.Exploration;
using Crpg.Unity.Art;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>CC-2: area looks light a scene by area and time of day, and hand the scene back when switched off.</summary>
    public class AreaLookSceneTests
    {
        private GameObject _root;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            StoryDirector.BanterOn = false;
            // A story scene left loaded by an earlier test has an Area Look of its own, which would go on driving
            // the lights these tests build (in a full run the sun read a town night's 0.7). Switch those off. (The
            // scene itself stays: unloading every scene here also unloads the test runner's and hangs the run.)
            foreach (var other in Object.FindObjectsByType<AreaLookDirector>(FindObjectsInactive.Exclude))
            {
                other.enabled = false;
            }

            foreach (var other in Object.FindObjectsByType<TimeOfDayLighting>(FindObjectsInactive.Exclude))
            {
                other.enabled = false;
            }

            // QB-5: its weather too: the looks now lay the weather's grey sky or rain over themselves, and a leftover
            // scene's weather (a rolled overcast) would grey the colours these tests set.
            foreach (var other in Object.FindObjectsByType<WeatherDirector>(FindObjectsInactive.Exclude))
            {
                other.enabled = false;
            }

            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_root != null)
            {
                Object.Destroy(_root);
            }

            AreaLookShots.Release();
            StoryDirector.BanterOn = true;
            GameSession.Clear();
            yield return null;
        }

        private static AreaLookLight Light(float key, Color fog, float warm, float rim) => new AreaLookLight
        {
            KeyColor = Color.white, KeyIntensity = key, KeyPitch = 40f, KeyYaw = -55f, ShadowStrength = 0.8f,
            Sky = new Color(key, key, key) * 0.4f, Equator = new Color(key, key, key) * 0.3f, Ground = new Color(key, key, key) * 0.2f,
            FogColor = fog, FogStart = 20f, FogEnd = 100f + (key * 100f), Exposure = key * 0.1f, WarmLights = warm, CoolLights = 1f, FigureRim = rim,
        };

        private static AreaLook Look(string id, bool followsClock, float day, float dusk, float night)
        {
            var look = ScriptableObject.CreateInstance<AreaLook>();
            look.LookId = id;
            look.FollowsClock = followsClock;
            look.SetLight(LookTime.Day, Light(day, Color.gray, 1f, 0.2f));
            look.SetLight(LookTime.Dusk, Light(dusk, Color.red, 1.25f, 0.3f));
            look.SetLight(LookTime.Night, Light(night, Color.blue, 1.5f, 0.5f));
            return look;
        }

        /// <summary>A scene of nothing but a sun, a torch, a ward-light and a director with two looks.</summary>
        private AreaLookDirector Build(out Light sun, out Light torch, out Light ward)
        {
            _root = new GameObject("Area look test");
            sun = Child("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 9f;
            torch = Child("Torch").AddComponent<Light>();
            torch.type = LightType.Point;
            torch.color = new Color(1f, 0.7f, 0.4f);
            torch.intensity = 2f;
            ward = Child("Ward").AddComponent<Light>();
            ward.type = LightType.Point;
            ward.color = new Color(0.7f, 0.85f, 1f);
            ward.intensity = 3f;

            var set = ScriptableObject.CreateInstance<AreaLookSet>();
            set.Entries = new[]
            {
                new AreaLookSet.Entry { Look = Look("town", true, 1.5f, 1.2f, 0.7f), AreaIds = new[] { "area.test-town" } },
                new AreaLookSet.Entry { Look = Look("cave", false, 0.4f, 0.4f, 0.4f), AreaIds = new[] { "area.test-cave" } },
            };
            var director = Child("Area Look").AddComponent<AreaLookDirector>();
            director.KeyLight = sun;
            director.Set = set;
            return director;
        }

        private GameObject Child(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform, false);
            return go;
        }

        [UnityTest]
        public IEnumerator ALook_SetsTheLightTheFogTheLampsAndTheRim_AndGivesThemBack()
        {
            var director = Build(out var sun, out var torch, out var ward);
            Assert.IsTrue(director.Hold(LookTime.Night), "the first look, at night");
            yield return null;
            Assert.AreEqual("town", director.CurrentLookId);
            Assert.AreEqual(0.7f, sun.intensity, 0.001f, "the moon");
            Assert.AreEqual(Color.blue, RenderSettings.fogColor);
            Assert.IsTrue(RenderSettings.fog);
            Assert.AreEqual(FogMode.Linear, RenderSettings.fogMode);
            Assert.AreEqual(170f, RenderSettings.fogEndDistance, 0.01f);
            Assert.AreEqual(0.28f, RenderSettings.ambientSkyColor.r, 0.001f);
            Assert.AreEqual(2f * 1.5f, torch.intensity, 0.001f, "warm lamps burn half again as strong at night");
            Assert.AreEqual(3f, ward.intensity, 0.001f, "cool lights have their own multiplier");
            Assert.AreEqual(0.5f, Shader.GetGlobalFloat(AreaLookDirector.RimGlobal), 0.001f);
            Assert.AreEqual(0.07f, director.Current.Exposure, 0.001f);

            Assert.IsTrue(director.Hold(LookTime.Day));
            Assert.AreEqual(1.5f, sun.intensity, 0.001f, "no fade when a time is held");
            Assert.AreEqual(2f, torch.intensity, 0.001f);
            Assert.AreEqual(0.2f, Shader.GetGlobalFloat(AreaLookDirector.RimGlobal), 0.001f);

            // A place with no sky shows its one light whatever hour is asked for.
            Assert.IsTrue(director.Hold(LookTime.Night, "cave"));
            Assert.AreEqual("cave", director.CurrentLookId);
            Assert.AreEqual(0.4f, sun.intensity, 0.001f);
            Assert.IsFalse(director.Hold(LookTime.Day, "no-such-look"));

            director.enabled = false;
            Assert.AreEqual(2f, torch.intensity, 0.001f, "the lamps are as the scene was built");
            Assert.AreEqual(0f, Shader.GetGlobalFloat(AreaLookDirector.RimGlobal), 0.001f);
            yield return null;
            Assert.AreEqual(0, director.transform.childCount, "its volumes are gone");
        }

        [UnityTest]
        public IEnumerator AFlickeringLamp_KeepsFlickeringAroundTheLooksStrength()
        {
            var director = Build(out _, out var torch, out _);
            var flicker = torch.gameObject.AddComponent<LightFlicker>();
            yield return null;
            Assert.IsTrue(director.Hold(LookTime.Night));
            var low = float.MaxValue;
            var high = float.MinValue;
            for (var i = 0; i < 30; i++)
            {
                yield return null;
                low = Mathf.Min(low, torch.intensity);
                high = Mathf.Max(high, torch.intensity);
            }

            Assert.AreEqual(1.5f, flicker.Scale, 0.001f);
            Assert.Greater(high, low, "still flickering");
            Assert.Greater(low, 3f * 0.8f, "around 2 x 1.5, within the flicker's 18 %");
            Assert.Less(high, 3f * 1.2f);
        }

        [UnityTest]
        public IEnumerator WithNoTimeHeld_AClockLookShowsTheHour()
        {
            // With no game running a scene makes itself a test party, whose clock is not at noon: set one that is.
            TownLifeSceneTests.TownAt(12);
            var director = Build(out var sun, out _, out _);
            director.ApplyNow();
            yield return null;
            Assert.AreEqual(1.5f, sun.intensity, 0.001f);
            Assert.AreEqual(1.5f, director.Current.KeyIntensity, 0.001f);
            Assert.IsFalse(director.Blending);
        }

        /// <summary>Needs the scenes rebuilt with area looks (CRPG > Art > Build Area Looks, then the greybox build).</summary>
        [UnityTest]
        public IEnumerator Silverdell_HasBothTownLooks_AndWindowsFollowAHeldNight()
        {
            TownLifeSceneTests.TownAt(12);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            var director = AreaLookShots.Director;
            Assert.IsNotNull(director, "Silverdell has no Area Look: rebuild the scenes");
            Assert.AreEqual(3, director.Set.Entries.Length, "Old Dell, the Diggings and the Lucky Strike (DD-1)");
            var timeOfDay = Object.FindAnyObjectByType<TimeOfDayLighting>();
            Assert.IsTrue(timeOfDay.LookDriven);
            Assert.IsFalse(timeOfDay.LampsLit[0].activeSelf, "noon: no lit windows");

            Assert.IsTrue(AreaLookShots.Show(LookTime.Night, "diggings"));
            yield return null;
            yield return null;
            Assert.AreEqual("diggings", director.CurrentLookId);
            Assert.IsTrue(timeOfDay.LampsLit[0].activeSelf, "a held night lights the windows");
            Assert.Greater(RenderSettings.ambientSkyColor.b, RenderSettings.ambientSkyColor.r, "moonlit blue fill");
            Assert.Greater(RenderSettings.ambientSkyColor.grayscale, 0.3f, "bright enough to read the ground");

            AreaLookShots.Release();
            yield return null;
            Assert.IsFalse(timeOfDay.LampsLit[0].activeSelf, "back on the party clock");
        }
    }
}
