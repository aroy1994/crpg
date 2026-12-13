#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.OpeningSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>T-5: the main quest in the mine: the trapped miners, Tobs pinned in his hiding place, and Mags Vettel.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator T5_TheMainQuestInTheMine()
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
            foreach (var flag in new[] { "flag.m2-thorne-met", "flag.m2-leads-done", "flag.m2-entered-mine", "flag.rook-arrived" })
            {
                party.Flags.Set(flag, true);
            }

            party.Quests.SetStage("quest.unwritten-door", "upper-workings");
            yield return MainQuestTownSceneTests.Go(SceneNames.MineUpperWorkings, "upper.from-town");

            Warp(new Vector3(44f, 0f, 27f));
            yield return Talk("the trapped miners", Prefer("Get the two by the gap out"), Shot5, "T-5-1", "Pell's leg's broken");

            Warp(new Vector3(42f, 0f, -29f));
            yield return Talk("Tobs", Prefer("Hold still", "Lift the prop"), Shot5, "T-5-2", "Tobias Underhill");

            foreach (var flag in new[] { "flag.m3-done", "flag.m4-started", "flag.m4-done" })
            {
                party.Flags.Set(flag, true);
            }

            party.Quests.SetStage("quest.unwritten-door", "deep-works");
            yield return MainQuestTownSceneTests.Go(SceneNames.MineDeepWorks, "deep.from-upper");
            Warp(new Vector3(68f, 0f, 0f));
            yield return Talk("Vettel", Prefer("How long", "Then we do this"), Shot5, "T-5-3", "three answers");
        }

        private static IEnumerator Shot5(string name) => CaptureWithUi(name);
    }
}

#endif
