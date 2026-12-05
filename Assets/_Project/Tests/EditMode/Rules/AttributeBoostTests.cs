using System;
using Crpg.Rules.Creatures;
using Crpg.Rules.Progression;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Rules
{
    public class AttributeBoostTests
    {
        private static readonly string Athletics = StandardStatistics.SkillId("athletics");

        [Test]
        public void Boost_BelowFour_AddsOne()
        {
            var attributes = new AttributeSet(3, 0, 0, 0, 0, 0);

            attributes.Boost(CoreAttribute.Strength);

            Assert.AreEqual(4, attributes[CoreAttribute.Strength]);
        }

        [Test]
        public void Boost_AtFourOrMore_TakesTwoToAddOne()
        {
            var attributes = new AttributeSet(4, 0, 0, 0, 0, 0);

            attributes.Boost(CoreAttribute.Strength);
            Assert.AreEqual(4, attributes[CoreAttribute.Strength]);
            Assert.IsTrue(attributes.HasPartialBoost(CoreAttribute.Strength));

            attributes.Boost(CoreAttribute.Strength);
            Assert.AreEqual(5, attributes[CoreAttribute.Strength]);
            Assert.IsFalse(attributes.HasPartialBoost(CoreAttribute.Strength));
        }

        [Test]
        public void Flaw_SubtractsOne()
        {
            var attributes = AttributeSet.Zero();

            attributes.Flaw(CoreAttribute.Charisma);

            Assert.AreEqual(-1, attributes[CoreAttribute.Charisma]);
        }

        private static Character LevelFourWithBoostsAtFive()
        {
            var hero = new Character("Boosted", 4, new AttributeSet(4, 2, 1, 0, 1, 0), 8, 10, CoreAttribute.Strength);
            hero.SetProgression(new ClassProgression("class.test", new[]
            {
                new LevelGains(5, attributeBoosts: 4, skillIncreases: 1),
                new LevelGains(7, skillIncreases: 2),
                new LevelGains(20, attributeBoosts: 4),
            }));
            return hero;
        }

        [Test]
        public void LevelFive_GivesFourBoosts_ToDifferentAttributes()
        {
            var hero = LevelFourWithBoostsAtFive();
            hero.GainLevel();
            Assert.AreEqual(4, hero.PendingAttributeBoosts);
            var maxHitPointsBefore = hero.MaxHitPoints;

            Assert.Throws<ArgumentException>(() => hero.ApplyAttributeBoosts(CoreAttribute.Strength, CoreAttribute.Strength));
            hero.ApplyAttributeBoosts(CoreAttribute.Strength, CoreAttribute.Dexterity, CoreAttribute.Constitution, CoreAttribute.Wisdom);

            Assert.AreEqual(0, hero.PendingAttributeBoosts);
            Assert.AreEqual(4, hero.Attributes[CoreAttribute.Strength], "+4 only gets a partial boost.");
            Assert.AreEqual(3, hero.Attributes[CoreAttribute.Dexterity]);
            Assert.AreEqual(maxHitPointsBefore + 5, hero.MaxHitPoints, "Constitution +1 adds 1 HP per level, back to level 1.");
            Assert.Throws<InvalidOperationException>(() => hero.ApplyAttributeBoosts(CoreAttribute.Charisma));
        }

        [Test]
        public void SkillIncreases_RaiseOneRank_WithLevelLimits()
        {
            var hero = LevelFourWithBoostsAtFive();
            hero.GainLevel();

            Assert.AreEqual(ProficiencyRank.Trained, hero.IncreaseSkill(Athletics));
            Assert.Throws<InvalidOperationException>(() => hero.IncreaseSkill(Athletics), "None left.");

            hero.GainLevel();
            hero.GainLevel();
            Assert.AreEqual(2, hero.PendingSkillIncreases);
            Assert.AreEqual(ProficiencyRank.Expert, hero.IncreaseSkill(Athletics));
            Assert.AreEqual(ProficiencyRank.Master, hero.IncreaseSkill(Athletics), "Master is allowed from level 7.");
            Assert.Throws<ArgumentException>(() => hero.IncreaseSkill("perception"));
        }

        [Test]
        public void SkillIncrease_ToMaster_RefusedBeforeLevelSeven()
        {
            var hero = new Character("Early", 5, AttributeSet.Zero(), 8, 8, CoreAttribute.Strength);
            hero.SetProgression(new ClassProgression("class.test", new[] { new LevelGains(5, skillIncreases: 1) }));
            hero.Proficiencies.RaiseTo(Athletics, ProficiencyRank.Expert);

            Assert.Throws<InvalidOperationException>(() => hero.IncreaseSkill(Athletics));
        }

        [Test]
        public void Level20_BoostsStillApply()
        {
            var hero = new Character("Top", 19, new AttributeSet(5, 0, 0, 0, 0, 0), 8, 10, CoreAttribute.Strength);
            hero.SetProgression(new ClassProgression("class.test", new[] { new LevelGains(20, attributeBoosts: 4) }));
            hero.GainLevel();

            hero.ApplyAttributeBoosts(CoreAttribute.Strength, CoreAttribute.Dexterity, CoreAttribute.Constitution, CoreAttribute.Intelligence);

            Assert.AreEqual(5, hero.Attributes[CoreAttribute.Strength]);
            Assert.IsTrue(hero.Attributes.HasPartialBoost(CoreAttribute.Strength));
            Assert.AreEqual(1, hero.Attributes[CoreAttribute.Intelligence]);
        }
    }
}
