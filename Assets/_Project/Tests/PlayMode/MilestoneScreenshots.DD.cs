#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System;
using System.Collections;
using System.Globalization;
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
    /// Batch 12: pictures of any spot from the game camera, for the before/after and review rounds. The shot list is
    /// a text file (CRPG_SHOT_LIST, default Logs/ddshots.txt), one shot per line:
    /// <c>name | scene | spawn | x,z (or -) | hour | zoom | story (town or late) | folder (docs or logs)</c>.
    /// "docs" shots go to docs/screenshots, "logs" shots to Logs/dd (not committed). Lines starting with # are skipped.
    /// </summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator DD_ShotList()
        {
            var listPath = Environment.GetEnvironmentVariable("CRPG_SHOT_LIST");
            if (string.IsNullOrEmpty(listPath))
            {
                listPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "ddshots.txt"));
            }

            if (!File.Exists(listPath))
            {
                Assert.Ignore("No shot list at " + listPath);
            }

            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            StoryDirector.BanterOn = false;
            Crpg.Unity.Settings.OptionsService.Current.Gameplay.Hints = false;
            Crpg.Game.Settings.GameplayOptions.Hints = false;
            DeveloperMode.Override = false;
            try
            {
                foreach (var raw in File.ReadAllLines(listPath))
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#"))
                    {
                        continue;
                    }

                    var f = line.Split('|');
                    for (var i = 0; i < f.Length; i++)
                    {
                        f[i] = f[i].Trim();
                    }

                    var name = f[0];
                    var scene = f[1];
                    var spawn = f[2];
                    var hour = int.Parse(f[4], CultureInfo.InvariantCulture);
                    var zoom = float.Parse(f[5], CultureInfo.InvariantCulture);
                    var late = f.Length > 6 && f[6] == "late";
                    var folder = f.Length > 7 && f[7] == "docs" ? Folder : Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "dd"));

                    GameSession.Clear();
                    var party = late ? BreachStorySceneTests.IntoTheBreach() : MainQuestTownSceneTests.AfterTheOpening();
                    party.Clock.Advance(Crpg.Game.Exploration.TimeOfDay.MinutesUntilHour(party.Clock.Minutes, hour));
                    yield return MainQuestTownSceneTests.Go(scene, spawn);
                    if (f[3] != "-")
                    {
                        var xz = f[3].Split(',');
                        OpeningSceneTests.Warp(new Vector3(float.Parse(xz[0], CultureInfo.InvariantCulture), 0f, float.Parse(xz[1], CultureInfo.InvariantCulture)));
                    }

                    yield return VirtualInput.Point(new Vector2(Screen.width * 0.25f, Screen.height * 0.75f));
                    var rig = Object.FindAnyObjectByType<IsometricCameraRig>();
                    Assert.IsNotNull(rig, scene + " has the game camera");
                    rig.Distance = zoom;
                    yield return new WaitForSeconds(6f);
                    yield return ShadersReady();
                    yield return Cc4Capture(folder, name, 85);
                }
            }
            finally
            {
                DeveloperMode.Override = null;
                StoryDirector.BanterOn = true;
                GameSession.Clear();
            }
        }

        /// <summary>DD-2: the World tab at each of its four levels, for docs/screenshots.</summary>
        [UnityTest]
        public IEnumerator DD2_AtlasLevels()
        {
            try
            {
                GameSession.Clear();
                MainQuestTownSceneTests.AfterTheOpening();
                yield return MapSceneTests.Arrive(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
                var map = MapSceneTests.Screens.AreaMap;
                map.Open();
                map.ShowTab(true);
                for (var level = 0; level < map.World.Atlas.LevelCount; level++)
                {
                    map.World.GoTo(level);
                    yield return OpeningSceneTests.WaitFor(() => !map.World.Animating, "the zoom");
                    yield return new WaitForSecondsRealtime(0.5f);
                    yield return Cc4Capture(Folder, $"DD-2-{level + 1}", 85);
                }

                map.Close();
            }
            finally
            {
                GameSession.Clear();
            }
        }
    }
}

#endif
