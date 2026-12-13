using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>4c: the headless Yarn runner plays a whole branch, with real functions and commands.</summary>
    public class YarnRunTests
    {
        [Test]
        public void TheCouncil_PlaysThroughToTheEnd_WithFlagsSet()
        {
            var party = YarnRun.NewParty();
            party.Flags.Set("flag.m5-vettel-custody", true);
            var run = new YarnRun(party, "Give it to Lady Thorne").Play("M7_Council");
            Assert.IsTrue(party.Flags.GetBool("flag.m7-proof-thorne"), run.Transcript);
            Assert.IsTrue(party.Flags.GetBool("flag.m7-done"), run.Transcript);
            Assert.IsTrue(run.Said("Lady Thorne"), run.Transcript);
        }
    }
}
