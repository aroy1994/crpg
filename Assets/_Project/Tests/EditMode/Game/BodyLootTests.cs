using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>DD-3: each defeated creature leaves its own body with its own loot; bodies survive saves; old saves have none.</summary>
    public class BodyLootTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static Body BodyOf(BodyList bodies, string creatureId, float x = 0f)
        {
            var creature = Registry.Get<CreatureData>(creatureId);
            var body = Body.Of(creature, Registry, bodies.NewId(creature.Id), x, 0f, 2f);
            bodies.Add(body);
            return body;
        }

        [Test]
        public void EachBody_CarriesOnlyItsOwnCreaturesLoot()
        {
            var bodies = new BodyList();
            var cutthroat = BodyOf(bodies, "creature.hollow-banner-cutthroat");
            var thug = BodyOf(bodies, "creature.hollow-banner-thug", 3f);

            var cutthroatData = Registry.Get<CreatureData>("creature.hollow-banner-cutthroat");
            var thugData = Registry.Get<CreatureData>("creature.hollow-banner-thug");
            foreach (var spec in cutthroatData.Loot)
            {
                Assert.IsTrue(cutthroat.Pile.Items.Any(i => i.ItemId == ItemSpec.ItemId(spec)), spec + " is on the body");
            }

            Assert.AreEqual(cutthroatData.LootCopper, cutthroat.Pile.Copper);
            Assert.AreEqual(thugData.LootCopper, thug.Pile.Copper);
            Assert.IsTrue(thug.Pile.Items.Any(i => i.Item.Id == "item.club"));
            Assert.IsFalse(cutthroat.Pile.Items.Any(i => i.Item.Id == "item.club"), "loot is never pooled between bodies");
            Assert.AreNotEqual(cutthroat.Id, thug.Id);
        }

        [Test]
        public void TwoBodiesOfOneKind_GetDifferentIds()
        {
            var bodies = new BodyList();
            var a = BodyOf(bodies, "creature.giant-rat");
            var b = BodyOf(bodies, "creature.giant-rat", 2f);
            Assert.AreEqual("body.giant-rat.1", a.Id);
            Assert.AreEqual("body.giant-rat.2", b.Id);
        }

        [Test]
        public void Animals_CarryOnlySellableParts()
        {
            foreach (var creature in Registry.OfType<CreatureData>().Where(c => c.Traits.Contains("trait.animal")))
            {
                Assert.AreEqual(0, creature.LootCopper, creature.Id + " carries no coins");
                foreach (var id in creature.Loot)
                {
                    var item = Registry.Get<ItemData>(ItemSpec.ItemId(id));
                    Assert.AreEqual(ItemType.Gear, item.ItemType, $"{creature.Id} carries {id}: animals carry parts only");
                }
            }

            Assert.IsTrue(Registry.Get<CreatureData>("creature.giant-rat").Loot.Contains("item.rat-tail"));
            Assert.IsTrue(Registry.Get<CreatureData>("creature.touched-rat").Loot.Contains("item.touched-remains"));
        }

        [Test]
        public void TouchedRemains_OnlyTheChapelBuysThem()
        {
            var remains = Registry.Get<ItemData>("item.touched-remains");
            var smith = new Merchant("Smith", new ItemData[0]);
            var chapel = new Merchant("Chapel", new ItemData[0]) { BuysTouched = true };
            Assert.IsNotNull(smith.WhyNotBuy(remains));
            Assert.IsNull(chapel.WhyNotBuy(remains));
            Assert.IsNull(smith.WhyNotBuy(Registry.Get<ItemData>("item.rat-tail")));
            Assert.IsTrue(Registry.Get<MerchantData>("merchant.chapel-stores").BuysTouched);
            Assert.IsFalse(Registry.Get<MerchantData>("merchant.silverdell-outfitter").BuysTouched);
        }

        [Test]
        public void TakeAll_PutsWhatDoesNotFitInTheStash()
        {
            var stash = new Stash();
            var inventory = new CharacterInventory(2, 2);
            var pile = new LootPile();
            for (var i = 0; i < 80; i++)
            {
                pile.Add(new InventoryItem(Registry.Get<ItemData>("item.breastplate")));
            }

            var stashed = pile.TakeAll(inventory, new Purse(), stash);
            Assert.Greater(stashed, 0);
            Assert.IsTrue(pile.IsEmpty);
            Assert.AreEqual(stashed, stash.Items.Count);
        }

        [Test]
        public void Bodies_SurviveSaveAndLoad()
        {
            var bodies = new BodyList();
            var searched = BodyOf(bodies, "creature.hollow-banner-thug");
            searched.Searched = true;
            searched.Pile.TakeCoins(new Purse());
            var club = searched.Pile.Items.First(i => i.Item.Id == "item.club");
            searched.Pile.Remove(club);
            BodyOf(bodies, "creature.giant-bat", 4f);

            var scene = new SceneState { Scene = "Test_Movement", Bodies = SaveWriter.WriteBodies(bodies) };
            var json = SaveFormat.Text(SaveWriter.Write(new PartyState(Registry), new LootPile(), new SaveHeader(), scene, "test"));
            var loaded = SaveReader.Read(SaveFormat.Parse(json), Registry);

            Assert.AreEqual(2, loaded.Bodies.Count);
            var back = loaded.Bodies.Find(searched.Id);
            Assert.IsNotNull(back);
            Assert.IsTrue(back.Searched);
            Assert.AreEqual(0, back.Pile.Copper);
            Assert.AreEqual(searched.Pile.Items.Count, back.Pile.Items.Count);
            Assert.IsFalse(back.Pile.Items.Any(i => i.Item.Id == "item.club"));
            Assert.AreEqual("creature.hollow-banner-thug", back.CreatureId);
            Assert.AreEqual(searched.X, back.X);
            var bat = loaded.Bodies.All.First(b => b.Id != searched.Id);
            Assert.AreEqual(2, bat.Pile.Items.Sum(i => i.Quantity), "two bat wings");
            Assert.IsFalse(bat.Searched);
        }

        [Test]
        public void OldSave_LoadsWithNoBodies()
        {
            var path = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Tests", "EditMode", "Fixtures", "save-v1.json");
            var loaded = SaveReader.Read(SaveFormat.Parse(File.ReadAllText(path)), Registry);
            Assert.IsNotNull(loaded.Bodies);
            Assert.AreEqual(0, loaded.Bodies.Count);
        }
    }
}
