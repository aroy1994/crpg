using System.Collections;
using Crpg.Unity.Session;
using Crpg.Unity.Settings;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// EE-2: every outdoor scene has its ground cover (a GroundCover object with a bake, a material and meshes for
    /// every kind), it draws near the camera, and a lower Quality level draws fewer clumps and less far.
    /// </summary>
    public class GroundCoverSceneTests
    {
        private static readonly string[] OutdoorScenes = { SceneNames.Silverdell, SceneNames.BurntMill, SceneNames.Opening };

        private string _quality;

        [UnitySetUp]
        public IEnumerator Fresh()
        {
            GameSession.Clear();
            Crpg.Unity.Story.StoryDirector.BanterOn = false;
            _quality = GraphicsQuality.Current;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Forget()
        {
            GraphicsQuality.Apply(_quality);
            Crpg.Unity.Story.StoryDirector.BanterOn = true;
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

        [Test]
        public void ALowerQuality_DrawsLessAndNotAsFar()
        {
            var low = GroundCover.ForQuality(GraphicsQuality.Low);
            var medium = GroundCover.ForQuality(GraphicsQuality.Medium);
            var high = GroundCover.ForQuality(GraphicsQuality.High);
            Assert.That(low.share, Is.LessThan(medium.share));
            Assert.That(medium.share, Is.LessThan(high.share));
            Assert.That(low.radius, Is.LessThan(medium.radius));
            Assert.That(medium.radius, Is.LessThan(high.radius));
        }

        [UnityTest]
        public IEnumerator EveryOutdoorScene_HasGroundCover_ThatDrawsNearTheCamera()
        {
            foreach (var scene in OutdoorScenes)
            {
                yield return Open(scene);
                var cover = Object.FindAnyObjectByType<GroundCover>();
                Assert.That(cover, Is.Not.Null, scene + ": no ground cover");
                Assert.That(cover.Bake, Is.Not.Null, scene + ": no bake");
                Assert.That(cover.Kinds.Count, Is.EqualTo(12), scene + ": a kind of clump has no mesh");
                GraphicsQuality.Apply(GraphicsQuality.High);
                yield return null;
                yield return null;
                Assert.That(cover.LastFrameClumps, Is.GreaterThan(200), scene + ": nothing drawn near the camera");
            }
        }

        [UnityTest]
        public IEnumerator Quality_SetsHowManyClumpsAreDrawn()
        {
            yield return Open(SceneNames.Silverdell);
            var cover = Object.FindAnyObjectByType<GroundCover>();
            GraphicsQuality.Apply(GraphicsQuality.High);
            var high = cover.DrawnClumps;
            GraphicsQuality.Apply(GraphicsQuality.Medium);
            var medium = cover.DrawnClumps;
            GraphicsQuality.Apply(GraphicsQuality.Low);
            var low = cover.DrawnClumps;
            Assert.That(medium, Is.EqualTo(high * 0.7f).Within(high * 0.03f));
            Assert.That(low, Is.EqualTo(high * 0.4f).Within(high * 0.03f));
        }
    }
}
