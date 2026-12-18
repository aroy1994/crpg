using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.Sneaking;
using Crpg.Game.Theft;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>GG-3: picking pockets (Steal) and breaking into homes at night (Pick a Lock with a sleeping household).</summary>
    public class CrimeTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static StealthSettingsData Stealth => StealthRules.Settings(Registry);

        private static ExplorationSettingsData Exploration => Registry.Get<SettingsData>("settings.exploration").Exploration;

        private static readonly StatisticValue Townsfolk = StealthChecks.Flat(StandardStatistics.Perception, 4); // DC 14

        private static PartyState Rogue(int level = 1)
        {
            var party = new PartyState(Registry);
            var build = Registry.Get<BuildData>("build.quickstart-rogue").Clone();
            build.Level = level;
            party.Add(build);
            Assert.IsTrue(party.Members[0].Inventory.Grid.TryAdd(new InventoryItem(Registry.Get<ItemData>("item.thieves-toolkit"))));
            party.Clock.Advance(Crpg.Game.Exploration.TimeOfDay.MinutesUntilHour(party.Clock.Minutes, 2));
            return party;
        }

        private static int Thievery(PartyState party) => party.Members[0].Character.GetStatistic(Crime.ThieveryId).Modifier;

        [Test]
        public void Pickpocket_BeatsPerceptionDcPlus5_TakesThePurse_OncePerDay()
        {
            var party = Rogue();
            var dc = 14 + Stealth.PickpocketPocketBonus;
            var dice = new ScriptedDiceRoller(dc - Thievery(party), 1);
            var result = Crime.Pickpocket(party, party.Members[0], "person.a", Townsfolk, new int[0], false, Stealth, dice);
            Assert.IsTrue(result.Done);
            Assert.IsFalse(result.Caught);
            Assert.AreEqual(Stealth.PurseCopperMin, party.Purse.Copper);
            var again = Crime.Pickpocket(party, party.Members[0], "person.a", Townsfolk, new int[0], false, Stealth, new ScriptedDiceRoller(20));
            Assert.IsFalse(again.Done, "once a day");
            party.Clock.Advance(24 * 60);
            Assert.IsTrue(Crime.Pickpocket(party, party.Members[0], "person.a", Townsfolk, new int[0], false, Stealth, new ScriptedDiceRoller(20, 1)).Done, "the next day");
        }

        [Test]
        public void Pickpocket_FailingIsCaught_OnGuardFailsOutright_OnlookersCanSeeIt()
        {
            var party = Rogue();
            var dc = 14 + Stealth.PickpocketPocketBonus;
            var miss = Crime.Pickpocket(party, party.Members[0], "person.b", Townsfolk, new int[0], false, Stealth, new ScriptedDiceRoller(dc - Thievery(party) - 1));
            Assert.IsTrue(miss.Caught);
            Assert.IsFalse(miss.Done);
            Assert.IsTrue(Crime.Pickpocket(party, party.Members[0], "person.c", Townsfolk, new int[0], true, Stealth, new ScriptedDiceRoller(20)).Caught, "on guard: an automatic failure");
            var seen = Crime.Pickpocket(party, party.Members[0], "person.d", Townsfolk, new[] { 40 }, false, Stealth, new ScriptedDiceRoller(dc - Thievery(party), 1));
            Assert.IsTrue(seen.Done && seen.Caught, "lifted, but an onlooker with a higher DC saw it");
        }

        [Test]
        public void BreakIn_PicksTheDoorQuietly_ThenTheHomeIsOpenTonight()
        {
            Crime.Forget();
            var party = Rogue();
            const string homeId = "home.test";
            // Rolls: lock 20 (a critical success, 2 of 3), the household 1; lock 20, household 1.
            var dice = new ScriptedDiceRoller(20, 1, 20, 1);
            var first = Crime.BreakIn(party, party.Members[0], homeId, Townsfolk, Stealth, Exploration, dice);
            Assert.IsFalse(first.Done);
            Assert.IsFalse(first.Caught);
            var second = Crime.BreakIn(party, party.Members[0], homeId, Townsfolk, Stealth, Exploration, dice);
            Assert.IsTrue(second.Done, second.Text);
            Assert.IsTrue(Crime.BrokenInto(party, homeId));
            party.Clock.Advance(12 * 60);
            Assert.IsFalse(Crime.BrokenInto(party, homeId), "only that night");
        }

        [Test]
        public void BreakIn_AFumbleIsLoud_TheHouseholdWakes()
        {
            Crime.Forget();
            var party = Rogue();
            // A lock roll of 2 fails; the household rolls Perception 4 - 4 against the noise DC 10: a 10 wakes them.
            var result = Crime.BreakIn(party, party.Members[0], "home.loud", Townsfolk, Stealth, Exploration, new ScriptedDiceRoller(2, 10));
            Assert.IsTrue(result.Caught, result.Text);
            Assert.IsFalse(Crime.BrokenInto(party, "home.loud"));
        }

        [Test]
        public void TodaysCrimes_AreSaved()
        {
            var party = Rogue();
            party.Thefts.MarkDone(Crime.PickpocketKind, "person.e", 3);
            var copy = new TheftLedger();
            copy.Import(Newtonsoft.Json.JsonConvert.DeserializeObject<TheftState>(Newtonsoft.Json.JsonConvert.SerializeObject(party.Thefts.Export())));
            Assert.IsTrue(copy.DidToday(Crime.PickpocketKind, "person.e", 3));
            var old = new TheftLedger();
            old.Import(new TheftState { Done = null });
            Assert.IsEmpty(old.Done, "older saves have none");
        }
    }
}
