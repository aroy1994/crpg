using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Crpg.Game.Theft;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>DD-5: stealing: seen and unseen, standing through PlayerStanding, the sergeant, companions, saves.</summary>
    public class TheftTests
    {
        private const string Smith = "individual.brunna-ironvein";
        private const string Wren = "companion.wren-ashby";
        private const string Tobs = "companion.tobias-underhill";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static TheftSettingsData Settings => TheftRules.Settings(Registry);

        private static PartyState Party()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.quickstart-fighter").Clone());
            return party;
        }

        [Test]
        public void TheSettings_AreInData()
        {
            Assert.Greater(Settings.SeenOwnerLoss, 0);
            Assert.AreEqual("Silverdell", Settings.ConfrontScene);
            Assert.IsNotEmpty(Settings.SeenLines);
            CollectionAssert.Contains(Settings.AlwaysNoticed, "individual.elinor-thorne");
        }

        [Test]
        public void ASeenTheft_CostsStandingWithTheOwnerAndTheirFaction()
        {
            var party = Party();
            var faction = TheftRules.FactionOf(Smith, Registry);
            Assert.IsNotNull(faction, "the owner has a faction");
            var owner = party.Standing.Get(Smith);
            var group = party.Standing.Get(faction);

            var outcome = TheftRules.Steal(party, Smith, true, "Silverdell", Registry);

            Assert.IsTrue(outcome.Seen);
            Assert.AreEqual(owner - Settings.SeenOwnerLoss, party.Standing.Get(Smith));
            Assert.AreEqual(group - Settings.SeenFactionLoss, party.Standing.Get(faction));
            Assert.IsTrue(party.Standing.Log.Any(e => e.Id == Smith), "written through the standing service, with a log entry");
            Assert.IsFalse(outcome.Confront, "one theft isn't enough for the sergeant");
        }

        [Test]
        public void AnUnseenTheft_CostsNothingNow_AndIsNoticedOnce()
        {
            var party = Party();
            var before = party.Standing.Get(Smith);
            TheftRules.Steal(party, Smith, false, "Silverdell", Registry);
            Assert.AreEqual(before, party.Standing.Get(Smith));
            CollectionAssert.Contains(party.Thefts.ToNotice, Smith);

            CollectionAssert.AreEqual(new[] { Smith }, TheftRules.NoticeLater(party, Registry));
            Assert.AreEqual(before, party.Standing.Get(Smith), "an ordinary owner only grumbles");
            TheftRules.Steal(party, Smith, false, "Silverdell", Registry);
            Assert.IsEmpty(TheftRules.NoticeLater(party, Registry), "one bark per owner at most");
        }

        [Test]
        public void TheManorAlwaysNoticesLater()
        {
            var party = Party();
            const string thorne = "individual.elinor-thorne";
            var before = party.Standing.Get(thorne);
            TheftRules.Steal(party, thorne, false, "Silverdell", Registry);
            TheftRules.NoticeLater(party, Registry);
            Assert.AreEqual(before - Settings.NoticedLaterLoss, party.Standing.Get(thorne));
        }

        [Test]
        public void ASecondSeenTheftInTown_BringsTheSergeant_OnlyThere()
        {
            var party = Party();
            Assert.IsFalse(TheftRules.Steal(party, Smith, true, "Mine_UpperWorkings", Registry).Confront);
            Assert.IsFalse(TheftRules.Steal(party, Smith, true, "Silverdell", Registry).Confront);
            Assert.IsTrue(TheftRules.Steal(party, Smith, true, "Silverdell", Registry).Confront);
            party.Thefts.Confronted = true;
            Assert.IsFalse(TheftRules.Steal(party, Smith, true, "Silverdell", Registry).Confront, "she comes once");
        }

        [Test]
        public void Companions_React_WrenFrowns_TobsGrins()
        {
            var party = Party();
            party.Standing.PartyCompanions = () => new[] { Wren, Tobs };
            var wren = party.Standing.Get(Wren);
            var tobs = party.Standing.Get(Tobs);
            TheftRules.Steal(party, Smith, false, "Silverdell", Registry);
            Assert.Less(party.Standing.Get(Wren), wren);
            Assert.Greater(party.Standing.Get(Tobs), tobs);
        }

        [Test]
        public void GivingItBack_ReturnsWhatWasStolenInTown()
        {
            var party = Party();
            var member = party.Members[0];
            Assert.IsTrue(member.Inventory.Grid.TryAdd(new InventoryItem(Registry.Get<ItemData>("item.whetstone"))));
            TheftRules.Steal(party, Smith, true, "Silverdell", Registry, new[] { "item.whetstone" });
            Assert.AreEqual(1, TheftRules.ReturnStolen(party));
            Assert.IsFalse(member.Inventory.AllItems.Any(i => i.ItemId == "item.whetstone"));
        }

        [Test]
        public void Thefts_SurviveSaveAndLoad()
        {
            var party = Party();
            TheftRules.Steal(party, Smith, true, "Silverdell", Registry, new[] { "item.rope" });
            TheftRules.Steal(party, "individual.father-tobin", false, "Chapel_StWendel", Registry);
            party.WorldObjects.For("wo.test.shelf").Stolen = true;

            var json = SaveFormat.Text(SaveWriter.Write(party, new LootPile(), new SaveHeader(), new SceneState { Scene = "Silverdell" }, "test"));
            var loaded = SaveReader.Read(SaveFormat.Parse(json), Registry).Party;

            Assert.AreEqual(1, loaded.Thefts.SeenIn("Silverdell"));
            CollectionAssert.Contains(loaded.Thefts.ToNotice, "individual.father-tobin");
            CollectionAssert.AreEqual(new[] { "item.rope" }, loaded.Thefts.StolenInTown);
            Assert.IsTrue(loaded.WorldObjects.For("wo.test.shelf").Stolen);
        }

        [Test]
        public void TheSergeantsScene_IsWritten()
        {
            var path = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Dialogue", "Town", "DD5_Theft.yarn");
            var text = File.ReadAllText(path);
            StringAssert.Contains("title: DD5_MossTheft", text);
            StringAssert.Contains("#check:deception:", text);
            StringAssert.Contains("#check:diplomacy:", text);
            StringAssert.Contains("<<return_stolen>>", text);
            StringAssert.Contains("pay_copper", text);
        }
    }
}
