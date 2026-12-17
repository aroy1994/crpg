using System;
using System.IO;
using System.Linq;
using Crpg.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Data
{
    /// <summary>
    /// The content validator: loads everything in Assets/_Project/Data and fails on any problem. If this fails,
    /// the message lists every problem with its file.
    /// </summary>
    public class ContentValidationTests
    {
        [Test]
        public void AllContent_LoadsWithZeroProblems()
        {
            var result = TestContent.Loaded;

            Assert.IsEmpty(result.Problems, "Content problems:\n" + string.Join("\n", result.Problems));
            Assert.Greater(result.Registry.Count, 0);
        }

        [Test]
        public void EveryContentType_HasAtLeastOneSample()
        {
            var registry = TestContent.Loaded.Registry;

            foreach (var type in ContentTypes.All)
            {
                // DD-12: the holdings types have samples only in the release-2 pack (release 1 must not change).
                var where = IsHoldingsType(type) ? Holdings.HoldingsContent.Registry : registry;
                Assert.IsTrue(where.All.Any(i => type.ClrType.IsInstanceOfType(i)), $"No {type.Folder} content.");
            }

            foreach (var itemType in new[] { typeof(WeaponData), typeof(ArmorData), typeof(ShieldData), typeof(GearData), typeof(ConsumableData), typeof(RuneData), typeof(MagicItemData) })
            {
                Assert.IsTrue(registry.All.Any(itemType.IsInstanceOfType), $"No {itemType.Name} sample.");
            }
        }

        private static bool IsHoldingsType(ContentType type) =>
            new[] { typeof(HoldingData), typeof(TenureData), typeof(SeatData), typeof(StructureData), typeof(SiteData), typeof(MatterData), typeof(ProjectData), typeof(ErrandData) }.Contains(type.ClrType);

        [Test]
        public void ClassesAndAncestries_DeclarePlayerSelectableFrom()
        {
            var registry = TestContent.Loaded.Registry;

            Assert.AreEqual(1, registry.Get<ClassData>("class.fighter").PlayerSelectableFrom);
            Assert.AreEqual(1, registry.Get<AncestryData>("ancestry.human").PlayerSelectableFrom);
        }

        // Each case below writes a tiny data folder with one deliberate mistake.
        private string _root;

        [SetUp]
        public void MakeTempFolder()
        {
            _root = Path.Combine(Path.GetTempPath(), "crpg-content-test-" + Guid.NewGuid().ToString("N"));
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

        private void Write(string folder, string fileName, string json)
        {
            Directory.CreateDirectory(Path.Combine(_root, folder));
            File.WriteAllText(Path.Combine(_root, folder, fileName), json);
        }

        private static string Trait(string id, string extra = "", int schemaVersion = 1)
        {
            return "{ \"id\": \"" + id + "\", \"schemaVersion\": " + schemaVersion + ", \"pack\": \"base\", \"name\": \"x\", \"description\": \"x\"" + extra + " }";
        }

        private string Problems()
        {
            return string.Join("\n", ContentLoader.LoadFolder(_root).Problems);
        }

        [TestCase("bool", "0", "a bool flag's default must be true or false")]
        [TestCase("int", "true", "an int flag's default must be a whole number")]
        [TestCase("int", "1.5", "an int flag's default must be a whole number")]
        public void Validator_CatchesFlagDefaultsOfTheWrongType(string type, string defaultValue, string problem)
        {
            Write("Flags", "flag.a.json", Trait("flag.a", ", \"type\": \"" + type + "\", \"default\": " + defaultValue + ", \"setBy\": \"a test\""));

            StringAssert.Contains(problem, Problems());
        }

        [Test]
        public void Validator_CatchesFlagsWithoutSetByOrAType()
        {
            Write("Flags", "flag.a.json", Trait("flag.a", ", \"type\": \"bool\", \"default\": false, \"setBy\": \" \""));
            Write("Flags", "flag.b.json", Trait("flag.b", ", \"type\": \"text\", \"default\": false, \"setBy\": \"a test\""));

            var problems = Problems();
            StringAssert.Contains("setBy must say what sets the flag", problems);
            StringAssert.Contains("flag.b", problems);
        }

        [Test]
        public void Validator_CatchesDuplicateIds()
        {
            Write("Traits", "trait.same.json", Trait("trait.same"));
            Write("Traits/Sub", "trait.same.json", Trait("trait.same"));

            StringAssert.Contains("duplicate ID \"trait.same\"", Problems());
        }

        [Test]
        public void Validator_CatchesBrokenReferences()
        {
            Write("Traits", "trait.a.json", Trait("trait.a"));
            Write("Factions", "faction.a.json",
                "{ \"id\": \"faction.a\", \"schemaVersion\": 1, \"pack\": \"base\", \"name\": \"A\", \"description\": \"x\", \"leaning\": \"good\", \"rivals\": [ \"faction.missing\" ] }");

            StringAssert.Contains("rivals: broken reference to \"faction.missing\"", Problems());
        }

        [Test]
        public void Validator_CatchesReferencesToTheWrongType()
        {
            Write("Traits", "trait.a.json", Trait("trait.a"));
            Write("Factions", "faction.a.json",
                "{ \"id\": \"faction.a\", \"schemaVersion\": 1, \"pack\": \"base\", \"name\": \"A\", \"description\": \"x\", \"leaning\": \"good\", \"rivals\": [ \"trait.a\" ] }");

            StringAssert.Contains("\"trait.a\" is a TraitData, expected FactionData", Problems());
        }

        [Test]
        public void Validator_CatchesMissingRequiredFields()
        {
            Write("Traits", "trait.a.json", "{ \"id\": \"trait.a\", \"schemaVersion\": 1, \"pack\": \"base\", \"name\": \"x\" }");

            StringAssert.Contains("description", Problems());
        }

        [Test]
        public void Validator_CatchesWrongSchemaVersion()
        {
            Write("Traits", "trait.a.json", Trait("trait.a", schemaVersion: 2));

            StringAssert.Contains("schemaVersion is 2, expected 1", Problems());
        }

        [Test]
        public void Validator_CatchesMisspeltFields()
        {
            Write("Traits", "trait.a.json", Trait("trait.a", ", \"descripton\": \"typo\""));

            StringAssert.Contains("descripton", Problems());
        }

        [Test]
        public void Validator_CatchesIdsThatDontMatchFolderOrFileName()
        {
            Write("Traits", "trait.a.json", Trait("feat.a"));
            Write("Traits", "trait.b.json", Trait("trait.c"));

            var problems = Problems();
            StringAssert.Contains("doesn't start with \"trait.\"", problems);
            StringAssert.Contains("file name should match the ID (\"trait.c.json\")", problems);
        }

        [Test]
        public void Validator_CatchesBadIdFormat()
        {
            Write("Traits", "trait.Bad_Name.json", Trait("trait.Bad_Name"));

            StringAssert.Contains("isn't in the form", Problems());
        }

        [Test]
        public void Validator_CatchesUnknownRulesValues()
        {
            Write("Conditions", "condition.a.json",
                "{ \"id\": \"condition.a\", \"schemaVersion\": 1, \"pack\": \"base\", \"name\": \"a\", \"description\": \"x\", \"hasValue\": true, " +
                "\"modifiers\": [ { \"type\": \"status\", \"perValue\": -1, \"targets\": [ \"dex-basd\" ] } ] }");

            StringAssert.Contains("modifier target \"dex-basd\" is not a statistic tag", Problems());
        }

        [Test]
        public void Validator_ReportsBadJson_WithoutStoppingTheLoad()
        {
            Write("Traits", "trait.a.json", "{ not json");
            Write("Traits", "trait.b.json", Trait("trait.b"));

            var result = ContentLoader.LoadFolder(_root);

            Assert.AreEqual(1, result.Problems.Count);
            Assert.IsTrue(result.Registry.Contains("trait.b"));
        }

        [Test]
        public void Registry_FindsItemsById_AndByType()
        {
            Write("Traits", "trait.a.json", Trait("trait.a"));

            var registry = ContentLoader.LoadFolder(_root).Registry;

            Assert.AreEqual("trait.a", registry.Get<TraitData>("trait.a").Id);
            Assert.IsFalse(registry.TryGet<FactionData>("trait.a", out _));
            Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => registry.Get<TraitData>("trait.none"));
            Assert.AreEqual(1, registry.OfType<TraitData>().Count());
        }
    }
}
