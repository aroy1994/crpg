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

        /// <summary>
        /// QB-13: the developer tools that aren't on a screen are shut too: every area unlocked for travel, the senses
        /// overlay (F8), and the test grounds as the scene for a save that names none. (The F7 camera spots:
        /// CameraSpotTests; the floating labels of every story scene: QbDetailSweepTests.)
        /// </summary>
        [UnityTest]
        public IEnumerator AReleaseBuild_KeepsTheOtherDeveloperToolsShut()
        {
            DeveloperMode.Override = false;
            var unlock = TravelService.UnlockAll;
            var overlay = new GameObject("Senses overlay (test)").AddComponent<Crpg.Unity.Exploration.SensesDebugOverlay>();
            try
            {
                TravelService.UnlockAll = true;
                Assert.IsFalse(TravelService.Unlocked, "every area unlocked for testing");
                Assert.AreEqual(SceneNames.Silverdell, SaveService.SceneFor(null), "a save with no scene opens the test grounds");
                Assert.AreEqual(SceneNames.Silverdell, SaveService.SceneFor(string.Empty));
                Assert.AreEqual(SceneNames.Chapel, SaveService.SceneFor(SceneNames.Chapel), "a save's own scene wins");

                Crpg.Unity.Exploration.SensesDebugOverlay.Show = true;
                yield return null;
                yield return null;
                Assert.IsFalse(Crpg.Unity.Exploration.SensesDebugOverlay.Show, "the senses overlay");

                DeveloperMode.Override = true;
                Assert.IsTrue(TravelService.Unlocked, "the editor can still unlock every area");
                Assert.AreEqual(SceneNames.TestMovement, SaveService.SceneFor(null));
            }
            finally
            {
                TravelService.UnlockAll = unlock;
                Crpg.Unity.Exploration.SensesDebugOverlay.Show = false;
                Object.Destroy(overlay.gameObject);
            }
        }

        /// <summary>P-4 fix 26: an item caption shrinks until its longest word fits the box, so names break between words.</summary>
        [Test]
        public void Fix26_ItemCaptions_FitTheirLongestWord()
        {
            Assert.AreEqual(13, InventoryView.CaptionSize("Longsword", 84f), "a two-cell box fits it at full size");
            Assert.AreEqual(11, InventoryView.CaptionSize("Iron Dagger", 38f), "a one-cell box: smaller, so 'Dagger' stays whole");
            Assert.AreEqual(9, InventoryView.CaptionSize("Extraordinarilylongword", 38f), "the floor; the tooltip has the name");
        }

        /// <summary>P-4 fix 27: play time reads as a length of time, not a clock time.</summary>
        [Test]
        public void Fix27_PlayTime_IsInWords()
        {
            Assert.AreEqual("12 min", Crpg.UI.Menu.SaveLoadView.PlayTime(12 * 60 + 5));
            Assert.AreEqual("1 min", Crpg.UI.Menu.SaveLoadView.PlayTime(3));
            Assert.AreEqual("2 h 05 min", Crpg.UI.Menu.SaveLoadView.PlayTime((2 * 3600) + (5 * 60)));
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
