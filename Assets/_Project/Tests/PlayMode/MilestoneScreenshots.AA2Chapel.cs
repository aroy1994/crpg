#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.IO;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// AA-2: the Chapel of St. Wendel built from the Blender chapel kit. AA-2-9 is the milestone shot (the party by
    /// the altar, from the game camera). Three more angles for whoever is checking the build go to Logs/aa2, not docs.
    /// </summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator AA2_TheChapel()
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

            // Past the waking talk, so the shots show the place.
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Chapel, "chapel.door");
            yield return new WaitForSeconds(1.5f);
            StopTalk();

            // AA-2-9: the party west of the altar (Warp lines them up northwards), the whole altar end in view.
            yield return AA2ChapelView(new Vector3(-1.6f, 0f, 5.2f), new Vector3(0f, 0f, 5.5f), 20f);
            yield return CaptureJpg("AA-2-9");

            // Developer angles: the door end, the cots in the middle of the nave, and the altar close up.
            yield return AA2ChapelView(new Vector3(-0.6f, 0f, -7.9f), new Vector3(0f, 0f, -6.5f), 16f);
            yield return AA2ChapelDevShot("chapel-door-end");
            yield return AA2ChapelView(new Vector3(0f, 0f, -2.4f), new Vector3(0f, 0f, -1f), 22f);
            yield return AA2ChapelDevShot("chapel-cots");
            yield return AA2ChapelView(new Vector3(-1.6f, 0f, 5.2f), new Vector3(0.3f, 0f, 7.4f), 9f);
            yield return AA2ChapelDevShot("chapel-altar-close");
        }

        /// <summary>Puts the party at a spot and the game camera on another, then waits for the walls, lights and shaders to settle.</summary>
        private static IEnumerator AA2ChapelView(Vector3 party, Vector3 lookAt, float distance)
        {
            OpeningSceneTests.Warp(party);
            // Parked well inside the screen: at an edge the pointer pans the camera away.
            yield return VirtualInput.Point(new Vector2(Screen.width * 0.25f, Screen.height * 0.75f));
            var rig = Object.FindAnyObjectByType<IsometricCameraRig>();
            rig.Distance = distance;
            rig.LookAt(lookAt);
            yield return new WaitForSeconds(1.5f);
            StopTalk();
            yield return ShadersReady();
        }

        /// <summary>A shot for the developer: taken like the others, then moved out of docs/screenshots into Logs/aa2.</summary>
        private static IEnumerator AA2ChapelDevShot(string name)
        {
            const string temp = "AA-2-chapel-dev";
            yield return CaptureJpg(temp);
            var from = Path.Combine(Folder, temp + ".jpg");
            if (!File.Exists(from))
            {
                Debug.LogWarning($"AA-2: no capture for {name}.");
                yield break;
            }

            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "aa2"));
            Directory.CreateDirectory(folder);
            var to = Path.Combine(folder, name + ".jpg");
            File.Copy(from, to, true);
            File.Delete(from);
            Debug.Log($"Saved Logs/aa2/{name}.jpg");
        }
    }
}

#endif
