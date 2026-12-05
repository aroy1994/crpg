using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Creatures;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Data
{
    /// <summary>The 4-3d feat list: counts, shape, and the effects the engine applies by itself.</summary>
    public class FeatContentTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static List<FeatData> Feats => Registry.OfType<FeatData>().ToList();

        private static Character Fighter(int level)
        {
            var hero = new Character("Test", 1, AttributeSet.Zero(), 8, 10, CoreAttribute.Strength) { Speed = 25 };
            hero.SetLevel(level);
            return hero;
        }

        [Test]
        public void EveryClassAndTypeHasItsFeats()
        {
            Assert.GreaterOrEqual(Feats.Count, 500);
            foreach (var trait in new[] { "trait.fighter", "trait.rogue", "trait.cleric", "trait.sorcerer", "trait.wizard" })
            {
                var levels = Feats.Where(f => f.FeatType == FeatType.Class && f.Traits.Contains(trait)).Select(f => f.Level).ToList();
                Assert.Greater(levels.Count, 30, trait);
                Assert.LessOrEqual(levels.Min(), 2, $"{trait} has early feats");
                Assert.AreEqual(20, levels.Max(), $"{trait} reaches 20th level");
            }

            foreach (var trait in new[] { "trait.human", "trait.dwarf", "trait.elf", "trait.halfling", "trait.half-elf", "trait.half-orc" })
            {
                Assert.IsTrue(Feats.Any(f => f.FeatType == FeatType.Ancestry && f.Traits.Contains(trait)), trait);
            }

            Assert.Greater(Feats.Count(f => f.FeatType == FeatType.Skill), 100);
            Assert.Greater(Feats.Count(f => f.FeatType == FeatType.General), 15);
        }

        [Test]
        public void NoDedicationsYet_AndAncestryFeatsStopAt17()
        {
            Assert.IsFalse(Feats.Any(f => f.Traits.Contains("trait.dedication") || f.Traits.Contains("trait.archetype")));
            Assert.LessOrEqual(Feats.Where(f => f.FeatType == FeatType.Ancestry).Max(f => f.Level), 17);
        }

        [Test]
        public void EarlierStubsKeepTheirIds()
        {
            Assert.AreEqual("Vicious Swing", Registry.Get<FeatData>("feat.power-attack").Name);
            foreach (var id in new[] { "feat.assurance", "feat.shield-block", "feat.domain-initiate", "feat.pickpocket", "feat.student-of-the-canon" })
            {
                Assert.IsTrue(Registry.TryGet<FeatData>(id, out _), id);
            }
        }

        [Test]
        public void PrerequisitesAreStructured()
        {
            var sharedFeat = Registry.Get<FeatData>("feat.shield-warden");
            Assert.AreEqual("feat.shield-block", sharedFeat.Prerequisites.Single().Feat);

            var battleMedicine = Registry.Get<FeatData>("feat.battle-medicine");
            Assert.AreEqual("skill.medicine", battleMedicine.Prerequisites.Single().Proficiency);
            Assert.AreEqual(ProficiencyRank.Trained, battleMedicine.Prerequisites.Single().Rank);
        }

        [Test]
        public void Toughness_AddsOneHpPerLevel_AtLevel1And20()
        {
            var toughness = Registry.Get<FeatData>("feat.toughness");

            var level1 = Fighter(1);
            var before1 = level1.MaxHitPoints;
            FeatEffects.Apply(level1, toughness);
            Assert.AreEqual(before1 + 1, level1.MaxHitPoints);

            var level20 = Fighter(20);
            var before20 = level20.MaxHitPoints;
            FeatEffects.Apply(level20, toughness);
            Assert.AreEqual(before20 + 20, level20.MaxHitPoints);
        }

        [Test]
        public void Fleet_AddsFiveFeetOfSpeed()
        {
            var hero = Fighter(1);
            FeatEffects.Apply(hero, Registry.Get<FeatData>("feat.fleet"));
            Assert.AreEqual(30, hero.Speed);
        }

        [Test]
        public void LoreFeat_TrainsItsSkills()
        {
            var hero = Fighter(1);
            FeatEffects.Apply(hero, Registry.Get<FeatData>("feat.elven-lore"));
            Assert.AreEqual(ProficiencyRank.Trained, hero.Proficiencies["skill.arcana"]);
            Assert.AreEqual(ProficiencyRank.Trained, hero.Proficiencies["skill.nature"]);
        }

        [Test]
        public void ModifierEffect_ReachesAStatisticByItsId()
        {
            var hero = Fighter(20);
            var feat = new FeatData
            {
                Name = "Test Feat",
                Effects = { new FeatEffect { Type = FeatEffectType.Modifier, Value = 2, BonusType = ModifierTypeName.Circumstance, Targets = { StandardStatistics.Will } } },
            };
            var before = hero.GetStatistic(StandardStatistics.Will).Modifier;
            var reflex = hero.GetStatistic(StandardStatistics.Reflex).Modifier;

            FeatEffects.Apply(hero, feat);

            Assert.AreEqual(before + 2, hero.GetStatistic(StandardStatistics.Will).Modifier);
            Assert.AreEqual(reflex, hero.GetStatistic(StandardStatistics.Reflex).Modifier);
        }

        [Test]
        public void Prerequisite_NeedsExactlyOneKind()
        {
            Assert.IsEmpty(new FeatPrerequisite { Feat = "feat.x" }.Problems());
            Assert.IsNotEmpty(new FeatPrerequisite().Problems());
            Assert.IsNotEmpty(new FeatPrerequisite { Feat = "feat.x", Text = "and more" }.Problems());
            Assert.IsNotEmpty(new FeatPrerequisite { Proficiency = "skill.athletics" }.Problems(), "a proficiency needs a rank");
        }
    }
}
