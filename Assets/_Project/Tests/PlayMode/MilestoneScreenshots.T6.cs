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
    /// <summary>T-6: the Breach's edge (rough mine rock meeting Elder stone), the Vigil's wardens, and the council in Silverdell.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator T6_TheBreachAndTheFinale()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            GameSession.Clear();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            var party = BreachStorySceneTests.IntoTheBreach();
            party.Flags.Set("flag.m6-corvin-rite", true);
            yield return MainQuestTownSceneTests.Go(SceneNames.MineBreach, "breach.from-deep");

            Warp(new Vector3(8f, 0f, 0f));
            yield return Talk("the breach edge", Prefer(), Shot6, "T-6-1", "No tool made this");
            yield return Fight("encounter.breach-touched", true);

            Warp(new Vector3(42f, 0f, 0f));
            yield return Talk("the wardens", Prefer("Speak St. Corvin's words"), Shot6, "T-6-2", "Light gathers in the passage");

            foreach (var flag in new[] { "flag.m4-vane-visited", "flag.m4-vane-refused", "flag.m6-ward-chosen", "flag.m6-ward-mended", "flag.m6-done", "flag.m5-vettel-custody" })
            {
                party.Flags.Set(flag, true);
            }

            party.Quests.SetStage("quest.unwritten-door", "proof");
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, "silverdell.chapel");
            Warp(new Vector3(-6f, 0f, 0f));
            yield return Talk("the return", Prefer());
            Warp(new Vector3(-24f, 0f, 10f));
            yield return Talk("the council", Prefer("Give it to Lady Thorne", "Cold. Nothing more.", "Say nothing"), Shot6, "T-6-3", "They're all here");
        }

        private static IEnumerator Shot6(string name) => CaptureWithUi(name);
    }
}

#endif
