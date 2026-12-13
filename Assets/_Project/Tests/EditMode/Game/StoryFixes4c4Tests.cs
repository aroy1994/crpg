using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>Batch 4c-4: voice and text (fixes 25–32).</summary>
    public class StoryFixes4c4Tests
    {
        private const string Folder = "Assets/_Project/Dialogue";

        private static string Yarn(string path) => File.ReadAllText(Path.Combine(Folder, path));

        private static string AllYarn => string.Join("\n", Directory.GetFiles(Folder, "*.yarn", SearchOption.AllDirectories).Select(File.ReadAllText));

        [Test]
        public void Fix25_RookIsInquisitorRookEverywhere()
        {
            StringAssert.DoesNotMatch(@"(?m)^\s*Rook:", AllYarn);
        }

        [Test]
        public void Fix26_TheLaughIsNarration_NotTheMarksVoice()
        {
            StringAssert.Contains("from a long way down.\n", Yarn("Companions/C3_Vance.yarn").Replace("\r\n", "\n"));
            StringAssert.DoesNotContain("from a long way down. #mark", Yarn("Companions/C3_Vance.yarn"));
        }

        [Test]
        public void Fix27And32_TheMarksLinesInM6()
        {
            var m6 = Yarn("Mine/M6.yarn");
            StringAssert.Contains("There. Now we both know you can. #mark", m6);
            StringAssert.Contains("That is not me. Only what I spilled. You may tidy it. #mark", m6);
            StringAssert.Contains("I had forgotten how that is said", Yarn("Town/M7.yarn"), "the epilogue keeps its line");
        }

        [Test]
        public void Fix28_RookAsksTwice()
        {
            var party = YarnRun.NewParty();
            var run = new YarnRun(party, "Hold them out", "waiting").Play("M2_RookQuestions");
            var asked = run.Lines.Select((line, i) => (line, i)).Where(x => x.line.StartsWith("Inquisitor Rook: What did you see")).Select(x => x.i).ToList();
            Assert.AreEqual(2, asked.Count, run.Transcript);
            Assert.AreEqual(2, asked[1] - asked[0], "two lines apart");
        }

        [Test]
        public void Fix29_OnlyOneRarerThanYoudThink()
        {
            Assert.AreEqual(1, Regex.Matches(AllYarn, "rarer than you'd think").Count);
        }

        [Test]
        public void Fix30_TobsSaysLovelyTwice()
        {
            Assert.AreEqual(2, Regex.Matches(AllYarn, @"Tobs: [^\n]*\bLovely\b").Count);
        }

        [Test]
        public void Fix31_TheOptionThatMakesTobsLeave()
        {
            var c2 = Yarn("Companions/C2_Tobs.yarn");
            Assert.AreEqual(2, Regex.Matches(c2, @"-> Go, then\. Run, if that's what you need\. #line:c2_walk").Count);
        }
    }
}
