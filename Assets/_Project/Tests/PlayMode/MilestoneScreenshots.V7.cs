#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using Crpg.UI.Menu;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>V-5 and V-7: the main menu with its version line, the Credits, and the Quality setting in Options.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator V7_ABuildToShare()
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

            yield return LoadMenu();
            yield return new WaitForSeconds(0.5f);
            yield return CaptureWithUi("V-7-1");

            var menu = Object.FindAnyObjectByType<MainMenuScreen>();
            menu.ShowCredits();
            yield return new WaitForSeconds(0.5f);
            yield return CaptureWithUi("V-7-2");

            menu.OpenOptions();
            menu.Options.ShowTab(OptionsView.Tab.Graphics);
            yield return new WaitForSeconds(0.5f);
            yield return CaptureWithUi("V-5-1");
        }
    }
}

#endif
