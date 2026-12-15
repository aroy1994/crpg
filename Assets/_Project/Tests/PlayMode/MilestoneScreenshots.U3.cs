#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.Linq;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.OpeningSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// U-3: every story scene from the game camera (lighting and readability), and the hover highlight. Story scenes
    /// that start on arrival are stopped first, so each shot shows the place.
    /// </summary>
    public partial class MilestoneScreenshots
    {
        private static readonly (string Scene, string Spawn, Vector3? At, string Shot)[] StoryScenes =
        {
            (SceneNames.Opening, "opening.track", null, "U-3-1"),
            (SceneNames.Chapel, "chapel.door", null, "U-3-2"),
            (SceneNames.Silverdell, "silverdell.chapel", null, "U-3-3"),
            (SceneNames.MineUpperWorkings, "upper.from-town", null, "U-3-4"),
            (SceneNames.MineDeepWorks, "deep.from-upper", null, "U-3-5"),
            (SceneNames.MineBreach, "breach.from-deep", new Vector3(20f, 0f, 0f), "U-3-6"),
            (SceneNames.MineBreach, "breach.from-deep", new Vector3(58f, 0f, 3f), "U-3-7"),
            (SceneNames.BurntMill, "burntmill.road", new Vector3(1f, 0f, -6f), "U-3-8"),
        };

        [UnityTest]
        public IEnumerator U3_EveryStoryScene()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            GameSession.Clear();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            StoryDirector.BanterOn = false;
            var party = BreachStorySceneTests.IntoTheBreach();
            foreach (var flag in new[] { "flag.m4-vane-visited", "flag.m4-vane-refused", "flag.m5-done", "flag.s4-offered" })
            {
                party.Flags.Set(flag, true);
            }

            foreach (var (scene, spawn, at, shot) in StoryScenes)
            {
                yield return MainQuestTownSceneTests.Go(scene, spawn);
                if (at.HasValue)
                {
                    Warp(at.Value);
                }

                yield return new WaitForSeconds(2.5f);
                StopTalk();
                yield return new WaitForSeconds(1f);
                StopTalk();
                yield return CaptureWithUi(shot);
            }

            // The hover highlight: an interactable under the pointer brightens through a property block.
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, "silverdell.chapel");
            StopTalk();
            var stores = Object.FindObjectsByType<Crpg.Unity.World.Interactable>(FindObjectsSortMode.None).First(i => i.MerchantId == "merchant.chapel-stores");
            stores.SetHovered(true);
            Assert.IsTrue(stores.GetComponentsInChildren<Renderer>().Any(r => r.HasPropertyBlock()), "hovered: brightened");
            stores.SetHovered(false);
            Assert.IsFalse(stores.GetComponentsInChildren<Renderer>().Any(r => r.HasPropertyBlock()), "back to normal");

            // U-3 (owner): the Brightness option adds to the scene's own exposure, and 0 leaves the scene as built.
            Crpg.Unity.Settings.BrightnessVolume.Apply(0.5f);
            // CC-2: with area looks the scene's exposure is the look's (it changes with the hour); before, the town's dusk grade had 0.3.
            var sceneExposure = Crpg.Unity.Art.AreaLookShots.Director?.Current?.Exposure ?? 0.3f;
            Assert.AreEqual(sceneExposure + 0.5f, Crpg.Unity.Settings.BrightnessVolume.AppliedExposure, 0.02f, "the scene's own exposure plus the offset");
            Crpg.Unity.Settings.BrightnessVolume.Apply(0f);
            StoryDirector.BanterOn = true;
        }

        private static void StopTalk()
        {
            if (DialogueController.IsAnyOpen)
            {
                DialogueController.Active.Runner.Stop();
            }
        }
    }
}

#endif
