using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Game.Dialogue;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>Batch 4c-5: owner choices (fixes 33–34, PM defaults).</summary>
    public class StoryFixes4c5Tests
    {
        private const string Vance = "build.vance";
        private const string Wren = "build.wren-ashby";

        [TestCase(false, false, false, 0)]
        [TestCase(true, false, false, 0)]
        [TestCase(true, true, false, 1)]
        [TestCase(true, false, true, 1)]
        [TestCase(false, true, true, 1)]
        [TestCase(true, true, true, 2)]
        public void Fix33_EachExtraPreparation_LowersTheVigilsDcByOne(bool sign, bool rite, bool vance, int extra)
        {
            var party = vance ? YarnRun.NewParty((Vance, 10)) : YarnRun.NewParty();
            party.Flags.Set("flag.closed-ring-sign", sign);
            party.Flags.Set("flag.m6-corvin-rite", rite);
            new YarnRun(party, "Draw steel").Play("M6_VigilChoice");
            Assert.AreEqual(extra, party.Flags.GetInt("flag.m6-vigil-extra-preparations"));

            var api = new DialogueApi(party);
            var check = api.Prepare(DialogueCheck.FromTags(new[] { "check:diplomacy:18", "dc_less:flag.m6-vigil-extra-preparations" }, "line:m6_vigil_sign"));
            Assert.AreEqual(18 - extra, check.Dc);
            StringAssert.Contains($"DC {18 - extra}]", check.Label);
        }

        [Test]
        public void Fix33_EveryVigilDiplomacyCheck_CarriesTheTag()
        {
            var m6 = File.ReadAllText("Assets/_Project/Dialogue/Mine/M6.yarn");
            var checks = Regex.Matches(m6, @"#check:diplomacy:\d+[^\n]*#line:m6_vigil_\w+").Cast<Match>().ToList();
            Assert.AreEqual(9, checks.Count);
            Assert.IsTrue(checks.All(m => m.Value.Contains("#dc_less:flag.m6-vigil-extra-preparations")));
        }

        [Test]
        public void Fix33_BeaIsASixthSourceOfProof_FourIsStrong()
        {
            var party = YarnRun.NewParty();
            foreach (var flag in new[] { "flag.m5-vettel-custody", "flag.s2-ledger-taken", "flag.s1-tarrow-confessed", "flag.s4-recruited" })
            {
                party.Flags.Set(flag, true);
            }

            var run = new YarnRun(party, "Give it to Lady Thorne").Play("M7_Council");
            Assert.AreEqual(4, party.Flags.GetInt("flag.m7-proof-strength"), run.Transcript);
            Assert.IsTrue(party.Flags.GetBool("flag.m7-proof-strong"), run.Transcript);
        }

        [TestCase("Give it to Lady Thorne", Vance, "she asked nicely")]
        [TestCase("Bishop Anselm", Wren, "A court. Fine. Just not his court.")]
        [TestCase("Factor Teague", Wren, "They'll own the vale and call it mercy.")]
        [TestCase("Factor Teague", Vance, "Settled by ledger")]
        [TestCase("Sell it to Sir Garrick", Vance, "Practical. I notice you didn't ask what he'll do with it.")]
        public void Fix34_ReactionsAtTheProofChoice(string choice, string companion, string line)
        {
            var party = YarnRun.NewParty((companion, 20));
            var run = new YarnRun(party, "Hear them out", choice).Play("M7_Council");
            Assert.IsTrue(run.Said(line), run.Transcript);
        }
    }
}
