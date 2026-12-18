using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.World;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// FF-5: comfort, not survival. A square meal leaves everyone well fed (temporary HP by level until the next
    /// rest); a bed or a camp bunk leaves them well rested (+1 Perception until the next rest); sleeping rough gives
    /// nothing. A cloak keeps its wearer dry. Shops keep hours, the chapel is barred at night, the tavern fills in the
    /// evening and the mine changes shifts. None of it is needed: nothing else reads it.
    /// </summary>
    public class ComfortTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static ComfortSettingsData Settings => Comfort.Settings(Registry);

        private static PartyState Two()
        {
            var party = YarnRun.NewParty(("build.wren-ashby", 0));
            party.Purse.Add(200);
            return party;
        }

        private static void At(PartyState party, int hour) =>
            party.Clock.Advance((((hour * 60) - (int)(party.Clock.Minutes % PartyClock.MinutesPerDay)) + PartyClock.MinutesPerDay) % PartyClock.MinutesPerDay);

        private static InventoryItem Give(PartyMember member, string itemId)
        {
            var item = new InventoryItem(Registry.Get<ItemData>(itemId));
            Assert.IsTrue(member.Inventory.Grid.TryAdd(item), itemId);
            return item;
        }

        private static int Perception(PartyMember member) => member.Character.GetStatistic("perception").Modifier;

        [Test]
        public void TheSettings_AreSound()
        {
            Assert.That(Settings.Check(), Is.Empty);
            Assert.That(Registry.Get<ItemData>(Settings.FedItem), Is.InstanceOf<ConsumableData>());
            Assert.That(Registry.Get<ItemData>(Settings.RestedItem), Is.InstanceOf<ConsumableData>());
            foreach (var flag in Settings.Meals.SelectMany(m => new[] { m.RequiresFlag, m.CheaperAfterFlag }).Where(f => f != null))
            {
                Assert.That(Registry.TryGet<FlagData>(flag, out _), Is.True, flag);
            }

            foreach (var item in Settings.CookItems.Concat(Settings.RainGear))
            {
                Assert.That(Registry.TryGet<ItemData>(item, out _), Is.True, item);
            }

            foreach (var hours in Settings.ShopHours)
            {
                Assert.That(Registry.TryGet<MerchantData>(hours.Merchant, out _), Is.True, hours.Merchant);
            }

            Assert.That(Settings.RainGear, Does.Contain("item.hooded-traveling-cloak"));
            Assert.That(Registry.TryGet<BarkData>(Settings.ShiftBark, out _), Is.True);
        }

        [Test]
        public void ASquareMeal_FeedsEveryone_UntilTheNextRest()
        {
            var party = Two();
            var copper = party.Purse.Copper;
            Assert.That(Comfort.BuyMeal(party, "meal.strike-stew"), Is.EqualTo(Comfort.Fed));
            Assert.That(party.Purse.Copper, Is.EqualTo(copper - 8), "4 cp each for two");
            foreach (var member in party.Members)
            {
                Assert.That(Comfort.IsWellFed(party, member), Is.True);
                Assert.That(member.Character.TemporaryHitPoints, Is.EqualTo(member.Character.Level), "temporary HP equal to level");
            }

            Comfort.BuyMeal(party, "meal.strike-rabbit-pie");
            Assert.That(party.MainCharacter.Character.TemporaryHitPoints, Is.EqualTo(party.MainCharacter.Character.Level), "doesn't stack with itself");

            PartyCare.Rest(party);
            Assert.That(Comfort.IsWellFed(party, party.MainCharacter), Is.False);
            Assert.That(party.MainCharacter.Character.TemporaryHitPoints, Is.Zero, "the temporary HP go at the rest");
        }

        [Test]
        public void APoorMeal_OrADrink_GivesNothing_AndSomeDishesWait()
        {
            var party = Two();
            Assert.That(Comfort.BuyMeal(party, "meal.strike-dripping"), Is.EqualTo(Comfort.Eaten));
            Assert.That(Comfort.IsWellFed(party, party.MainCharacter), Is.False);
            Assert.That(Comfort.BuyMeal(party, "meal.strike-trout"), Is.EqualTo(Comfort.NotServed), "only after Dewberry's trout favour");
            party.Flags.Set("flag.favour-dewberry-trout-done", true);
            Assert.That(Comfort.BuyMeal(party, "meal.strike-trout"), Is.EqualTo(Comfort.Fed));

            At(party, 12);
            Assert.That(Comfort.OnMenu(party, Settings.Meal("meal.strike-hot-cider")), Is.False, "hot cider by night or in the rain");
            At(party, 21);
            Assert.That(Comfort.OnMenu(party, Settings.Meal("meal.strike-hot-cider")), Is.True);

            var pie = Settings.Meal("meal.market-pie");
            Assert.That(Comfort.PriceOf(party, pie), Is.EqualTo(2));
            party.Flags.Set("flag.favour-sybil-pies-done", true);
            Assert.That(Comfort.PriceOf(party, pie), Is.EqualTo(1), "cheaper once Sybil's helped");

            var poor = YarnRun.NewParty();
            poor.Purse.TrySpend(poor.Purse.Copper);
            Assert.That(Comfort.BuyMeal(poor, "meal.strike-stew"), Is.EqualTo(Comfort.Poor));
        }

        [Test]
        public void CookingAtAFire_FeedsOnePerCatch()
        {
            var party = Two();
            Assert.That(Comfort.Cook(party), Is.Zero, "nothing to cook");
            Give(party.MainCharacter, "item.game-rabbit");
            Give(party.MainCharacter, "item.herb-feverfew");
            Assert.That(Comfort.CanCook(party), Is.EqualTo(1), "feverfew doesn't go in the pot");
            Assert.That(Comfort.Cook(party), Is.EqualTo(1));
            Assert.That(Comfort.CanCook(party), Is.Zero);
            Assert.That(party.Members.Count(m => Comfort.IsWellFed(party, m)), Is.EqualTo(1));
        }

        [Test]
        public void ABed_LeavesYouWellRested_SleepingRoughDoesNot()
        {
            var party = Two();
            var hero = party.MainCharacter;
            var perception = Perception(hero);
            At(party, 21);
            Assert.That(Activities.RentBed(party), Is.True);
            Assert.That(Comfort.IsWellRested(party, hero), Is.True);
            Assert.That(Perception(hero), Is.EqualTo(perception + 1));

            var copper = party.Purse.Copper;
            Assert.That(Activities.RentBed(party), Is.False, "too soon to rest again");
            Assert.That(party.Purse.Copper, Is.EqualTo(copper), "and not charged for it");

            party.Clock.Advance(PartyClock.MinutesPerDay);
            PartyCare.Rest(party);
            Assert.That(Comfort.IsWellRested(party, hero), Is.False, "sleeping rough: nothing");
            Assert.That(Perception(hero), Is.EqualTo(perception));

            party.Clock.Advance(PartyClock.MinutesPerDay);
            Assert.That(Activities.Bunk(party), Is.True, "a camp bunk is free");
            Assert.That(party.Purse.Copper, Is.EqualTo(copper));
            Assert.That(Comfort.IsWellRested(party, hero), Is.True);
            Assert.That(Activities.Hour(party), Is.EqualTo(7));
        }

        [Test]
        public void ACloak_KeepsTheRainOff_AndTheSoakedGrumble()
        {
            var party = Two();
            var wren = party.Members[1];
            Assert.That(Comfort.IsSoaked(Settings, wren, true), Is.True);
            Assert.That(Comfort.IsSoaked(Settings, wren, false), Is.False);
            Assert.That(Comfort.Grumble(Settings, wren, new System.Random(1)), Is.Not.Null);
            Assert.That(Comfort.Grumble(Settings, party.MainCharacter, new System.Random(1)), Is.Null, "the hero says nothing");
            var cloak = Give(wren, "item.hooded-traveling-cloak");
            Assert.That(wren.Inventory.TryEquip(cloak, EquipSlot.Worn), Is.Null);
            Assert.That(Comfort.IsSoaked(Settings, wren, true), Is.False);
        }

        [Test]
        public void ShopsKeepHours_AndTheChapelIsBarredAtNight()
        {
            var party = Two();
            At(party, 10);
            Assert.That(Comfort.ShopClosed(party, "merchant.silverdell-smith"), Is.Null);
            Assert.That(Comfort.DoorBarred(party, "Chapel_StWendel"), Is.Null);
            Assert.That(Comfort.DoorBarred(party, "Silverdell"), Is.Null);
            At(party, 23);
            Assert.That(Comfort.ShopClosed(party, "merchant.silverdell-smith"), Does.Contain("07:00"));
            Assert.That(Comfort.DoorBarred(party, "Chapel_StWendel"), Does.Contain("barred"));
            Assert.That(Comfort.ShopClosed(party, null), Is.Null, "a shop with no hours is always open");
        }

        [Test]
        public void TheTavernFillsInTheEvening_AndTheMineChangesShifts()
        {
            int At(int hour, string spot) => Registry.OfType<ScheduleData>().Count(s => s.Slots.Any(x =>
                (x.From <= x.To ? hour >= x.From && hour < x.To : hour >= x.From || hour < x.To) && x.Spots.Contains(spot)));
            Assert.That(At(20, "silverdell.lucky-strike"), Is.GreaterThan(3 * At(10, "silverdell.lucky-strike")));
            Assert.That(At(9, "silverdell.gate-yard"), Is.GreaterThan(At(20, "silverdell.gate-yard")), "the crews work by day");
            Assert.That(Comfort.IsShiftChange(Settings, 6), Is.True);
            Assert.That(Comfort.IsShiftChange(Settings, 14), Is.True);
            Assert.That(Comfort.IsShiftChange(Settings, 10), Is.False);
        }

        [Test]
        public void TheYarn_Feeds_Clothes_Cooks_AndBeds()
        {
            var party = Two();
            var run = new YarnRun(party, "Something to eat", "stew") { PreferOnce = true }.Play("Act_Bar");
            Assert.That(run.Said("bowls are clean"), Is.True, run.Transcript);
            Assert.That(Comfort.IsWellFed(party, party.MainCharacter), Is.True);

            run = new YarnRun(party, "hooded cloak").Play("Comfort_ClothStall");
            Assert.That(party.MainCharacter.Inventory.AllItems.Any(i => i.Item.Id == "item.hooded-traveling-cloak"), Is.True, run.Transcript);

            PartyCare.Rest(party);
            Give(party.MainCharacter, "item.fish-brown-trout");
            run = new YarnRun(party, "Cook").Play("Comfort_Cook");
            Assert.That(run.Said("1 of you eat well"), Is.True, run.Transcript);

            party.Clock.Advance(PartyClock.MinutesPerDay);
            run = new YarnRun(party, "Sleep here").Play("Comfort_Bunk");
            Assert.That(run.Said("rested"), Is.True, run.Transcript);
            Assert.That(new YarnRun(party).Play("Comfort_Bunk").Said("not tired"), Is.True);

            party.Purse.Add(5);
            run = new YarnRun(party, "mutton pie").Play("Comfort_PieStall");
            Assert.That(run.Said("Proper food"), Is.True, run.Transcript);
        }
    }
}
