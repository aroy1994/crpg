using System.Linq;
using Crpg.Game.Party;
using Crpg.Game.Story;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>T-6: the end screen's summary reads the story flags, one line per big choice, in story order.</summary>
    public class StoryEndingTests
    {
        [Test]
        public void TheSummary_ListsTheChoicesMade_AndLeavesOutTheRest()
        {
            var party = new PartyState(TestContent.Loaded.Registry);
            foreach (var flag in new[] { "flag.m5-tobs-forgiven", "flag.m6-vigil-reasoned", "flag.m6-ward-mended", "flag.m7-proof-thorne", "flag.m7-vane-arrested", "flag.m7-rook-watched" })
            {
                party.Flags.Set(flag, true);
            }

            var lines = StoryEnding.Summarize(party);

            Assert.AreEqual("You forgave Tobs for the fuse.", lines[0]);
            Assert.That(lines, Has.Some.Contains("Lady Thorne"));
            Assert.That(lines, Has.Some.Contains("Lady Thorne's cells"));
            Assert.That(lines, Has.Some.Contains("stayed in the vale"));
            Assert.That(lines, Has.None.Contains("Blackwood. The Free Lords"));
            Assert.That(lines, Has.None.Contains("Wren"));
            Assert.That(lines.Last(), Does.StartWith("The vale knows you as"));
        }

        [Test]
        public void Showing_WaitsForTheViewer_UntilClosed()
        {
            var party = new PartyState(TestContent.Loaded.Registry);
            party.Flags.Set("flag.m7-proof-blackwood", true);
            System.Collections.Generic.IReadOnlyList<string> shown = null;
            void Listen(System.Collections.Generic.IReadOnlyList<string> l) => shown = l;
            StoryEnding.Shown += Listen;
            try
            {
                StoryEnding.Show(party);
                Assert.IsTrue(StoryEnding.HasViewer);
                Assert.That(shown, Has.Some.Contains("sold the proof to Blackwood"));
                Assert.IsNotNull(StoryEnding.Showing);
                StoryEnding.Close();
                Assert.IsNull(StoryEnding.Showing);
            }
            finally
            {
                StoryEnding.Shown -= Listen;
            }
        }
    }
}
