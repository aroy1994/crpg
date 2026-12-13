#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>Batch 7 screenshots (JPG, see docs/storage.md), taken as a release build shows the game.</summary>
    public partial class MilestoneScreenshots
    {
        /// <summary>X-1: the main menu with the real title, and a town view with no build labels.</summary>
        [UnityTest]
        public IEnumerator X1_TitleAndTown()
        {
            UseFixedGameViewSize(1920, 1080);
            DeveloperMode.Override = false;
            try
            {
                yield return LoadMenu();
                yield return CaptureJpg("X-1-1");

                yield return Frame("Silverdell", new Vector3(12f, 0f, 1f), new Vector3(12f, 0f, 2f), 26f, torches: false);
                yield return CaptureJpg("X-1-2");
            }
            finally
            {
                DeveloperMode.Override = null;
            }
        }
    }
}

#endif
