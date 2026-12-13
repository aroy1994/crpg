using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Rules.Items;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>Grid placement, equipment slots, Bulk and encumbrance, stash, buy/sell math and loot.</summary>
    public class InventoryTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static InventoryItem Item(string id, int quantity = 1) => new InventoryItem(Registry.Get<ItemData>(id), quantity);

        [Test]
        public void Grid_PlacesWithinBoundsWithoutOverlap()
        {
            var grid = new InventoryGrid(4, 4);
            var greatsword = Item("item.greatsword"); // 2x4
            var shield = Item("item.steel-shield");   // 2x2
            Assert.IsTrue(grid.TryPlace(greatsword, 0, 0));
            Assert.IsFalse(grid.TryPlace(shield, 1, 0), "overlaps the greatsword");
            Assert.IsFalse(grid.TryPlace(shield, 3, 0), "hangs off the edge");
            Assert.IsTrue(grid.TryPlace(shield, 2, 2));
            Assert.AreSame(greatsword, grid.ItemAt(1, 3));
            Assert.AreSame(shield, grid.ItemAt(3, 3));
            Assert.IsNull(grid.ItemAt(2, 0));
        }

        [Test]
        public void Grid_MovesAnItemOverItsOwnCells()
        {
            var grid = new InventoryGrid(4, 4);
            var shield = Item("item.steel-shield");
            Assert.IsTrue(grid.TryPlace(shield, 0, 0));
            Assert.IsTrue(grid.TryPlace(shield, 1, 1), "moving overlaps only itself");
            Assert.AreEqual(new GridPosition(1, 1), grid.PositionOf(shield));
            Assert.AreEqual(1, grid.Items.Count());
        }

        [Test]
        public void Grid_AutoAddFindsSpace_UntilFull()
        {
            var grid = new InventoryGrid(4, 4);
            Assert.IsTrue(grid.TryAdd(Item("item.steel-shield")));
            Assert.IsTrue(grid.TryAdd(Item("item.steel-shield")));
            Assert.IsTrue(grid.TryAdd(Item("item.steel-shield")));
            Assert.IsTrue(grid.TryAdd(Item("item.steel-shield")));
            Assert.IsFalse(grid.TryAdd(Item("item.dagger")), "4x4 is full of 2x2 shields");
        }

        [Test]
        public void Consumables_Stack_AndSplit()
        {
            var grid = new InventoryGrid(4, 4);
            Assert.IsTrue(grid.TryAdd(Item("item.minor-healing-potion")));
            Assert.IsTrue(grid.TryAdd(Item("item.minor-healing-potion", 2)));
            var stack = grid.Items.Single();
            Assert.AreEqual(3, stack.Quantity);
            Assert.AreEqual(Bulk.Light * 3, stack.Bulk, "3 light items");

            var one = grid.Split(stack, 1);
            Assert.AreEqual(1, one.Quantity);
            Assert.AreEqual(2, stack.Quantity);
            Assert.IsFalse(grid.Contains(one));
        }

        [Test]
        public void TwoHandedWeapon_BlocksTheOffHand()
        {
            var inventory = new CharacterInventory();
            var shield = Item("item.steel-shield");
            var longsword = Item("item.longsword");
            var greatsword = Item("item.greatsword");
            Assert.IsNull(inventory.TryEquip(longsword, EquipSlot.MainHand));
            Assert.IsNull(inventory.TryEquip(shield, EquipSlot.OffHand));

            Assert.IsNull(inventory.TryEquip(greatsword, EquipSlot.MainHand));
            Assert.AreSame(greatsword, inventory.Equipment.MainHand);
            Assert.IsNull(inventory.Equipment.OffHand, "the shield came off");
            Assert.IsTrue(inventory.Grid.Contains(shield));
            Assert.IsTrue(inventory.Grid.Contains(longsword));

            Assert.IsNull(inventory.TryEquip(shield, EquipSlot.OffHand), "taking up a shield puts the greatsword away");
            Assert.IsNull(inventory.Equipment.MainHand);
            Assert.IsTrue(inventory.Grid.Contains(greatsword));

            StringAssert.Contains("both hands", inventory.TryEquip(greatsword, EquipSlot.OffHand));
            StringAssert.Contains("isn't armor", inventory.TryEquip(longsword, EquipSlot.Armor));
        }

        [Test]
        public void Equip_FailsCleanly_WhenThePackIsFull()
        {
            var inventory = new CharacterInventory(2, 2);
            var leather = Item("item.leather-armor"); // 2x2
            var scale = Item("item.scale-mail");      // 2x3, doesn't fit a 2x2 pack
            Assert.IsNull(inventory.TryEquip(scale, EquipSlot.Armor));
            Assert.IsTrue(inventory.Grid.TryPlace(leather, 0, 0));

            Assert.IsNotNull(inventory.TryEquip(leather, EquipSlot.Armor), "scale mail can't go into the pack");
            Assert.AreSame(scale, inventory.Equipment.Armor);
            Assert.AreEqual(new GridPosition(0, 0), inventory.Grid.PositionOf(leather));
        }

        [Test]
        public void Unequip_ToAChosenCell()
        {
            var inventory = new CharacterInventory(4, 4);
            var dagger = Item("item.dagger"); // 1x2
            Assert.IsNull(inventory.TryEquip(dagger, EquipSlot.MainHand));
            Assert.IsTrue(inventory.Grid.TryPlace(Item("item.steel-shield"), 0, 0));
            Assert.IsFalse(inventory.TryUnequip(dagger, new GridPosition(1, 1)), "the shield is there");
            Assert.IsTrue(inventory.TryUnequip(dagger, new GridPosition(3, 2)));
            Assert.AreEqual(new GridPosition(3, 2), inventory.Grid.PositionOf(dagger));
            Assert.AreEqual(EquipSlot.OffHand, CharacterInventory.DefaultSlotFor(Item("item.steel-shield")));
            Assert.IsNull(CharacterInventory.DefaultSlotFor(Item("item.rope")));
        }

        [Test]
        public void WornItems_NeedTheWornCategory()
        {
            var inventory = new CharacterInventory();
            Assert.IsNull(inventory.TryEquip(Item("item.ring-of-sigils"), EquipSlot.Worn));
            StringAssert.Contains("isn't a worn item", inventory.TryEquip(Item("item.rope"), EquipSlot.Worn));
            Assert.AreEqual(10, CharacterEquipment.MaxWornItems);
        }

        [Test]
        public void Bulk_CountsWornArmorAsListed_AndPackedArmorOneMore()
        {
            var inventory = new CharacterInventory();
            var scale = Item("item.scale-mail"); // Bulk 2
            inventory.Grid.TryAdd(scale);
            Assert.AreEqual(Bulk.Of(3), inventory.TotalBulk, "carried, not worn");
            inventory.TryEquip(scale, EquipSlot.Armor);
            Assert.AreEqual(Bulk.Of(2), inventory.TotalBulk);
            inventory.Grid.TryAdd(Item("item.dagger"));
            inventory.Grid.TryAdd(Item("item.rope"));
            Assert.AreEqual(Bulk.Of(2) + Bulk.Light * 2, inventory.TotalBulk, "2 + two light items");
        }

        [Test]
        public void Encumbrance_FollowsTheInventory()
        {
            // Bram: Str +4, so encumbered past 9 Bulk, can't carry more than 14 (5/10 + Str).
            var member = new PartyMember(Registry.Get<BuildData>("build.quickstart-fighter").Clone(), Registry);
            Assert.AreEqual(9, member.Character.EncumberedBulkLimit);
            Assert.IsFalse(member.Character.Conditions.Has("condition.encumbered"));

            for (var i = 0; i < 4; i++)
            {
                member.Inventory.Grid.TryAdd(Item("item.scale-mail")); // 3 Bulk each when packed
            }

            Assert.Greater(member.Inventory.TotalBulk.Whole, 9);
            Assert.IsTrue(member.Character.Conditions.Has("condition.encumbered"));
        }

        [Test]
        public void Equipping_UpdatesTheCharacter()
        {
            var member = new PartyMember(Registry.Get<BuildData>("build.quickstart-fighter").Clone(), Registry);
            Assert.AreEqual("item.chain-mail", member.Build.Armor);
            var acInChainMail = member.Character.ArmorClass().Dc;

            var leather = Item("item.leather-armor");
            member.Inventory.Grid.TryAdd(leather);
            Assert.IsNull(member.Inventory.TryEquip(leather, EquipSlot.Armor));
            Assert.AreEqual("item.leather-armor", member.Build.Armor);
            Assert.AreNotEqual(acInChainMail, member.Character.ArmorClass().Dc);

            var greatsword = Item("item.greatsword");
            member.Inventory.Grid.TryAdd(greatsword);
            Assert.IsNull(member.Inventory.TryEquip(greatsword, EquipSlot.MainHand));
            Assert.AreEqual("item.greatsword", member.Build.Weapons[0]);
            Assert.IsNull(member.Build.Shield, "the shield went to the pack");
        }

        [TestCase("item.longsword", 100, 50)]
        [TestCase("item.minor-healing-potion", 400, 200)]
        [TestCase("item.dagger", 20, 10)]
        [TestCase("item.silver-chunk", 1000, 1000)] // raw material: full price
        public void BuyAtPrice_SellAtHalf(string id, int buy, int sell)
        {
            var item = Registry.Get<ItemData>(id);
            Assert.AreEqual(buy, Merchant.BuyPrice(item));
            Assert.AreEqual(sell, Merchant.SellPrice(item));
        }

        [Test]
        public void Shop_SellsScrolls_WithTheirSpell()
        {
            var merchant = new Merchant("Chapel", Merchant.OffersFrom(new[] { "item.1st-rank-scroll@spell.heal", "item.1st-rank-scroll@spell.bless", "item.missing@spell.heal" }, Registry));
            Assert.AreEqual(2, merchant.Offers.Count, "unknown items are skipped");
            Assert.AreEqual(1, merchant.Stock.Count, "one scroll item behind two offers");
            var purse = new Purse(1000);
            var inventory = new CharacterInventory();
            Assert.IsNull(merchant.TryBuy(merchant.Offers[1], purse, inventory));
            var scroll = inventory.Grid.Items.Single();
            Assert.AreEqual("spell.bless", scroll.Spell.Id);
            Assert.AreEqual("item.1st-rank-scroll@spell.bless", scroll.Spec);
            Assert.AreEqual(600, purse.Copper, "a 1st-rank scroll costs 4 crowns");
            StringAssert.Contains("doesn't sell", merchant.TryBuy(new MerchantOffer(Registry.Get<ItemData>("item.1st-rank-scroll"), Registry.Get<SpellData>("spell.grease")), purse, inventory));
        }

        [Test]
        public void ShopScrolls_HoldSpellsTheirRankCanCarry()
        {
            var specs = Registry.OfType<MerchantData>().SelectMany(m => m.Stock).Where(spec => ItemSpec.SpellId(spec) != null).ToList();
            Assert.GreaterOrEqual(specs.Count, 10, "the chapel and Fennick sell scrolls");
            foreach (var spec in specs)
            {
                var scroll = (ConsumableData)Registry.Get<ItemData>(ItemSpec.ItemId(spec));
                var spell = Registry.Get<SpellData>(ItemSpec.SpellId(spec));
                Assert.LessOrEqual(spell.Rank, scroll.SpellRank, spec);
                Assert.IsFalse(spell.IsCantrip || spell.IsFocus, spec + ": no cantrips or focus spells on scrolls");
            }
        }

        [Test]
        public void Shop_BuyAndSell_MoveMoneyAndItems()
        {
            var merchant = new Merchant("Test Merchant", new[] { Registry.Get<ItemData>("item.longsword") });
            var purse = new Purse(150);
            var inventory = new CharacterInventory();
            Assert.IsNull(merchant.TryBuy(Registry.Get<ItemData>("item.longsword"), purse, inventory));
            Assert.AreEqual(50, purse.Copper);
            StringAssert.Contains("Not enough money", merchant.TryBuy(Registry.Get<ItemData>("item.longsword"), purse, inventory));
            StringAssert.Contains("doesn't sell", merchant.TryBuy(Registry.Get<ItemData>("item.dagger"), purse, inventory));

            var sword = inventory.Grid.Items.Single();
            merchant.Sell(sword, purse, inventory);
            Assert.AreEqual(100, purse.Copper);
            CollectionAssert.IsEmpty(inventory.Grid.Items);
        }

        [TestCase(0, "0 pennies")]
        [TestCase(1, "1 penny")]
        [TestCase(7, "7 pennies")]
        [TestCase(150, "1 crown 5 shillings")]
        [TestCase(6000, "60 crowns")]
        [TestCase(12345, "12 sovereigns 3 crowns 4 shillings 5 pennies")]
        public void Purse_ShowsCoins(int copper, string text)
        {
            Assert.AreEqual(text, Purse.Format(copper));
        }

        [Test]
        public void Stash_StacksAndHoldsAnything()
        {
            var stash = new Stash();
            stash.Add(Item("item.minor-healing-potion"));
            stash.Add(Item("item.minor-healing-potion"));
            stash.Add(Item("item.greatsword"));
            stash.Add(Item("item.greatsword"));
            Assert.AreEqual(3, stash.Items.Count);
            Assert.AreEqual(2, stash.Items.First().Quantity);
        }

        [Test]
        public void Loot_DropsTheCreaturesGear()
        {
            var cutthroat = Registry.Get<CreatureData>("creature.hollow-banner-cutthroat");
            var pile = new LootPile();
            pile.AddFrom(cutthroat, Registry);
            pile.AddFrom(cutthroat, Registry);
            Assert.AreEqual(700, pile.Copper);
            Assert.AreEqual(2, pile.Items.Single(i => i.ItemId == "item.minor-healing-potion").Quantity);
            Assert.AreEqual(2, pile.Items.Count(i => i.ItemId == "item.shortsword"));

            var purse = new Purse();
            var inventory = new CharacterInventory();
            var left = pile.TakeAll(inventory, purse);
            Assert.AreEqual(700, purse.Copper);
            Assert.AreEqual(0, left);
            Assert.IsTrue(pile.IsEmpty);
        }

        [Test]
        public void ItemMover_MovesBetweenMembersStashLootAndShop()
        {
            var places = new ItemPlaces(new Stash(), new LootPile(), new Purse(500));
            var a = new CharacterInventory(4, 4);
            var b = new CharacterInventory(4, 4);
            var sword = Item("item.longsword"); // 1x3
            a.Grid.TryPlace(sword, 0, 0);

            Assert.IsNull(ItemMover.ToGrid(ItemSource.InGrid(a, sword), b, new GridPosition(2, 1), places));
            Assert.IsFalse(a.Grid.Contains(sword));
            Assert.AreEqual(new GridPosition(2, 1), b.Grid.PositionOf(sword));

            Assert.IsNull(ItemMover.ToSlot(ItemSource.InGrid(b, sword), a, EquipSlot.MainHand, places));
            Assert.AreSame(sword, a.Equipment.MainHand);
            Assert.IsFalse(b.Grid.Contains(sword));

            StringAssert.Contains("isn't armor", ItemMover.ToSlot(ItemSource.InSlot(a, sword), b, EquipSlot.Armor, places));
            Assert.AreSame(sword, a.Equipment.MainHand, "a failed move leaves it where it was");

            Assert.IsNull(ItemMover.ToStash(ItemSource.InSlot(a, sword), places));
            Assert.IsNull(a.Equipment.MainHand);
            Assert.Contains(sword, places.Stash.Items.ToList());

            var potion = Item("item.minor-healing-potion");
            places.Loot.Add(potion);
            Assert.IsNull(ItemMover.ToPack(ItemSource.InLoot(potion), b, places));
            Assert.IsTrue(places.Loot.IsEmpty);

            places.Merchant = new Merchant("Test", new[] { Registry.Get<ItemData>("item.dagger") });
            Assert.IsNull(ItemMover.ToGrid(ItemSource.InShop(Registry.Get<ItemData>("item.dagger")), a, new GridPosition(0, 0), places));
            Assert.AreEqual(480, places.Purse.Copper);
            Assert.IsNull(ItemMover.Sell(ItemSource.InStash(sword), places));
            Assert.AreEqual(530, places.Purse.Copper, "longsword sells for half of 1 gp");
        }

        [Test]
        public void StartingKit_IsWornAndPacked()
        {
            var member = new PartyMember(Registry.Get<BuildData>("build.quickstart-rogue").Clone(), Registry);
            var equipment = member.Inventory.Equipment;
            Assert.AreEqual("item.leather-armor", equipment.Armor.ItemId);
            Assert.AreEqual("item.rapier", equipment.MainHand.ItemId);
            Assert.IsTrue(member.Inventory.Grid.Items.Any(i => i.ItemId == "item.shortbow"));
            Assert.AreEqual(2, member.Built.Weapons.Count, "a packed weapon is still a Strike until there's a draw action");
        }

        [Test]
        public void Party_SharesXpAndGold()
        {
            var party = new PartyState(Registry, 1500);
            party.Add(Registry.Get<BuildData>("build.quickstart-fighter").Clone());
            party.Add(Registry.Get<BuildData>("build.wren-ashby").Clone());
            party.AwardExperience(80);
            Assert.IsTrue(party.Members.All(m => m.Experience == 80));
            Assert.AreEqual("15 crowns", party.Purse.ToString());
            Assert.AreSame(party.Members[0], party.MainCharacter);
        }
    }
}
