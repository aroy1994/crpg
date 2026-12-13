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
    /// <summary>T-7: Wren's Lowmere rubbing (C1 begins), Captain Harrow, and Hester Coombs at her door (C2).</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator T7_CompanionQuests()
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
            party.Flags.Set("flag.m4-vane-visited", true);
            party.Flags.Set("flag.m4-vane-refused", true);
            foreach (var build in new[] { "build.wren-ashby", "build.tobs" })
            {
                var member = ContentSource.Registry.Get<BuildData>(build).Clone();
                party.Add(member);
                party.Standing.Set(member.CompanionId, 35, "test");
            }

            party.Quests.BanterSeen.Add("banter.c2-start");
            StoryDirector.BanterOn = true;
            try
            {
                yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, "silverdell.chapel");
                yield return Talk("Wren's quest begins", Prefer("together"), Shot7, "T-7-1", "I was eleven");

                Warp(new Vector3(44f, 0f, 22f));
                StoryDirector.Instance.Queue("C1_Harrow");
                yield return Talk("Harrow", Prefer("Walk away"), Shot7, "T-7-2", "A grey, square man");

                StoryDirector.Instance.Queue("C2_Start");
                yield return Talk("Tobs's quest begins", Prefer("take them home"));
                Warp(new Vector3(-12f, 0f, -3f));
                StoryDirector.Instance.Queue("C2_Hester");
                yield return Talk("Hester", Prefer("Say nothing"), Shot7, "T-7-3", "A tired woman opens the door");
            }
            finally
            {
                StoryDirector.BanterOn = false;
            }
        }

        private static IEnumerator Shot7(string name) => CaptureWithUi(name);
    }
}

#endif
