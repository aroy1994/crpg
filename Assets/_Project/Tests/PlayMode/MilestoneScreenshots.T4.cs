#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using Crpg.Unity.Exploration;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.OpeningSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>T-4: the main quest in town: Lady Thorne, Wren joining at the Grey Company camp, and the first dream.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator T4_TheMainQuestInTown()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            GameSession.Clear();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            var party = MainQuestTownSceneTests.AfterTheOpening();
            party.Flags.Set("flag.m2-rook-questioned", true);
            party.Flags.Set("flag.m4-vane-visited", true);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);

            Warp(new Vector3(-44.5f, 0f, 14f));
            yield return new WaitForSeconds(1f);
            StoryDirector.Instance.Queue("Silverdell_LadyThorne");
            yield return Talk("Lady Thorne", Prefer("I'll find them"), Shot4, "T-4-1", "Someone did this to my mine");

            // Rook's hearing in the chapel: the close look at the player's hand.
            party.Flags.Set("flag.m2-rook-questioned", false);
            yield return MainQuestTownSceneTests.Go(SceneNames.Chapel, "chapel.door");
            yield return Talk("Rook's hearing", Prefer("Hold them out", "It said"), Shot4, "T-4-2", "faint grey tracing");
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, "silverdell.chapel");

            party.Flags.Set("flag.m4-started", true);
            Warp(new Vector3(17f, 0f, 9f));
            yield return new WaitForSeconds(1f);
            Object.FindAnyObjectByType<ExplorationController>().Rest();
            yield return Talk("the first dream", Prefer("Accept the Mark's gift"), Shot4, "T-4-3", "Let me give them a little more");
        }

        private static IEnumerator Shot4(string name) => CaptureWithUi(name);
    }
}

#endif
