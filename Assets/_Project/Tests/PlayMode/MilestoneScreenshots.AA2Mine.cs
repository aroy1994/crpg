#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.IO;
using System.Linq;
using Crpg.Unity.Combat;
using Crpg.Unity.Exploration;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// AA-2 (the mine): the Blender mine kit in the Opening, the Upper Workings, the Deep Works and the Breach.
    /// AA-2-5 to AA-2-8 go to docs/screenshots; a round of extra angles for checking placements goes to Logs/aa2
    /// (not committed). The mine is dark, so each shot is framed round a lamp and the hero carries a torch.
    /// </summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator AA2Mine_TheKitInTheMineScenes()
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

            // The Opening: the deep gallery (track in from the tunnel, the cart at its end stop, shoring by the carvings).
            MainQuestTownSceneTests.AfterTheOpening();
            yield return AA2MineEnter(SceneNames.Opening, "opening.gallery");
            yield return AA2MineShot("AA-2-5", new Vector3(66f, 0f, -2.5f), new Vector3(66f, 0f, 0.5f), 16f, true);
            yield return AA2MineShot("opening-gallery-east", new Vector3(70f, 0f, -1f), new Vector3(71.5f, 0f, -1f), 14f);
            yield return AA2MineShot("opening-tunnel", new Vector3(52f, 0f, 0.8f), new Vector3(52f, 0f, 0f), 14f);
            yield return AA2MineShot("opening-old-working", new Vector3(39f, 0f, -1.5f), new Vector3(38.5f, 0f, 1.5f), 15f);
            yield return AA2MineShot("opening-ladder", new Vector3(21f, 0f, -2f), new Vector3(20.5f, 0f, -1f), 12f);
            yield return AA2MineShot("opening-gate", new Vector3(-15f, 0f, -2.5f), new Vector3(-13f, 0f, -1f), 16f);

            // The Upper Workings: the entrance gallery (the siding, the loaded cart, the lantern, the first frame).
            yield return AA2MineEnter(SceneNames.MineUpperWorkings, "upper.from-town");
            yield return AA2MineShot("AA-2-6", new Vector3(6f, 0f, 0.5f), new Vector3(8.5f, 0f, 0f), 17f, true);
            yield return AA2MineShot("upper-tunnel", new Vector3(22f, 0f, 0.6f), new Vector3(23f, 0f, 0f), 14f);
            yield return AA2MineShot("upper-collapse", new Vector3(37f, 0f, 1.5f), new Vector3(39.5f, 0f, -0.5f), 16f);
            yield return AA2MineShot("upper-north-tunnel", new Vector3(42f, 0f, 16f), new Vector3(42f, 0f, 16f), 13f);
            yield return AA2MineShot("upper-miners", new Vector3(41f, 0f, 31f), new Vector3(42f, 0f, 32f), 16f);
            yield return AA2MineShot("upper-tobs", new Vector3(42f, 0f, -28.5f), new Vector3(41f, 0f, -30.5f), 14f);
            yield return AA2MineShot("upper-saboteurs", new Vector3(75f, 0f, 2f), new Vector3(75.5f, 0f, 1.5f), 17f);

            // The Deep Works: the shaft landing (the shaft's timbers and ladder, the line running into the flood).
            yield return AA2MineEnter(SceneNames.MineDeepWorks, "deep.from-upper");
            yield return AA2MineShot("AA-2-7", new Vector3(5f, 0f, 0.6f), new Vector3(6.5f, 0f, 0f), 16f, true);
            yield return AA2MineShot("deep-flooded-tunnel", new Vector3(20f, 0f, 0.5f), new Vector3(21f, 0f, 0f), 14f);
            yield return AA2MineShot("deep-gallery", new Vector3(33.5f, 0f, 1f), new Vector3(34f, 0f, -1f), 16f);
            yield return AA2MineShot("deep-hideout-camp", new Vector3(69f, 0f, -3.5f), new Vector3(69f, 0f, -6f), 13f);
            yield return AA2MineShot("deep-hideout", new Vector3(72f, 0f, 3f), new Vector3(74f, 0f, 3f), 18f);
            yield return AA2MineShot("deep-evidence", new Vector3(74.5f, 0f, 13.5f), new Vector3(75f, 0f, 16f), 13f);
            yield return AA2MineShot("deep-south-tunnel", new Vector3(74f, 0f, -16f), new Vector3(74f, 0f, -16f), 13f);

            // The Breach: the crack on the mine's side, the breach edge, and Elder stone beyond with nothing of the mine in it.
            GameSession.Clear();
            BreachStorySceneTests.IntoTheBreach();
            yield return AA2MineEnter(SceneNames.MineBreach, "breach.from-deep");
            yield return AA2MineShot("AA-2-8", new Vector3(5f, 0f, -0.5f), new Vector3(9f, 0f, 0f), 15f, true);
            yield return AA2MineShot("breach-crack", new Vector3(3.5f, 0f, 0f), new Vector3(3.5f, 0f, 0f), 11f);
            StoryDirector.BanterOn = true;
        }

        /// <summary>
        /// Goes to a scene for pictures: nobody fights and no story beat starts while the party is moved about, and the
        /// hero carries a torch.
        /// </summary>
        private static IEnumerator AA2MineEnter(string scene, string spawn)
        {
            yield return MainQuestTownSceneTests.Go(scene, spawn);
            Object.FindAnyObjectByType<CombatController>().enabled = false;
            foreach (var trigger in Object.FindObjectsByType<StoryTrigger>(FindObjectsInactive.Include))
            {
                trigger.enabled = false;
            }

            // Parked well inside the screen: at an edge the pointer pans the camera away.
            yield return VirtualInput.Point(new Vector2(Screen.width * 0.25f, Screen.height * 0.75f));
            var exploration = ExplorationController.Instance;
            GiveTorch(exploration, exploration.PartyViews.First());
            var kit = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            Debug.Log($"AA2 mine: {scene} holds {kit.Count(t => t.name.StartsWith("Mine Kit: "))} mine-kit pieces and {kit.Count(t => t.name.StartsWith("Mine Clutter: "))} clutter pieces");
        }

        /// <summary>
        /// Stands the party at <paramref name="stand"/>, frames <paramref name="look"/> from the game camera and saves
        /// the picture: a milestone shot to docs/screenshots (JPG), any other to Logs/aa2 for checking placements.
        /// </summary>
        private static IEnumerator AA2MineShot(string name, Vector3 stand, Vector3 look, float distance, bool milestone = false)
        {
            OpeningSceneTests.Warp(stand);
            var rig = Object.FindAnyObjectByType<IsometricCameraRig>();
            rig.Distance = distance;
            rig.LookAt(look);
            yield return null;
            var exploration = ExplorationController.Instance;
            exploration.Tick();
            yield return new WaitForSeconds(1.5f);
            Debug.Log($"AA2 mine: {name} from {stand}, light readout \"{exploration.LightReadout}\"");
            yield return ShadersReady();
            if (milestone)
            {
                yield return CaptureJpg(name);
                yield break;
            }

            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "aa2"));
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, name + ".png");
            var before = File.Exists(path) ? File.GetLastWriteTimeUtc(path) : System.DateTime.MinValue;
            ScreenCapture.CaptureScreenshot(path);
            var start = Time.realtimeSinceStartup;
            while ((!File.Exists(path) || File.GetLastWriteTimeUtc(path) == before) && Time.realtimeSinceStartup - start < 10f)
            {
                yield return null;
            }

            yield return new WaitForSecondsRealtime(0.3f);
        }
    }
}

#endif
