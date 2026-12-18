using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using Crpg.Game.Dialogue;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Crpg.Game.Story;
using Crpg.Rules.Checks;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// BB-1, story fixes for release 1 (docs/systems/batch-10.md): Duke Blackwood's letters each turn up in the right
    /// place, the end screen's lines for all four endings, the unsigned note after the right rest, the
    /// point-of-no-return list, and the vale after the end. The real scripts are played through the Yarn runner.
    /// </summary>
    public class StoryFixesBB1Tests
    {
        private const string PurseLetter = "readable.blackwood-purse-letter";
        private const string LastCard = "readable.blackwood-last-card";
        private const string CircleNote = "readable.circle-note";
        private const string CircleNoteItem = "item.circle-note";
        private const string NoteFound = "flag.circle-note-found";
        private const string SignNamed = "flag.circle-sign-named";
        private const string Inn = "area.lucky-strike";
        private const string Wren = "companion.wren-ashby";

        /// <summary>The option that gives the proof, the patron's name in the data, its council letter and flag.proof-given-to.</summary>
        private static readonly (string choice, string patron, string letter, int givenTo)[] Endings =
        {
            ("Give it to Lady Thorne", "thorne", "readable.blackwood-council-thorne", 1),
            ("Give it to Bishop Anselm", "church", "readable.blackwood-council-church", 2),
            ("Give it to Factor Teague", "bank", "readable.blackwood-council-bank", 3),
            ("Sell it to Sir Garrick", "blackwood", "readable.blackwood-council-sold", 4),
        };

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static EndingSettingsData Ending => Registry.OfType<SettingsData>().Single(s => s.Ending != null).Ending;

        [TearDown]
        public void PutEverythingDown()
        {
            Readables.Close();
            StoryEnding.Close();
        }

        /// <summary>The hero back from the Breach, M7 begun, with the given flags set.</summary>
        private static PartyState AfterTheBreach(params string[] flags)
        {
            var party = YarnRun.NewParty();
            foreach (var flag in new[] { "flag.m6-done", "flag.m7-started" }.Concat(flags))
            {
                party.Flags.Set(flag, true);
            }

            return party;
        }

        private static YarnRun PlayTheCouncil(PartyState party, string choice) =>
            new YarnRun(party, choice, "Cold. Nothing more.", "Say nothing").Play("M7_Council");

        private static string Flat(string text) => Regex.Replace(text ?? string.Empty, @"\s+", " ").Trim();

        // ---- 1. Blackwood's letters ----

        [TestCase("Take the purse")]
        [TestCase("Keep your money")]
        [TestCase("Why does a duke")]
        public void ThePurseLetter_ComesWithTheCoin_WhateverThePlayerDoesWithIt_AndLandsInTheLibrary(string choice)
        {
            var party = YarnRun.NewParty();
            party.Flags.Set("flag.m4-started", true);

            var run = new YarnRun(party, choice).Play("M4_VaneVisit");

            var read = run.Commands.IndexOf("read " + PurseLetter);
            Assert.GreaterOrEqual(read, 0, "the letter is offered\n" + run.Transcript);
            Assert.Less(read, run.Commands.FindIndex(c => c == "autosave"), "it comes with the purse, before the choice");
            Assert.IsTrue(party.Library.HasFound(PurseLetter), "it lands in the Library");
            Assert.AreEqual(LibraryCategories.Letter, party.Library.Entry(PurseLetter).Category);
            Assert.That(run.Chosen.Single(), Does.Contain(choice));
        }

        [Test]
        public void LettersAddressedToThePlayer_UseTheirName()
        {
            var party = YarnRun.NewParty();
            var name = party.MainCharacter.Name;
            Assert.IsNotEmpty(name);

            foreach (var id in new[] { PurseLetter, "readable.blackwood-council-sold" })
            {
                StringAssert.Contains(ReadableData.PlayerToken, Registry.Get<ReadableData>(id).Text, id + " is addressed to the player in its data");
                var shown = party.Library.Entry(id).Text;
                StringAssert.DoesNotContain(ReadableData.PlayerToken, shown, id);
                StringAssert.Contains(name, shown, id);
            }

            StringAssert.StartsWith($"To {name}, in Silverdell.", party.Library.Entry(PurseLetter).Text);

            // With nobody to name, a letter still reads as a letter.
            var empty = new PartyState(Registry);
            StringAssert.StartsWith($"To {Library.NamelessPlayer}, in Silverdell.", empty.Library.Entry(PurseLetter).Text);
        }

        [Test]
        public void TheCouncilLetter_IsReadAloud_InTheVersionMatchingTheProofChoice_ThenTheCouncilGoesOn()
        {
            foreach (var (choice, _, letter, givenTo) in Endings)
            {
                var party = AfterTheBreach("flag.m5-vettel-custody", "flag.m5-tobs-witness");
                var run = PlayTheCouncil(party, choice);

                var letters = run.Commands.Where(c => c.StartsWith("read readable.blackwood-council-", StringComparison.Ordinal)).ToList();
                CollectionAssert.AreEqual(new[] { "read " + letter }, letters, choice + "\n" + run.Transcript);
                Assert.IsTrue(party.Library.HasFound(letter), choice);
                Assert.AreEqual(givenTo, party.Flags.GetInt("flag.proof-given-to"), choice);

                // After the proof changes hands, before Vane and Harrow's fate: the council continues after the card.
                var given = run.Nodes.IndexOf("M7_Given");
                var read = run.Nodes.IndexOf("M7_BlackwoodLetter");
                var fate = run.Nodes.IndexOf("M7_VaneHarrow");
                Assert.That(given, Is.GreaterThanOrEqualTo(0).And.LessThan(read), choice);
                Assert.Less(read, fate, choice);
                Assert.IsTrue(party.Flags.GetBool("flag.m7-done"), choice + ": the council runs on to its end");
            }
        }

        [Test]
        public void ThinProof_AddsTheForgeriesLine_AfterTheFirstParagraph_OfVersionsAToC_Only()
        {
            const string forged = "I am also told the papers are forgeries. I am too old to be angry about such things.";
            foreach (var (_, patron, letter, _) in Endings)
            {
                var party = YarnRun.NewParty();
                StringAssert.DoesNotContain("forgeries", party.Library.Entry(letter).Text, letter + " with solid proof");

                party.Flags.Set("flag.m7-proof-thin", true);
                var paragraphs = party.Library.Entry(letter).Text.Split(new[] { "\n\n" }, StringSplitOptions.None);
                if (patron == "blackwood")
                {
                    CollectionAssert.DoesNotContain(paragraphs, forged, "the letter read out by Vane has no such line");
                    continue;
                }

                // The greeting, the first paragraph, then the added line; the rest is unchanged.
                Assert.AreEqual(forged, paragraphs[2], letter);
                var solid = Registry.Get<ReadableData>(letter).Text.Split(new[] { "\n\n" }, StringSplitOptions.None).ToList();
                solid.Insert(2, forged);
                CollectionAssert.AreEqual(solid, paragraphs, letter);
            }
        }

        [Test]
        public void ThinProof_AtTheCouncil_ReadsTheLetterWithTheForgeriesLine()
        {
            var party = AfterTheBreach();
            PlayTheCouncil(party, "Give it to Lady Thorne");

            Assert.IsTrue(party.Flags.GetBool("flag.m7-proof-thin"), "no witnesses, no books: thin");
            Assert.LessOrEqual(party.Flags.GetInt("flag.m7-proof-strength"), 1);
            StringAssert.Contains("forgeries", party.Library.Entry("readable.blackwood-council-thorne").Text);
        }

        [Test]
        public void TheLastCard_ClosesTheEndScreen_BeforeTheDream_InEveryEnding()
        {
            Assert.AreEqual(LastCard, Ending.LastCard);
            foreach (var (choice, _, _, _) in Endings)
            {
                var party = AfterTheBreach("flag.m5-vettel-custody", "flag.m5-tobs-witness");
                var run = PlayTheCouncil(party, choice);

                Assert.IsTrue(run.Ran("end_screen"), choice);
                var end = run.Nodes.IndexOf("M7_End");
                var dream = run.Nodes.IndexOf("M7_Dream");
                Assert.That(end, Is.GreaterThanOrEqualTo(0).And.LessThan(dream), choice + ": the end screen comes before the epilogue dream");

                StoryEnding.Show(party);
                Assert.IsNotNull(StoryEnding.LastCard, choice);
                Assert.AreEqual(LastCard, StoryEnding.LastCard.Id, choice);
                StringAssert.StartsWith("You did well, whatever you think of what you did.", StoryEnding.LastCard.Text);
                StringAssert.EndsWith("R. B.", StoryEnding.LastCard.Text);
                Assert.IsTrue(party.Library.HasFound(LastCard), choice + ": the note can be reread in the Library");
                StoryEnding.Close();
                Assert.IsNull(StoryEnding.LastCard);
            }
        }

        /// <summary>
        /// The texts are the owner's, word for word: each readable's data is compared with its entry in
        /// docs/world/readables.md (the quoted lines under the heading that names its ID; italics marks dropped).
        /// </summary>
        [TestCase(PurseLetter)]
        [TestCase("readable.blackwood-council-thorne")]
        [TestCase("readable.blackwood-council-church")]
        [TestCase("readable.blackwood-council-bank")]
        [TestCase("readable.blackwood-council-sold")]
        [TestCase(LastCard)]
        [TestCase(CircleNote)]
        [TestCase("readable.powder-bill")]
        public void TheReadable_MatchesTheApprovedText_WordForWord(string id)
        {
            var doc = Path.GetFullPath(Path.Combine(TestContent.DataRoot, "..", "..", "..", "docs", "world", "readables.md"));
            Assert.IsTrue(File.Exists(doc), doc);
            var quoted = new List<string>();
            var inside = false;
            foreach (var line in File.ReadAllLines(doc))
            {
                if (line.StartsWith("#", StringComparison.Ordinal))
                {
                    if (inside)
                    {
                        break;
                    }

                    inside = line.Contains("`" + id + "`");
                }
                else if (inside && line.StartsWith(">", StringComparison.Ordinal))
                {
                    quoted.Add(line.Substring(1).Trim().Replace("*", string.Empty));
                }
            }

            Assert.IsNotEmpty(quoted, id + " has an entry in readables.md");
            Assert.AreEqual(Flat(string.Join(" ", quoted)), Flat(Registry.Get<ReadableData>(id).Text), id);
        }

        // ---- 2. The end screen ----

        [Test]
        public void TheEndScreen_GainsTheGrantOfLowmere_AndLadyThornesDebts_ForAllFourEndings()
        {
            var words = new Dictionary<string, (string lowmere, string debts)>
            {
                ["thorne"] = ("outright", "for a year"),
                ["church"] = ("tithe", "The Church bought"),
                ["bank"] = ("mortgage", "calls that fair"),
                ["blackwood"] = ("Raven's due", "holds Lady Thorne's paper now"),
            };
            foreach (var (choice, patron, _, _) in Endings)
            {
                var party = AfterTheBreach("flag.m5-vettel-custody", "flag.m5-tobs-witness");
                PlayTheCouncil(party, choice);
                var data = Ending.Patrons.Single(p => p.Id == patron);
                var lines = StoryEnding.Summarize(party).ToList();

                Assert.IsTrue(party.Flags.GetBool("flag.lowmere-granted"), choice);
                CollectionAssert.Contains(lines, data.Lowmere, choice);
                CollectionAssert.Contains(lines, data.Debts, choice);
                StringAssert.Contains("Lowmere", data.Lowmere);
                StringAssert.Contains(words[patron].lowmere, data.Lowmere, patron);
                StringAssert.Contains(words[patron].debts, data.Debts, patron);
                foreach (var other in Ending.Patrons.Where(p => p.Id != patron))
                {
                    CollectionAssert.DoesNotContain(lines, other.Lowmere, choice);
                    CollectionAssert.DoesNotContain(lines, other.Debts, choice);
                }

                // Straight after the line that says who got the proof, in that order.
                var proof = lines.FindIndex(l => l.Contains("proof"));
                Assert.AreEqual(proof + 1, lines.IndexOf(data.Lowmere), choice);
                Assert.AreEqual(proof + 2, lines.IndexOf(data.Debts), choice);
                Assert.That(lines.Last(), Does.StartWith("The vale knows you as"));
            }
        }

        [Test]
        public void TheLowmereAndDebtLines_LiveInOneDataFile_AndSayNothingBeforeTheProofIsGiven()
        {
            Assert.AreEqual(1, Registry.OfType<SettingsData>().Count(s => s.Ending != null), "one data file");
            CollectionAssert.AreEquivalent(Endings.Select(e => e.patron), Ending.Patrons.Select(p => p.Id));
            foreach (var patron in Ending.Patrons)
            {
                Assert.IsTrue(Registry.TryGet<FlagData>(patron.ProofFlag, out _), patron.ProofFlag);
                Assert.Less(patron.Lowmere.Length, 140, patron.Id + ": one short line");
                Assert.Less(patron.Debts.Length, 140, patron.Id + ": one short line");
            }

            var party = AfterTheBreach();
            Assert.IsNull(StoryEnding.Patron(party));
            Assert.That(StoryEnding.Summarize(party), Has.None.Contains("Lowmere"));
            Assert.IsFalse(party.Flags.GetBool("flag.lowmere-granted"));
            Assert.AreEqual(0, party.Flags.GetInt("flag.proof-given-to"));
        }

        // ---- 3. The Crowned Circle's note ----

        [Test]
        public void TheNote_IsLeft_AfterTheFirstCompletedRestInSilverdell_OnceM6IsDone_AndOnlyOnce()
        {
            var party = YarnRun.NewParty();
            var note = RestNotes.All(party).Single(n => n.Readable == CircleNote);
            Assert.AreEqual("Something has been left in your pack.", note.Toast);
            Assert.AreEqual(NoteFound, note.OnceFlag);
            CollectionAssert.Contains(note.Areas, Inn);
            foreach (var area in note.Areas)
            {
                Assert.AreEqual("Silverdell", Registry.Get<AreaData>(area).Scene, area + " is in Silverdell");
                Assert.IsTrue(Registry.Get<AreaData>(area).RestAllowed, area + " is somewhere the party can rest");
            }

            // Before the Breach is done: nothing, wherever the party sleeps.
            Assert.IsEmpty(RestNotes.AfterRest(party, Inn));
            Assert.IsFalse(party.Flags.GetBool(NoteFound));

            // After it, but not in Silverdell: still nothing.
            party.Flags.Set("flag.m6-done", true);
            Assert.IsEmpty(RestNotes.AfterRest(party, "area.mine-breach"));
            Assert.IsEmpty(RestNotes.AfterRest(party, null));
            Assert.IsFalse(party.Library.HasFound(CircleNote));

            // The first rest in Silverdell: the note, once.
            var left = RestNotes.AfterRest(party, Inn);
            Assert.AreEqual(1, left.Count);
            Assert.AreSame(note, left[0]);
            Assert.IsTrue(party.Flags.GetBool(NoteFound));
            Assert.IsTrue(party.Library.HasFound(CircleNote), "it can be read from the Library");
            Assert.AreEqual(1, party.MainCharacter.Inventory.AllItems.Count(i => i.Item.Id == CircleNoteItem), "it is in the player's own pack");
            Assert.AreEqual(CircleNote, Registry.Get<ItemData>(CircleNoteItem).Readable);

            Assert.IsEmpty(RestNotes.AfterRest(party, Inn), "the toast and the note come once");
            Assert.AreEqual(1, party.MainCharacter.Inventory.AllItems.Count(i => i.Item.Id == CircleNoteItem));
        }

        [Test]
        public void TheNote_IsNotLeftAgain_AfterASaveAndLoad()
        {
            var party = YarnRun.NewParty();
            party.Flags.Set("flag.m6-done", true);
            Assert.AreEqual(1, RestNotes.AfterRest(party, Inn).Count);

            var loaded = RoundTrip(party);

            Assert.IsTrue(loaded.Flags.GetBool(NoteFound));
            Assert.IsTrue(loaded.Library.HasFound(CircleNote));
            Assert.IsEmpty(RestNotes.AfterRest(loaded, Inn));
        }

        [Test]
        public void TheNote_NamesNoOne_AndTheOldDraftIsNotInTheContent()
        {
            var text = Registry.Get<ReadableData>(CircleNote).Text;
            foreach (var word in new[] { "Morwen", "Crowned Circle", "Prisoner", "cult" })
            {
                StringAssert.DoesNotContain(word, text);
            }

            StringAssert.Contains("a crown, upside down, inside a circle", text);
            Assert.IsFalse(Registry.TryGet<BookData>("book.unsigned-note", out _), "the earlier draft isn't placed, or in the content at all");
            Assert.That(Registry.All.Select(i => i.Id), Has.None.EqualTo("book.unsigned-note"));
        }

        [Test]
        public void AReligionCheck_AgainstTheLevelTablesDc_NamesTheSign_AndNothingMore()
        {
            var party = YarnRun.NewParty();
            party.Flags.Set("flag.m6-done", true);
            RestNotes.AfterRest(party, Inn);
            var node = RestNotes.All(party).Single(n => n.Readable == CircleNote).Node;
            Assert.IsTrue(YarnRun.NodeExists(node), node);

            var run = new YarnRun(party, "Study the sign");
            run.Dice.Value = 20;
            var check = run.Api.Prepare(DialogueCheck.FromTags(new[] { "check:religion:level", "check_by:choose" }, "line:circle_note_religion"));
            Assert.AreEqual("skill.religion", check.Skill);
            Assert.AreEqual(LevelBasedDc.ForLevel(party.MainCharacter.Level), check.Dc);
            Assert.IsTrue(run.Api.Roll(check).Succeeded);
            run.Play(node);

            Assert.IsTrue(run.OfferedLineIds.Contains("line:circle_note_religion"), run.Transcript);
            Assert.IsTrue(run.Ran("read " + CircleNote), run.Transcript);
            Assert.IsTrue(party.Flags.GetBool(SignNamed), run.Transcript);
            Assert.IsTrue(run.Said("St. Morwen's sign"), run.Transcript);
            Assert.IsFalse(run.Said("Crowned Circle") || run.Said("cult") || run.Said("Prisoner"), "the sign's name, and nothing more\n" + run.Transcript);
        }

        [Test]
        public void AFailedReligionCheck_LeavesTheSignUnnamed()
        {
            var party = YarnRun.NewParty();
            party.Flags.Set(NoteFound, true);
            var run = new YarnRun(party, "Study the sign");
            run.Dice.Value = 1;
            var check = run.Api.Prepare(DialogueCheck.FromTags(new[] { "check:religion:level" }, "line:circle_note_religion"));
            Assert.IsFalse(run.Api.Roll(check).Succeeded);
            run.Play("CircleNote_Found");

            Assert.IsFalse(party.Flags.GetBool(SignNamed), run.Transcript);
            Assert.IsFalse(run.Said("Morwen"), run.Transcript);
        }

        /// <summary>"DC by the level table" holds at any level: GM Core's DC by level, 15 at level 1 and 40 at level 20.</summary>
        [TestCase(1, 15)]
        [TestCase(2, 16)]
        [TestCase(3, 18)]
        [TestCase(20, 40)]
        public void TheLevelDc_FollowsTheMainCharactersLevel(int level, int dc)
        {
            Assert.AreEqual(dc, LevelBasedDc.ForLevel(level), "GM Core, DCs by level");
            var party = YarnRun.NewParty();
            party.MainCharacter.Build.Level = level;
            Assert.AreEqual(level, party.MainCharacter.Level);

            var check = DialogueCheck.FromTags(new[] { "check:religion:level" }, "line:circle_note_religion");
            Assert.IsTrue(check.DcByLevel);
            var prepared = new DialogueApi(party).Prepare(check);

            Assert.AreEqual(dc, prepared.Dc);
            Assert.AreEqual($"[Religion DC {dc}]", prepared.Label);

            // A written number still means that number.
            Assert.AreEqual(15, new DialogueApi(party).Prepare(DialogueCheck.FromTags(new[] { "check:religion:15" }, "line:x")).Dc);
            Assert.Throws<FormatException>(() => DialogueCheck.FromTags(new[] { "check:religion:hard" }, "line:x"));
        }

        [Test]
        public void FatherTobin_NamesTheSign_AndNothingMore_ThenStopsOffering()
        {
            var party = YarnRun.NewParty();
            var before = new YarnRun(party).Play("Silverdell_FatherTobin");
            Assert.IsFalse(before.Nodes.Contains("Tobin_CircleNote"), "he has nothing to say about a note the player hasn't got");

            party.Flags.Set(NoteFound, true);
            var later = new YarnRun(party, "Something else").Play("Silverdell_FatherTobin");
            Assert.IsTrue(later.WasOffered("Show him the sign"), later.Transcript);
            Assert.IsFalse(party.Flags.GetBool(SignNamed), "putting it off names nothing");
            Assert.IsTrue(later.Nodes.Contains("Silverdell_FatherTobinMore"), "and he goes on to his usual talk");

            var asked = new YarnRun(party, "Show him the sign").Play("Silverdell_FatherTobin");
            Assert.IsTrue(party.Flags.GetBool(SignNamed), asked.Transcript);
            Assert.IsTrue(asked.Said("St. Morwen's sign"), asked.Transcript);
            Assert.IsFalse(asked.Said("Crowned Circle") || asked.Said("cult") || asked.Said("Prisoner"), asked.Transcript);

            var after = new YarnRun(party).Play("Silverdell_FatherTobin");
            Assert.IsFalse(after.Nodes.Contains("Tobin_CircleNote"), "once named, he doesn't bring it up again");
        }

        // ---- 4. The point of no return ----

        [Test]
        public void TheList_IsBuiltFromTheQuests_WithWhatEachWouldAdd()
        {
            var party = YarnRun.NewParty(("build.wren-ashby", 30));
            party.Flags.Set("flag.m6-done", true);
            party.Quests.Start("quest.s1-powder");
            party.Quests.Start("quest.c1-burned-village");
            party.Quests.Start("quest.s3-quiet-sleep");
            party.Quests.Complete("quest.s3-quiet-sleep");
            party.Quests.Start("quest.s6-tithe-barn");
            party.Quests.Fail("quest.s6-tithe-barn");

            var list = PointOfNoReturn.Unfinished(party);
            UnfinishedQuest Of(string id) => list.SingleOrDefault(q => q.QuestId == id);

            var powder = Of("quest.s1-powder");
            Assert.IsNotNull(powder);
            Assert.IsTrue(powder.Started);
            Assert.AreEqual(Registry.Get<QuestData>("quest.s1-powder").Name, powder.Name);
            Assert.AreEqual(Registry.Get<QuestData>("quest.s1-powder").BeforeNoReturn.Adds, powder.Adds);
            StringAssert.StartsWith("Proof: +1", powder.Adds);

            var debts = Of("quest.s2-paper-debts");
            Assert.IsNotNull(debts, "a side quest not yet picked up is still listed");
            Assert.IsFalse(debts.Started);
            StringAssert.StartsWith("Proof: +1", debts.Adds);

            Assert.IsNotNull(Of("quest.c1-burned-village"), "Wren's quest, while she is with the player");
            Assert.AreEqual(QuestData.CompanionQuest, Of("quest.c1-burned-village").Category);
            Assert.IsNull(Of("quest.s3-quiet-sleep"), "finished quests aren't listed");
            Assert.IsNull(Of("quest.s6-tithe-barn"), "failed quests aren't listed");
            Assert.IsNull(Of("quest.c2-what-we-buried"), "Tobs isn't with the player");
            Assert.IsNull(Of("quest.unwritten-door"), "the main quest isn't a side quest");
            Assert.That(list.Select(q => q.QuestId), Has.None.StartsWith("quest.test-"));

            // Side quests first, then the companions'.
            var categories = list.Select(q => q.Category).ToList();
            Assert.Less(categories.LastIndexOf(QuestData.Side), categories.IndexOf(QuestData.CompanionQuest));

            // What is already won isn't promised again.
            party.Flags.Set("flag.s1-tarrow-confessed", true);
            StringAssert.Contains("already counted", PointOfNoReturn.Unfinished(party).Single(q => q.QuestId == "quest.s1-powder").Adds);

            // A companion who has gone takes their quest off the list.
            party.LeaveParty(Wren);
            Assert.IsFalse(PointOfNoReturn.Unfinished(party).Any(q => q.QuestId == "quest.c1-burned-village"));
        }

        [Test]
        public void EverySideAndCompanionQuest_SaysWhatItWouldAdd_InItsData()
        {
            var quests = Registry.OfType<QuestData>()
                .Where(q => q.Pack == "base" && !q.Id.StartsWith("quest.test-") && q.Category != QuestData.Main && q.Category != QuestData.Errand)
                .ToList();
            Assert.GreaterOrEqual(quests.Count, 9, "S1 to S6 and C1 to C3");
            foreach (var quest in quests)
            {
                Assert.IsNotNull(quest.BeforeNoReturn, quest.Id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(quest.BeforeNoReturn.Adds), quest.Id);
                Assert.That(quest.BeforeNoReturn.Adds, Does.StartWith("Proof: +1").Or.StartWith("No proof."), quest.Id + " says whether it counts toward the proof");
                if (quest.Category == QuestData.CompanionQuest)
                {
                    Assert.IsNotNull(quest.BeforeNoReturn.RequiresCompanion, quest.Id + " needs its companion");
                }
            }

            // The quests that add to the proof are the ones M7 counts (flags read by M7_CountProof).
            CollectionAssert.AreEquivalent(
                new[] { "flag.s1-tarrow-confessed", "flag.s2-ledger-taken", "flag.s4-recruited" },
                quests.Where(q => q.BeforeNoReturn.Adds.StartsWith("Proof: +1")).Select(q => q.BeforeNoReturn.DoneFlag).ToList());
        }

        [Test]
        public void TheCard_ListsNamesAndNotes_OrSaysNothingIsLeft()
        {
            var party = YarnRun.NewParty();
            party.Quests.Start("quest.s1-powder");
            var card = PointOfNoReturn.Card(party);

            Assert.AreEqual(Ending.NoReturn.Title, card.Name);
            StringAssert.Contains("Powder and Lies", card.Text);
            StringAssert.Contains("Proof: +1", card.Text);
            StringAssert.Contains("Paper Debts " + Ending.NoReturn.NotStarted, card.Text);
            StringAssert.DoesNotContain("Powder and Lies " + Ending.NoReturn.NotStarted, card.Text);
            Assert.IsFalse(party.Library.HasFound(card.Id), "the warning isn't a paper: it isn't kept");

            // Nothing unfinished: the card says so (every quest finished here, whatever the content holds).
            foreach (var quest in Registry.OfType<QuestData>())
            {
                party.Quests.Start(quest.Id);
                party.Quests.Fail(quest.Id);
            }

            Assert.IsEmpty(PointOfNoReturn.Unfinished(party));
            Assert.AreEqual(Ending.NoReturn.NothingLeft, PointOfNoReturn.Card(party).Text);
        }

        [Test]
        public void BeforeTheCouncil_AnAutosave_TheList_ThenGoOrNotYet()
        {
            var party = AfterTheBreach("flag.m5-vettel-custody");
            var run = new YarnRun(party, "Not yet").Play("M7_Council");

            CollectionAssert.AreEqual(new[] { "Go to the council.", "Not yet." }, run.Offered, run.Transcript);
            var save = run.Commands.IndexOf("autosave");
            var list = run.Commands.IndexOf("before_council");
            Assert.That(save, Is.GreaterThanOrEqualTo(0).And.LessThan(list), "the autosave comes before the dialog");
            Assert.AreEqual(PointOfNoReturn.CardId, Readables.Showing?.Id, "the list is shown as a card");
            Assert.IsFalse(party.Flags.GetBool("flag.m7-council-begun"));
            Assert.IsFalse(run.Nodes.Contains("M7_CouncilOpens"), "the council hasn't started");
            Assert.IsFalse(party.Flags.GetBool("flag.m7-proof-given"));

            // Everyone who could open the choice leads back to the same warning until the player says go.
            foreach (var node in new[] { "M7_Claimant", "Silverdell_LadyThorne", "Silverdell_GarrickVane" })
            {
                var again = new YarnRun(party, "Not yet").Play(node);
                Assert.IsTrue(again.Nodes.Contains("M7_BeforeCouncil"), node + "\n" + again.Transcript);
                Assert.IsFalse(again.Nodes.Contains("M7_CountProof"), node);
                Assert.IsFalse(party.Flags.GetBool("flag.m7-proof-given"), node);
            }

            var go = new YarnRun(party, "Go to the council", "Not yet. I need time").Play("M7_Claimant");
            Assert.IsTrue(party.Flags.GetBool("flag.m7-council-begun"), go.Transcript);
            Assert.IsTrue(go.Nodes.Contains("M7_CouncilOpens"), go.Transcript);
            Assert.IsFalse(party.Flags.GetBool("flag.m7-proof-given"), "the player can still step back before choosing");

            // Once it has begun, the warning doesn't come back.
            var choose = new YarnRun(party, "Give it to Lady Thorne", "Cold. Nothing more.", "Say nothing").Play("M7_Claimant");
            Assert.IsFalse(choose.Nodes.Contains("M7_BeforeCouncil"), choose.Transcript);
            Assert.IsTrue(party.Flags.GetBool("flag.m7-proof-thorne"), choose.Transcript);
        }

        // ---- 5. After the end ----

        private static readonly string[] EndingFlags =
        {
            "flag.m7-done", "flag.m7-dream-seen", "flag.m7-proof-given", "flag.m7-proof-thorne", "flag.m7-proof-church", "flag.m7-proof-bank",
            "flag.m7-proof-blackwood", "flag.m7-proof-thin", "flag.m7-proof-strong", "flag.m7-vane-arrested", "flag.m7-vane-fled",
            "flag.m7-vane-church-court", "flag.m7-vane-left", "flag.m7-vane-stays", "flag.m7-rook-cleared", "flag.m7-rook-watched",
            "flag.m7-rook-denounced", "flag.m7-wren-left", "flag.m7-wren-turns", "flag.m7-council", "flag.m7-council-begun", "flag.lowmere-granted",
        };

        private static string Snapshot(PartyState party) =>
            string.Join(",", EndingFlags.Select(f => $"{f}={party.Flags.GetBool(f)}"))
            + $",given-to={party.Flags.GetInt("flag.proof-given-to")},strength={party.Flags.GetInt("flag.m7-proof-strength")}"
            + $",main={party.Quests.StatusOf("quest.unwritten-door")}";

        [Test]
        public void AfterTheEndScreen_ThePlayerWakesInSilverdellTheNextMorning_WithEveryResultInPlace()
        {
            var party = AfterTheBreach("flag.m5-vettel-custody", "flag.m5-tobs-witness");
            party.Clock.Advance(15 * 60); // the council sits in the afternoon
            var day = party.Clock.Day;
            var run = PlayTheCouncil(party, "Give it to Lady Thorne");

            var order = new[] { "M7_End", "M7_Dream", "M7_Morning" }.Select(n => run.Nodes.IndexOf(n)).ToList();
            CollectionAssert.DoesNotContain(order, -1, run.Transcript);
            CollectionAssert.IsOrdered(order, "the end screen, the dream, then morning");
            Assert.AreEqual("M7_Morning", run.Nodes.Last(), "nothing plays after waking: the vale is the player's again");
            Assert.IsFalse(run.Ran("travel"), "the player stays in Silverdell");

            Assert.AreEqual(7, party.Clock.Minutes % PartyClock.MinutesPerDay / 60, "morning");
            Assert.AreEqual(0, party.Clock.Minutes % 60);
            Assert.AreEqual(day + 1, party.Clock.Day, "the next morning");

            // The story's results are set before the end screen opens, and saved without the 30-second rule.
            var commands = run.Commands;
            var screen = commands.IndexOf("end_screen");
            Assert.Less(commands.IndexOf("set_flag flag.m7-done true"), screen);
            Assert.Less(commands.IndexOf("quest_complete quest.unwritten-door"), screen);
            Assert.AreEqual(screen - 1, commands.IndexOf("autosave_now"), "saved just before the end screen");
            Assert.AreEqual("autosave_now", commands.Last(c => c.StartsWith("autosave", StringComparison.Ordinal)), "and again on waking");

            Assert.IsTrue(party.Flags.GetBool("flag.m7-done"));
            Assert.IsTrue(party.Flags.GetBool("flag.m7-dream-seen"));
            Assert.IsTrue(party.Flags.GetBool("flag.m7-vane-arrested"));
            Assert.AreEqual(QuestStatus.Completed, party.Quests.StatusOf("quest.unwritten-door"));
        }

        [Test]
        public void AfterTheEnd_SideQuestsAndWrensQuest_CanStillBeFinished_AndNothingUndoesTheEnding()
        {
            var party = YarnRun.NewParty(("build.wren-ashby", 60));
            foreach (var flag in new[] { "flag.m6-done", "flag.m7-started", "flag.m5-vettel-custody", "flag.m5-tobs-witness" })
            {
                party.Flags.Set(flag, true);
            }

            party.Quests.Start("quest.s1-powder");
            PlayTheCouncil(party, "Give it to Lady Thorne");
            var ending = Snapshot(party);
            var summary = StoryEnding.Summarize(party).ToList();
            StringAssert.Contains("flag.m7-vane-arrested=True", ending);
            Assert.IsTrue(party.Members.Any(m => m.Build.CompanionId == Wren), "Wren stays unless the proof is sold");

            // An unfinished side quest (S1): Pratt's bill, Tarrow, the hand-over.
            party.Purse.Add(1000);
            new YarnRun(party, "Five crowns").Play("S1_Pratt");
            Assert.IsTrue(party.Flags.GetBool("flag.s1-bill-found"));
            var tarrow = new YarnRun(party, "Who did you buy it for", "Hand him to Lady Thorne").Play("S1_Tarrow");
            Assert.AreEqual(QuestStatus.Completed, party.Quests.StatusOf("quest.s1-powder"), tarrow.Transcript);

            // Wren's quest (C1), started after the council: Harrow is in the cells, and she faces him there.
            var wren = new YarnRun(party, "Then we'll find him", "Tell the court").Play("C1_Start");
            Assert.IsTrue(wren.Nodes.Contains("C1_AfterM7"), wren.Transcript);
            Assert.AreEqual(QuestStatus.Completed, party.Quests.StatusOf("quest.c1-burned-village"), wren.Transcript);

            // Everyone who had a hand in the council has only a closing line now; the council can't be reopened.
            foreach (var node in new[] { "M7_Claimant", "Silverdell_LadyThorne", "Silverdell_GarrickVane", "Silverdell_FatherTobin" })
            {
                var after = new YarnRun(party, "Give it to Bishop Anselm", "Sell it to Sir Garrick", "Go to the council").Play(node);
                Assert.IsFalse(after.Nodes.Contains("M7_Decide") || after.Nodes.Contains("M7_BeforeCouncil"), node + "\n" + after.Transcript);
            }

            Assert.AreEqual(ending, Snapshot(party), "nothing undoes the ending");
            CollectionAssert.AreEqual(summary, StoryEnding.Summarize(party).ToList(), "the end screen would read the same");
            Assert.IsEmpty(PointOfNoReturn.Unfinished(party).Where(q => q.QuestId == "quest.s1-powder" || q.QuestId == "quest.c1-burned-village"));
        }

        [Test]
        public void ASaveMadeAfterTheEnd_Loads_WithTheEndingAndTheLettersInPlace()
        {
            var party = AfterTheBreach("flag.m5-vettel-custody", "flag.m5-tobs-witness");
            party.Flags.Set("flag.m4-started", true);
            new YarnRun(party, "Keep your money").Play("M4_VaneVisit");
            PlayTheCouncil(party, "Give it to Factor Teague");
            StoryEnding.Show(party);
            StoryEnding.Close();
            var ending = Snapshot(party);
            var clock = party.Clock.Minutes;

            var loaded = RoundTrip(party);

            Assert.AreEqual(ending, Snapshot(loaded));
            Assert.AreEqual(3, loaded.Flags.GetInt("flag.proof-given-to"));
            Assert.AreEqual(clock, loaded.Clock.Minutes);
            foreach (var letter in new[] { PurseLetter, "readable.blackwood-council-bank", LastCard })
            {
                Assert.IsTrue(loaded.Library.HasFound(letter), letter);
            }

            CollectionAssert.AreEqual(StoryEnding.Summarize(party).ToList(), StoryEnding.Summarize(loaded).ToList());
        }

        private static PartyState RoundTrip(PartyState party)
        {
            var header = new SaveHeader { Name = "BB-1", Kind = SaveKind.Manual, SavedAtUtc = new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc) };
            var scene = new SceneState { Scene = "Silverdell", Location = "Silverdell", Camera = new CameraState() };
            var save = SaveWriter.Write(party, new LootPile(), header, scene, "0.1.0-test");
            return SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(save)), Registry).Party;
        }

        // ---- 6 and 7. Small text fixes ----

        [Test]
        public void SmallFixes_TheChapelStores_TheVenom_ThePrimer_AndTheHollowling()
        {
            var stores = Registry.Get<MerchantData>("merchant.chapel-stores");
            StringAssert.Contains("an unnamed lay sister", stores.Description);
            StringAssert.DoesNotContain("Maud", stores.Description);

            // A display name only: the item keeps its ID, and so does the affliction it carries.
            var venom = Registry.Get<ItemData>("item.giant-centipede-venom");
            Assert.AreEqual("Rubble Crawler Venom", venom.Name);
            Assert.That(Registry.OfType<ItemData>().Select(i => i.Name), Has.None.EqualTo("Giant Centipede Venom"));

            var primer = Registry.Get<BookData>("book.saints-primer");
            Assert.AreEqual(1, primer.Reward.RecallKnowledgeBonus);
            CollectionAssert.AreEqual(new[] { "creature.ward-wraith" }, primer.Reward.RecallCreatures);
            Assert.AreEqual("+1 to Recall Knowledge about ward-wraiths.", primer.Reward.Text);

            var bargain = Registry.Get<CreatureData>("creature.touched-hollowling").Abilities.Single(a => a.Name == "Whispered Bargain");
            StringAssert.DoesNotContain("soul", bargain.Description);
            StringAssert.EndsWith("take the better.", bargain.Description);
        }

        [Test]
        public void ThePowderStory_AgreesWithTheBillOfSale()
        {
            // R11: Pratt, a licensed Compact seller, sold four kegs of army powder off the books to Jem Tarrow.
            var bill = Registry.Get<ReadableData>("readable.powder-bill").Text;
            StringAssert.Contains("Sold to Jem Tarrow", bill);
            StringAssert.Contains("4 kegs blasting powder, army grade", bill);
            StringAssert.Contains("J. Pratt, Pratt's Supply", bill);

            var folder = Path.GetFullPath(Path.Combine(TestContent.DataRoot, "..", "Dialogue"));
            var s1 = File.ReadAllText(Path.Combine(folder, "Side", "S1_PowderAndLies.yarn"));
            StringAssert.Contains("Pratt sells blasting powder, Compact license only.", s1);
            StringAssert.Contains("Jem Tarrow. Pawnshop in the Diggings.", s1);
            StringAssert.Contains("Army grade", s1);

            // The kegs were army surplus sold off the books, not the Compact's own stock.
            var all = string.Join("\n", Directory.GetFiles(folder, "*.yarn", SearchOption.AllDirectories).Select(File.ReadAllText));
            StringAssert.DoesNotContain("the Compact's kegs", all);
            StringAssert.Contains("Ask who sold army kegs off the books.", all);
        }
    }
}
