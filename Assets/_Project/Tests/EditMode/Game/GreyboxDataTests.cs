using System;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Encounters;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>M8a: the Silverdell and mine data: encounter threats match their XP at the planned level, and the area rules.</summary>
    public class GreyboxDataTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static readonly string[] MineEncounters =
        {
            "encounter.mine-vermin-nest", "encounter.mine-saboteurs", "encounter.mine-wandering-vermin",
            "encounter.mine-flooded-gallery", "encounter.mine-banner-hideout", "encounter.mine-banner-patrol",
            "encounter.breach-touched", "encounter.breach-vigil-final", "encounter.breach-wandering-touched", "encounter.breach-touched-horror",
        };

        [TestCaseSource(nameof(MineEncounters))]
        public void MineEncounters_AreFixed_AndTheirThreatMatchesTheirXp(string id)
        {
            var encounter = Registry.Get<EncounterData>(id);
            Assert.AreEqual("fixed", encounter.LevelType);
            Assert.AreEqual(encounter.MinLevel, encounter.MaxLevel);
            Assert.That(encounter.MinLevel, Is.InRange(1, 3));
            var xp = encounter.Creatures.Sum(c => c.Count * EncounterBudget.CreatureCost(Registry.Get<CreatureData>(c.CreatureId).Level, encounter.MinLevel));
            var threat = (Threat)Enum.Parse(typeof(Threat), encounter.Threat, true);
            Assert.AreEqual(threat, EncounterBudget.ThreatOf(xp, 4), $"{id}: {xp} XP at level {encounter.MinLevel}");
        }

        [Test]
        public void OnlyTheFinalEncounter_IsSevere()
        {
            var severe = MineEncounters.Where(id => Registry.Get<EncounterData>(id).Threat == "severe").ToList();
            // T-6: the Vigil's wardens (reason with them or fight) and the final fight are severe.
            CollectionAssert.AreEquivalent(new[] { "encounter.breach-touched-horror", "encounter.breach-vigil-final" }, severe);
        }

        [Test]
        public void Areas_TownRestsOnlyAtTheLuckyStrike_TheMineIsDarkAndGetsRiskierDeeper()
        {
            var town = new[] { "area.silverdell-old-dell", "area.silverdell-diggings", "area.silverdell-outskirts" };
            Assert.IsTrue(town.All(id => !Registry.Get<AreaData>(id).RestAllowed));
            Assert.IsTrue(Registry.Get<AreaData>("area.lucky-strike").RestAllowed);
            Assert.IsTrue(Registry.Get<AreaData>("area.lucky-strike").Town);
            var camp = Registry.Get<AreaData>("area.grey-company-camp");
            Assert.IsTrue(camp.RestAllowed, "B-1: the camp is a rest spot");
            Assert.AreEqual(0f, camp.RestInterruptChance, "the Company keeps watch");

            var mine = new[] { "area.mine-upper-workings", "area.mine-deep-works", "area.mine-breach" }.Select(id => Registry.Get<AreaData>(id)).ToList();
            Assert.IsTrue(mine.All(a => a.Light == "darkness" && a.RestAllowed && a.InterruptEncounters.Count == 1));
            Assert.Less(mine[0].RestInterruptChance, mine[1].RestInterruptChance);
            Assert.Less(mine[1].RestInterruptChance, mine[2].RestInterruptChance);
        }

        [Test]
        public void TheKeyPeople_HaveStandingData_WithNoStartingStanding()
        {
            foreach (var id in new[]
            {
                "individual.elinor-thorne", "individual.brunna-ironvein", "individual.osric-penn", "individual.garrick-vane",
                "individual.father-tobin", "individual.captain-hale", "individual.matthias-rook",
            })
            {
                Assert.AreEqual(0, Registry.Get<IndividualData>(id).StartingStanding, id);
            }

            Assert.IsNotNull(Registry.Get<CompanionData>("companion.aurelian-vance"));
        }
    }
}
