using System.Collections;
using System.Linq;
using Crpg.Game.Lore;
using Crpg.UI.Party;
using Crpg.UI.Story;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using static Crpg.Tests.PlayMode.MainQuestTownSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// GG-E done-test: hover "frightened" in the combat log, click through to its page, follow it to "Will save", and
    /// search "Silverdell" to find its place, its people and its lore books.
    /// </summary>
    public class EncyclopediaSceneTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            StoryDirector.BanterOn = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            StoryDirector.BanterOn = true;
            GameSession.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator FrightenedInTheLog_OpensItsPage_ThenTheWillSave_AndSearchFindsSilverdell()
        {
            var party = BreachStorySceneTests.IntoTheBreach();
            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            party.People.Meet("person.osric-penn");
            party.Library.Read("book.founding-and-electors");
            var screens = Object.FindAnyObjectByType<PartyScreens>();

            // A combat-log line, as the log builds it: "frightened" is a linked term.
            var line = EncyclopediaLinks.Label("Mags Vettel Demoralizes Wren: Wren is frightened 1.", "combat-log-entry");
            var term = EncyclopediaLinks.Terms(line).FirstOrDefault(t => (string)t.userData == "ency.condition.frightened");
            Assert.IsNotNull(term, "frightened is underlined");
            StringAssert.Contains("Fear shakes your focus.", EncyclopediaLinks.Definition("ency.condition.frightened"), "hover shows the definition");

            // Click: the Journal opens on the page.
            EncyclopediaLinks.Open("ency.condition.frightened", false);
            yield return null;
            Assert.IsTrue(screens.JournalOpen);
            Assert.IsTrue(screens.Journal.EncyclopediaTab);
            Assert.AreEqual("ency.condition.frightened", screens.Journal.Encyclopedia.Current);
            var willLink = EncyclopediaLinks.Terms(screens.Journal.Body).FirstOrDefault(t => (string)t.userData == "ency.will-save");
            Assert.IsNotNull(willLink, "the page links on to the Will save");

            // Follow it, then Back.
            EncyclopediaLinks.Open("ency.will-save", false);
            yield return null;
            Assert.AreEqual("ency.will-save", screens.Journal.Encyclopedia.Current);
            screens.Journal.Encyclopedia.Back();
            Assert.AreEqual("ency.condition.frightened", screens.Journal.Encyclopedia.Current);

            // Search.
            screens.Journal.Encyclopedia.Search("Silverdell");
            screens.Journal.Refresh(party);
            yield return null;
            var listed = screens.Journal.Encyclopedia.Listed(party);
            Assert.AreEqual("ency.silverdell", listed[0].Id);
            Assert.IsTrue(listed.Any(p => p.Category == "People"));
            Assert.IsTrue(listed.Any(p => p.Category == Encyclopedia.LibraryCategory));
            screens.OpenJournal(false);
        }
    }
}
