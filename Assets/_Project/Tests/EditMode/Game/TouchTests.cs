using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.World;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// FF-6: the touchable town's rules: homes barred at night and a knock answered by whoever's up (by their
    /// schedules), the shop bell, the well, the stray dog's scrap, fire banter, and the new books on the home shelves.
    /// </summary>
    public class TouchTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static TouchSettingsData Settings => Comfort.Settings(Registry).Touch;

        private static void At(PartyState party, int hour) =>
            party.Clock.Advance((((hour * 60) - (int)(party.Clock.Minutes % PartyClock.MinutesPerDay)) + PartyClock.MinutesPerDay) % PartyClock.MinutesPerDay);

        [Test]
        public void TheSettings_AreSound()
        {
            Assert.That(Settings.SeatKinds, Does.Contain("bench").And.Contain(Settings.FireKind));
            Assert.That(Settings.Homes.Count, Is.EqualTo(4));
            foreach (var home in Settings.Homes)
            {
                Assert.That(home.Household, Is.Not.Empty, home.Home);
                Assert.That(home.Household.All(id => Registry.TryGet<PersonData>(id, out _)), Is.True, home.Home);
                Assert.That(new[] { home.Answer, home.Asleep, home.Nobody }.All(s => !string.IsNullOrWhiteSpace(s)), Is.True, home.Home);
            }

            Assert.That(Settings.DogFood.All(id => Registry.TryGet<ItemData>(id, out _)), Is.True);
            Assert.That(Registry.TryGet<BarkData>(Settings.DarkStreetBark, out _), Is.True);
        }

        [Test]
        public void Homes_AreBarredAtNight_AndAKnockIsAnsweredByTheirSchedules()
        {
            var party = YarnRun.NewParty();
            At(party, 14);
            Assert.That(Touch.HomeLocked(party, "home.gerta-stone"), Is.Null, "open in the day");
            Assert.That(Touch.HomeLocked(party, "home.nobody-lives-here"), Is.Null);

            At(party, 21);
            Assert.That(Touch.HomeLocked(party, "home.gerta-stone"), Is.EqualTo(Settings.HomeLocked));
            var gerta = Settings.Home("home.gerta-stone");
            Assert.That(Touch.Knock(party, "home.gerta-stone"), Is.EqualTo(gerta.Answer), "home before her bed at ten");
            Assert.That(Touch.Knock(party, "home.old-hamm"), Is.EqualTo(Settings.Home("home.old-hamm").Asleep), "Hamm's abed by eight");

            At(party, 23);
            Assert.That(Touch.Knock(party, "home.gerta-stone"), Is.EqualTo(gerta.Asleep));
            Assert.That(Touch.Knock(party, "home.coombs"), Is.EqualTo(Settings.Home("home.coombs").Asleep));

            At(party, 5);
            Assert.That(Touch.Knock(party, "home.old-hamm"), Is.EqualTo(Settings.Home("home.old-hamm").Nobody), "out with his lamps before dawn");
            At(party, 7);
            Assert.That(Touch.HomeLocked(party, "home.old-hamm"), Is.Null);
        }

        [Test]
        public void TheShopBell_BringsSomeone_OnlyInOpeningHours()
        {
            var party = YarnRun.NewParty();
            var shop = Comfort.Settings(Registry).ShopHours.First();
            At(party, 12);
            Assert.That(Touch.RingBell(party, shop.Merchant, "the smithy"), Does.Contain("Coming").And.Contain("the smithy"));
            At(party, 23);
            Assert.That(Touch.RingBell(party, shop.Merchant, "the smithy"), Does.Contain("Nobody comes"));
        }

        [Test]
        public void TheWell_GivesADrink_AndTheYarnSaysIt()
        {
            var party = YarnRun.NewParty();
            Assert.That(Settings.WellLines, Does.Contain(Touch.DrinkWell(party)));
            var run = new YarnRun(party).Play("Touch_Well");
            Assert.That(Settings.WellLines.Any(run.Said), Is.True, run.Transcript);
        }

        [Test]
        public void TheDog_TakesAScrap_AndOnlyIfYouHaveOne()
        {
            var party = YarnRun.NewParty();
            foreach (var food in party.Members.SelectMany(m => m.Inventory.AllItems.Where(i => Settings.DogFood.Contains(i.Item.Id)).Select(i => (m, i))).ToList())
            {
                PartyCare.TakeOne(food.m, food.i);
                while (food.m.Inventory.AllItems.Contains(food.i))
                {
                    PartyCare.TakeOne(food.m, food.i);
                }
            }

            Assert.That(Touch.HasDogFood(party), Is.False);
            Assert.That(Touch.FeedDog(party), Is.False);

            Assert.That(party.MainCharacter.Inventory.Grid.TryAdd(new InventoryItem(Registry.Get<ItemData>("item.game-rabbit"))), Is.True);
            Assert.That(Touch.FeedDog(party), Is.True);
            Assert.That(Touch.HasDogFood(party), Is.False, "the rabbit went to the dog");
        }

        [Test]
        public void FireBanter_IsSound_AndPicked()
        {
            var fire = Registry.OfType<BanterData>().Where(b => b.Trigger == BanterData.FireTrigger).ToList();
            Assert.That(fire.Count, Is.EqualTo(3));
            Assert.That(fire.All(b => b.CheckFields().Count() == 0 && YarnRun.NodeExists(b.YarnNode)), Is.True);

            var party = YarnRun.NewParty(("build.wren-ashby", 0), ("build.tobs", 0));
            Assert.That(Crpg.Game.Story.Banter.Pick(party, BanterData.FireTrigger)?.Id, Is.EqualTo("banter.fire-wren-tobs"));
        }

        [Test]
        public void TheHomeShelves_HoldBooks_YouCanRead()
        {
            var shelves = Registry.OfType<ActivitySetData>().SelectMany(s => s.Spots).Where(s => s.Kind == ActivityKinds.Book).ToList();
            Assert.That(shelves.Count, Is.EqualTo(3));
            foreach (var shelf in shelves)
            {
                var party = YarnRun.NewParty();
                new YarnRun(party).Play(shelf.Node);
                Assert.That(party.Library.Found.Count(id => id.StartsWith("book.")), Is.GreaterThanOrEqualTo(1), shelf.Node);
            }
        }

        [Test]
        public void TheNoticeBoard_ReadsWhatsUpNow()
        {
            var party = YarnRun.NewParty();
            var board = Registry.Get<ReadableData>("readable.notice-board");
            Assert.That(party.Library.TextOf(board), Does.Contain("THE DEEPDELVE IS CLOSED").And.Contain("Carts to Saint's Ford"));
            party.Flags.Set("flag.m1-miner-saved", true);
            Assert.That(party.Library.TextOf(board), Does.StartWith("\"Dace Hollin is alive"));
        }
    }
}
