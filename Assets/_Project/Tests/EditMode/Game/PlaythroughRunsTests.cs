using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Story;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// U-7: two more playthroughs beside the four Batch 4 ones (PlaythroughSceneTests). They play the real Mark scenes
    /// in story order through the Yarn runner: one hero who always accepts the Mark, and a cleric whose saint forbids
    /// it, who is warned twice, cut off, and then atones with Father Tobin.
    /// </summary>
    public class PlaythroughRunsTests
    {
        /// <summary>Each Mark scene on the main path, in story order, with the flags the story has set by then.</summary>
        private static readonly (string node, string[] flags)[] MarkScenes =
        {
            ("Silverdell_OsricPenn", new string[0]),
            ("M3_TrappedMiners", new string[0]),
            ("M4_VaneVisit", new[] { "flag.m4-started" }),
            ("Dream_FirstBargain", new string[0]),
            // Rook's S5 offer comes first; the stare is the next time you speak to him.
            ("Silverdell_Rook", new[] { "flag.m2-rook-questioned", "flag.m4-rook-noticed" }),
            ("Silverdell_Rook", new string[0]),
            ("M5_VettelRefuses", new string[0]),
            ("M6_Fragment", new[] { "flag.m6-entered", "flag.vance-refused" }),
            ("M6_WardChoice", new[] { "flag.m6-vigil-passed", "flag.m6-horror-beaten" }),
            ("M7_Council", new[] { "flag.m7-started" }),
        };

        private static readonly string[] AcceptTheMark = { "The Mark", "Accept the Mark", "Give it to Lady Thorne", "Cold. Nothing more.", "Say nothing", "Then go" };

        private static int Mark(PartyState party) => party.Standing.Get(StandingIds.Mark);

        /// <summary>Plays the scenes in order; returns the scenes where the Mark rose.</summary>
        private static List<string> PlayTheMarkScenes(PartyState party)
        {
            var rose = new List<string>();
            foreach (var (node, flags) in MarkScenes)
            {
                foreach (var flag in flags)
                {
                    party.Flags.Set(flag, true);
                }

                var before = Mark(party);
                var run = new YarnRun(party, AcceptTheMark);
                run.Dice.Value = 20;
                run.Play(node);
                if (Mark(party) > before)
                {
                    rose.Add(node);
                }
            }

            return rose;
        }

        [Test]
        public void AlwaysAcceptingTheMark_RaisesItInEveryMarkScene_EndsMarked_NotClaimed()
        {
            var party = YarnRun.NewParty();
            party.Standing.ChangeMark("marking", "M1");
            var rose = PlayTheMarkScenes(party);

            CollectionAssert.AreEquivalent(MarkScenes.Select(s => s.node).Distinct(), rose, "every Mark scene offered and took a bargain");
            Assert.That(Mark(party), Is.InRange(50, 69), "the main path, always accepting");
            Assert.AreEqual(2, party.Standing.GetMarkStage(), "Marked, never Claimed in the first release");
            Assert.IsTrue(new YarnRun(party).Api.HasStoryFeat("feat.hollow-strength"), "the dream's gift");
            Assert.IsTrue(party.Flags.GetBool("flag.m6-ward-broken"), "the Mark breaks the ward");
            Assert.IsTrue(party.Flags.GetBool("flag.m7-proof-thorne"));
            Assert.IsTrue(party.Flags.GetBool("flag.m7-done"));
        }

        [Test]
        public void AClericOfHilde_IsWarnedTwice_CutOff_ThenAtonesWithTobin_AndFinishesTheStory()
        {
            var build = YarnRun.Registry.Get<BuildData>("build.quickstart-cleric").Clone();
            build.SaintId = "saint.hilde";
            var party = new PartyState(YarnRun.Registry, 100000);
            party.Add(build);
            party.Standing.ChangeMark("marking", "M1");
            var reports = new List<string>();

            // The first two favors (Penn, the trapped miners): two warnings.
            foreach (var (node, flags) in MarkScenes.Take(2))
            {
                foreach (var flag in flags)
                {
                    party.Flags.Set(flag, true);
                }

                var run = new YarnRun(party, AcceptTheMark);
                run.Api.Report = reports.Add;
                run.Play(node);
                Assert.IsTrue(run.WasOffered("Anathema"), node + " offers the Mark as a broken oath\n" + run.Transcript);
            }

            Assert.AreEqual(2, party.Flags.GetInt(PartyState.AnathemaStrikesFlag));
            Assert.IsFalse(party.Flags.GetBool(PartyState.AnathemaBrokenFlag));
            Assert.AreEqual(2, reports.Count(r => r.Contains("Anathema:")), string.Join("\n", reports));

            // The third: cut off.
            party.Flags.Set("flag.m4-started", true);
            new YarnRun(party, AcceptTheMark).Play("M4_VaneVisit");
            Assert.IsTrue(party.Flags.GetBool(PartyState.AnathemaBrokenFlag));

            // Father Tobin's atonement, then the rite: both from the same conversation.
            party.Flags.Set("flag.m5-done", true);
            var copper = party.Purse.Copper;
            var tobin = new YarnRun(party, "Atonement", "Pay", "Give me the rite").Play("Silverdell_FatherTobin");
            Assert.IsFalse(party.Flags.GetBool(PartyState.AnathemaBrokenFlag), tobin.Transcript);
            Assert.IsTrue(party.Flags.GetBool("flag.atoned"), tobin.Transcript);
            Assert.Less(party.Purse.Copper, copper, "the atonement's materials");

            // A cleric who has atoned can still finish the story: refuse the Mark from here on.
            foreach (var flag in new[] { "flag.m6-entered", "flag.m6-vigil-passed", "flag.m6-horror-beaten", "flag.m7-started" })
            {
                party.Flags.Set(flag, true);
            }

            new YarnRun(party, "Mend the ward").Play("M6_WardChoice");
            Assert.IsTrue(party.Flags.GetBool("flag.m6-ward-mended"));
            new YarnRun(party, "Hear them out", "Give it to Bishop Anselm", "Cold. Nothing more.", "Say nothing", "Then go").Play("M7_Council");
            Assert.IsTrue(party.Flags.GetBool("flag.m7-proof-church"));
            Assert.IsTrue(party.Flags.GetBool("flag.m7-done"));
            Assert.IsFalse(party.Flags.GetBool(PartyState.AnathemaBrokenFlag), "refusing keeps faith");
        }
    }
}
