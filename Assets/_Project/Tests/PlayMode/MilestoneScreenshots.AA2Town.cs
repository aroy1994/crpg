#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.IO;
using System.Linq;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// AA-2 (town): Silverdell and the Burnt Mill dressed with the Blender sets, from the game camera at midday.
    /// Four shots go to docs/screenshots; extra angles for checking the placement go to Logs/aa2 (not committed).
    /// </summary>
    public partial class MilestoneScreenshots
    {
        private static string Aa2TownDevFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "aa2"));

        [UnityTest]
        public IEnumerator AA2_TownAndRoad_WithTheBlenderSets()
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

            TownLifeSceneTests.TownAt(12);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);

            // AA-2-1: Old Dell by the chapel: the Sun shrine and plaque, the picket yard, the cottages.
            yield return Aa2TownFrame(new Vector3(-21f, 0f, 9f), new Vector3(-20f, 0f, 14f), 30f);
            yield return CaptureJpg("AA-2-1");

            // The same view as it was before AA-2's colour change (Y-1: "everything reads warm and orange"): the new
            // grade off and the sun back at its old dusk colour.
            var grade = GameObject.Find("Grade AA-2 (Silverdell colour)");
            var sun = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).FirstOrDefault(l => l.type == LightType.Directional);
            if (grade != null && sun != null)
            {
                var newColour = sun.color;
                grade.SetActive(false);
                sun.color = new Color(1f, 0.72f, 0.50f);
                yield return new WaitForSeconds(0.5f);
                yield return CaptureJpg("AA-2-1-before");
                sun.color = newColour;
                grade.SetActive(true);
                yield return new WaitForSeconds(0.5f);
            }

            // AA-2-2: the market: Z-4's two rows, with goods between the stalls and at the rows' ends.
            yield return Aa2TownFrame(new Vector3(0f, 0f, -19.5f), new Vector3(0f, 0f, -12f), 28f);
            yield return CaptureJpg("AA-2-2");

            // AA-2-3: the Diggings at the mine gate: rails, carts, crates and the yard fences.
            yield return Aa2TownFrame(new Vector3(45f, 0f, 17f), new Vector3(47f, 0f, 17f), 30f);
            yield return CaptureJpg("AA-2-3");

            // Developer angles (Logs/aa2): each place the Blender pieces went, closer in.
            var extras = new (string name, Vector3 lookAt, float distance)[]
            {
                ("forge", new Vector3(39f, 0f, -5f), 14f),
                ("lucky-strike", new Vector3(17f, 0f, 10f), 16f),
                ("guild", new Vector3(26f, 0f, 22f), 20f),
                ("alchemist", new Vector3(12f, 0f, -8f), 12f),
                ("house-east", new Vector3(-7f, 0f, 13f), 18f),
                ("house-north", new Vector3(-31f, 0f, 25f), 20f),
                ("house-west", new Vector3(-44.5f, 0f, -10f), 18f),
                ("mill-race", new Vector3(-69f, 0f, -18.5f), 16f), // PT-3 #4: the mill and its race moved; the plank bridge went with the old race
                ("chapel-shrine", new Vector3(-18f, 0f, 18f), 16f),
                ("south-yard", new Vector3(-16f, 0f, -11f), 20f),
                ("gate-close", new Vector3(49f, 0f, 20f), 16f),
                ("store-tent", new Vector3(44.5f, 0f, -10f), 14f),
            };
            foreach (var (name, lookAt, distance) in extras)
            {
                yield return Aa2TownFrame(null, lookAt, distance);
                yield return Aa2TownDevShot("silverdell-" + name);
            }

            // AA-2-4: the Burnt Mill: the burnt shell, the stream's bridge, the roadside fences and shrine.
            yield return MainQuestTownSceneTests.Go(SceneNames.BurntMill, "burntmill.road");
            yield return Aa2TownFrame(new Vector3(0f, 0f, -10f), new Vector3(4f, 0f, 1f), 30f);
            yield return CaptureJpg("AA-2-4");
            foreach (var (name, lookAt, distance) in new[]
            {
                ("mill-shell", new Vector3(8f, 0f, 6f), 16f), ("stream", new Vector3(13f, 0f, 3f), 22f), ("shrine", new Vector3(-5f, 0f, -11f), 12f), ("camp", new Vector3(6f, 0f, -1.5f), 12f),
            })
            {
                yield return Aa2TownFrame(null, lookAt, distance);
                yield return Aa2TownDevShot("burntmill-" + name);
            }
        }

        /// <summary>Puts the party somewhere (if asked), points the camera and waits for people and shaders to settle.</summary>
        private static IEnumerator Aa2TownFrame(Vector3? party, Vector3 lookAt, float distance)
        {
            if (party.HasValue)
            {
                OpeningSceneTests.Warp(party.Value);
            }

            // Parked well inside the screen: at an edge the pointer pans the camera away.
            yield return VirtualInput.Point(new Vector2(Screen.width * 0.25f, Screen.height * 0.75f));
            var rig = Object.FindAnyObjectByType<IsometricCameraRig>();
            rig.Distance = distance;
            if (!party.HasValue)
            {
                // Follow is on when a scene starts, and it would pull the camera straight back to the party.
                rig.SetFollowTarget(null);
            }

            rig.LookAt(lookAt);
            yield return new WaitForSeconds(party.HasValue ? 3f : 1f);
            yield return ShadersReady();
        }

        /// <summary>A Game-view shot as a JPG in Logs/aa2: for checking the build, not for the docs.</summary>
        private static IEnumerator Aa2TownDevShot(string name)
        {
            Directory.CreateDirectory(Aa2TownDevFolder);
            var png = Path.Combine(Aa2TownDevFolder, name + ".png");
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

            yield return new WaitForSecondsRealtime(0.3f);
            if (!File.Exists(png))
            {
                yield break;
            }

            var texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            texture.LoadImage(File.ReadAllBytes(png));
            File.WriteAllBytes(Path.Combine(Aa2TownDevFolder, name + ".jpg"), texture.EncodeToJPG(85));
            File.Delete(png);
            Object.Destroy(texture);
            Debug.Log($"Saved Logs/aa2/{name}.jpg");
        }
    }
}

#endif
