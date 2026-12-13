using System.Collections;
using System.Linq;
using Crpg.UI.Menu;
using Crpg.UI.Party;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// P-4 fix 21 (CLAUDE.md, the one developer switch): with the switch off, as in a release build, the game shows
    /// no test buttons, cheats, debug blocks or floating build labels.
    /// </summary>
    public class ReleaseModeTests
    {
        [TearDown]
        public void TearDown() => DeveloperMode.Override = null;

        [UnityTest]
        public IEnumerator AReleaseBuild_ShowsNoDeveloperTools()
        {
            DeveloperMode.Override = false;

            // The main menu: no test fight.
            SceneManager.LoadScene(SceneNames.MainMenu);
            yield return OpeningSceneTests.WaitFor(() => Object.FindAnyObjectByType<MainMenuScreen>() != null, "the main menu");
            yield return null;
            var menuRoot = Object.FindAnyObjectByType<MainMenuScreen>().GetComponent<UIDocument>().rootVisualElement;
            var menuButtons = menuRoot.Query<Button>().ToList().Select(b => b.text).ToList();
            Assert.IsFalse(menuButtons.Any(t => t.Contains("Test")), "menu: " + string.Join(", ", menuButtons));

            // The opening: no floating build labels ("A rat in the dark", "Daylight above").
            GameSession.NewGame(ContentSource.Registry.Get<Crpg.Data.BuildData>("build.quickstart-fighter").Clone());
            GameSession.BeginNewGame();
            yield return OpeningSceneTests.WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.Opening && Object.FindAnyObjectByType<PartyScreens>() != null, "the opening");
            yield return null;
            var labels = Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None)
                .Where(t => t.GetComponent<MeshRenderer>().enabled && t.name != "Bark")
                .Select(t => t.name).ToList();
            CollectionAssert.IsEmpty(labels, "world labels showing");
            Assert.IsTrue(Object.FindObjectsByType<DevOnly>(FindObjectsSortMode.None).Length > 0, "the scene has build labels to hide");

            // The character sheet: no Debug block (+XP, respec, JSON export); the Standing tab: no Debug either.
            var screens = Object.FindAnyObjectByType<PartyScreens>();
            screens.Select(0);
            screens.OpenSheet();
            yield return null;
            foreach (var tab in new[] { SheetTab.Summary, SheetTab.Standing })
            {
                screens.Sheet.ShowTab(tab);
                yield return null;
                var root = screens.GetComponent<UIDocument>().rootVisualElement;
                var texts = root.Query<TextElement>().ToList().Select(t => t.text ?? string.Empty).ToList();
                Assert.IsFalse(texts.Any(t => t == "Debug" || t.Contains("Export to JSON") || t.StartsWith("+1000 XP")), $"{tab}: a developer block shows");
            }
        }

        [UnityTest]
        public IEnumerator TheEditor_ShowsThem()
        {
            Assert.IsTrue(DeveloperMode.IsOn, "the editor and development builds have the switch on");
            DeveloperMode.Override = null;
            yield return null;
        }
    }
}
