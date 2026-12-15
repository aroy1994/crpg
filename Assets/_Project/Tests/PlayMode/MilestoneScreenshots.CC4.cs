#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System;
using System.Collections;
using System.IO;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// CC-4: every story scene from the game camera. Silverdell is shot by day, at dusk and at night; the opening, the Burnt Mill (both always dusk), the
    /// chapel and the mine levels once (their light doesn't follow the clock). The wide shot (zoom 20) goes to
    /// docs/screenshots as "CC-4-scene-time.jpg"; the close shot (zoom 8) to Logs/cc4 (not committed). The
    /// environment variable CRPG_SHOT_PREFIX changes the name's start, so the same sweep run before the art switch
    /// gives the "before" pictures.
    /// </summary>
    public partial class MilestoneScreenshots
    {
        private static readonly (string scene, string spawn, string name, bool sky, bool late)[] Cc4Scenes =
        {
            (SceneNames.Opening, SceneNames.NewGameSpawn, "opening", false, false),
            (SceneNames.Chapel, "chapel.door", "chapel", false, false),
            (SceneNames.Silverdell, "silverdell.chapel", "silverdell", true, false),
            (SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn, "diggings-road", true, false),
            (SceneNames.BurntMill, "burntmill.road", "burntmill", false, false),
            (SceneNames.MineUpperWorkings, "upper.from-town", "upper-workings", false, false),
            (SceneNames.MineDeepWorks, "deep.from-upper", "deep-works", false, true),
            (SceneNames.MineBreach, "breach.from-deep", "breach", false, true),
        };

        private static readonly (int hour, string name)[] Cc4Times = { (12, "day"), (19, "dusk"), (23, "night") };

        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator CC4_EverySceneFromTheGameCamera()
        {
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            var prefix = Environment.GetEnvironmentVariable("CRPG_SHOT_PREFIX");
            if (string.IsNullOrEmpty(prefix))
            {
                prefix = "CC-4-";
            }

            StoryDirector.BanterOn = false;
            Crpg.Unity.Settings.OptionsService.Current.Gameplay.Hints = false;
            Crpg.Game.Settings.GameplayOptions.Hints = false;
            DeveloperMode.Override = false;
            try
            {
                foreach (var (scene, spawn, name, sky, late) in Cc4Scenes)
                {
                    foreach (var (hour, time) in Cc4Times)
                    {
                        if (!sky && hour != 12)
                        {
                            continue;
                        }

                        GameSession.Clear();
                        var party = late ? BreachStorySceneTests.IntoTheBreach() : MainQuestTownSceneTests.AfterTheOpening();
                        party.Clock.Advance(Crpg.Game.Exploration.TimeOfDay.MinutesUntilHour(party.Clock.Minutes, hour));
                        yield return MainQuestTownSceneTests.Go(scene, spawn);
                        yield return VirtualInput.Point(new Vector2(Screen.width * 0.25f, Screen.height * 0.75f));
                        var rig = Object.FindAnyObjectByType<IsometricCameraRig>();
                        Assert.IsNotNull(rig, scene + " has the game camera");
                        rig.Distance = 20f;
                        // Long enough for arrival toasts to go and the light to settle.
                        yield return new WaitForSeconds(6f);
                        yield return ShadersReady();
                        yield return Cc4Capture(Folder, $"{prefix}{name}-{time}", 80);
                        rig.Distance = 8f;
                        yield return new WaitForSeconds(1.5f);
                        yield return Cc4Capture(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "cc4")), $"{prefix}{name}-{time}-close", 80);
                    }
                }
            }
            finally
            {
                DeveloperMode.Override = null;
                StoryDirector.BanterOn = true;
                GameSession.Clear();
            }
        }

        private static IEnumerator Cc4Capture(string folder, string name, int quality)
        {
            Directory.CreateDirectory(folder);
            var png = Path.Combine(folder, name + ".png");
            if (File.Exists(png))
            {
                File.Delete(png);
            }

            ScreenCapture.CaptureScreenshot(png);
            var start = Time.realtimeSinceStartup;
            while (!File.Exists(png) && Time.realtimeSinceStartup - start < 10f)
            {
                yield return null;
            }

            yield return new WaitForSecondsRealtime(0.2f);
            Assert.IsTrue(File.Exists(png), name + " was written");
            var texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            texture.LoadImage(File.ReadAllBytes(png));
            File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), texture.EncodeToJPG(quality));
            File.Delete(png);
            Object.Destroy(texture);
            Debug.Log($"Saved {name}.jpg");
        }
    }
}

#endif
