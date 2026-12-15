#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// BB-1: the point-of-no-return card, the end screen's summary and Duke Blackwood's last card. The pictures are
    /// taken on the way through the story test itself, so they show exactly what that test checks.
    /// </summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator BB1_TheCouncilCards()
        {
            UseFixedGameViewSize(1920, 1080);
            yield return ShadersReady();
            var story = new StoryFixesBB1SceneTests();
            StoryFixesBB1SceneTests.Shot = CaptureJpg;
            try
            {
                yield return story.SetUp();
                yield return story.TheCouncil_Warns_ReadsBlackwoodsLetter_EndsOnHisCard_ThenMorningInSilverdell();
            }
            finally
            {
                StoryFixesBB1SceneTests.Shot = null;
            }

            yield return story.TearDown();
        }
    }
}
#endif
