using System;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Crpg.Game.Travel;
using Crpg.Rules.Exploration;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>EE-1: free travel between visited areas: the pace, which areas can be picked and why not, the time on the road, and saves.</summary>
    public class TravelTests
    {
        private const string OldDell = "area.silverdell-old-dell";
        private const string Diggings = "area.silverdell-diggings";
        private const string Chapel = "area.chapel-st-wendel";
        private const string Upper = "area.mine-upper-workings";
        private const string Deep = "area.mine-deep-works";
        private const string Breach = "area.mine-breach";
        private const string Mill = "area.burnt-mill";
        private const string Approach = "area.deepdelve-approach";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static TravelPlanner Planner => new TravelPlanner(Registry);

        private static AreaData Area(string id) => Registry.Get<AreaData>(id);

        private static PartyState Hero()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.hero").Clone());
            return party;
        }

        // ---- The pace (Player Core travel speed table: a tenth of the Speed in miles an hour) ----

        [TestCase(10, 1.0)]
        [TestCase(25, 2.5)]
        [TestCase(30, 3.0)]
        [TestCase(60, 6.0)]
        public void MilesPerHour_IsATenthOfTheSpeed(int speed, double mph)
        {
            Assert.AreEqual(mph, TravelSpeed.MilesPerHour(speed), 1e-9);
        }

        [Test]
        public void Minutes_ForTwentyMilesAtTwentyFiveFeet_IsAnEightHourDay()
        {
            Assert.AreEqual(8 * 60, TravelSpeed.Minutes(20, 25));
            Assert.AreEqual(0, TravelSpeed.Minutes(0, 25));
            Assert.AreEqual(1, TravelSpeed.Minutes(0.01, 25), "rounded up");
            Assert.Throws<ArgumentOutOfRangeException>(() => TravelSpeed.Minutes(1, 0));
        }

        // ---- The data ----

        [Test]
        public void EveryTravelArea_StandsOnAnAtlasPlace_AndEveryDestinationHasASpawn()
        {
            var planner = Planner;
            var areas = planner.TravelAreas.ToList();
            Assert.GreaterOrEqual(areas.Count, 10);
            foreach (var area in areas)
            {
                Assert.IsNotNull(planner.PlaceOf(area), area.Id + " stands on a place of the atlas");
                if (area.Travel.Destination && !area.Travel.Closed)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(area.Travel.Spawn), area.Id);
                }
            }

            CollectionAssert.IsSubsetOf(new[] { OldDell, Diggings, Chapel, Upper, Deep, Breach, Mill }, planner.Destinations.Select(a => a.Id).ToList());
        }

        [Test]
        public void ThePrologue_IsClosedForGood_InData()
        {
            var party = Hero();
            party.VisitedAreas.Add(Approach);
            var option = Planner.Option(Area(Approach), party, OldDell);
            Assert.AreEqual(TravelState.Closed, option.State);
            Assert.IsFalse(option.CanGo);
            Assert.IsNotEmpty(option.Reason);
        }

        // ---- Visited, open, locked ----

        [Test]
        public void AnAreaNotVisited_CantBePicked_AndSaysWhy()
        {
            var option = Planner.Option(Area(Chapel), Hero(), OldDell);
            Assert.AreEqual(TravelState.NotVisited, option.State);
            Assert.AreEqual(TravelPlanner.NotVisitedReason, option.Reason);
        }

        [Test]
        public void AVisitedArea_CanBePicked_AndWhereThePartyStandsIsHere()
        {
            var party = Hero();
            party.VisitedAreas.Add(Chapel);
            party.VisitedAreas.Add(OldDell);
            Assert.AreEqual(TravelState.Open, Planner.Option(Area(Chapel), party, OldDell).State);
            Assert.AreEqual(TravelState.Here, Planner.Option(Area(OldDell), party, OldDell).State);
        }

        [Test]
        public void AVisitedArea_TheStoryHasntOpened_IsLockedWithItsReason_UntilTheFlagIsSet()
        {
            var party = Hero();
            party.VisitedAreas.Add(Deep);
            var locked = Planner.Option(Area(Deep), party, OldDell);
            Assert.AreEqual(TravelState.NotOpen, locked.State);
            Assert.AreEqual(Area(Deep).Travel.OpenReason, locked.Reason);

            party.Flags.Set(Area(Deep).Travel.OpenFlag, true);
            Assert.AreEqual(TravelState.Open, Planner.Option(Area(Deep), party, OldDell).State);
        }

        [Test]
        public void UnlockAll_OpensEveryArea_ForTesting_ButNotThePrologue()
        {
            var options = Planner.Options(Hero(), OldDell, unlockAll: true);
            Assert.IsTrue(options.Where(o => o.Area.Id != OldDell && !o.Area.Travel.Closed).All(o => o.CanGo));
            Assert.AreEqual(TravelState.Closed, options.Single(o => o.Area.Id == Approach).State);
        }

        // ---- The time on the road ----

        [Test]
        public void TheRoadToTheBurntMill_TakesTheMilesAtTheWalkingPace()
        {
            var planner = Planner;
            var miles = planner.Miles(Area(OldDell), Area(Mill));
            Assert.That(miles, Is.InRange(2.0, 6.0), "the Burnt Mill is a few miles down the Ravensmoor road");
            var minutes = planner.Minutes(Area(OldDell), Area(Mill), 25);
            Assert.AreEqual(0, minutes % TravelPlanner.RoundTo);
            Assert.That(minutes, Is.InRange(TravelSpeed.Minutes(miles, 25), TravelSpeed.Minutes(miles, 25) + TravelPlanner.RoundTo));
            Assert.Greater(planner.Minutes(Area(OldDell), Area(Mill), 20), minutes, "a slower party takes longer");
        }

        [Test]
        public void InsideTheMine_OnlyTheDepthCounts_AndNothingIsUnderTheMinimum()
        {
            var planner = Planner;
            var upper = Area(Upper);
            var breach = Area(Breach);
            Assert.AreEqual(breach.Travel.DepthMinutes - upper.Travel.DepthMinutes, planner.Minutes(upper, breach, 25));
            Assert.AreEqual(TravelPlanner.MinimumMinutes, planner.Minutes(Area(OldDell), Area(Chapel), 25), "next door still takes the minimum");
            Assert.AreEqual(0, planner.Minutes(upper, upper, 25));
            Assert.Greater(planner.Minutes(Area(OldDell), breach, 25), planner.Minutes(Area(OldDell), upper, 25), "deeper is further");
        }

        [Test]
        public void ThePartyTravels_AtItsSlowestMembersSpeed()
        {
            var party = Hero();
            Assert.AreEqual(party.Members.Min(m => m.Character.Speed), TravelPlanner.PartySpeed(party));
            Assert.AreEqual(TravelPlanner.DefaultSpeed, TravelPlanner.PartySpeed(null));
        }

        // ---- Saves ----

        private static JObject Write(PartyState party) =>
            SaveWriter.Write(party, new LootPile(), new SaveHeader { Name = "travel" }, new SceneState(), "test");

        [Test]
        public void VisitedAreas_SurviveASaveAndLoad()
        {
            var party = Hero();
            party.VisitedAreas.Add(Chapel);
            party.VisitedAreas.Add(Mill);
            var loaded = SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(Write(party))), Registry);
            Assert.IsEmpty(loaded.Missing);
            CollectionAssert.AreEquivalent(new[] { Chapel, Mill }, loaded.Party.VisitedAreas);
        }

        [Test]
        public void ASaveFromBeforeTravel_CountsTheAreasItsFlagsShow_WithoutAVersionBump()
        {
            var party = Hero();
            party.Flags.Set("flag.m1-woke", true);
            party.Flags.Set("flag.m2-entered-mine", true);
            var save = Write(party);
            var section = save.Properties().Single(p => string.Equals(p.Name, "visitedAreas", StringComparison.OrdinalIgnoreCase));
            section.Remove();

            var loaded = SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(save)), Registry).Party;
            CollectionAssert.IsSubsetOf(new[] { Chapel, OldDell, Diggings, Upper }, loaded.VisitedAreas);
            CollectionAssert.DoesNotContain(loaded.VisitedAreas, Mill);
            CollectionAssert.DoesNotContain(loaded.VisitedAreas, Breach);
            Assert.AreEqual(SaveMigrations.CurrentVersion, (int)save["saveVersion"]);
        }

        [Test]
        public void TheV1Fixture_LoadsWithItsVisitedAreasFromItsFlags()
        {
            var fixture = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Tests", "EditMode", "Fixtures", "save-v1.json");
            var old = SaveReader.Read(SaveFormat.Parse(File.ReadAllText(fixture)), Registry);
            Assert.IsEmpty(old.Missing);
            var expected = Registry.OfType<AreaData>()
                .Where(a => a.Travel != null && a.Travel.VisitedFlags.Any(f => old.Party.Flags.IsDeclared(f) && old.Party.Flags.GetBool(f)))
                .Select(a => a.Id).ToList();
            CollectionAssert.AreEquivalent(expected, old.Party.VisitedAreas);
        }

        [Test]
        public void ASaveWithNothingVisited_StaysEmpty_RatherThanBeingMigrated()
        {
            var party = Hero();
            party.Flags.Set("flag.m1-woke", true);
            var loaded = SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(Write(party))), Registry).Party;
            Assert.IsEmpty(loaded.VisitedAreas, "an empty list in today's format means none, not an old save");
        }
    }
}
