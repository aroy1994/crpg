using System.Collections;
using System.Linq;
using Crpg.Game.Story;
using Crpg.UI.Party;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Crpg.Tests.PlayMode
{
    /// <summary>4-6 in the test scene: notes, the Standing tab and the Mark placeholder.</summary>
    public class StandingSceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test_Movement.unity";

        private PartyScreens _screens;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Runs in the editor only.");
            yield break;
#endif
            yield return null;
            _screens = Object.FindAnyObjectByType<PartyScreens>();
        }

        [UnityTest]
        public IEnumerator OneChoice_ShowsItsNotesTogether_WithoutMoralityOrTheMark()
        {
            var standing = _screens.Party.Standing;
            standing.Change("companion.wren-ashby", 5, "test");
            standing.Change("faction.grey-company", 10, "test");
            standing.Change(StandingIds.GoodEvil, 10, "test");
            standing.ChangeMark("favor", "test");
            yield return null;

            CollectionAssert.AreEqual(new[] { "Wren approves", "The Grey Company approves", "The Hollow Banners disapproves" }, _screens.Notes.Visible);
        }

        [UnityTest]
        public IEnumerator StandingTab_ShowsWordsForWhoThePlayerHasMet()
        {
            var standing = _screens.Party.Standing;
            standing.Meet("faction.grey-company");
            standing.Change("faction.grey-company", 35, "test");
            _screens.OpenSheet();
            _screens.Sheet.ShowTab(SheetTab.Standing);
            yield return null;

            var root = _screens.GetComponent<UIDocument>().rootVisualElement;
            var texts = root.Query<Label>().ToList().Select(l => l.text).ToList();
            CollectionAssert.Contains(texts, "True Neutral");
            CollectionAssert.Contains(texts, "The Grey Company");
            CollectionAssert.Contains(texts, "Trusted");
            CollectionAssert.DoesNotContain(texts, "The Hollow Banners", "not met yet");
        }

        [UnityTest]
        public IEnumerator MarkPlaceholder_ShowsFromTheSpreadingStage()
        {
            var indicator = Object.FindAnyObjectByType<MarkIndicator>();
            Assert.IsNotNull(indicator, "the main character carries the indicator");
            var standing = _screens.Party.Standing;
            standing.Set(StandingIds.Mark, 19, "test");
            yield return null;
            Assert.IsFalse(indicator.Showing);

            standing.Set(StandingIds.Mark, 20, "test");
            yield return null;
            Assert.IsTrue(indicator.Showing);

            standing.IsMarkHidden = true;
            yield return null;
            Assert.IsFalse(indicator.Showing);
        }
    }
}
