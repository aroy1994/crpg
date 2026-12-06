using System.Linq;
using Crpg.Data;
using Crpg.Game.Dialogue;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.Rules.Dice;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>B-7: what hides the Mark at each stage, and the Silverdell outfitter.</summary>
    public class MarkCoverTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static StandingSettingsData Settings => Registry.OfType<SettingsData>().Single(s => s.Standing != null).Standing;

        private static MarkStageData Stage(string id) => Settings.MarkStages.Single(s => s.Id == id);

        private static ItemData Item(string id) => Registry.Get<ItemData>(id);

        [Test]
        public void GlovesAlone_HideTheMark_UntilItIsClaimed()
        {
            var gloves = new[] { Item("item.work-gloves") };
            Assert.IsTrue(MarkCover.IsCovered(Stage("mark-stage.spreading"), gloves));
            Assert.IsTrue(MarkCover.IsCovered(Stage("mark-stage.marked"), gloves));
            Assert.IsFalse(MarkCover.IsCovered(Stage("mark-stage.claimed"), gloves));
            CollectionAssert.AreEqual(new[] { "neck" }, MarkCover.Showing(Stage("mark-stage.claimed"), gloves));
        }

        [Test]
        public void ClaimedNeedsGloves_AndACollarOrHood()
        {
            var claimed = Stage("mark-stage.claimed");
            Assert.IsTrue(MarkCover.IsCovered(claimed, new[] { Item("item.work-gloves"), Item("item.high-collared-coat") }));
            Assert.IsTrue(MarkCover.IsCovered(claimed, new[] { Item("item.healers-gloves"), Item("item.hooded-traveling-cloak") }), "older gloves count as hands");
            Assert.IsFalse(MarkCover.IsCovered(claimed, new[] { Item("item.hooded-traveling-cloak") }), "a hood alone leaves the hand bare");
            Assert.IsFalse(MarkCover.IsCovered(Stage("mark-stage.spreading"), new[] { Item("item.high-collared-coat") }), "a collar doesn't cover the hand");
            Assert.IsTrue(MarkCover.IsCovered(Stage("mark-stage.faint"), new ItemData[0]), "nothing shows yet");
        }

        [Test]
        public void WornGarments_HideTheMark_AndACloseLookNeedsDeception()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.hero").Clone());
            var dice = new ScriptedDiceRoller();
            var api = new DialogueApi(party, dice);
            party.Standing.Change(StandingIds.Mark, 80, "test");
            Assert.IsTrue(api.MarkVisible(), "claimed and uncovered");
            Assert.IsFalse(api.MarkCloseLook(10), "seen without a roll");

            var inventory = party.MainCharacter.Inventory;
            Assert.IsNull(inventory.TryEquip(new InventoryItem(Item("item.work-gloves")), EquipSlot.Worn));
            Assert.IsTrue(api.MarkVisible(), "the neck still shows");
            Assert.IsNull(inventory.TryEquip(new InventoryItem(Item("item.high-collared-coat")), EquipSlot.Worn));
            Assert.IsFalse(api.MarkVisible());
            Assert.IsTrue(api.MarkHidden());

            dice.Enqueue(20);
            Assert.IsTrue(api.MarkCloseLook(25), "a good bluff");
            dice.Enqueue(1);
            Assert.IsFalse(api.MarkCloseLook(25), "a poor one");
        }

        [Test]
        public void TheSilverdellOutfitter_SellsTheGarments_AndReplacementPicks()
        {
            var outfitter = Registry.Get<MerchantData>("merchant.silverdell-outfitter");
            CollectionAssert.IsSubsetOf(new[] { "item.high-collared-coat", "item.hooded-traveling-cloak", "item.work-gloves", "item.thieves-toolkit-replacement-picks" }, outfitter.Stock);
            Assert.IsTrue(outfitter.Stock.Select(Item).Where(i => i.HidesMark).All(i => i.Level <= 1));
        }
    }
}
