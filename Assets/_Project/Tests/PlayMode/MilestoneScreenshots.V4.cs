#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.UI.Menu;
using Crpg.Unity.Content;
using Crpg.Unity.World;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>V-4: the first hour: the difficulty choice, a hint, the How to Play page and a loading screen.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator V4_FirstHour()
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

            // The new-game difficulty choice.
            yield return LoadMenu();
            Object.FindAnyObjectByType<MainMenuScreen>().AskDifficulty(null);
            yield return new WaitForSeconds(0.5f);
            yield return CaptureWithUi("V-4-1");

            // Old Dell in the morning, with the moving hint up.
            TownLifeSceneTests.TownAt(9);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(1f);
            StopTalk();
            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            screens.Hints.Show(ContentSource.Registry.Get<HintData>("hint.move"));
            yield return new WaitForSeconds(0.5f);
            yield return CaptureWithUi("V-4-2");
            screens.Hints.Dismiss();

            // The journal's How to Play page.
            screens.ToggleJournal();
            screens.Journal.ShowHowTo();
            screens.Journal.Refresh(GameSession.PartyForScene());
            yield return new WaitForSeconds(0.5f);
            yield return CaptureWithUi("V-4-3");
            screens.ToggleJournal();

            // Through an exit: the loading screen, caught while the tip is up.
            var exit = Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude).First(i => i.Kind == InteractableKind.Exit);
            GameSession.Travel(exit.TargetScene, exit.TargetSpawn);
            var start = Time.realtimeSinceStartup;
            while (SceneManager.GetActiveScene().name != exit.TargetScene && Time.realtimeSinceStartup - start < 20f)
            {
                yield return null;
            }

            yield return null;
            Assert.IsNotNull(Crpg.UI.Common.LoadingScreen.ShowingTip, "the loading screen is up");
            yield return CaptureWithUi("V-4-4");
            StoryDirector.BanterOn = true;
        }
    }
}

#endif
