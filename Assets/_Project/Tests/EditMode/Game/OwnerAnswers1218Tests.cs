using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Trade;
using Crpg.Game.World;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// The owner's answers of 2026-12-18 to the Batch 13 and 14 questions, as data: the calendar's dates, the four
    /// approved names, the Lucky Strike's keeper as a merchant, and the chapel's tithe box.
    /// </summary>
    public class OwnerAnswers1218Tests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        [Test]
        public void TheCalendar_FullMoonOnDay5_FrostFromDay18_Day1IsAMarasday()
        {
            var life = Registry.OfType<SettingsData>().Select(s => s.WorldLife).First(w => w?.Nature != null);
            Assert.AreEqual(5, life.Nature.FullMoonDay, "full moon on day 5 (7 Leaffall)");
            Assert.AreEqual(18, life.Nature.FrostFromDay, "frost from day 18");
            Assert.AreEqual(18, Registry.Get<TownStateData>("townstate.silverdell.frost").FromDay, "the frost town state starts with the frost");
            Assert.AreEqual("Marasday", life.People.FirstWeekday, "day 1 (3 Leaffall) is a Marasday");
            Assert.AreEqual("Marasday", Week.Weekday(1, life.People));
        }

        [Test]
        public void TheFourApprovedNames_AreFinal()
        {
            foreach (var (id, name) in new[] { ("person.kit-varley", "Kit Varley"), ("person.dunstan-pole", "Dunstan Pole"), ("person.wenna-hollis", "Wenna Hollis"), ("person.ezra-coyle", "Ezra Coyle") })
            {
                var person = Registry.Get<PersonData>(id);
                Assert.AreEqual(name, person.Name);
                StringAssert.DoesNotContain("New minor townsperson", person.Description, id + " is no longer a proposal");
            }
        }

        [Test]
        public void TheLuckyStrike_SellsMealsAndDrink_AndBuysFoodGameAndFish()
        {
            var tavern = Registry.Get<MerchantData>("merchant.lucky-strike");
            Assert.AreEqual("person.barnaby-crook", tavern.Keeper);
            Assert.IsEmpty(tavern.CheckFields().ToList());
            var settings = Economy.Settings(Registry);
            foreach (var id in new[] { "item.game-rabbit", "item.fish-brown-trout", "item.rations" })
            {
                Assert.IsNull(Economy.WhyNotBuy(tavern, Registry.Get<ItemData>(id), Registry, settings), id);
            }

            Assert.IsNotNull(Economy.WhyNotBuy(tavern, Registry.Get<ItemData>("item.longsword"), Registry, settings), "no swords over the bar");

            // Meals cost what a square and a poor meal cost in the cost of living (Player Core).
            int Living(string id) => settings.Living.Single(l => l.Id == id).Copper;
            Assert.AreEqual(Living("living.square-meal"), Registry.Get<ItemData>("item.food-square-meal").PriceCopper);
            Assert.AreEqual(Living("living.poor-meal"), Registry.Get<ItemData>("item.food-poor-meal").PriceCopper);
            CollectionAssert.Contains(tavern.Stock, "item.food-cider-jug", "drink");
        }

        [Test]
        public void TheTitheBox_TakesTheTithe_OnceADay_AndRaisesStandingWithTheChurch()
        {
            const string box = "act.chapel.tithe-box";
            var spot = Activities.Spot(Registry, box);
            Assert.IsNotNull(spot);
            Assert.AreEqual(ActivityKinds.Offering, spot.Kind);

            var party = new PartyState(Registry);
            var tithe = Activities.TitheCopper(Registry);
            Assert.AreEqual(Economy.Settings(Registry).Living.Single(l => l.Id == "living.tithe").Copper, tithe);
            Assert.Greater(tithe, 0);
            Assert.IsFalse(Activities.PayTithe(party, box), "an empty purse pays nothing");

            party.Purse.Add(tithe * 3);
            var before = party.Standing.Get("faction.church");
            Assert.IsTrue(Activities.PayTithe(party, box));
            Assert.AreEqual(tithe * 2, party.Purse.Copper);
            Assert.AreEqual(before + Activities.Settings(Registry).TitheStanding, party.Standing.Get("faction.church"));
            Assert.IsFalse(Activities.PayTithe(party, box), "once a day");
            Assert.AreEqual(tithe * 2, party.Purse.Copper);
        }
    }
}
