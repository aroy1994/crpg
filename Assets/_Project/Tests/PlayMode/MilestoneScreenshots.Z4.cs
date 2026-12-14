#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using Crpg.Unity.Exploration;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>Z-4: Silverdell at night (readable, with the true light in the area box) and the two-row market.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator Z4_TheTownAtNight_AndTheMarket()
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
            Crpg.Unity.Settings.OptionsService.Current.Gameplay.Hints = false;
            Crpg.Game.Settings.GameplayOptions.Hints = false;

            // Z-4-1: Old Dell at eleven at night: the chapel, the cottages and the street, lit by the moon and the windows.
            TownLifeSceneTests.TownAt(23);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            OpeningSceneTests.Warp(new Vector3(-21f, 0f, 9f));
            // Parked well inside the screen: at an edge the pointer pans the camera away.
            yield return VirtualInput.Point(new Vector2(Screen.width * 0.25f, Screen.height * 0.75f));
            var rig = Object.FindAnyObjectByType<IsometricCameraRig>();
            rig.Distance = 30f;
            rig.LookAt(new Vector3(-21f, 0f, 10f));
            yield return new WaitForSeconds(2f);
            var exploration = ExplorationController.Instance;
            exploration.Tick();
            Debug.Log($"Z4 night: light readout \"{exploration.LightReadout}\", night light {exploration.NightLight}, daylight {Object.FindAnyObjectByType<TimeOfDayLighting>().Daylight}");
            yield return ShadersReady();
            yield return CaptureJpg("Z-4-1");

            // Z-4-2: the market at midday: two facing rows of stalls with the Ravensmoor road as the lane between.
            GameSession.Clear();
            TownLifeSceneTests.TownAt(12);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            OpeningSceneTests.Warp(new Vector3(0f, 0f, -19.5f));
            yield return VirtualInput.Point(new Vector2(Screen.width * 0.25f, Screen.height * 0.75f));
            rig = Object.FindAnyObjectByType<IsometricCameraRig>();
            rig.Distance = 28f;
            rig.LookAt(new Vector3(0f, 0f, -12f));
            // Long enough for the stallholders and shoppers to be standing where the routine puts them.
            yield return new WaitForSeconds(3f);
            Debug.Log($"Z4 market: light readout \"{ExplorationController.Instance.LightReadout}\"");
            yield return ShadersReady();
            yield return CaptureJpg("Z-4-2");
        }
    }
}

#endif
