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

            Warp(new Vector3(21.5f, 0f, -18.5f));
            yield return new WaitForSeconds(1f);
            StoryDirector.Instance.Queue("Silverdell_CaptainHale");
            yield return Talk("Captain Hale", Prefer("Fifteen gold. Here."), Shot4, "T-4-2", "Wren Ashby. Grey Company");

            party.Flags.Set("flag.m4-started", true);
            Warp(new Vector3(17f, 0f, 9f));
            yield return new WaitForSeconds(1f);
            Object.FindAnyObjectByType<ExplorationController>().Rest();
            yield return Talk("the first dream", Prefer("Accept the Mark's gift"), Shot4, "T-4-3", "Let me give them a little more");
        }

        private static IEnumerator Shot4(string name) => CaptureWithUi(name);
    }
}
