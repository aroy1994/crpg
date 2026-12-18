using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.Trade;
using Crpg.Rules.Checks;
using Crpg.Rules.Dice;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>GG-5 to GG-7: prices that move inside the limit, stock that runs out, haggling, reputation prices, the bank.</summary>
    public class EconomyTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static EconomySettingsData Settings => Economy.Settings(Registry);

        private const string Smith = "merchant.silverdell-smith";

        private static PartyState Party(int level = 1)
        {
            var party = new PartyState(Registry);
            var build = Registry.Get<BuildData>("build.quickstart-rogue").Clone();
            build.Level = level;
            party.Add(build);
            return party;
        }

        private static ItemData Item(string id) => Registry.Get<ItemData>(id);

        [Test]
        public void Settings_AreLoaded_AndCheckClean()
        {
            Assert.AreEqual(0.25, Settings.MaxSwing, 1e-9);
            Assert.IsEmpty(Settings.Check().ToList());
            Assert.IsTrue(Settings.GoodsOf("food").Has(Item("item.rations")));
            Assert.IsTrue(Settings.GoodsOf("scrap").Has(Item("item.longsword")), "by item type");
        }

        [Test]
        public void ASimulatedWeek_MovesPricesAndStock_AndEveryPriceStaysInsideTheLimit()
        {
            var party = Party();
            var rations = Item("item.rations");
            var pick = Item("item.pick");
            var potion = Item("item.minor-healing-potion");
            var seen = new System.Collections.Generic.HashSet<double>();
            var stockSeen = new System.Collections.Generic.HashSet<int>();
            for (var day = 0; day < 7; day++)
            {
                // The story moves on through the week: the blast, the Quiet Sleep, the council, the mine reopening.
                if (day == 1) party.Flags.Set("flag.m1-blast", true);
                if (day == 2) party.Flags.Set("flag.s3-offered", true);
                if (day == 3) party.Flags.Set("flag.m2-thorne-met", true);
                if (day == 4) party.Flags.Set("flag.s3-done", true);
                if (day == 5) party.Flags.Set("flag.m7-council", true);
                if (day == 6) party.Flags.Set("flag.m7-done", true);
                Economy.RestockIfDue(party, Smith, Settings);
                party.Trade.AddSold(Smith, rations.Id, 2);
                stockSeen.Add(Economy.Left(party, Smith, rations, Settings));
                foreach (var item in new[] { rations, pick, potion })
                {
                    foreach (var keeper in new[] { 0.5, 1.0, 1.25, 2.0 })
                    {
                        foreach (var haggle in new[] { -0.1, 0, 0.05 })
                        {
                            var f = Economy.BuyFactor(party, Smith, item, Settings, keeper, 1, haggle);
                            Assert.That(f, Is.InRange(0.75 - 1e-9, 1.25 + 1e-9), $"day {day} {item.Id}");
                            Assert.That(Economy.SellFactor(party, item, Settings, keeper, haggle), Is.InRange(0.75 - 1e-9, 1.25 + 1e-9));
                        }
                    }

                    seen.Add(System.Math.Round(Economy.BuyFactor(party, Smith, item, Settings), 4));
                }

                party.Clock.Advance(24 * 60);
            }

            Assert.Greater(seen.Count, 3, "prices moved through the week");
            Assert.Greater(stockSeen.Count, 1, "stock moved through the week");
        }

        [Test]
        public void Stock_RunsOut_AndComesBackOnRestockDay()
        {
            var party = Party();
            var sword = Item("item.longsword");
            Economy.RestockIfDue(party, Smith, Settings);
            var full = Economy.Left(party, Smith, sword, Settings);
            Assert.AreEqual(Settings.StockOf(sword), full);
            var shop = new Merchant("Smith", new[] { sword });
            shop.Left = i => Economy.Left(party, Smith, i, Settings);
            shop.Sold = i => party.Trade.AddSold(Smith, i.Id);
            party.Purse.Add(100000);
            for (var i = 0; i < full; i++)
            {
                Assert.IsNull(shop.TryBuy(sword, party.Purse, party.Members[0].Inventory));
            }

            StringAssert.Contains("sold out", shop.TryBuy(sword, party.Purse, party.Members[0].Inventory));
            party.Clock.Advance(Settings.RestockDays * 24 * 60);
            Economy.RestockIfDue(party, Smith, Settings);
            Assert.AreEqual(full, Economy.Left(party, Smith, sword, Settings));
        }

        [Test]
        public void TheStory_MovesPrices_FoodAfterTheBlast_HealingInTheQuietSleep_ToolsWhenTheMineReopens()
        {
            var party = Party();
            Assert.AreEqual(1.0, Economy.StoryFactor(party, Item("item.rations"), Settings), 1e-9);
            party.Flags.Set("flag.m1-blast", true);
            Assert.Greater(Economy.StoryFactor(party, Item("item.rations"), Settings), 1.0);
            Assert.Less(Economy.FullStock(party, Item("item.rations"), Settings), Settings.StockOf(Item("item.rations")));
            party.Flags.Set("flag.s3-offered", true);
            Assert.Greater(Economy.StoryFactor(party, Item("item.minor-healing-potion"), Settings), 1.0);
            party.Flags.Set("flag.m7-done", true);
            Assert.Greater(Economy.StoryFactor(party, Item("item.pick"), Settings), 1.0);
        }

        [Test]
        public void TheSilverBoard_MovesWithEvents()
        {
            var party = Party();
            Assert.AreEqual(Settings.SilverBase, Economy.SilverPrice(party, Settings));
            party.Flags.Set("flag.m1-blast", true);
            Assert.Less(Economy.SilverPrice(party, Settings), Settings.SilverBase);
            Economy.UpdateSilverMood(party, Settings);
            Assert.IsTrue(party.Flags.GetBool(Economy.SilverLowFlag));
            party.Flags.Set("flag.m7-done", true);
            party.Flags.Set("flag.m7-council", true);
            Assert.Greater(Economy.SilverPrice(party, Settings), Settings.SilverBase);
            Economy.UpdateSilverMood(party, Settings);
            Assert.IsTrue(party.Flags.GetBool(Economy.SilverHighFlag));
            Assert.IsFalse(party.Flags.GetBool(Economy.SilverLowFlag));
        }

        [TestCase(1, 15)]
        [TestCase(2, 16)]
        [TestCase(3, 18)]
        [TestCase(10, 27)]
        [TestCase(20, 40)]
        public void HaggleDc_IsTheLevelBasedDc(int level, int dc) => Assert.AreEqual(dc, Economy.HaggleDc(level));

        [Test]
        public void Haggling_DegreesShiftThePriceALittle()
        {
            var party = Party();
            var member = party.Members[0];
            Assert.AreEqual(DegreeOfSuccess.CriticalSuccess, Economy.Haggle(member, "skill.diplomacy", 1, new ScriptedDiceRoller(20)).Degree, "a natural 20");
            Assert.AreEqual(Settings.HaggleCriticalSuccess, Economy.HaggleShift(DegreeOfSuccess.CriticalSuccess, Settings));
            Assert.AreEqual(Settings.HaggleSuccess, Economy.HaggleShift(DegreeOfSuccess.Success, Settings));
            Assert.AreEqual(0, Economy.HaggleShift(DegreeOfSuccess.Failure, Settings));
            Assert.Greater(Economy.HaggleShift(DegreeOfSuccess.CriticalFailure, Settings), 0);
            Assert.That(Settings.HaggleCriticalSuccess, Is.GreaterThanOrEqualTo(-0.1), "modest");
            var sword = Item("item.longsword");
            var plain = Economy.BuyFactor(party, Smith, sword, Settings);
            Assert.Less(Economy.BuyFactor(party, Smith, sword, Settings, haggle: Settings.HaggleSuccess), plain);
            Assert.Greater(Economy.BuyFactor(party, Smith, sword, Settings, haggle: Settings.HaggleCriticalFailure), plain);
        }

        [Test]
        public void Reputation_FriendsPayLess_ThievesMore_ARobbedKeeperRefusesUntilAmends()
        {
            var party = Party();
            var data = Registry.Get<MerchantData>(Smith);
            Assert.AreEqual(Settings.FriendFactor, Economy.StandingFactor(Settings.FriendStanding, Settings));
            Assert.AreEqual(Settings.ColdFactor, Economy.StandingFactor(Settings.ColdStanding, Settings));
            Assert.AreEqual(1.0, Economy.StandingFactor(0, Settings));
            Assert.IsNull(ShopEconomy.Refuses(data, party));
            party.People.Remember(data.Keeper, ShopEconomy.StoleMemory);
            Assert.IsNotNull(ShopEconomy.Refuses(data, party));
            var shop = new Merchant(data.Name, Merchant.OffersFrom(data.Stock, Registry));
            ShopEconomy.Wire(shop, data, party, Registry, 1.25, null);
            Assert.IsNotNull(shop.WhyNotBuy(Item("item.longsword")), "won't buy from a thief");
            Assert.IsNotNull(ShopEconomy.MakeAmends(data, party, Registry), "amends cost coin");
            party.Purse.Add(Settings.AmendsCopper);
            Assert.IsNull(ShopEconomy.MakeAmends(data, party, Registry));
            Assert.IsNull(ShopEconomy.Refuses(data, party));
            Assert.AreEqual(0, party.Purse.Copper);
        }

        [Test]
        public void Keepers_BuyWhatSuitsThem()
        {
            var smith = Registry.Get<MerchantData>(Smith);
            var alchemist = Registry.Get<MerchantData>("merchant.diggings-alchemist");
            Assert.IsNull(Economy.WhyNotBuy(smith, Item("item.scrap-iron"), Registry, Settings));
            Assert.IsNotNull(Economy.WhyNotBuy(smith, Item("item.herb-yarrow"), Registry, Settings));
            Assert.IsNull(Economy.WhyNotBuy(alchemist, Item("item.herb-yarrow"), Registry, Settings));
            Assert.IsNotNull(Economy.WhyNotBuy(alchemist, Item("item.scrap-iron"), Registry, Settings));
        }

        [Test]
        public void TheBank_HoldsCoinForAFee_AndLendsOnClearTerms()
        {
            var party = Party(1);
            party.Purse.Add(1000);
            Assert.IsNull(Bank.Deposit(party, 1000, Settings));
            Assert.AreEqual(1000 - Bank.Fee(1000, Settings), party.Trade.Banked);
            Assert.IsNull(Bank.Withdraw(party, 100));
            Assert.AreEqual(100, party.Purse.Copper);
            Assert.IsNotNull(Bank.Borrow(party, Bank.LoanLimit(1, Settings) + 1, 1, Settings), "over the limit");
            Assert.IsNull(Bank.Borrow(party, 500, 1, Settings));
            Assert.AreEqual(Bank.Repayment(500, Settings), party.Trade.Owed);
            Assert.IsNotNull(Bank.Borrow(party, 100, 1, Settings), "one at a time");
            Assert.IsNull(Bank.Repay(party));
            Assert.AreEqual(0, party.Trade.Owed);
        }

        [Test]
        public void AMissedPayment_CostsStandingWithTheBank_Once()
        {
            var party = Party(20);
            Assert.Greater(Bank.LoanLimit(20, Settings), Bank.LoanLimit(1, Settings));
            Assert.IsNull(Bank.Borrow(party, 1000, 20, Settings));
            party.Purse.TrySpend(party.Purse.Copper);
            party.Clock.Advance((Settings.LoanDays + 1) * 24 * 60);
            var before = party.Standing.Get(Settings.BankFaction);
            Assert.IsTrue(Bank.CheckDue(party, Settings));
            Assert.IsFalse(Bank.CheckDue(party, Settings), "once");
            Assert.AreEqual(before - Settings.MissedPaymentLoss, party.Standing.Get(Settings.BankFaction));
            Assert.Greater(party.Trade.Owed, 0, "still owed");
        }

        [Test]
        public void TheLedger_RoundTrips()
        {
            var party = Party();
            party.Trade.AddSold(Smith, "item.longsword", 2);
            party.Trade.Banked = 77;
            party.Trade.Owed = 550;
            party.Trade.DueDay = 31;
            var copy = new TradeLedger();
            copy.Import(party.Trade.Export());
            Assert.AreEqual(2, copy.Sold(Smith, "item.longsword"));
            Assert.AreEqual(77, copy.Banked);
            Assert.AreEqual(550, copy.Owed);
            copy.Import(null);
            Assert.AreEqual(0, copy.Banked, "old saves: nothing banked");
        }

        [Test]
        public void LivingCosts_MatchTheRulesPrices()
        {
            int Cost(string id) => Settings.Living.Single(l => l.Id == id).Copper;
            Assert.AreEqual(10, Cost("living.bed"));
            Assert.AreEqual(3, Cost("living.floor"));
            Assert.AreEqual(80, Cost("living.private-room"));
            Assert.AreEqual(3, Cost("living.square-meal"));
            Assert.AreEqual(1, Cost("living.poor-meal"));
            Assert.AreEqual(2, Cost("living.stabling"));
            Assert.AreEqual(200, Cost("living.collegium-licence"), "2 crowns a year");
        }
    }
}
