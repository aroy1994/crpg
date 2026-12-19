using System.Collections;
using System.Linq;
using Crpg.UI.Menu;
using Crpg.Unity.Session;
using Crpg.Unity.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>V-5 and V-7: the main menu shows the version and the Credits, and the Quality setting is in Options.</summary>
    public class ReleaseSceneTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            SaveFolderSetup.UseTestOptions();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameSession.Clear();
            SaveFolderSetup.UseTestOptions();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheMainMenu_ShowsTheVersion_AndCredits_WithEveryLicence()
        {
            SceneManager.LoadScene(SceneNames.MainMenu);
            yield return WaitForMenu();
            var menu = Object.FindAnyObjectByType<MainMenuScreen>();
            var root = menu.GetComponent<UIDocument>().rootVisualElement;

            var version = root.Q<Label>(className: "menu-version");
            Assert.AreEqual("Version " + Application.version, version.text);
            // AA-4: the number changes with every batch's build, so check its shape and that the log line carries it.
            StringAssert.IsMatch(@"^\d+\.\d+\.\d+(\.\d+)?$", Application.version, "the version is three numbers, like 0.1.3, or four for a fix build, like 0.1.10.1");
            StringAssert.Contains(Application.version, GameLog.VersionLine);

            Assert.IsTrue(root.Query<Button>().ToList().Any(b => b.text == "Credits"), "a Credits button");
            Assert.IsFalse(menu.CreditsOpen);
            menu.ShowCredits();

            yield return null;
            Assert.IsTrue(menu.CreditsOpen);
            var lines = root.Q(className: "credits").Query<Label>(className: "credits-line").ToList().Select(l => l.text).ToList();
            foreach (var needed in new[] { "Anthony Roy", "Claude", "Polytope", "Kevin Iglesias", "Hovl", "L2S", "Chris Gruchacz", "Alegreya", "Cinzel", "Noto", "ORC License", "Yarn Spinner" })
            {
                Assert.That(lines, Has.Some.Contains(needed), needed);
            }

            Assert.IsTrue(lines.Where(l => l.Contains("Asset Store") || l.Contains("Font License")).All(l => l.Contains("EULA") || l.Contains("1.1")), "each pack and font says its licence");
        }

        [UnityTest]
        public IEnumerator Options_OffersLowMediumHigh_AndKeepsTheChoice()
        {
            SceneManager.LoadScene(SceneNames.MainMenu);
            yield return WaitForMenu();
            var menu = Object.FindAnyObjectByType<MainMenuScreen>();
            menu.OpenOptions();
            yield return null;
            menu.Options.ShowTab(OptionsView.Tab.Graphics);
            yield return null;
            var texts = menu.Options.Panel.Query<TextElement>().ToList().Select(t => t.text).ToList();
            Assert.That(texts, Has.Some.EqualTo("Quality"));
            Assert.That(texts, Has.Some.StartsWith("High:"), "the line on what the level gives up");

            OptionsService.Current.Graphics.QualityLevel = GraphicsQuality.Medium;
            OptionsService.Save();
            OptionsService.ApplyGraphics();
            Assert.AreEqual(GraphicsQuality.Medium, GraphicsQuality.Current);
            OptionsService.Reload();
            Assert.AreEqual(GraphicsQuality.Medium, OptionsService.Current.Graphics.QualityLevel);
            OptionsService.Current.Graphics.QualityLevel = GraphicsQuality.High;
            OptionsService.ApplyGraphics();
        }

        private static IEnumerator WaitForMenu()
        {
            var start = Time.realtimeSinceStartup;
            while (Object.FindAnyObjectByType<MainMenuScreen>() == null)
            {
                Assert.Less(Time.realtimeSinceStartup - start, 20f, "the main menu");
                yield return null;
            }

            yield return null;
        }
    }
}
