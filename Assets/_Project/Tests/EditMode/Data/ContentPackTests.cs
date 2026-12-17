using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Data
{
    /// <summary>4-10: packs are found, loaded in order into one registry, conflicts reported, and saves survive a missing DLC.</summary>
    public class ContentPackTests
    {
        private const string DlcItem = "item.test-dlc-silver-knife";
        private const string DlcFlag = "flag.test-dlc-visited";

        private static string PacksRoot => Path.Combine(UnityEngine.Application.dataPath, "_Project", "Packs");

        private static string DlcRoot => Path.Combine(PacksRoot, "TestDlc", "Data");

        private static ContentLoadResult _withDlc;

        private static ContentLoadResult WithDlc => _withDlc ?? (_withDlc = ContentLoader.LoadPacks(new[] { PackSource.FromFolder(TestContent.DataRoot), PackSource.FromFolder(DlcRoot) }));

        // ---- Discovery and loading ----

        [Test]
        public void APackArchive_RoundTrips_AndLoadsTheSameAsTheFolder()
        {
            var folder = PackSource.FromFolder(DlcRoot);
            var files = PackArchive.Read(PackArchive.Write(folder.Files));
            Assert.AreEqual(folder.Files.Select(f => f.RelativePath), files.Select(f => f.RelativePath));
            Assert.AreEqual(folder.Files.Select(f => f.Text), files.Select(f => f.Text));
            var fromArchive = ContentLoader.LoadPacks(new[] { PackSource.FromFolder(TestContent.DataRoot), new PackSource(folder.Manifest, files, "archive") });
            Assert.AreEqual(WithDlc.Registry.All.Count, fromArchive.Registry.All.Count);
            Assert.Catch<System.Exception>(() => PackArchive.Read("{\"format\": 99, \"files\": []}"));
        }

        [Test]
        public void Discovery_FindsTheBasePackTheTestDlcAndRelease2()
        {
            var folders = PackSource.FindPackFolders(TestContent.DataRoot, PacksRoot).Select(f => PackSource.FromFolder(f).Manifest.Id).ToList();
            CollectionAssert.AreEquivalent(new[] { "pack.base", "pack.release2", "pack.test-dlc" }, folders);
        }

        [Test]
        public void BaseAlone_LoadsCleanly_WithoutDlcContent()
        {
            var baseOnly = TestContent.Loaded;
            Assert.IsEmpty(baseOnly.Problems);
            Assert.AreEqual("pack.base", baseOnly.Registry.Packs.Single().Id);
            Assert.IsFalse(baseOnly.Registry.Contains(DlcItem));
        }

        [Test]
        public void BaseAndDlc_LoadIntoOneRegistry()
        {
            Assert.IsEmpty(WithDlc.Problems, string.Join("\n", WithDlc.Problems));
            CollectionAssert.AreEqual(new[] { "pack.base", "pack.test-dlc" }, WithDlc.Registry.Packs.Select(p => p.Id));
            Assert.IsTrue(WithDlc.Registry.Contains(DlcItem));
            Assert.IsTrue(WithDlc.Registry.Contains(DlcFlag));
            Assert.IsTrue(WithDlc.Registry.Contains("creature.test-dlc-tunnel-rat"));
            Assert.IsTrue(WithDlc.Registry.Contains("item.dagger"), "base content is all still there");
        }

        [Test]
        public void LoadOrder_FollowsRequires_WhateverOrderThePacksAreFound()
        {
            var result = ContentLoader.LoadPacks(new[] { PackSource.FromFolder(DlcRoot), PackSource.FromFolder(TestContent.DataRoot) });
            Assert.IsEmpty(result.Problems);
            Assert.AreEqual("pack.base", result.Registry.Packs[0].Id);
        }

        // ---- Conflicts ----

        [Test]
        public void SameIdInTwoPacks_IsAnError()
        {
            var result = ContentLoader.LoadPacks(new[] { Pack("pack.base", "base", TraitFile("base", "Base version")), Pack("pack.extra", "extra", TraitFile("extra", "Extra version"), requires: "pack.base") });
            StringAssert.Contains("defined by both pack base and pack extra", string.Join("\n", result.Problems));
            Assert.AreEqual("Base version", result.Registry.Get<TraitData>("trait.shared").Description, "the first definition stays");
        }

        [Test]
        public void DeclaredOverride_ReplacesTheItem()
        {
            var extra = Pack("pack.extra", "extra", TraitFile("extra", "Extra version"), requires: "pack.base");
            extra.Manifest.Overrides.Add("trait.shared");
            var result = ContentLoader.LoadPacks(new[] { Pack("pack.base", "base", TraitFile("base", "Base version")), extra });
            Assert.IsEmpty(result.Problems);
            Assert.AreEqual("Extra version", result.Registry.Get<TraitData>("trait.shared").Description);
        }

        [Test]
        public void OverrideOfNothing_IsReported()
        {
            var extra = Pack("pack.extra", "extra", TraitFile("extra", "Extra version"), requires: "pack.base");
            extra.Manifest.Overrides.Add("trait.nothing-here");
            var result = ContentLoader.LoadPacks(new[] { Pack("pack.base", "base"), extra });
            StringAssert.Contains("doesn't replace anything", string.Join("\n", result.Problems));
        }

        [Test]
        public void MissingRequiredPack_SkipsThePack()
        {
            var result = ContentLoader.LoadPacks(new[] { Pack("pack.extra", "extra", TraitFile("extra", "Extra"), requires: "pack.base") });
            StringAssert.Contains("needs pack.base", string.Join("\n", result.Problems));
            Assert.IsFalse(result.Registry.Contains("trait.shared"));
        }

        [Test]
        public void ContentMustNameItsOwnPack()
        {
            var result = ContentLoader.LoadPacks(new[] { Pack("pack.base", "base", TraitFile("wrong", "Mislabelled")) });
            StringAssert.Contains("doesn't match the pack the file is in", string.Join("\n", result.Problems));
        }

        [Test]
        public void SamePackTwice_LoadsOnce()
        {
            var result = ContentLoader.LoadPacks(new[] { Pack("pack.base", "base"), Pack("pack.base", "base") });
            StringAssert.Contains("installed twice", string.Join("\n", result.Problems));
            Assert.AreEqual(1, result.Registry.Packs.Count);
        }

        // ---- Saves ----

        [Test]
        public void SaveListsPacksWithTheirManifestVersions()
        {
            var party = new PartyState(WithDlc.Registry);
            party.Add(WithDlc.Registry.Get<BuildData>("build.hero").Clone());
            var file = Save(party);
            var packs = file["packs"].ToObject<PackState[]>();
            CollectionAssert.AreEqual(new[] { "base", "test-dlc" }, packs.Select(p => p.Id));
            Assert.AreEqual("0.1.0", packs[0].Version);
        }

        [Test]
        public void SaveWithDlc_LoadsWithoutIt_KeepsItsData_AndGetsItBackWithIt()
        {
            var party = new PartyState(WithDlc.Registry);
            party.Add(WithDlc.Registry.Get<BuildData>("build.hero").Clone());
            party.Stash.Add(new InventoryItem(WithDlc.Registry.Get<ItemData>(DlcItem)));
            party.Flags.Set(DlcFlag, true);

            var withoutDlc = SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(Save(party))), TestContent.Loaded.Registry);
            Assert.Contains("pack test-dlc", withoutDlc.Missing);
            Assert.IsFalse(withoutDlc.Party.Stash.Items.Any(i => i.Item.Id == DlcItem));
            Assert.AreEqual(1, withoutDlc.Party.Members.Count, "the rest of the game loads");

            var resaved = Save(withoutDlc.Party);
            var back = SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(resaved)), WithDlc.Registry);
            Assert.IsEmpty(back.Missing);
            Assert.IsTrue(back.Party.Stash.Items.Any(i => i.Item.Id == DlcItem), "the DLC item came back");
            Assert.IsTrue(back.Party.Flags.GetBool(DlcFlag), "the DLC flag came back");
        }

        private static Newtonsoft.Json.Linq.JObject Save(PartyState party)
        {
            return SaveWriter.Write(party, new LootPile(), new SaveHeader { Name = "packs" }, new SceneState(), "test");
        }

        private static PackSource Pack(string id, string shortName, PackFile file = null, string requires = null)
        {
            var manifest = new PackManifest { Id = id, Version = "1", DisplayName = shortName };
            if (requires != null)
            {
                manifest.Requires.Add(requires);
            }

            return new PackSource(manifest, file == null ? new PackFile[0] : new[] { file }, id);
        }

        private static PackFile TraitFile(string pack, string description)
        {
            return new PackFile("Traits/trait.shared.json", $"{{\"id\":\"trait.shared\",\"schemaVersion\":1,\"pack\":\"{pack}\",\"name\":\"shared\",\"description\":\"{description}\"}}");
        }
    }
}
