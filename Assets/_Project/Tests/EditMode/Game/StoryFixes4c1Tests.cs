using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Story;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// Batch 4c-1: branches that broke. Each test plays the real Yarn with the real functions and commands (YarnRun)
    /// and checks the flags and lines that come out.
    /// </summary>
    public class StoryFixes4c1Tests
    {
        private const string Wren = "companion.wren-ashby";
        private const string Tobs = "companion.tobias-underhill";
        private const string C1 = "quest.c1-burned-village";

        private static PartyState WithFlags(PartyState party, params string[] flags)
        {
            foreach (var flag in flags)
            {
                party.Flags.Set(flag, true);
            }

            return party;
        }

        // ---- Fix 1: Harrow isn't named in any proof branch once C1 has dealt with him ----

        [TestCase("flag.m7-proof-thorne", null)]
        [TestCase("flag.m7-proof-thorne", "flag.m5-vettel-fled")]
        [TestCase("flag.m7-proof-church", null)]
        [TestCase("flag.m7-proof-bank", null)]
        [TestCase("flag.m7-proof-blackwood", null)]
        [TestCase("flag.m7-proof-thin", null)]
        public void Fix1_AfterJusticeOrDuel_NoProofBranchNamesHarrow(string proof, string extra)
        {
            foreach (var c1 in new[] { "flag.c1-justice", "flag.c1-duel" })
            {
                var party = WithFlags(YarnRun.NewParty(), proof, "flag.m7-proof-given", c1);
                if (extra != null)
                {
                    party.Flags.Set(extra, true);
                }

                var run = new YarnRun(party).Play("M7_VaneHarrow");
                var harrowLines = run.Lines.Where(l => l.Contains("Harrow")).ToList();
                // The one line that says where C1 left him stays; nothing after it names him.
                Assert.AreEqual(1, harrowLines.Count, $"{proof} {c1}:\n{run.Transcript}");
            }
        }

        [Test]
        public void Fix1_WithoutC1_HarrowIsStillArrestedWithVane()
        {
            var party = WithFlags(YarnRun.NewParty(), "flag.m7-proof-thorne", "flag.m7-proof-given");
            var run = new YarnRun(party).Play("M7_VaneHarrow");
            Assert.IsTrue(run.Said("Captain Edwin Harrow. By Lady Thorne's order"), run.Transcript);
        }

        // ---- Fix 2: C1 after the proof is given ----

        [TestCase("flag.m7-vane-arrested")]
        [TestCase("flag.m7-vane-church-court")]
        public void Fix2_HarrowHeld_WrenFacesHimInTheCell_JusticeOrLetGoOnly(string fate)
        {
            var party = WithFlags(YarnRun.NewParty(("build.wren-ashby", 40)), "flag.m5-evidence-found", "flag.m7-proof-given", fate);
            var run = new YarnRun(party, "Put his name in the record").Play("C1_Start");
            Assert.Contains("C1_Cell", run.Nodes, run.Transcript);
            Assert.IsFalse(run.WasOffered("Draw on him"), "No duel in a cell.");
            Assert.IsTrue(party.Flags.GetBool("flag.c1-justice"));
            Assert.IsTrue(party.Flags.GetBool("flag.c1-done"));
            Assert.AreEqual("completed", party.Quests.StateOf(C1));
        }

        [TestCase("flag.m7-vane-left")]
        [TestCase("flag.m7-vane-fled")]
        public void Fix2_HarrowGone_C1ClosesForRelease2(string fate)
        {
            var party = WithFlags(YarnRun.NewParty(("build.wren-ashby", 40)), "flag.m7-proof-given", fate);
            var run = new YarnRun(party).Play("C1_Start");
            Assert.IsTrue(run.Said("He's gone. Another day."), run.Transcript);
            Assert.IsTrue(party.Flags.GetBool("flag.c1-harrow-escaped"));
            Assert.IsTrue(party.Flags.GetBool("flag.c1-done"));
        }

        [Test]
        public void Fix2_BlackwoodKeptTheProof_C1PlaysAsWritten()
        {
            var party = WithFlags(YarnRun.NewParty(("build.wren-ashby", 40)), "flag.m7-proof-given", "flag.m7-proof-blackwood", "flag.m7-vane-stays");
            var run = new YarnRun(party).Play("C1_Start");
            Assert.IsTrue(run.Said("still here"), run.Transcript);
            Assert.IsFalse(party.Flags.GetBool("flag.c1-done"));
            Assert.AreEqual("active", party.Quests.StateOf(C1));
        }

        [Test]
        public void Fix2_BanterStartsTheAfterScene_WhenC1WasAlreadyOpen()
        {
            var party = WithFlags(YarnRun.NewParty(("build.wren-ashby", 40)), "flag.c1-started", "flag.m7-proof-given");
            Assert.AreEqual("banter.c1-after-m7", Banter.Pick(party, BanterData.FlagTrigger)?.Id);
            party.Flags.Set("flag.c1-after-m7-seen", true);
            Assert.AreNotEqual("banter.c1-after-m7", Banter.Pick(party, BanterData.FlagTrigger)?.Id);
        }

        // ---- Fix 3 and 8: Wren at camp still hears of the sale; her quest closes ----

        [Test]
        public void Fix3_WrenAtCamp_WalksIntoTownForTheSameScene()
        {
            var party = YarnRun.NewParty();
            party.AddToCamp(YarnRun.Registry.Get<BuildData>("build.wren-ashby").Clone());
            party.Standing.Set(Wren, 20, "test");
            party.Quests.Start(C1);
            var run = new YarnRun(party).Play("M7_Wren");
            Assert.IsTrue(run.Said("By evening"), run.Transcript);
            Assert.IsTrue(party.Flags.GetBool("flag.m7-wren-left"), run.Transcript);
            Assert.IsNull(party.FindCompanion(Wren));
            Assert.AreEqual("failed", party.Quests.StateOf(C1), "Fix 8: her open quest closes.");
        }

        [Test]
        public void Fix3_WrenLeftForGood_SkipsTheScene()
        {
            var party = YarnRun.NewParty();
            var run = new YarnRun(party).Play("M7_Wren");
            Assert.IsFalse(party.Flags.GetBool("flag.m7-wren-left"));
            Assert.Contains("M7_Rook", run.Nodes);
        }

        [TestCase("Wren_Leaves", "build.wren-ashby", "quest.c1-burned-village")]
        [TestCase("Tobs_Leaves", "build.tobs", "quest.c2-what-we-buried")]
        [TestCase("Vance_Leaves", "build.vance", "quest.c3-locked-margin")]
        public void Fix8_ALeavingCompanion_FailsTheirOpenQuest_WithAJournalLine(string node, string build, string quest)
        {
            var party = YarnRun.NewParty((build, -70));
            party.Quests.Start(quest);
            new YarnRun(party).Play(node);
            Assert.AreEqual("failed", party.Quests.StateOf(quest));
            Assert.IsFalse(string.IsNullOrEmpty(YarnRun.Registry.Get<QuestData>(quest).FailedText));
        }

        // ---- Fix 4: atonement is an option, not a gate ----

        [Test]
        public void Fix4_BrokenCleric_CanStillReachTheRite()
        {
            var party = WithFlags(YarnRun.NewParty(), "flag.anathema-broken", "flag.m5-done");
            var run = new YarnRun(party, "Something else first", "Give me the rite").Play("Silverdell_FatherTobin");
            Assert.IsTrue(run.WasOffered("Atonement"), run.Transcript);
            Assert.IsTrue(party.Flags.GetBool("flag.m6-corvin-rite"), run.Transcript);
        }

        [Test]
        public void Fix4_BrokenCleric_CanChooseToAtone()
        {
            var party = WithFlags(YarnRun.NewParty(), "flag.anathema-broken");
            var run = new YarnRun(party, "Atonement").Play("Silverdell_FatherTobin");
            Assert.Contains("Tobin_Atonement", run.Nodes, run.Transcript);
        }

        // ---- Fix 5: S3 can't dead-end ----

        [Test]
        public void Fix5_TheBrewCanBeRetried()
        {
            var text = File.ReadAllText("Assets/_Project/Dialogue/Side/S3_TheQuietSleep.yarn");
            StringAssert.IsMatch(@"#retry_on_improve[^\n]*#line:s3_brew", text);
            StringAssert.DoesNotContain("You could try again", text);
        }

        [Test]
        public void Fix5_AgnaPikeSellsWakeroot_OnceTheNotesAreRead()
        {
            var party = WithFlags(YarnRun.NewParty(), "flag.s5-notes-read");
            party.Quests.Start("quest.s3-quiet-sleep");
            var run = new YarnRun(party, "Do you have wakeroot", "Pay three crowns");
            run.Api.GiveCopper(300);
            run.Play("Silverdell_AgnaPike");
            Assert.IsTrue(run.Api.HasItem("item.wakeroot"), run.Transcript);
            Assert.AreEqual(0, run.Api.Copper);

            var before = YarnRun.NewParty();
            before.Quests.Start("quest.s3-quiet-sleep");
            Assert.IsFalse(new YarnRun(before).Play("Silverdell_AgnaPike").WasOffered("wakeroot"), "Not before Elsa's notes.");
        }

        [Test]
        public void Fix5_RooksOfferCanBeTakenLater()
        {
            var party = WithFlags(YarnRun.NewParty(), "flag.m2-rook-questioned", "flag.s3-rook-asked");
            party.Quests.Start("quest.s3-quiet-sleep");
            var run = new YarnRun(party, "carry them down", "Lock them away").Play("Silverdell_Rook");
            Assert.IsTrue(party.Flags.GetBool("flag.s3-locked-away"), run.Transcript);
        }

        // ---- Fix 6: Rook's stare is offered once ----

        [Test]
        public void Fix6_RooksStare_IsOfferedOnce()
        {
            var party = WithFlags(YarnRun.NewParty(), "flag.m2-rook-questioned", "flag.m4-rook-noticed", "flag.s5-done");
            var first = new YarnRun(party, "Good day");
            first.Api.GrantStoryFeat("feat.hollow-strength");
            first.Play("Silverdell_Rook");
            Assert.IsTrue(first.WasOffered("Look at him"), first.Transcript);
            var second = new YarnRun(party).Play("Silverdell_Rook");
            Assert.IsFalse(second.Offered.Any(o => o.Contains("Look at him")), second.Transcript);
        }

        // ---- Fix 7: Tobs's secret when he wasn't with the party ----

        [Test]
        public void Fix7_TobsBackInTheParty_HearsTheLedger()
        {
            var party = WithFlags(YarnRun.NewParty(("build.tobs", 10)), "flag.m5-tobs-named", "flag.m5-evidence-found");
            Assert.AreEqual("banter.tobs-secret-later", Banter.Pick(party, BanterData.FlagTrigger)?.Id);
            var run = new YarnRun(party, "You didn't know").Play("M5_TobsSecretLater");
            Assert.IsTrue(party.Flags.GetBool("flag.m5-tobs-resolved"), run.Transcript);
            Assert.IsTrue(party.Flags.GetBool("flag.m5-tobs-forgiven"));
        }

        [Test]
        public void Fix7_TalkingToTobs_PlaysTheSecretFirst()
        {
            var party = WithFlags(YarnRun.NewParty(("build.tobs", 10)), "flag.m5-tobs-named");
            var run = new YarnRun(party, "You didn't know").Play("Talk_Tobs");
            Assert.Contains("M5_TobsSecret", run.Nodes, run.Transcript);
            Assert.IsTrue(party.Flags.GetBool("flag.m5-tobs-resolved"));
        }

        // ---- Fix 9: a bribed Vettel warns Vane ----

        [Test]
        public void Fix9_BribedVettel_VaneFlees()
        {
            var party = WithFlags(YarnRun.NewParty(), "flag.m7-proof-thorne", "flag.m7-proof-given", "flag.m5-vettel-bribed");
            var run = new YarnRun(party).Play("M7_VaneHarrow");
            Assert.IsTrue(party.Flags.GetBool("flag.m7-vane-fled"), run.Transcript);
            Assert.IsFalse(party.Flags.GetBool("flag.m7-vane-arrested"));
        }

        // ---- Fix 10: the town after the ending ----

        [TestCase("flag.m7-proof-blackwood", "nothing more to say")]
        [TestCase("flag.m7-vane-arrested", "in my cells")]
        [TestCase("flag.m7-proof-church", "The Bishop has Vane")]
        [TestCase("flag.m7-proof-bank", "The bank")]
        public void Fix10_LadyThorne_HasOneLineByProofChoice(string flag, string line)
        {
            var party = WithFlags(YarnRun.NewParty(), "flag.m7-started", "flag.m7-proof-given", "flag.m7-done", flag);
            var run = new YarnRun(party).Play("Silverdell_LadyThorne");
            Assert.IsTrue(run.Said(line), run.Transcript);
            Assert.AreEqual(1, run.Lines.Count, run.Transcript);
        }

        [TestCase("flag.m7-penn-exposed", "crosses the road")]
        [TestCase(null, "quieter vale")]
        public void Fix10_Penn_HasOneLineByExposure(string flag, string line)
        {
            var party = WithFlags(YarnRun.NewParty(), "flag.m7-done");
            if (flag != null)
            {
                party.Flags.Set(flag, true);
            }

            var run = new YarnRun(party).Play("Silverdell_OsricPenn");
            Assert.IsTrue(run.Said(line), run.Transcript);
        }

        [Test]
        public void Fix10_Vane_WhenHeStays_HasOneLine()
        {
            var party = WithFlags(YarnRun.NewParty(), "flag.m7-started", "flag.m7-proof-given", "flag.m7-done", "flag.m7-vane-stays");
            var run = new YarnRun(party).Play("Silverdell_GarrickVane");
            Assert.IsTrue(run.Said("Still here"), run.Transcript);
        }

        [TestCase("flag.m7-rook-denounced", "Saint's Ford", false)]
        [TestCase("flag.m7-rook-watched", "staying in the vale", true)]
        public void Fix10_Rook_ByVerdict_AndS5OnlyIfWatched(string verdict, string line, bool s5)
        {
            var party = WithFlags(YarnRun.NewParty(), "flag.m2-rook-questioned", "flag.m4-started", "flag.m4-rook-noticed", "flag.m7-done", verdict);
            var run = new YarnRun(party).Play("Silverdell_Rook");
            Assert.AreEqual(s5, run.Nodes.Contains("S5_Offer"), run.Transcript);
            if (!s5)
            {
                Assert.IsTrue(run.Said(line), run.Transcript);
            }
        }

        [Test]
        public void Fix10_TheBuilderHidesVaneHarrowAndAClearedRook()
        {
            var code = File.ReadAllText("Assets/_Project/Code/Editor/GreyboxBuilder.Silverdell.cs");
            StringAssert.Contains("\"Rook (unless cleared)\", \"flag.m7-rook-cleared\", false", code);
            Assert.AreEqual(2, Regex.Matches(code, "flag.m7-vane-church-court").Count, "Vane and Harrow both hide when Vane is taken.");
        }
    }
}
