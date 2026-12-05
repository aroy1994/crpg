using System;
using System.Linq;
using Crpg.Rules.Conditions;
using Crpg.Rules.Creatures;
using Crpg.Rules.Dice;
using Crpg.Rules.Items;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Rules
{
    /// <summary>Bulk, encumbrance, armor check penalty and fundamental runes (Player Core and GM Core numbers).</summary>
    public class ItemRulesTests
    {
        private static Character MakeCharacter(int level, int strength, int dexterity = 2)
        {
            var hero = new Character("Test Hero", level, new AttributeSet(strength, dexterity, 2, 0, 1, 0), 8, 10, CoreAttribute.Strength);
            hero.Proficiencies[StandardStatistics.SkillId("athletics")] = ProficiencyRank.Trained;
            hero.Proficiencies[StandardStatistics.SkillId("acrobatics")] = ProficiencyRank.Trained;
            hero.Proficiencies[StandardStatistics.SkillId("arcana")] = ProficiencyRank.Trained;
            hero.Proficiencies[ProficiencyKeys.HeavyArmor] = ProficiencyRank.Trained;
            foreach (var save in new[] { StandardStatistics.Fortitude, StandardStatistics.Reflex, StandardStatistics.Will })
            {
                hero.Proficiencies[save] = ProficiencyRank.Trained;
            }

            return hero;
        }

        private static int Skill(Creature c, string skill) => c.GetStatistic(StandardStatistics.SkillId(skill)).Modifier;

        // Full plate: AC +6, Dex cap 0, check penalty -3, Strength +4.
        private static ArmorProfile FullPlate(int potency = 0) => new ArmorProfile("full plate", ProficiencyKeys.HeavyArmor, 0, 6 + potency, -3, 4);

        [Test]
        public void Bulk_TenLightItemsMakeOneBulk_LeftoversDrop()
        {
            Assert.AreEqual(1, (Bulk.Light * 10).Whole);
            Assert.AreEqual(0, (Bulk.Light * 9).Whole);
            Assert.AreEqual(3, Bulk.Sum(new[] { Bulk.Of(2), Bulk.Light * 14, Bulk.Negligible }).Whole);
            Assert.AreEqual(Bulk.Light, Bulk.Parse("L"));
            Assert.AreEqual(Bulk.Negligible, Bulk.Parse("-"));
            Assert.AreEqual(Bulk.Of(4), Bulk.Parse("4"));
            Assert.Throws<FormatException>(() => Bulk.Parse("heavy"));
        }

        [Test]
        public void Coins_ThousandMakeOneBulk()
        {
            Assert.AreEqual(0, BulkRules.Coins(999).Whole);
            Assert.AreEqual(1, BulkRules.Coins(1000).Whole);
            Assert.AreEqual(2, BulkRules.Coins(2999).Whole);
        }

        [Test]
        public void CarriedArmor_WeighsOneMore_LightArmorBecomesOne()
        {
            Assert.AreEqual(5, BulkRules.CarriedArmor(Bulk.Of(4)).Whole);
            Assert.AreEqual(1, BulkRules.CarriedArmor(Bulk.Light).Whole);
        }

        [TestCase(4, 9, 14)]
        [TestCase(0, 5, 10)]
        [TestCase(-1, 4, 9)]
        public void Limits_AreFiveAndTenPlusStrength(int str, int encumbered, int maximum)
        {
            Assert.AreEqual(encumbered, BulkRules.EncumberedLimit(str));
            Assert.AreEqual(maximum, BulkRules.MaximumLimit(str));
        }

        [Test]
        public void Level_ExceedingMeansMoreThanTheLimit()
        {
            Assert.AreEqual(EncumbranceLevel.Unencumbered, BulkRules.Level(Bulk.Of(9), 4));
            Assert.AreEqual(EncumbranceLevel.Encumbered, BulkRules.Level(Bulk.Of(10), 4));
            Assert.AreEqual(EncumbranceLevel.Encumbered, BulkRules.Level(Bulk.Of(14), 4));
            Assert.AreEqual(EncumbranceLevel.OverMaximum, BulkRules.Level(Bulk.Of(15), 4));
            Assert.AreEqual(EncumbranceLevel.Unencumbered, BulkRules.Level(Bulk.Of(11), 4, bonus: 2), "Hefty Hauler raises both limits by 2.");
        }

        [TestCase(1)]
        [TestCase(20)]
        public void Encumbered_IsClumsyOneAndTenFeetSlower(int level)
        {
            var hero = MakeCharacter(level, 0);
            hero.Speed = 25;
            var reflex = hero.GetStatistic(StandardStatistics.Reflex).Modifier;

            Assert.AreEqual(EncumbranceLevel.Encumbered, hero.UpdateEncumbrance(Bulk.Of(6)));
            Assert.IsTrue(hero.Conditions.Has(ConditionCatalog.Encumbered));
            Assert.AreEqual(15, hero.Speed);
            Assert.AreEqual(25, hero.BaseSpeed);
            Assert.AreEqual(reflex - 1, hero.GetStatistic(StandardStatistics.Reflex).Modifier, "clumsy 1: -1 status to Dex-based");

            Assert.AreEqual(EncumbranceLevel.Unencumbered, hero.UpdateEncumbrance(Bulk.Of(5)));
            Assert.AreEqual(25, hero.Speed);
            Assert.AreEqual(reflex, hero.GetStatistic(StandardStatistics.Reflex).Modifier);
        }

        [Test]
        public void SpeedPenalty_CantGoBelowFiveFeet()
        {
            var hero = MakeCharacter(1, 0);
            hero.Speed = 10;
            hero.UpdateEncumbrance(Bulk.Of(8));
            Assert.AreEqual(5, hero.Speed);
        }

        [TestCase(1)]
        [TestCase(20)]
        public void ArmorCheckPenalty_HitsStrAndDexSkills_UnlessStrongEnough(int level)
        {
            var weak = MakeCharacter(level, 3);
            var athletics = Skill(weak, "athletics");
            var acrobatics = Skill(weak, "acrobatics");
            var arcana = Skill(weak, "arcana");
            var reflex = weak.GetStatistic(StandardStatistics.Reflex).Modifier;

            weak.Armor = FullPlate();

            Assert.AreEqual(athletics - 3, Skill(weak, "athletics"));
            Assert.AreEqual(acrobatics - 3, Skill(weak, "acrobatics"));
            Assert.AreEqual(arcana, Skill(weak, "arcana"), "Int skills aren't affected.");
            Assert.AreEqual(reflex, weak.GetStatistic(StandardStatistics.Reflex).Modifier, "Saves aren't skills.");

            var strong = MakeCharacter(level, 4);
            var strongAthletics = Skill(strong, "athletics");
            strong.Armor = FullPlate();
            Assert.AreEqual(strongAthletics, Skill(strong, "athletics"), "Strength +4 meets full plate's requirement.");
        }

        [TestCase(0, "1d8")]
        [TestCase(1, "2d8")]
        [TestCase(2, "3d8")]
        [TestCase(3, "4d8")]
        public void Striking_AddsWeaponDamageDice(int striking, string expected)
        {
            Assert.AreEqual(DiceExpression.Parse(expected).ToString(), FundamentalRunes.WeaponDamageDice(DiceExpression.Parse("1d8"), striking).ToString());
        }

        [Test]
        public void Runes_OutOfRange_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => FundamentalRunes.WeaponDamageDice(DiceExpression.Parse("1d8"), 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => FundamentalRunes.PropertyRuneSlots(4));
            Assert.Throws<ArgumentOutOfRangeException>(() => FundamentalRunes.ResilientModifier("x", -1));
        }

        [TestCase(1)]
        [TestCase(20)]
        public void Potency_RaisesAcAndAttack_ResilientRaisesSaves(int level)
        {
            var hero = MakeCharacter(level, 4);
            hero.Armor = FullPlate();
            var ac = hero.ArmorClass().Dc;
            var will = hero.GetStatistic(StandardStatistics.Will).Modifier;

            hero.Armor = FullPlate(potency: 3);
            hero.ConstantModifiers.Add(FundamentalRunes.ResilientModifier("resilient", 3));

            Assert.AreEqual(ac + 3, hero.ArmorClass().Dc);
            Assert.AreEqual(will + 3, hero.GetStatistic(StandardStatistics.Will).Modifier);

            var plain = new WeaponProfile("sword", ProficiencyKeys.MartialWeapons);
            var magic = new WeaponProfile("sword +2", ProficiencyKeys.MartialWeapons, itemBonus: 2);
            Assert.AreEqual(hero.AttackRoll(plain).Modifier + 2, hero.AttackRoll(magic).Modifier);
        }

        [Test]
        public void ResilientIsItemBonus_DoesntStackWithAnotherItemBonus()
        {
            var hero = MakeCharacter(1, 0);
            var will = hero.GetStatistic(StandardStatistics.Will).Modifier;
            hero.ConstantModifiers.Add(FundamentalRunes.ResilientModifier("resilient", 1));
            hero.ConstantModifiers.Add(new Modifier("charm", 2, ModifierType.Item, new[] { StatTags.Will }));
            Assert.AreEqual(will + 2, hero.GetStatistic(StandardStatistics.Will).Modifier);
        }
    }
}
