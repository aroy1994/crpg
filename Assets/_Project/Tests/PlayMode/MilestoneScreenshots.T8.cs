#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using Crpg.Data;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.OpeningSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>T-8: Bea Holloway at the Burnt Mill (S4), Elsa Reed at Reed's Hollow (S5), and the tithe barn (S6).</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator T8_SideQuests()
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
            foreach (var flag in new[] { "flag.m4-vane-visited", "flag.m4-vane-refused", "flag.m4-rook-noticed", "flag.m2-rook-questioned", "flag.m6-corvin-rite", "flag.m2-paid-company", "flag.s4-offered", "flag.s5-offered" })
            {
                party.Flags.Set(flag, true);
            }

            party.Add(ContentSource.Registry.Get<BuildData>("build.wren-ashby").Clone());
            party.Quests.Start("quest.s4-old-soldiers");
            party.Quests.Start("quest.s5-witch");

            yield return MainQuestTownSceneTests.Go(SceneNames.BurntMill, "burntmill.road");
            Warp(new Vector3(3f, 0f, -5f));
            StoryDirector.Instance.Queue("S4_Holloway");
            yield return Talk("Holloway", Prefer("Wren can vouch", "Walk away"), Shot8, "T-8-1", "A broad woman sits by a smoky fire");

            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, "silverdell.chapel");
            Warp(new Vector3(-30f, 0f, -28.5f));
            StoryDirector.Instance.Queue("S5_Elsa");
            yield return Talk("Elsa", Prefer("I need to think"), Shot8, "T-8-2", "A small grey-haired woman");

            Warp(new Vector3(-33f, 0f, -4f));
            StoryDirector.Instance.Queue("S6_Osgood");
            yield return Talk("Osgood", Prefer("I'll think about it"), Shot8, "T-8-3", "A neat man in grey");
        }

        private static IEnumerator Shot8(string name) => CaptureWithUi(name);
    }
}

#endif
