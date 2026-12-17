using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Crpg.Rules.Dice;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>DD-4: pickups and containers: contents from data, the ledger, the stash overflow, locks, saves.</summary>
    public class WorldObjectTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static ExplorationSettingsData Settings => Registry.Get<SettingsData>("settings.exploration").Exploration;

        private static PartyState PartyOf(string buildId, int level = 1)
        {
            var party = new PartyState(Registry);
            var build = Registry.Get<BuildData>(buildId).Clone();
            build.Level = level;
            party.Add(build);
            return party;
        }

        private static WorldObjectData Pickup(string id, params string[] items) =>
            new WorldObjectData { Id = id, Kind = WorldObjectData.Pickup, Model = "herb_bundle", Name = "Thing", Why = "test", Items = items.ToList() };

        private static WorldObjectData Chest(string id, string lockGrade = "", string key = "") =>
            new WorldObjectData { Id = id, Kind = WorldObjectData.Container, Model = "chest_wood", Name = "Chest", Why = "test", Lock = lockGrade, Key = key, Items = new List<string> { "item.rope", "item.candle", "item.candle" }, Copper = 75 };

        [Test]
        public void APickup_GoesToThePack_AndStaysTaken()
        {
            var party = PartyOf("build.quickstart-fighter");
            var member = party.Members[0];
            var data = Pickup("wo.test.whetstone", "item.whetstone");
            var pile = party.WorldObjects.PileFor(data, Registry);
            var item = pile.Items.Single();

            Assert.IsFalse(pile.TakeOrStash(item, member.Inventory, party.Stash), "room in the pack");
            party.WorldObjects.For(data.Id).Taken = true;

            Assert.IsTrue(member.Inventory.AllItems.Any(i => i.ItemId == "item.whetstone"));
            Assert.IsTrue(party.WorldObjects.PileFor(data, Registry).IsEmpty, "the same pile, now empty");
        }

        [Test]
        public void APickup_WithAFullPack_GoesToTheStash()
        {
            var party = PartyOf("build.quickstart-fighter");
            var member = party.Members[0];
            while (member.Inventory.Grid.TryAdd(new InventoryItem(Registry.Get<ItemData>("item.breastplate"))))
            {
            }

            var data = Pickup("wo.test.plate", "item.breastplate");
            var pile = party.WorldObjects.PileFor(data, Registry);
            Assert.IsTrue(pile.TakeOrStash(pile.Items.Single(), member.Inventory, party.Stash), "it went to the stash");
            Assert.AreEqual(1, party.Stash.Items.Count);
            Assert.IsTrue(pile.IsEmpty);
        }

        [Test]
        public void AContainer_HoldsWhatItsDataSays_AndKeepsWhatsLeft()
        {
            var party = PartyOf("build.quickstart-fighter");
            var data = Chest("wo.test.chest");
            var pile = party.WorldObjects.PileFor(data, Registry);
            Assert.AreEqual(75, pile.Copper);
            Assert.AreEqual(2, pile.Items.Where(i => i.ItemId == "item.candle").Sum(i => i.Quantity), "both candles");
            pile.TryTake(pile.Items.Single(i => i.ItemId == "item.rope"), party.Members[0].Inventory);
            Assert.AreSame(pile, party.WorldObjects.PileFor(data, Registry));
            Assert.IsFalse(party.WorldObjects.PileFor(data, Registry).Items.Any(i => i.ItemId == "item.rope"));
        }

        [Test]
        public void ALockedContainer_OpensWithItsKey()
        {
            var party = PartyOf("build.quickstart-fighter");
            var data = Chest("wo.test.cellar-chest", "good", "item.cellar-key");
            var lockState = new LockState(data.Lock, data.Key);
            Assert.IsNull(Locks.UseKey(party, lockState, Registry), "no key yet");
            Assert.IsTrue(party.Members[0].Inventory.Grid.TryAdd(new InventoryItem(Registry.Get<ItemData>("item.cellar-key"))));
            Locks.UseKey(party, lockState, Registry);
            Assert.IsTrue(lockState.IsOpen);
        }

        [Test]
        public void ALockedContainer_OpensWithKnock()
        {
            var party = PartyOf("build.vance", 3);
            var vance = party.Members[0];
            var slot = vance.Spells.Prepared.Slots.ToList().FindIndex(s => s.Rank == 2 && s.Label == null);
            vance.Spells.Prepared.Prepare(slot, Locks.KnockSpellId, 2);
            var data = Chest("wo.test.poor-box", "poor");
            var lockState = new LockState(data.Lock);
            Locks.CastKnock(vance, lockState, Settings, new ScriptedDiceRoller(20));
            Assert.IsTrue(lockState.IsOpen);
        }

        [Test]
        public void TheLedger_SurvivesSaveAndLoad()
        {
            var party = PartyOf("build.quickstart-fighter");
            var chest = Chest("wo.test.chest");
            var pile = party.WorldObjects.PileFor(chest, Registry);
            pile.TakeCoins(party.Purse);
            pile.Remove(pile.Items.Single(i => i.ItemId == "item.rope"));
            var record = party.WorldObjects.For(chest.Id);
            record.Searched = true;
            record.Unlocked = true;
            party.WorldObjects.For("wo.test.coin").Taken = true;
            party.WorldObjects.PileFor(Chest("wo.test.untouched"), Registry); // looked at, never opened: not saved

            var json = SaveFormat.Text(SaveWriter.Write(party, new LootPile(), new SaveHeader(), new SceneState { Scene = "Test_Movement" }, "test"));
            var loaded = SaveReader.Read(SaveFormat.Parse(json), Registry).Party.WorldObjects;

            Assert.AreEqual(2, loaded.Count);
            Assert.IsTrue(loaded.For("wo.test.coin").Taken);
            var back = loaded.For(chest.Id);
            Assert.IsTrue(back.Searched && back.Unlocked);
            Assert.AreEqual(0, back.Pile.Copper);
            Assert.IsTrue(back.Pile.Items.All(i => i.ItemId == "item.candle"), "only the candles are left");
            Assert.AreEqual(2, back.Pile.Items.Sum(i => i.Quantity));
            Assert.AreSame(back.Pile, loaded.PileFor(chest, Registry), "what's left, not the data's contents");
            Assert.IsTrue(loaded.PileFor(Pickup("wo.test.coin", "item.candle"), Registry).IsEmpty, "a taken pickup holds nothing");
        }

        [Test]
        public void EveryWorldObject_HasAReason_AndRealContents()
        {
            var sets = Registry.OfType<WorldObjectSetData>().ToList();
            foreach (var set in sets)
            {
                CollectionAssert.IsEmpty(set.CheckFields().ToList(), set.Id);
                foreach (var o in set.Objects)
                {
                    foreach (var spec in o.Items)
                    {
                        Assert.IsTrue(Registry.TryGet<ItemData>(ItemSpec.ItemId(spec), out _), $"{o.Id}: {spec}");
                    }
                }
            }

            var ids = sets.SelectMany(s => s.Objects).Select(o => o.Id).ToList();
            Assert.AreEqual(ids.Count, ids.Distinct().Count(), "world object ids are unique across scenes");
        }
    }
}
