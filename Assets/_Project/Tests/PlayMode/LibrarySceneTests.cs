using System;
using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Story;
using Crpg.UI.Party;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using static Crpg.Tests.PlayMode.OpeningSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// Z-5: the lore books in the built scenes. The party reads one text of each category where it lies (a letter and
    /// a book in the mine, a book, a notice and an inscription in town, and one of the old readables), the Journal's
    /// Library lists them under its four headings, and the Library comes back from a save.
    /// </summary>
    public class LibrarySceneTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameSession.Clear();
            yield return null;
        }

        /// <summary>Reads the text whose world object runs <paramref name="node"/>, as a click on it would once the party stands beside it.</summary>
        private static IEnumerator Read(string node)
        {
            yield return WaitFor(() => !DialogueController.IsAnyOpen, "the last conversation to end");
            var spots = UnityEngine.Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude).Where(i => i.YarnNode == node).ToList();
            Assert.AreEqual(1, spots.Count, $"one object in the scene opens {node}");
            var spot = spots[0];
            Assert.AreEqual(InteractableKind.Talk, spot.Kind);
            Assert.IsFalse(string.IsNullOrWhiteSpace(spot.HoverText), node + " has a hover name");
            UnityEngine.Object.FindAnyObjectByType<DialogueController>().StartConversation(spot.YarnNode, spot.DisplayName);
            yield return Talk(spot.DisplayName, Prefer("Leave it"));
        }

        [UnityTest]
        public IEnumerator OneTextOfEachCategory_IsReadInTheWorld_ListedInTheLibrary_AndKeptInTheSave()
        {
#if !UNITY_EDITOR
            Assert.Ignore("Runs in the editor only.");
            yield break;
#else
            StoryDirector.BanterOn = false;
            Crpg.Unity.Settings.OptionsService.Current.Gameplay.Hints = false;
            Crpg.Game.Settings.GameplayOptions.Hints = false;
            var party = MainQuestTownSceneTests.AfterTheOpening();

            // The mine: a letter by the trapped miners and the Compact's handbook (a Recall Knowledge reward).
            yield return MainQuestTownSceneTests.Go(SceneNames.MineUpperWorkings, "upper.from-town");
            yield return Read("Book_MinersNote");
            yield return Read("Book_CompactHandbook");
            CollectionAssert.AreEqual(new[] { "book.miners-note", "book.compact-handbook" }, party.Library.Found.ToList());
            CollectionAssert.Contains(party.Library.Rewarded.ToList(), "book.compact-handbook");

            // The town: a book, a notice, an inscription and one of the readables from before the Library.
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            Assert.IsFalse(UnityEngine.Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude).Any(i => i.YarnNode == "Book_CollegiumLicence"), "the Collegium's notice waits for Vance");
            yield return Read("Book_FoundingAndElectors");
            yield return Read("Book_WendelDayNotice");
            yield return Read("Book_HedgeRhyme");
            yield return Read("Read_NoticeBoard");
            yield return Read("Book_HedgeRhyme");

            var library = party.Library;
            CollectionAssert.AreEqual(new[] { "book.compact-handbook", "book.founding-and-electors" }, library.Section(LibraryCategories.Book).Select(e => e.Id).ToList());
            CollectionAssert.AreEqual(new[] { "book.miners-note" }, library.Section(LibraryCategories.Letter).Select(e => e.Id).ToList());
            CollectionAssert.AreEqual(new[] { "book.hedge-rhyme" }, library.Section(LibraryCategories.Inscription).Select(e => e.Id).ToList());
            CollectionAssert.AreEqual(new[] { "book.wendel-day-notice", "readable.notice-board" }, library.Section(LibraryCategories.Notice).Select(e => e.Id).ToList());
            Assert.AreEqual(6, library.Count, "reading the rhyme twice lists it once");

            // The Journal's Library tab: four headings, a row for each text, and the chosen text to reread.
            var screens = UnityEngine.Object.FindAnyObjectByType<PartyScreens>();
            screens.OpenJournal(true);
            screens.Journal.ShowLibrary();
            screens.Journal.SelectText("book.miners-note");
            screens.Journal.Refresh(party);
            yield return null;
            var headings = screens.Journal.Body.Query<Label>(className: "library-section").ToList().Select(l => l.text).ToList();
            CollectionAssert.AreEqual(new[] { "Books (2)", "Letters (1)", "Inscriptions (1)", "Notices (2)" }, headings);
            Assert.AreEqual(6, screens.Journal.Body.Query<Button>(className: "library-row").ToList().Count);
            var page = string.Join("\n", screens.Journal.Body.Query<Label>().ToList().Select(l => l.text));
            StringAssert.Contains("Your mam", page, "the letter can be reread");
            StringAssert.Contains("Library (6)", string.Join("\n", screens.Journal.Body.Query<Button>(className: "journal-tab").ToList().Select(b => b.text)));
            screens.OpenJournal(false);

            // Save, lose it, load: the Library and its reward come back.
            var service = SaveService.Instance;
            var asked = DateTime.UtcNow.AddSeconds(-2);
            service.QuickSave();
            yield return WaitFor(() => service.Slots.Quicksave() != null && service.Slots.Quicksave().Header.SavedAtUtc >= asked, "the quicksave");
            var found = library.Found.ToList();
            var controller = UnityEngine.Object.FindAnyObjectByType<PartyController>();
            Assert.IsNull(service.Load(service.Slots.Quicksave()));
            yield return WaitFor(() => GameSession.Party != party && UnityEngine.Object.FindAnyObjectByType<PartyController>() != null
                && UnityEngine.Object.FindAnyObjectByType<PartyController>() != controller, "the save to load");
            yield return null;
            yield return null;

            var loaded = GameSession.PartyForScene();
            Assert.AreNotSame(party, loaded);
            CollectionAssert.AreEqual(found, loaded.Library.Found.ToList());
            CollectionAssert.AreEquivalent(new[] { "book.compact-handbook" }, loaded.Library.Rewarded.ToList());
            Assert.AreEqual(1, loaded.Library.RecallKnowledgeModifier(Crpg.Unity.Content.ContentSource.Registry.Get<CreatureData>("creature.giant-rat")).Value);

            // And reading the handbook again after loading gives nothing new.
            Assert.IsNull(loaded.Library.Read("book.compact-handbook").Reward);
#endif
        }
    }
}
