using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>Batch 4c-3: lore and consistency (fixes 14–24). Text that must (or mustn't) appear, and the branches that pick it.</summary>
    public class StoryFixes4c3Tests
    {
        private const string Folder = "Assets/_Project/Dialogue";

        private static string AllYarn => string.Join("\n", Directory.GetFiles(Folder, "*.yarn", SearchOption.AllDirectories).Select(File.ReadAllText));

        private static string Yarn(string path) => File.ReadAllText(Path.Combine(Folder, path));

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        [Test]
        public void Fix14_NoFirearmsOrCannonInAnythingThePlayerReads()
        {
            var words = new Regex(@"\b(gun|guns|cannon|musket|pistol|firearm|gunpowder)\b", RegexOptions.IgnoreCase);
            StringAssert.DoesNotMatch(words.ToString(), AllYarn);
            // HH-7: firearms content stays hidden behind settings.firearms (off) until the firearms lore is approved.
            foreach (var item in Registry.OfType<ItemData>().Where(i => !i.Traits.Contains(Crpg.Game.Settings.FirearmsGate.Trait)))
            {
                Assert.IsFalse(words.IsMatch(item.Description ?? string.Empty), item.Id);
            }
        }

        [Test]
        public void Fix15_TheEmpire_NotAKingdom()
        {
            var m4 = Yarn("Town/M4.yarn");
            StringAssert.Contains("the most interesting thing in the Empire", m4);
            StringAssert.Contains("every soul in the Empire", m4);
            StringAssert.Contains("a duke on the far side of the fells", m4);
            StringAssert.DoesNotContain("hundred miles", m4);
            StringAssert.Contains("older than every kingdom we know", Yarn("Mine/M6.yarn"), "M6's line stays");
        }

        [Test]
        public void Fix16_WrensYears()
        {
            var c1 = Yarn("Companions/C1_Wren.yarn");
            StringAssert.Contains("The seventh year of the war", c1);
            StringAssert.Contains("Near thirty years", c1);
            StringAssert.DoesNotContain("Third year", c1);
        }

        [Test]
        public void Fix17And18_RookAndVaneLines()
        {
            var m7 = Yarn("Town/M7.yarn");
            StringAssert.Contains("I asked you twice, under this roof.", m7);
            StringAssert.Contains("No court in the Empire will believe a word.", m7);
            StringAssert.Contains("for Ravensmoor", Registry.Get<FlagData>("flag.m7-vane-left").Description);
        }

        [TestCase("S5_TurnIn")]
        [TestCase("S5_Hide")]
        [TestCase("S3_Wakeroot")]
        public void Fix19_ElsaMovesTheGreenwardens_MetFirst(string node)
        {
            var party = YarnRun.NewParty();
            var run = new YarnRun(party);
            if (node == "S3_Wakeroot")
            {
                run.Api.GiveItem("item.wakeroot");
            }

            run.Play(node);
            var meet = run.Commands.FindIndex(c => c == "meet faction.greenwardens");
            var standing = run.Commands.FindIndex(c => c.StartsWith("standing faction.greenwardens"));
            Assert.That(meet, Is.GreaterThanOrEqualTo(0), run.Transcript);
            Assert.Less(meet, standing);
            Assert.IsFalse(run.Commands.Any(c => c.Contains("faction.hedge-mages")), node);
        }

        [Test]
        public void Fix21_TheThirdTag_IsMerriweather()
        {
            var c2 = Yarn("Companions/C2_Tobs.yarn");
            StringAssert.Contains("Then the roof came down on me, which I'd earned.", c2);
            StringAssert.Contains("MERRIWEATHER", c2);
            StringAssert.DoesNotContain("marked HAMM", c2);
            StringAssert.Contains("MERRIWEATHER", Registry.Get<ItemData>("item.compact-tags").Description);
            StringAssert.Contains("Hobb Merriweather", File.ReadAllText("Assets/_Project/Data/Readables/readable.chapel-list.json"));
            StringAssert.Contains("ran out the front", c2, "fix 24: how Fletch lit it");
        }

        [Test]
        public void Fix22_TheDead_DaceAndTheMinersBelowTheList()
        {
            var party = YarnRun.NewParty();
            party.Flags.Set("flag.m1-miner-left", true);
            party.Flags.Set("flag.m3-miners-saved", 2);
            var run = new YarnRun(party).Play("Read_ChapelList");
            Assert.IsTrue(run.Said("Dace Hollin"), run.Transcript);
            Assert.IsTrue(run.Said("Pell. Marrow."), run.Transcript);

            var saved = YarnRun.NewParty();
            saved.Flags.Set("flag.m3-miners-saved", 4);
            Assert.AreEqual(0, new YarnRun(saved).Play("Read_ChapelList").Lines.Count);

            var gil = YarnRun.NewParty();
            gil.Flags.Set("flag.m3-miners-saved", 2);
            Assert.IsTrue(new YarnRun(gil).Play("Silverdell_GilHaddow").Said("Eleven now. Brunna carved the names herself."));
        }

        [Test]
        public void Fix23_ChurchInUndyedWhite_KellInRedBorderedGrey()
        {
            var m7 = Yarn("Town/M7.yarn");
            StringAssert.Contains("a bishop in undyed white with the gold ray", m7);
            StringAssert.Contains("a clerk in undyed white", m7);
            StringAssert.Contains("in the Ashen's red-bordered grey", m7);
            StringAssert.Contains("undyed white, the gold ray", Yarn("Side/S6_TheTitheBarn.yarn"));
            var builder = File.ReadAllText("Assets/_Project/Code/Editor/GreyboxBuilder.Silverdell.cs");
            StringAssert.Contains("[\"Bishop Anselm\"] = (Hex(\"e8e2d0\")", builder);
            StringAssert.Contains("[\"Brother Osgood\"] = (Hex(\"e8e2d0\")", builder);
        }

        [Test]
        public void Fix24_SmallFixes()
        {
            StringAssert.Contains("sent the one person I trusted", Yarn("Town/M2.yarn"));
            StringAssert.Contains("His Grace of Ravensmoor's Second Foot, turned off unpaid", Yarn("Mine/M5.yarn"));
            StringAssert.Contains("the Ravensmoor campaign", Yarn("Side/S4_OldSoldiers.yarn"));
            StringAssert.Contains("the lamps the town has lit for its dead", Yarn("Town/M7.yarn"));
            StringAssert.DoesNotContain("Corvin's Night lamps", Yarn("Town/M7.yarn"));
        }

        [Test]
        public void Fix24_WrensCouncilLine_FollowsHowSheJoined()
        {
            foreach (var volunteered in new[] { true, false })
            {
                var party = YarnRun.NewParty(("build.wren-ashby", 20));
                party.Flags.Set("flag.m2-wren-volunteered", volunteered);
                var run = new YarnRun(party, "Hear them out", "Give it to Lady Thorne").Play("M7_Council");
                Assert.AreEqual(volunteered, run.Said("Nobody paid for my sword"), run.Transcript);
                Assert.AreEqual(!volunteered, run.Said("Thorne paid for my sword"), run.Transcript);
            }
        }

        [Test]
        public void Fix24_VettelsRegiment_LandsOnceAtTheCouncil()
        {
            var party = YarnRun.NewParty();
            party.Flags.Set("flag.m5-vettel-met", true);
            var run = new YarnRun(party, "Hear them out", "Give it to Lady Thorne").Play("M7_Council");
            Assert.AreEqual(1, run.Lines.Count(l => l.Contains("Second Foot")), run.Transcript);
        }

        [Test]
        public void Fix24_TheLeadsSummary_NamesOnlyTheLeadsFound()
        {
            var party = YarnRun.NewParty();
            party.Flags.Set("flag.m2-lead-brunna", true);
            party.Flags.Set("flag.m2-lead-penn", true);
            party.Flags.Set("flag.m2-leads", 1);
            var run = new YarnRun(party).Play("M2_LeadFound");
            Assert.IsTrue(run.Said("Powder, not gas"), run.Transcript);
            Assert.IsTrue(run.Said("debts, bought up cheap"), run.Transcript);
            Assert.IsFalse(run.Said("Riders and kegs"), run.Transcript);
        }
    }
}
