#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>T-3: the opening, from the game camera: the carvings split, the injured miner, waking in the chapel.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator T3_TheOpening()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            Crpg.Unity.Session.GameSession.Clear();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            yield return OpeningSceneTests.Play(Shot);
            UnityEngine.Time.timeScale = 1f;
        }

        private static IEnumerator Shot(string moment)
        {
            switch (moment)
            {
                case "gallery": return CaptureWithUi("T-3-1");
                case "miner": return CaptureWithUi("T-3-2");
                default: return CaptureWithUi("T-3-3");
            }
        }
    }
}

#endif
