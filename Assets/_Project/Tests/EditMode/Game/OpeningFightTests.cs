using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Ai;
using Crpg.Game.Movement;
using Crpg.Rules.Dice;
using Crpg.Rules.Encounters;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// PT-1 (owner playtest of 0.1.9): the opening's lone-hero rat fights killed the hero too often. They now use a weak
    /// giant rat; a level-1 Quick Start hero of each first-release class, fighting it alone with the simple AI, should
    /// win nearly every time.
    /// </summary>
    public class OpeningFightTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        public static readonly string[] Heroes = { "build.quickstart-fighter", "build.quickstart-rogue", "build.quickstart-cleric", "build.quickstart-sorcerer" };

        [Test]
        public void TheOpeningRats_AreWeak_AndLowThreat()
        {
            foreach (var id in new[] { "encounter.opening-rat", "encounter.opening-rat-tunnel" })
            {
                var encounter = Registry.Get<EncounterData>(id);
                Assert.AreEqual("low", encounter.Threat, id);
                Assert.IsTrue(encounter.Creatures.All(c => c.Adjustment == EncounterCreatureData.Weak), id);
            }
        }

        [TestCaseSource(nameof(Heroes))]
        public void ALoneLevel1Hero_BeatsTheWeakRat_NearlyAlways(string buildId)
        {
            var rat = CreatureAdjuster.Adjusted(Registry.Get<CreatureData>("creature.giant-rat"), Adjustment.Weak);
            var wins = 0;
            for (var seed = 1; seed <= 20; seed++)
            {
                var build = Registry.Get<BuildData>(buildId).Clone();
                wins += NewClassTests.FightRat(build, rat, buildId.GetHashCode() + seed, new List<string>()).Won ? 1 : 0;
            }

            Assert.GreaterOrEqual(wins, 18, $"{buildId} won {wins} of 20");
        }
    }
}
