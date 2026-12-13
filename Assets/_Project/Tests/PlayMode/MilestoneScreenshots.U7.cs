#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.OpeningSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>U-7: the "after" shots for the Batch 5 summary: Silverdell, a mine fight, the Breach, the Burnt Mill, the end screen.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator U7_AfterBatch5()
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

            // 1. Silverdell, by the chapel green.
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, "silverdell.chapel");
            yield return Settle();
            yield return CaptureWithUi("U-7-1");

            // 2. A fight in the Deep Works.
            yield return MainQuestTownSceneTests.Go(SceneNames.MineDeepWorks, "deep.from-upper");
            yield return FightAt("encounter.mine-flooded-gallery", new Vector3(-3f, 0f, 2f));
            yield return new WaitForSeconds(1.5f);
            yield return CaptureWithUi("U-7-2");
            GameSession.Clear();
            party = BreachStorySceneTests.IntoTheBreach();

            // 3. The Breach, where the mine's rock meets Elder stone.
            yield return MainQuestTownSceneTests.Go(SceneNames.MineBreach, "breach.from-deep");
            Warp(new Vector3(20f, 0f, 0f));
            yield return Settle();
            yield return CaptureWithUi("U-7-3");

            // 4. The Burnt Mill.
            yield return MainQuestTownSceneTests.Go(SceneNames.BurntMill, "burntmill.road");
            Warp(new Vector3(1f, 0f, -6f));
            yield return Settle();
            yield return CaptureWithUi("U-7-4");

            // 5. The end screen (the ward broken, the proof sold to Blackwood).
            foreach (var flag in new[] { "flag.m6-ward-broken", "flag.m7-proof-blackwood", "flag.m7-blackwood-remembers", "flag.m7-rook-watched", "flag.m7-done" })
            {
                party.Flags.Set(flag, true);
            }

            party.Flags.Set("flag.m7-proof-strength", 2);
            Crpg.Game.Story.StoryEnding.Show(party);
            yield return new WaitForSeconds(1f);
            yield return CaptureWithUi("U-7-5");
            Crpg.Game.Story.StoryEnding.Close();
            StoryDirector.BanterOn = true;
        }

        /// <summary>Lets a scene's arrival talk start, then stops it, so the shot shows the place.</summary>
        private static IEnumerator Settle()
        {
            for (var i = 0; i < 2; i++)
            {
                yield return new WaitForSeconds(i == 0 ? 2.5f : 1f);
                if (DialogueController.IsAnyOpen)
                {
                    DialogueController.Active.Runner.Stop();
                }
            }
        }
    }
}

#endif
