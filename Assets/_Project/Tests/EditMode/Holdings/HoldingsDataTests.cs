using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using Crpg.Game.Holdings;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Holdings
{
    /// <summary>HA-1: the holdings content types load, validate and register; the sample lives only in pack.release2.</summary>
    public class HoldingsDataTests
    {
        private static ContentRegistry Registry => HoldingsContent.Registry;

        [Test]
        public void TheRelease2Pack_LoadsCleanly_OnTopOfTheBase()
        {
            var loaded = HoldingsContent.Loaded;
            Assert.IsEmpty(loaded.Problems, string.Join("\n", loaded.Problems));
            CollectionAssert.AreEqual(new[] { "pack.base", "pack.release2" }, loaded.Registry.Packs.Select(p => p.Id));
            Assert.IsEmpty(HoldingsContent.Catalog.Validate(), string.Join("\n", HoldingsContent.Catalog.Validate()));
        }

        [Test]
        public void EveryHoldingsType_IsRegistered_WithItsPrefix_AndHasSamples()
        {
            var expected = new[] { ("Holdings", "holding", typeof(HoldingData)), ("Tenures", "tenure", typeof(TenureData)), ("Seats", "seat", typeof(SeatData)),
                ("Structures", "structure", typeof(StructureData)), ("Sites", "site", typeof(SiteData)), ("Matters", "matter", typeof(MatterData)),
                ("Projects", "project", typeof(ProjectData)), ("Errands", "errand", typeof(ErrandData)) };
            foreach (var (folder, prefix, type) in expected)
            {
                var registered = ContentTypes.ForPrefix(prefix);
                Assert.IsNotNull(registered, prefix);
                Assert.AreEqual(folder, registered.Folder);
                Assert.AreEqual(type, registered.ClrType);
                Assert.IsTrue(Registry.All.Any(type.IsInstanceOfType), $"no {prefix} sample");
                Assert.IsTrue(Registry.All.Where(type.IsInstanceOfType).All(i => i.Pack == "release2"), $"{prefix} samples belong to the release-2 pack");
            }

            Assert.AreEqual(4, Registry.OfType<TenureData>().Count(), "Thorne, the Bishop, the bank and Blackwood");
            Assert.AreEqual(6, Registry.OfType<SeatData>().Count(), "four Manor seats and two Barony seats");
            Assert.IsFalse(Registry.OfType<StructureData>().Any(s => s.Id.StartsWith("build.", StringComparison.Ordinal)));
        }

        [Test]
        public void ReleaseOne_HasNoHoldingsContent_AndHoldingsSayTheyCantRun()
        {
            var baseOnly = TestContent.Loaded.Registry;
            Assert.IsFalse(baseOnly.All.Any(i => i is HoldingData || i is TenureData || i is SeatData || i is StructureData || i is SiteData || i is MatterData || i is ProjectData || i is ErrandData));
            Assert.IsFalse(HoldingsCatalog.IsAvailable(baseOnly));
            Assert.Throws<InvalidOperationException>(() => new HoldingsCatalog(baseOnly));
            Assert.IsTrue(HoldingsCatalog.IsAvailable(Registry));
        }

        [Test]
        public void SettingsHoldings_HasTheDesignDefaults()
        {
            var s = HoldingsContent.Catalog.Settings;
            Assert.AreEqual(0, s.StatMin);
            Assert.AreEqual(10, s.StatMax);
            Assert.AreEqual(5, s.CapFor(HoldingTier.Manor));
            Assert.AreEqual(10, s.CapFor(HoldingTier.Barony));
            Assert.AreEqual(7, s.ReckoningGapDays);
            Assert.AreEqual(4, s.MaxBankedReckonings);
            Assert.AreEqual(3, s.StatBonusDivisor);
            int Mod(string word) => s.ApprovalModifiers.Single(a => a.Word == word).Modifier;
            Assert.AreEqual(2, Mod("Devoted"));
            Assert.AreEqual(1, Mod("Loyal"));
            Assert.AreEqual(0, Mod("Friendly"));
            Assert.AreEqual(0, Mod("Neutral"));
            Assert.AreEqual(-1, Mod("Uneasy"));
            CollectionAssert.AreEquivalent(new[] { "Disillusioned", "Hostile" }, s.ApprovalModifiers.Where(a => a.GivesUpSeat).Select(a => a.Word));
            Assert.AreEqual(-2, s.EmptySeatModifier);
            CollectionAssert.AreEqual(new[] { 0, 4, 7, 10 }, s.StrainBands.Select(b => b.Min));
            Assert.AreEqual(-1, s.StrainBands[1].CheckModifier);
            Assert.IsTrue(s.StrainBands[1].AdvisorWarning);
            Assert.IsTrue(s.StrainBands[2].ClosesStructure && s.StrainBands[2].Confrontation);
            Assert.IsTrue(s.StrainBands[3].Crisis);
            Assert.AreEqual(10, s.StrainMax);
            Assert.AreEqual(5, s.StrainAfterCrisis);
            Assert.IsTrue(s.WallMasksCrisis);
            Assert.AreEqual(4, s.BaronyMinStats);
            Assert.AreEqual("flag.barony-story-step", s.BaronyStoryFlag);
            Assert.AreEqual("flag.barony-recognised", s.BaronyRecognitionFlag);
            Assert.AreEqual(6, s.BaronyMaxSites);
            Assert.AreEqual(6, s.BaronySeats);
            Assert.AreEqual(5, s.RavensShadowMax);
            Assert.AreEqual(0.1, s.LordsShare, 1e-9);
            Assert.AreEqual(0.1, s.TitheShare, 1e-9);
            Assert.AreEqual(2, s.Liens.ClerkAfterMissedPayments);
            Assert.AreEqual(1, s.Liens.PlotsPerMissedPayment);
        }

        [Test]
        public void TheSampleHolding_HasTheDesignPlots()
        {
            var lowmere = Registry.Get<HoldingData>("holding.sample-lowmere");
            Assert.AreEqual(12, lowmere.PlotsAt(HoldingTier.Manor));
            Assert.AreEqual(9, lowmere.PlotsBeforeHallUpgrade);
            Assert.IsTrue(Registry.OfType<StructureData>().All(s => s.Levels.Count == 3));
        }

        [Test]
        public void TheCatalog_Throws_ForUnknownOrWrongPrefixIds()
        {
            var catalog = HoldingsContent.Catalog;
            Assert.Throws<ArgumentException>(() => catalog.Tenure("tenure.no-such-terms"));
            Assert.Throws<ArgumentException>(() => catalog.Tenure("holding.sample-lowmere"), "a holding isn't a tenure");
            Assert.Throws<ArgumentException>(() => catalog.Structure("build.hero"), "structures never use build.*");
            Assert.Throws<ArgumentException>(() => catalog.Seat(null));
            Assert.Throws<ArgumentException>(() => catalog.DcStep("impossible"));
            Assert.Throws<ArgumentException>(() => catalog.CheckPerson("faction.church"));
            Assert.DoesNotThrow(() => catalog.CheckPerson("companion.wren-ashby"));
        }

        [Test]
        public void SeatCandidates_AreOnlyInTheRelease2Overrides_AndChangeNothingElse()
        {
            var baseRegistry = TestContent.Loaded.Registry;
            Assert.IsNull(baseRegistry.Get<CompanionData>("companion.wren-ashby").SeatCandidate);
            Assert.IsFalse(Directory.GetFiles(TestContent.DataRoot, "*.json", SearchOption.AllDirectories).Any(f => File.ReadAllText(f).Contains("seatCandidate")), "no base data file has seat-candidate fields");

            foreach (var id in new[] { "companion.wren-ashby", "companion.aurelian-vance", "companion.tobias-underhill", "individual.captain-hale" })
            {
                var withPack = Registry.Get<ContentItem>(id);
                var candidate = withPack is CompanionData c ? c.SeatCandidate : ((IndividualData)withPack).SeatCandidate;
                Assert.IsNotNull(candidate, id);
                Assert.IsNotEmpty(candidate.BestSeats, id);

                var mine = JObject.FromObject(withPack);
                var theirs = JObject.FromObject(baseRegistry.Get<ContentItem>(id));
                mine.Remove("SeatCandidate");
                theirs.Remove("SeatCandidate");
                mine.Remove("Pack");
                theirs.Remove("Pack");
                mine.Remove("SourceFile");
                theirs.Remove("SourceFile");
                Assert.IsTrue(JToken.DeepEquals(mine, theirs), $"{id}: the override is the base file plus seat-candidate fields\n{mine}\n{theirs}");
            }
        }

        [Test]
        public void NoBannedWord_IsUsed_InHoldingsCodeOrData()
        {
            // Rule 5 (H1): kept reversed so this file doesn't spell them either.
            var banned = new[] { "erutluC", "ymonocE", "ytlayoL", "ytilibatS", "tsernU", "niuR", "emaF", "ymafnI", "stnioP ecruoseR", "stnioP dliuB", "nrut modgnik", "rekamgniK" }
                .Select(w => new string(w.Reverse().ToArray())).ToList();
            var root = Path.GetFullPath(Path.Combine(TestContent.DataRoot, ".."));
            var files = Directory.GetFiles(Path.Combine(root, "Code", "Game", "Holdings"), "*.cs")
                .Concat(new[] { Path.Combine(root, "Code", "Data", "Schemas", "HoldingsData.cs") })
                .Concat(Directory.GetFiles(HoldingsContent.Release2Root, "*.json", SearchOption.AllDirectories))
                .Concat(Directory.GetFiles(Path.Combine(root, "Tests", "EditMode", "Holdings"), "*.cs"));
            foreach (var file in files)
            {
                var text = File.ReadAllText(file);
                foreach (var word in banned)
                {
                    Assert.IsFalse(Regex.IsMatch(text, @"\b" + Regex.Escape(word) + @"\b", RegexOptions.IgnoreCase), $"{Path.GetFileName(file)} uses \"{word}\"");
                }
            }
        }

        // ---- The validator, on small hand-made packs ----

        private string _root;

        [SetUp]
        public void MakeTempFolder()
        {
            _root = Path.Combine(Path.GetTempPath(), "crpg-holdings-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
        }

        [TearDown]
        public void DeleteTempFolder()
        {
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, true);
            }
        }

        private void Write(string folder, string id, string body)
        {
            Directory.CreateDirectory(Path.Combine(_root, folder));
            File.WriteAllText(Path.Combine(_root, folder, id + ".json"),
                "{ \"id\": \"" + id + "\", \"schemaVersion\": 1, \"pack\": \"base\", \"name\": \"x\", \"description\": \"x\"" + body + " }");
        }

        private string Problems() => string.Join("\n", ContentLoader.LoadFolder(_root).Problems);

        private const string ThreeLevels = ", \"levels\": [ { \"reckonings\": 1 }, { \"reckonings\": 1 }, { \"reckonings\": 1 } ]";

        [Test]
        public void Validator_CatchesAWrongPrefix()
        {
            Write("Tenures", "holding.misfiled", ", \"holding\": \"holding.x\", \"patron\": \"faction.x\", \"dues\": { \"kind\": \"tithe\" }");
            StringAssert.Contains("doesn't start with \"tenure.\"", Problems());
        }

        [Test]
        public void Validator_CatchesBrokenHoldingsReferences()
        {
            Write("Holdings", "holding.x", ", \"plots\": { \"manor\": 12, \"barony\": 18 }, \"hallStructure\": \"structure.missing\"");
            StringAssert.Contains("hallStructure: broken reference to \"structure.missing\"", Problems());
        }

        [Test]
        public void Validator_CatchesStructuresWithoutThreeLevels()
        {
            Write("Structures", "structure.x", ", \"levels\": [ { \"reckonings\": 1 }, { \"reckonings\": 0 } ]");
            var problems = Problems();
            StringAssert.Contains("exactly three levels", problems);
            StringAssert.Contains("at least 1 Reckoning", problems);
        }

        [Test]
        public void Validator_CatchesAnEverydayMatterWithoutASafeRuling()
        {
            Write("Structures", "structure.x", ThreeLevels);
            Write("Matters", "matter.x", ", \"rulings\": [ { \"id\": \"a\", \"name\": \"A\", \"tags\": [ \"harsh\" ], \"rolls\": true } ]");
            var problems = Problems();
            StringAssert.Contains("needs a ruling tagged \"safe\"", problems);
            StringAssert.Contains("the matter has no check", problems);
        }

        [Test]
        public void Validator_CatchesDuesWithoutWhatTheyNeed()
        {
            Write("Tenures", "tenure.x", ", \"holding\": \"holding.x\", \"patron\": \"faction.x\", \"dues\": { \"kind\": \"note\" }");
            Write("Tenures", "tenure.y", ", \"holding\": \"holding.x\", \"patron\": \"faction.x\", \"dues\": { \"kind\": \"service\" }");
            var problems = Problems();
            StringAssert.Contains("need an amount above 0", problems);
            StringAssert.Contains("needs a lienClerk", problems);
            StringAssert.Contains("service is never coin", problems);
        }

        [Test]
        public void Validator_CatchesProjectsOutsideTwoToFourReckonings_AndUnknownSkills()
        {
            Write("Projects", "project.x", ", \"reckonings\": 5");
            Write("Seats", "seat.x", ", \"skills\": [ \"skill.juggling\" ]");
            Write("Errands", "errand.x", ", \"skill\": \"skill.juggling\", \"dcStep\": \"standard\"");
            var problems = Problems();
            StringAssert.Contains("2 to 4 Reckonings", problems);
            StringAssert.Contains("\"skill.juggling\" isn't a skill", problems);
        }

        [Test]
        public void Validator_CatchesSettingsHoldingsWithBadBands()
        {
            Write("Settings", "settings.holdings", ", \"holdings\": { \"statMax\": 10, \"tierCaps\": { \"manor\": 5, \"barony\": 10 }, \"reckoningGapDays\": 7, \"maxBankedReckonings\": 4, \"statBonusDivisor\": 3, "
                + "\"courtMin\": 2, \"courtMax\": 3, \"strainMax\": 10, \"strainBands\": [ { \"id\": \"b\", \"min\": 4 }, { \"id\": \"a\", \"min\": 2 } ], \"crisisFlag\": \"flag.x\", \"confrontationFlag\": \"flag.x\", "
                + "\"baronyStoryFlag\": \"flag.x\", \"baronyRecognitionFlag\": \"flag.x\", \"wardship\": { \"incomeShare\": 2, \"recoveryFlag\": \"flag.x\" }, \"dcSteps\": {} }");
            var problems = Problems();
            StringAssert.Contains("the first Strain band must start at 0", problems);
            StringAssert.Contains("lowest first", problems);
            StringAssert.Contains("incomeShare 0 to 1", problems);
            StringAssert.Contains("\"standard\" step", problems);
            StringAssert.Contains("clerkSeat", problems);
        }
    }
}
