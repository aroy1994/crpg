using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Holdings;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Holdings.HoldingsContent;

namespace Crpg.Tests.EditMode.Holdings
{
    /// <summary>HA-3: the holding in the save, additive to version 2.</summary>
    public class HoldingsSaveTests
    {
        internal const string FixturePath = "Assets/_Project/Tests/EditMode/Fixtures/save-holding-v2.json";

        private static readonly SaveHeader Header = new SaveHeader { Name = "Holding test", Kind = SaveKind.Manual, SavedAtUtc = new System.DateTime(2026, 12, 17, 12, 0, 0, System.DateTimeKind.Utc) };

        private static readonly SceneState Scene = new SceneState { Scene = "Lowmere", Location = "Lowmere" };

        private static PartyState NewParty(ContentRegistry registry)
        {
            var party = new PartyState(registry);
            party.Add(registry.Get<BuildData>("build.hero").Clone());
            party.Add(registry.Get<BuildData>("build.wren-ashby").Clone());
            return party;
        }

        /// <summary>
        /// The fixture's holding: Blackwood's terms after a few weeks, with a structure being built, an errand out, a
        /// lien (set by hand: Blackwood's own dues never bring one), Strain 5 and the Raven's shadow at 2.
        /// </summary>
        internal static PartyState FixtureParty()
        {
            var party = NewParty(Registry);
            party.Holding = HoldingService.Begin(Catalog, Blackwood, 0);
            var rig = new HoldingRig(Blackwood, 0, party.Holding);
            rig.Skills.People["companion.tobias-underhill"] = 4;
            rig.Flags.Set("flag.sample-ravens-shadow-1", true);
            rig.Flags.Set("flag.sample-ravens-shadow-2", true);
            rig.State.Resources.Crowns = 200;
            rig.Next(reckoning =>
            {
                reckoning.Build(3, "structure.sample-farmstead");
            });
            rig.Day += 7;
            rig.State.Resources.Crowns = 200;
            rig.State.Resources.Stores = 20;
            rig.Next(reckoning =>
            {
                reckoning.Build(4, "structure.sample-market");
                reckoning.SendErrand("errand.sample-buy-seed", "companion.tobias-underhill");
            }, advance: false);
            rig.State.Plots.First(p => p.Index == 3).Lien = true;
            rig.State.Strain = 5;
            return party;
        }

        [Test]
        public void ASaveWithoutAHolding_HasNoHoldingsSection()
        {
            var save = SaveWriter.Write(NewParty(TestContent.Loaded.Registry), null, Header, Scene, "test");
            Assert.IsNull(save["holdings"], "release-1 saves are unchanged");
            Assert.AreEqual(SaveMigrations.CurrentVersion, (int)save["saveVersion"]);
            var loaded = SaveReader.Read(save, TestContent.Loaded.Registry);
            Assert.IsNull(loaded.Party.Holding);
            Assert.IsNull(loaded.Party.KeptHolding);
        }

        [Test]
        public void TheFixture_HasWhatTheTaskAsksFor()
        {
            var holding = FixtureParty().Holding;
            Assert.IsNotEmpty(holding.Works, "a structure being built");
            Assert.IsNotEmpty(holding.Errands, "an errand out");
            Assert.That(holding.Plots.Any(p => p.Lien), "a lien");
            Assert.AreEqual(5, holding.Strain);
            Assert.AreEqual(2, holding.RavensShadow);
        }

        [Test]
        public void AHolding_RoundTrips_Identically()
        {
            var party = FixtureParty();
            var first = SaveWriter.Write(party, null, Header, Scene, "test");
            Assert.IsNotNull(first["holdings"]);
            var loaded = SaveReader.Read((JObject)first.DeepClone(), Registry);
            Assert.IsEmpty(loaded.Missing, string.Join(", ", loaded.Missing));
            Assert.IsNotNull(loaded.Party.Holding);
            var second = SaveWriter.Write(loaded.Party, null, Header, Scene, "test");
            Assert.IsTrue(JToken.DeepEquals(first["holdings"], second["holdings"]), $"{first["holdings"]}\n---\n{second["holdings"]}");
        }

        [Test]
        public void TheFixture_Loads_AndPlaysOn()
        {
            var raw = SaveFormat.Parse(File.ReadAllText(FixturePath));
            Assert.AreEqual(2, (int)raw["saveVersion"]);
            var loaded = SaveReader.Read((JObject)raw.DeepClone(), Registry);
            Assert.IsEmpty(loaded.Missing, string.Join(", ", loaded.Missing));
            var holding = loaded.Party.Holding;
            Assert.AreEqual(Blackwood, holding.Tenure);
            Assert.AreEqual(5, holding.Strain);
            Assert.AreEqual(2, holding.RavensShadow);
            Assert.That(holding.Plots.Any(p => p.Lien));
            Assert.AreEqual("structure.sample-market", holding.Works.Single().Structure);
            Assert.AreEqual("errand.sample-buy-seed", holding.Errands.Single().Errand);

            Assert.IsTrue(JToken.DeepEquals(raw["holdings"], SaveWriter.Write(loaded.Party, null, Header, Scene, "test")["holdings"]), "written back unchanged");

            // It keeps going: the next Reckoning finishes the market and brings Tobs home.
            var rig = new HoldingRig(Blackwood, holding.LastReckoningDay.Value + 7, holding);
            rig.Skills.People["companion.tobias-underhill"] = 4;
            rig.Next(advance: false);
            Assert.AreEqual(1, rig.Service.PlotAt(4).Level);
            Assert.IsEmpty(holding.Errands);
        }

        [Test]
        public void OlderFixtures_StillLoad_WithoutAHolding()
        {
            var raw = SaveFormat.Parse(File.ReadAllText("Assets/_Project/Tests/EditMode/Fixtures/save-v1.json"));
            var loaded = SaveReader.Read(raw, Registry);
            Assert.IsNull(loaded.Party.Holding);
            Assert.IsNull(loaded.Party.KeptHolding);
            Assert.IsNull(SaveWriter.Write(loaded.Party, null, Header, Scene, "test")["holdings"]);
        }

        [Test]
        public void WithoutTheRelease2Pack_TheHoldingIsKept_AndComesBackWithIt()
        {
            var original = SaveFormat.Parse(File.ReadAllText(FixturePath));
            var baseOnly = TestContent.Loaded.Registry;

            var without = SaveReader.Read((JObject)original.DeepClone(), baseOnly);
            Assert.IsNull(without.Party.Holding, "no holdings content: nothing to run");
            Assert.IsNotNull(without.Party.KeptHolding);
            CollectionAssert.Contains(without.Missing, "pack release2");
            CollectionAssert.Contains(without.Missing, Blackwood);
            CollectionAssert.Contains(without.Missing, HoldingsCatalog.SettingsId);

            var savedWithout = SaveWriter.Write(without.Party, null, Header, Scene, "test");
            Assert.IsTrue(JToken.DeepEquals(original["holdings"], savedWithout["holdings"]), "kept exactly");

            var back = SaveReader.Read(savedWithout, Registry);
            Assert.IsNotNull(back.Party.Holding, "the pack is back: the holding plays again");
            Assert.IsNull(back.Party.KeptHolding);
            Assert.IsTrue(JToken.DeepEquals(original["holdings"], SaveWriter.Write(back.Party, null, Header, Scene, "test")["holdings"]));
        }

        [Test]
        public void AnUnknownId_KeepsTheWholeHoldingRaw()
        {
            var raw = SaveFormat.Parse(File.ReadAllText(FixturePath));
            raw["holdings"]["sites"] = new JArray(new JObject { ["site"] = "site.from-a-later-pack", ["terms"] = "taken" });
            var loaded = SaveReader.Read((JObject)raw.DeepClone(), Registry);
            CollectionAssert.Contains(loaded.Missing, "site.from-a-later-pack");
            Assert.IsNull(loaded.Party.Holding);
            Assert.IsTrue(JToken.DeepEquals(raw["holdings"], SaveWriter.Write(loaded.Party, null, Header, Scene, "test")["holdings"]));
        }

        [Test]
        public void TheIdsOfAHolding_AreAllContentIds()
        {
            var ids = HoldingSave.IdsOf(FixtureParty().Holding).ToList();
            CollectionAssert.IsSubsetOf(new List<string> { "holding.sample-lowmere", Blackwood, "structure.sample-hall", "structure.sample-market", "errand.sample-buy-seed", "companion.tobias-underhill" }, ids);
            Assert.That(ids.All(id => Registry.TryGet<ContentItem>(id, out _)), string.Join(", ", ids));
        }
    }
}
