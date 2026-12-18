using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Dialogue;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Crpg.Game.Story;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// Z-5: the lore books (docs/world/lore-books.md) and the Journal's Library: all 17 load from data with their
    /// category and place, reading files them under the right section, rewards fire once, Elder script stays shut
    /// until rendered, the Library is saved (and older saves still load), and the texts keep the name rules.
    /// </summary>
    public class LibraryTests
    {
        private const string Primer = "book.saints-primer";
        private const string Memoir = "book.soldiers-memoir";
        private const string Handbook = "book.compact-handbook";
        private const string FennimoreRules = "book.fennimore-rules";
        private const string Letter = "book.banner-grievance";
        private const string Notice = "book.wendel-day-notice";
        private const string HedgeRhyme = "book.hedge-rhyme";
        private const string Tablet = "book.elder-tablet";
        private const string Watchers = "book.elder-watchers";
        private const string Fighter = "build.quickstart-fighter";
        private const string Wraith = "creature.ward-wraith";

        private static readonly Dictionary<string, string> Expected = new Dictionary<string, string>
        {
            [Primer] = LibraryCategories.Book,
            ["book.founding-and-electors"] = LibraryCategories.Book,
            [Memoir] = LibraryCategories.Book,
            [Handbook] = LibraryCategories.Book,
            ["book.ashen-sermon"] = LibraryCategories.Book,
            ["book.silverdell-founding"] = LibraryCategories.Book,
            ["book.ring-people-rhyme"] = LibraryCategories.Book,
            [FennimoreRules] = LibraryCategories.Book,

            // FF-6: on the shelves of the homes.
            ["book.hamm-lamp-roll"] = LibraryCategories.Book,
            ["book.gerta-prayer-book"] = LibraryCategories.Book,
            ["book.pip-copybook"] = LibraryCategories.Book,
            [Letter] = LibraryCategories.Letter,
            ["book.miners-note"] = LibraryCategories.Letter,
            ["book.collegium-licence"] = LibraryCategories.Notice,
            [Notice] = LibraryCategories.Notice,
            ["book.grey-company-articles"] = LibraryCategories.Notice,
            [HedgeRhyme] = LibraryCategories.Inscription,
            [Tablet] = LibraryCategories.Inscription,
            ["book.elder-floor-ring"] = LibraryCategories.Inscription,
            [Watchers] = LibraryCategories.Inscription,

            // FF-10: read where a found story lies (Dialogue/Town/Found.yarn).
            ["book.merrow-miller-letter"] = LibraryCategories.Letter,
            ["book.lark-letters"] = LibraryCategories.Letter,
            ["book.copley-slate"] = LibraryCategories.Inscription,
            ["book.lookout-tally"] = LibraryCategories.Inscription,
        };

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static IEnumerable<BookData> Books => Registry.OfType<BookData>().Where(b => b.Pack == "base");

        private static PartyState Hero()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.hero").Clone());
            return party;
        }

        private static DialogueApi Api(PartyState party, List<string> reports = null)
        {
            var api = new DialogueApi(party, new ScriptedDiceRoller());
            if (reports != null)
            {
                api.Report = reports.Add;
            }

            return api;
        }

        private static PartyState RoundTrip(PartyState party)
        {
            var header = new SaveHeader { Name = "Z-5", Kind = SaveKind.Manual, SavedAtUtc = new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc) };
            var scene = new SceneState { Scene = "Silverdell", Location = "Silverdell", Camera = new CameraState() };
            var save = SaveWriter.Write(party, new LootPile(), header, scene, "0.1.0-test");
            return SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(save)), Registry).Party;
        }

        [TearDown]
        public void PutTheTextDown() => Readables.Close();

        // ---- The data ----

        [Test]
        public void AllTwentyBooks_LoadFromData_WithTheirCategoryAndPlace()
        {
            CollectionAssert.AreEquivalent(Expected.Keys, Books.Select(b => b.Id).ToList());
            foreach (var book in Books)
            {
                Assert.AreEqual(Expected[book.Id], book.Category, book.Id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(book.Place), book.Id + " has no place");
                Assert.IsFalse(string.IsNullOrWhiteSpace(book.Text), book.Id + " has no text");
                Assert.IsFalse(string.IsNullOrWhiteSpace(book.Description), book.Id + " has no description");
            }

            Assert.AreEqual(11, Books.Count(b => b.Category == LibraryCategories.Book));
            Assert.AreEqual(4, Books.Count(b => b.Category == LibraryCategories.Letter));
            Assert.AreEqual(3, Books.Count(b => b.Category == LibraryCategories.Notice));
            Assert.AreEqual(6, Books.Count(b => b.Category == LibraryCategories.Inscription));
        }

        [Test]
        public void TheSermonWaitsForRook_AndTheCollegiumNoticeForVance_AndNothingElseWaits()
        {
            Assert.AreEqual("flag.rook-arrived", Registry.Get<BookData>("book.ashen-sermon").RequiresFlag);
            Assert.AreEqual("flag.vance-arrived", Registry.Get<BookData>("book.collegium-licence").RequiresFlag);
            Assert.AreEqual(2, Books.Count(b => !string.IsNullOrEmpty(b.RequiresFlag)));
        }

        [Test]
        public void FiveBooksCarryAReward_ThreeForRecallKnowledge_TwoForDialogue()
        {
            var rewarded = Books.Where(b => b.Reward != null).ToList();
            CollectionAssert.AreEquivalent(new[] { Primer, Memoir, Handbook, FennimoreRules, Watchers }, rewarded.Select(b => b.Id).ToList());
            CollectionAssert.AreEquivalent(new[] { Primer, Handbook, Watchers }, rewarded.Where(b => b.Reward.RecallKnowledgeBonus == 1).Select(b => b.Id).ToList());
            CollectionAssert.AreEquivalent(new[] { Memoir, FennimoreRules }, rewarded.Where(b => !string.IsNullOrEmpty(b.Reward.SetFlag)).Select(b => b.Id).ToList());
        }

        [Test]
        public void OnlyTheThreeElderFragments_AreInElderScript()
        {
            CollectionAssert.AreEquivalent(new[] { Tablet, "book.elder-floor-ring", Watchers }, Books.Where(b => b.ElderScript).Select(b => b.Id).ToList());
        }

        [Test]
        public void EveryReadable_HasALibrarySection()
        {
            foreach (var readable in Registry.OfType<ReadableData>())
            {
                CollectionAssert.Contains(LibraryCategories.All.ToList(), readable.Category, readable.Id);
            }

            Assert.AreEqual(LibraryCategories.Notice, Registry.Get<ReadableData>("readable.notice-board").Category);
            Assert.AreEqual(LibraryCategories.Inscription, Registry.Get<ReadableData>("readable.wendel-plaque").Category);
            Assert.AreEqual(LibraryCategories.Book, Registry.Get<ReadableData>("readable.coombs-log").Category);
            Assert.AreEqual(LibraryCategories.Letter, Registry.Get<ReadableData>("readable.vane-letter").Category);
        }

        // ---- The name rules ----

        [Test]
        public void NoBook_ShowsThePrisonersName_AndTownsfolkTextNeverSaysVigilOrWardStone()
        {
            // The same name DialogueScriptTests guards; it may appear in IDs and notes for writers, never in what is shown.
            const string name = "Vaelthas";
            var problems = new List<string>();
            foreach (var book in Books)
            {
                var shown = string.Join(" ", book.Name, book.Description, book.Text, book.Note, book.Place, book.WrittenBy, book.Reward?.Text);
                if (shown.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    problems.Add(book.Id + " shows the Prisoner's name");
                }

                // The words on every text, Elder or not, and everything the Library says about a townsfolk text. Only
                // the Library's own reward line for an Elder fragment may name the wardens (the party is in the Breach).
                var townsfolk = string.Join(" ", book.Name, book.Description, book.Text, book.Note, book.Place, book.WrittenBy, book.ElderScript ? null : book.Reward?.Text);
                if (Regex.IsMatch(townsfolk, @"\bVigil\b|ward stone", RegexOptions.IgnoreCase))
                {
                    problems.Add(book.Id + " says Vigil or ward stone");
                }
            }

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        // ---- Reading and the sections ----

        [Test]
        public void ReadingATextFromDialogue_ShowsIt_AndFilesItUnderItsSection()
        {
            var party = Hero();
            var reports = new List<string>();
            var api = Api(party, reports);
            ReadableData shown = null;
            void Listen(ReadableData r) => shown = r;
            Readables.Opened += Listen;
            try
            {
                api.Read(Primer);
                Assert.AreEqual(Primer, shown?.Id);
                Assert.AreEqual(Registry.Get<BookData>(Primer).Text, shown.Text);
                api.Read(Letter);
                api.Read(Notice);
                api.Read(HedgeRhyme);
                api.Read("readable.notice-board");
                api.Read("readable.wendel-plaque");
            }
            finally
            {
                Readables.Opened -= Listen;
            }

            var library = party.Library;
            CollectionAssert.AreEqual(new[] { Primer }, library.Section(LibraryCategories.Book).Select(e => e.Id).ToList());
            CollectionAssert.AreEqual(new[] { Letter }, library.Section(LibraryCategories.Letter).Select(e => e.Id).ToList());
            CollectionAssert.AreEqual(new[] { Notice, "readable.notice-board" }, library.Section(LibraryCategories.Notice).Select(e => e.Id).ToList(), "the old readables are listed too, oldest first");
            CollectionAssert.AreEqual(new[] { HedgeRhyme, "readable.wendel-plaque" }, library.Section(LibraryCategories.Inscription).Select(e => e.Id).ToList());
            Assert.AreEqual(6, library.Count);
            Assert.AreEqual(6, reports.Count(r => r.StartsWith("Added to the Library", StringComparison.Ordinal)));

            // Rereading adds nothing.
            api.Read(Letter);
            Assert.AreEqual(6, library.Count);
            Assert.AreEqual(6, reports.Count(r => r.StartsWith("Added to the Library", StringComparison.Ordinal)));
        }

        [Test]
        public void TheFourSections_AreBooksLettersInscriptionsNotices_InThatOrder()
        {
            CollectionAssert.AreEqual(new[] { "Books", "Letters", "Inscriptions", "Notices" }, LibraryCategories.All.Select(LibraryCategories.Heading).ToList());
        }

        [Test]
        public void AnUnknownId_IsAContentError()
        {
            Assert.Throws<ArgumentException>(() => Hero().Library.Read("book.no-such-book"));
        }

        // ---- Rewards ----

        [Test]
        public void AReward_FiresTheFirstTimeTheTextIsRead_AndNeverAgain()
        {
            var party = Hero();
            var reports = new List<string>();
            var api = Api(party, reports);

            Assert.IsFalse(party.Flags.GetBool("flag.book-soldiers-memoir-read"));
            api.Read(Memoir);
            api.Read(Memoir);
            api.Read(Primer);
            api.Read(Primer);
            api.Read(Letter);

            Assert.IsTrue(party.Flags.GetBool("flag.book-soldiers-memoir-read"), "Wren's line opens");
            Assert.IsFalse(party.Flags.GetBool("flag.book-fennimore-rules-read"), "Penn's doesn't until his House's rules are read");
            CollectionAssert.AreEquivalent(new[] { Memoir, Primer }, party.Library.Rewarded.ToList());
            Assert.AreEqual(2, reports.Count(r => r.StartsWith("Reward:", StringComparison.Ordinal)), "one each, and none for a text with no reward");

            api.Read(FennimoreRules);
            Assert.IsTrue(party.Flags.GetBool("flag.book-fennimore-rules-read"));
            Assert.IsNull(party.Library.Read(FennimoreRules).Reward, "read again: nothing more");
        }

        [Test]
        public void TheRecallKnowledgeBooks_GiveOnePointAboutTheirCreatures_AndOnlyThose()
        {
            var party = Hero();
            var sentry = Registry.Get<CreatureData>(Wraith);
            var rat = Registry.Get<CreatureData>("creature.giant-rat");
            var crawler = Registry.Get<CreatureData>("creature.giant-centipede");
            var warden = Registry.Get<CreatureData>("creature.vigil-warden");
            var cutthroat = Registry.Get<CreatureData>(CombatTestKit.Cutthroat);
            Assert.IsNull(party.Library.RecallKnowledgeModifier(sentry), "nothing read yet");

            party.Library.Read(Primer);
            var wraiths = party.Library.RecallKnowledgeModifier(sentry);
            Assert.AreEqual(1, wraiths.Value);
            Assert.AreEqual(ModifierType.Circumstance, wraiths.Type);
            Assert.IsNull(party.Library.RecallKnowledgeModifier(Registry.Get<CreatureData>("creature.bone-sentry")), "the primer is about ward-wraiths, not every restless thing");
            Assert.IsNull(party.Library.RecallKnowledgeModifier(rat));
            Assert.IsNull(party.Library.RecallKnowledgeModifier(cutthroat));
            Assert.IsNull(party.Library.RecallKnowledgeModifier(null));

            party.Library.Read(Handbook);
            Assert.AreEqual(1, party.Library.RecallKnowledgeModifier(rat).Value);
            Assert.AreEqual(1, party.Library.RecallKnowledgeModifier(crawler).Value);
            Assert.IsNull(party.Library.RecallKnowledgeModifier(cutthroat));

            // The alcove's words cover the wardens, once rendered.
            Assert.IsNull(party.Library.RecallKnowledgeModifier(warden));
            party.Flags.Set(Registry.Get<BookData>(Watchers).RenderedFlag, true);
            party.Library.Read(Watchers);
            Assert.AreEqual(1, party.Library.RecallKnowledgeModifier(warden).Value);
        }

        [TestCase(1)]
        [TestCase(20)]
        public void TheBonus_AddsOneToTheRecallKnowledgeSkill_AtAnyLevel(int level)
        {
            var party = Hero();
            party.Library.Read(Primer);
            var build = Registry.Get<BuildData>(Fighter).Clone();
            build.Level = level;
            var fighter = CombatantFactory.FromBuild(CharacterFactory.Create(build, Registry), Registry, 0);
            var sentry = CombatantFactory.FromCreature(Registry.Get<CreatureData>(Wraith), "wraith#1", 1);
            var skill = RecallKnowledgeAction.SkillsFor(sentry).First();
            Assert.AreEqual("skill.occultism", skill, "spirits are known by Occultism");

            var plain = fighter.Creature.GetStatistic(skill).Modifier;
            var studied = fighter.Creature.GetStatistic(skill, new[] { party.Library.RecallKnowledgeModifier(sentry.StatBlock) }).Modifier;
            Assert.AreEqual(plain + 1, studied);
        }

        [Test]
        public void InAFight_TheBookTurnsANearMissIntoASuccess_ForThePartyOnly()
        {
            var party = Hero();
            Modifier Bonus(Combatant actor, Combatant foe) => actor.Side == CombatSide.Party ? party.Library.RecallKnowledgeModifier(foe.StatBlock) : null;

            int FactsLearned()
            {
                var dice = new ScriptedDiceRoller();
                var fighter = CombatTestKit.Party(Fighter, 0, 0);
                var sentry = CombatantFactory.FromCreature(Registry.Get<CreatureData>(Wraith), "wraith#1", 1);
                sentry.Position = new Crpg.Game.Movement.GroundPoint(0, 30);
                var encounter = CombatTestKit.StartWithFirstActing(dice, null, fighter, sentry);
                encounter.RecallKnowledgeBonus = Bonus;
                var skill = RecallKnowledgeAction.SkillsFor(sentry).OrderByDescending(s => fighter.Creature.GetStatistic(s).Modifier).First();
                var roll = RecallKnowledgeAction.DcFor(sentry) - fighter.Creature.GetStatistic(skill).Modifier - 1;
                Assume.That(roll, Is.InRange(2, 19), "the fighter's skill leaves room for a roll that misses by one");
                dice.Enqueue(roll);
                encounter.Perform(CombatActions.RecallKnowledge, ActionTarget.For(sentry));
                return sentry.KnownFacts.Count;
            }

            Assert.AreEqual(0, FactsLearned(), "one short of the DC: nothing recalled");
            party.Library.Read(Primer);
            Assert.AreEqual(1, FactsLearned(), "the primer's +1 makes the same roll a success");
        }

        // ---- Elder script ----

        [Test]
        public void ElderScript_ShowsOnlyItsDescription_UntilItIsRendered_ThenTheRoughRenderingInItalics()
        {
            var party = Hero();
            var book = Registry.Get<BookData>(Watchers);
            var reports = new List<string>();
            var api = Api(party, reports);

            api.Read(Watchers);
            var shown = Readables.Showing;
            Assert.AreEqual(book.Description, shown.Description);
            Assert.AreEqual(Library.UnreadText, shown.Text, "the reading panel doesn't show the words");
            var entry = party.Library.Section(LibraryCategories.Inscription).Single();
            Assert.IsTrue(entry.Unread);
            Assert.IsNull(entry.Text);
            Assert.IsNull(entry.Note, "the Library's note waits for the rendering too");
            Assert.IsEmpty(party.Library.Rewarded, "no reward for a text nobody has read");
            Assert.IsNull(party.Library.RecallKnowledgeModifier(Registry.Get<CreatureData>("creature.vigil-warden")));

            // A passed check, Vance or Father Tobin's rite sets the flag (Town/Library.yarn).
            party.Flags.Set(book.RenderedFlag, true);
            api.Read(Watchers);
            entry = party.Library.Section(LibraryCategories.Inscription).Single();
            Assert.IsFalse(entry.Unread);
            Assert.IsTrue(entry.RenderedRoughly);
            Assert.AreEqual($"<i>{book.Text}</i> (rendered roughly)", entry.Text);
            Assert.AreEqual(entry.Text, Readables.Showing.Text);
            Assert.AreEqual(book.Note, entry.Note);
            CollectionAssert.AreEquivalent(new[] { Watchers }, party.Library.Rewarded.ToList(), "the reward comes with the first real reading");
            Assert.AreEqual(1, party.Library.RecallKnowledgeModifier(Registry.Get<CreatureData>("creature.vigil-warden")).Value);

            api.Read(Watchers);
            Assert.AreEqual(1, reports.Count(r => r.StartsWith("Reward:", StringComparison.Ordinal)));
            Assert.AreEqual(1, reports.Count(r => r.StartsWith("Added to the Library", StringComparison.Ordinal)));
        }

        [Test]
        public void APlainBook_IsNeverMarkedRenderedRoughly()
        {
            var entry = Hero().Library.Read(Primer).Entry;
            Assert.IsFalse(entry.Unread);
            Assert.IsFalse(entry.RenderedRoughly);
            StringAssert.DoesNotContain(Library.RenderedRoughlyMark, entry.Text);
        }

        // ---- Saves ----

        [Test]
        public void TheLibrary_SurvivesSaveAndLoad()
        {
            var party = Hero();
            party.Library.Read(Notice);
            party.Library.Read(Primer);
            party.Library.Read("readable.notice-board");
            party.Library.Read(Tablet);
            party.Library.Read(Memoir);

            var loaded = RoundTrip(party);
            CollectionAssert.AreEqual(new[] { Notice, Primer, "readable.notice-board", Tablet, Memoir }, loaded.Library.Found.ToList(), "in the order found");
            CollectionAssert.AreEquivalent(new[] { Primer, Memoir }, loaded.Library.Rewarded.ToList());
            Assert.IsTrue(loaded.Flags.GetBool("flag.book-soldiers-memoir-read"));
            Assert.AreEqual(1, loaded.Library.RecallKnowledgeModifier(Registry.Get<CreatureData>(Wraith)).Value, "the bonus is kept");
            Assert.IsTrue(loaded.Library.Section(LibraryCategories.Inscription).Single().Unread, "the tablet is still unread");
            Assert.IsNull(loaded.Library.Read(Primer).Reward, "and a loaded game doesn't pay a reward twice");
        }

        [Test]
        public void ASaveFromBeforeTheLibrary_LoadsWithAnEmptyOne()
        {
            // The v1 fixture was written long before Z-5.
            var fixture = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Tests", "EditMode", "Fixtures", "save-v1.json");
            var old = SaveReader.Read(SaveFormat.Parse(File.ReadAllText(fixture)), Registry);
            Assert.IsEmpty(old.Missing);
            Assert.IsEmpty(old.Party.Library.Found);
            Assert.IsEmpty(old.Party.Library.Rewarded);

            // And a save of today's format with the section taken out (what a 0.1.2 save looks like): no version bump needed.
            var party = Hero();
            party.Library.Read(Primer);
            var save = SaveWriter.Write(party, new LootPile(), new SaveHeader { Name = "old" }, new SceneState(), "test");
            var section = save.Properties().Single(p => string.Equals(p.Name, "library", StringComparison.OrdinalIgnoreCase));
            Assert.AreEqual(1, ((JArray)section.Value["found"]).Count, "the Library is written to the save");
            section.Remove();
            var loaded = SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(save)), Registry);
            Assert.IsEmpty(loaded.Missing);
            Assert.AreEqual(0, loaded.Party.Library.Count);
            Assert.AreEqual(SaveMigrations.CurrentVersion, (int)save["saveVersion"], "an additive section: the format number didn't move");
        }

        [Test]
        public void ATextFromAPackThatIsNotLoaded_IsKeptInTheSave_ButNotListed()
        {
            var party = Hero();
            party.Library.Import(new LibraryState { Found = new List<string> { "book.from-a-dlc", Primer }, Rewarded = new List<string> { "book.from-a-dlc" } });
            Assert.AreEqual(1, party.Library.Count);
            CollectionAssert.AreEqual(new[] { Primer }, party.Library.Section(LibraryCategories.Book).Select(e => e.Id).ToList());
            CollectionAssert.AreEqual(new[] { "book.from-a-dlc", Primer }, RoundTrip(party).Library.Found.ToList());
        }

        // ---- In the world and in conversation ----

        private static string NodeFor(string bookId)
        {
            return "Book_" + string.Concat(bookId.Substring("book.".Length).Split('-').Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1)));
        }

        [Test]
        public void EveryBook_HasAYarnNodeThatReadsIt_AndAPlaceInTheWorld()
        {
            var yarn = File.ReadAllText("Assets/_Project/Dialogue/Town/Library.yarn");
            // FF-6: the books on the home shelves are activity spots (Data/Activities), placed by the activity placer.
            var builder = File.ReadAllText("Assets/_Project/Code/Editor/GreyboxBuilder.Books.cs")
                + string.Concat(Directory.GetFiles("Assets/_Project/Data/Activities", "*.json").Select(File.ReadAllText));
            // FF-10: a book lying in a found story is read from that story's node, and the found story places it.
            var found = File.ReadAllText("Assets/_Project/Dialogue/Town/Found.yarn");
            foreach (var book in Books.Where(b => !found.Contains($"<<read {b.Id}>>")))
            {
                var node = NodeFor(book.Id);
                StringAssert.Contains($"title: {node}\n", yarn.Replace("\r", string.Empty), book.Id + " has no node");
                StringAssert.Contains($"<<read {book.Id}>>", yarn, book.Id + " is never read");
                StringAssert.Contains($"\"{node}\"", builder, book.Id + " is not placed in any scene");
                if (!string.IsNullOrEmpty(book.RequiresFlag))
                {
                    StringAssert.Contains($"\"{book.RequiresFlag}\", true), \"{book.Name}\"", builder, book.Id + " should wait behind its flag");
                }

                if (book.ElderScript)
                {
                    StringAssert.Contains($"<<set_flag {book.RenderedFlag} true>>", yarn, book.Id + " can never be rendered");
                }
            }
        }

        [Test]
        public void WrenAndPenn_EachHaveOneLine_BehindTheirBooksFlag()
        {
            var wren = File.ReadAllText("Assets/_Project/Dialogue/Companions/Talk.yarn");
            StringAssert.Contains("<<if flag(\"flag.book-soldiers-memoir-read\")>> #line:talk_wren_haddon", wren);
            var penn = File.ReadAllText("Assets/_Project/Dialogue/Side/S2_PaperDebts.yarn");
            StringAssert.Contains("flag(\"flag.book-fennimore-rules-read\")", penn);
            StringAssert.Contains("#line:s2_penn_rule5", penn);
        }
    }
}
