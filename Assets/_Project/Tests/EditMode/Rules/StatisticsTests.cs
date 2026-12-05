using System;
using System.Linq;
using Crpg.Rules.Creatures;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Rules
{
    public class StatisticsTests
    {
        // A generic test character; the numbers are arbitrary, not any real class or ancestry.
        private static Character MakeCharacter(int level, int str = 4, int dex = 2, int con = 2, int intel = 0, int wis = 1, int cha = 0)
        {
            return new Character("Test Hero", level, new AttributeSet(str, dex, con, intel, wis, cha), ancestryHitPoints: 8, classHitPoints: 10, keyAttribute: CoreAttribute.Strength);
        }

        [TestCase(ProficiencyRank.Untrained, 1, 0)]
        [TestCase(ProficiencyRank.Trained, 1, 3)]
        [TestCase(ProficiencyRank.Expert, 1, 5)]
        [TestCase(ProficiencyRank.Master, 1, 7)]
        [TestCase(ProficiencyRank.Legendary, 1, 9)]
        [TestCase(ProficiencyRank.Untrained, 20, 0)]
        [TestCase(ProficiencyRank.Trained, 20, 22)]
        [TestCase(ProficiencyRank.Expert, 20, 24)]
        [TestCase(ProficiencyRank.Master, 20, 26)]
        [TestCase(ProficiencyRank.Legendary, 20, 28)]
        public void ProficiencyBonus_ByRankAndLevel(ProficiencyRank rank, int level, int expected)
        {
            Assert.AreEqual(expected, Proficiency.Bonus(rank, level));
        }

        // Athletics uses Strength (+4 here), so the skill is 4 + proficiency bonus.
        [TestCase(1, ProficiencyRank.Untrained, 4)]
        [TestCase(1, ProficiencyRank.Trained, 7)]
        [TestCase(1, ProficiencyRank.Expert, 9)]
        [TestCase(1, ProficiencyRank.Master, 11)]
        [TestCase(1, ProficiencyRank.Legendary, 13)]
        [TestCase(20, ProficiencyRank.Untrained, 4)]
        [TestCase(20, ProficiencyRank.Trained, 26)]
        [TestCase(20, ProficiencyRank.Expert, 28)]
        [TestCase(20, ProficiencyRank.Master, 30)]
        [TestCase(20, ProficiencyRank.Legendary, 32)]
        public void SkillModifier_AtLevels1And20_ForEachRank(int level, ProficiencyRank rank, int expected)
        {
            var hero = MakeCharacter(level);
            var athletics = StandardStatistics.SkillId("athletics");
            hero.Proficiencies[athletics] = rank;

            Assert.AreEqual(expected, hero.GetStatistic(athletics).Modifier);
        }

        [Test]
        public void Untrained_AtLevel20_GetsNoLevelBonus()
        {
            var hero = MakeCharacter(20);

            var arcana = hero.GetStatistic(StandardStatistics.SkillId("arcana"));

            Assert.AreEqual(0, arcana.Modifier, "Intelligence +0 and untrained: no level added.");
        }

        [Test]
        public void PerceptionAndSaves_UseTheirAttributes()
        {
            var hero = MakeCharacter(5);
            hero.Proficiencies[StandardStatistics.Perception] = ProficiencyRank.Expert;
            hero.Proficiencies[StandardStatistics.Fortitude] = ProficiencyRank.Expert;
            hero.Proficiencies[StandardStatistics.Reflex] = ProficiencyRank.Trained;
            hero.Proficiencies[StandardStatistics.Will] = ProficiencyRank.Trained;

            Assert.AreEqual(1 + 9, hero.GetStatistic(StandardStatistics.Perception).Modifier);
            Assert.AreEqual(2 + 9, hero.GetStatistic(StandardStatistics.Fortitude).Modifier);
            Assert.AreEqual(2 + 7, hero.GetStatistic(StandardStatistics.Reflex).Modifier);
            Assert.AreEqual(1 + 7, hero.GetStatistic(StandardStatistics.Will).Modifier);
        }

        [Test]
        public void ArmorClass_CapsDexterity_AndAddsItemBonus()
        {
            var hero = MakeCharacter(1, dex: 4);
            hero.Proficiencies[ProficiencyKeys.MediumArmor] = ProficiencyRank.Trained;
            hero.Armor = new ArmorProfile("test medium armor", ProficiencyKeys.MediumArmor, dexterityCap: 1, itemBonus: 4);

            var ac = hero.ArmorClass();

            // 10 + Dex 1 (capped from 4) + trained 3 + item 4
            Assert.AreEqual(18, ac.Dc);
            Assert.IsTrue(ac.Tags.Contains(StatTags.DexterityBased));
        }

        [Test]
        public void ArmorClass_Unarmored_HasNoDexCap()
        {
            var hero = MakeCharacter(1, dex: 4);
            hero.Proficiencies[ProficiencyKeys.Unarmored] = ProficiencyRank.Trained;

            Assert.AreEqual(10 + 4 + 3, hero.ArmorClass().Dc);
        }

        [Test]
        public void ArmorClass_DexBelowCap_UsesActualDex()
        {
            var hero = MakeCharacter(1, dex: 1);
            hero.Proficiencies[ProficiencyKeys.LightArmor] = ProficiencyRank.Trained;
            hero.Armor = new ArmorProfile("test light armor", ProficiencyKeys.LightArmor, dexterityCap: 3, itemBonus: 1);

            Assert.AreEqual(10 + 1 + 3 + 1, hero.ArmorClass().Dc);
        }

        [Test]
        public void HitPoints_AtLevels1And20()
        {
            // ancestry 8 + (class 10 + Con 2) × level
            Assert.AreEqual(20, MakeCharacter(1).MaxHitPoints);
            Assert.AreEqual(248, MakeCharacter(20).MaxHitPoints);
        }

        [Test]
        public void ClassDc_AndSpellDc_AreTenPlusModifier()
        {
            var hero = MakeCharacter(1, intel: 4);
            hero.SpellcastingAttribute = CoreAttribute.Intelligence;
            hero.Proficiencies[StandardStatistics.ClassDc] = ProficiencyRank.Trained;
            hero.Proficiencies[ProficiencyKeys.Spellcasting] = ProficiencyRank.Trained;

            Assert.AreEqual(10 + 4 + 3, hero.GetStatistic(StandardStatistics.ClassDc).Dc, "Key attribute is Strength +4.");
            Assert.AreEqual(4 + 3, hero.GetStatistic(StandardStatistics.SpellAttack).Modifier);
            Assert.AreEqual(10 + 4 + 3, hero.GetStatistic(StandardStatistics.SpellDc).Dc);
            Assert.IsTrue(hero.GetStatistic(StandardStatistics.SpellDc).Tags.Contains(StatTags.IntelligenceBased));
        }

        [Test]
        public void SpellStatistic_WithoutSpellcasting_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => MakeCharacter(1).GetStatistic(StandardStatistics.SpellDc));
        }

        [Test]
        public void AttackRolls_UseStrengthMelee_DexterityRanged_AndFinesse()
        {
            var hero = MakeCharacter(1, str: 1, dex: 4);
            hero.Proficiencies[ProficiencyKeys.MartialWeapons] = ProficiencyRank.Trained;

            var melee = new WeaponProfile("test blade", ProficiencyKeys.MartialWeapons, itemBonus: 1);
            var finesse = new WeaponProfile("test rapier", ProficiencyKeys.MartialWeapons, isFinesse: true);
            var ranged = new WeaponProfile("test bow", ProficiencyKeys.MartialWeapons, isRanged: true);

            Assert.AreEqual(1 + 3 + 1, hero.AttackRoll(melee).Modifier);
            Assert.AreEqual(4 + 3, hero.AttackRoll(finesse).Modifier);
            Assert.AreEqual(4 + 3, hero.AttackRoll(ranged).Modifier);
            Assert.IsTrue(hero.AttackRoll(ranged).Tags.Contains(StatTags.RangedAttack));
        }

        [Test]
        public void LoreSkill_IsIntelligenceBased()
        {
            var hero = MakeCharacter(3, intel: 2);
            var lore = StandardStatistics.Lore("sailing");
            hero.Proficiencies[lore.Id] = ProficiencyRank.Trained;

            Assert.AreEqual(2 + 5, hero.GetStatistic(lore.Id).Modifier);
        }

        [TestCase(0)]
        [TestCase(21)]
        public void Character_RejectsLevelsOutside1To20(int level)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MakeCharacter(level));
            Assert.Throws<ArgumentOutOfRangeException>(() => MakeCharacter(1).SetLevel(level));
        }

        [TestCase(-1)]
        [TestCase(25)]
        [TestCase(30)]
        public void StatBlockCreature_AllowsAnyLevel(int level)
        {
            var creature = new StatBlockCreature("test creature", level, armorClass: 15, maxHitPoints: 9);

            Assert.AreEqual(level, creature.Level);
        }

        [Test]
        public void StatBlockCreature_UsesGivenNumbers()
        {
            var creature = new StatBlockCreature("test creature", 3, armorClass: 19, maxHitPoints: 45)
                .With(StandardStatistics.Perception, 9)
                .With(StandardStatistics.SkillId("stealth"), 10)
                .With(StatBlockCreature.AttributeKey(CoreAttribute.Strength), 4);
            var claw = new WeaponProfile("test claw", ProficiencyKeys.UnarmedAttacks, isAgile: true).WithFixedAttackBonus(12);

            Assert.AreEqual(19, creature.ArmorClass().Dc);
            Assert.AreEqual(45, creature.MaxHitPoints);
            Assert.AreEqual(9, creature.GetStatistic(StandardStatistics.Perception).Modifier);
            Assert.AreEqual(19, creature.GetStatistic(StandardStatistics.Perception).Dc);
            Assert.AreEqual(10, creature.GetStatistic(StandardStatistics.SkillId("stealth")).Modifier);
            Assert.AreEqual(4, creature.GetStatistic(StandardStatistics.SkillId("athletics")).Modifier, "Unlisted skill falls back to the attribute.");
            Assert.AreEqual(12, creature.AttackRoll(claw).Modifier);
        }
    }
}
