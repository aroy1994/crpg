#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using Crpg.UI.Party;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// BB-6: the map screen. BB-6-1 is Silverdell's map open with a followed objective; BB-6-2 is a mine level's floor
    /// plan. A third shot (Logs/bb6, not committed) shows the town with the map closed and the marker at the screen edge.
    /// Bake the maps first (CRPG > Bake Maps).
    /// </summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator BB6_TheMap_InTownAndInTheMine()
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
            Crpg.Game.Settings.GameplayOptions.ObjectiveMarkers = true;

            // A game just out of the chapel: the main quest sends the hero to Lady Thorne; two side quests add pins.
            var party = TownLifeSceneTests.TownAt(12);
            party.Quests.Start("quest.s6-tithe-barn");
            party.Quests.Start("quest.s5-witch");
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            OpeningSceneTests.Warp(new Vector3(0f, 0f, -8f));
            yield return VirtualInput.Point(new Vector2(Screen.width * 0.25f, Screen.height * 0.75f));
            yield return new WaitForSeconds(3f);
            yield return ShadersReady();

            var screens = Object.FindAnyObjectByType<PartyScreens>();
            Assert.IsNotNull(screens.Objective.Target, "the followed objective has a spot (were the maps baked?)");
            yield return new WaitForSeconds(4f); // the camera is still catching up with the party
            yield return CaptureJpg("BB-6-marker");
            MoveToLogs("BB-6-marker");

            screens.AreaMap.Open();
            yield return new WaitForSeconds(0.6f);
            Assert.IsNull(screens.AreaMap.Message, "Silverdell's map is drawn");
            Assert.Greater(screens.AreaMap.Pins.Count, 0, "with pins on it");
            yield return CaptureJpg("BB-6-1");
            screens.AreaMap.Close();

            // BB-6-2: the first mine level as a floor plan, with the level's objectives.
            foreach (var flag in new[] { "flag.m2-leads-done", "flag.m2-entered-mine" })
            {
                party.Flags.Set(flag, true);
            }

            party.Quests.SetStage("quest.unwritten-door", "upper-workings");
            yield return MainQuestTownSceneTests.Go(SceneNames.MineUpperWorkings, "upper.from-town");
            yield return new WaitForSeconds(2f);
            yield return ShadersReady();
            screens = Object.FindAnyObjectByType<PartyScreens>();
            screens.AreaMap.Open();
            yield return new WaitForSeconds(0.6f);
            Assert.IsNull(screens.AreaMap.Message, "the Upper Workings' floor plan is drawn");
            yield return CaptureJpg("BB-6-2");
            screens.AreaMap.Close();
        }

        /// <summary>A checking shot doesn't belong in docs/screenshots: move it to Logs/bb6.</summary>
        private static void MoveToLogs(string name)
        {
            var from = System.IO.Path.Combine(Folder, name + ".jpg");
            if (!System.IO.File.Exists(from))
            {
                return;
            }

            var folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Logs", "bb6"));
            System.IO.Directory.CreateDirectory(folder);
            var to = System.IO.Path.Combine(folder, name + ".jpg");
            System.IO.File.Delete(to);
            System.IO.File.Move(from, to);
        }
    }
}

#endif
