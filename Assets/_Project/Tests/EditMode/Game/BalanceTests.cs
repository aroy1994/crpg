using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Rules.Progression;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// T-9: the first release's XP budget. On the critical path the party reaches level 2 as the Upper Workings end
    /// (the main quest's "magister" stage) and level 3 as the Breach begins ("breach"); doing everything stays under
    /// level 4 (3000 XP), since the release's content stops at level 3.
    /// </summary>
    public class BalanceTests
    {
        private const string Quest = "quest.unwritten-door";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        /// <summary>Fights the story can't skip, by the party level the story expects there.</summary>
        private static readonly (string encounter, int partyLevel)[] CriticalFightsToLevel2 =
        {
            ("encounter.opening-rat", 1), ("encounter.opening-rat-tunnel", 1),
            ("encounter.mine-saboteurs", 1), ("encounter.mine-vermin-nest", 1), ("encounter.mine-wandering-vermin", 1),
        };

        private static readonly (string encounter, int partyLevel)[] CriticalFightsToLevel3 =
        {
            ("encounter.mine-flooded-gallery", 2), ("encounter.mine-banner-patrol", 2), ("encounter.mine-banner-hideout", 2),
        };

        /// <summary>Every other fight, at its most generous: the Breach's (all of them), the side and companion fights.</summary>
        private static readonly (string encounter, int partyLevel)[] OptionalFights =
        {
            ("encounter.breach-touched", 3), ("encounter.breach-wandering-touched", 3), ("encounter.breach-touched-horror", 3),
            ("encounter.breach-vigil-final", 3), ("encounter.s4-burnt-mill", 2), ("encounter.c1-harrow", 3), ("encounter.m7-wren", 3),
        };

        private static int FightXp(IEnumerable<(string encounter, int partyLevel)> fights) =>
            fights.Sum(f => Registry.Get<EncounterData>(f.encounter).Creatures
                .Sum(c => ExperienceRules.CreatureXp(Registry.Get<CreatureData>(c.CreatureId).Level, f.partyLevel) * c.Count));

        private static int StageXpThrough(string lastStage)
        {
            var stages = Registry.Get<QuestData>(Quest).Stages;
            var last = stages.FindIndex(s => s.Id == lastStage);
            return stages.Take(last + 1).Sum(s => s.Experience);
        }

        [Test]
        public void CriticalPath_ReachesLevel2_AsTheUpperWorkingsEnd()
        {
            var xp = FightXp(CriticalFightsToLevel2) + StageXpThrough("magister");
            Assert.That(xp, Is.InRange(ExperienceRules.PerLevel, ExperienceRules.PerLevel + 100), "level 2 at the magister stage");
            Assert.Less(FightXp(CriticalFightsToLevel2) + StageXpThrough("upper-workings"), ExperienceRules.PerLevel, "not before");
        }

        [Test]
        public void CriticalPath_ReachesLevel3_AsTheBreachBegins()
        {
            var xp = FightXp(CriticalFightsToLevel2) + FightXp(CriticalFightsToLevel3) + StageXpThrough("breach");
            Assert.That(xp, Is.InRange(2 * ExperienceRules.PerLevel, (2 * ExperienceRules.PerLevel) + 100));
            Assert.Less(FightXp(CriticalFightsToLevel2) + FightXp(CriticalFightsToLevel3) + StageXpThrough("deep-works"), 2 * ExperienceRules.PerLevel);
        }

        [Test]
        public void DoingEverything_StaysBelowLevel4()
        {
            var questXp = Registry.OfType<QuestData>().Where(q => !q.Id.StartsWith("quest.test-")).Sum(q => q.Rewards.Experience + q.Stages.Sum(s => s.Experience));
            var xp = FightXp(CriticalFightsToLevel2) + FightXp(CriticalFightsToLevel3) + FightXp(OptionalFights) + questXp;
            Assert.Less(xp, 3 * ExperienceRules.PerLevel, $"everything adds up to {xp} XP");
        }

        [Test]
        public void Shops_SellOnlyLevel0To3Items_ThatWork()
        {
            var merchants = Registry.OfType<MerchantData>().ToList();
            Assert.GreaterOrEqual(merchants.Count, 4, "Maren, the smith, the chapel stores and the alchemist");
            foreach (var item in merchants.SelectMany(m => m.Stock).Select(id => Registry.Get<ItemData>(ItemSpec.ItemId(id))))
            {
                Assert.That(item.Level, Is.InRange(0, 3), item.Id);
                Assert.Greater(item.PriceCopper, 0, item.Id);
                Assert.IsFalse(item.NeedsEngineSupport, item.Id + " needs engine support");
            }
        }

        [Test]
        public void StageXp_IsPaidOnce_WhenTheStageIsFirstReached()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.hero").Clone());
            var hero = party.MainCharacter;
            party.Quests.SetStage(Quest, "escape");
            Assert.AreEqual(60, hero.Experience);
            party.Quests.SetStage(Quest, "summoned");
            party.Quests.SetStage(Quest, "escape");
            Assert.AreEqual(100, hero.Experience, "going back to a stage pays nothing");
        }
    }
}
