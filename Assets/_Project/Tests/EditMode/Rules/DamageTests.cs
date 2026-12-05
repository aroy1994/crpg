using System.Linq;
using Crpg.Rules.Conditions;
using Crpg.Rules.Creatures;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Rules
{
    public class DamageTests
    {
        // Level 1: 8 + (10 + 2) = 20 max HP.
        private static Character MakeCharacter(int level = 1)
        {
            return new Character("Test Hero", level, new AttributeSet(4, 2, 2, 0, 1, 0), 8, 10, CoreAttribute.Strength);
        }

        private static DamageRollResult Roll(string dice, string type, bool critical, params int[] rolls)
        {
            return new DamageRoll(DiceExpression.Parse(dice), type).Roll(new ScriptedDiceRoller(rolls), critical);
        }

        [Test]
        public void CriticalHit_DoublesTheTotal()
        {
            var normal = Roll("2d6+4", DamageTypes.Slashing, false, 3, 5);
            var critical = Roll("2d6+4", DamageTypes.Slashing, true, 3, 5);

            Assert.AreEqual(12, normal.Total);
            Assert.AreEqual(24, critical.Total);
        }

        [Test]
        public void CriticalHit_DoublesModifiersAndEveryPart()
        {
            var roll = new DamageRoll(
                new[] { new DamagePart(DiceExpression.Parse("1d8"), DamageTypes.Slashing), new DamagePart(DiceExpression.Parse("1d6"), DamageTypes.Fire) },
                new[] { new Modifier("Strength", 3, ModifierType.Base) });

            var result = roll.Roll(new ScriptedDiceRoller(5, 2), critical: true);

            Assert.AreEqual(16, result.Amounts.Single(a => a.Type == DamageTypes.Slashing).Amount, "(5 + 3) x 2");
            Assert.AreEqual(4, result.Amounts.Single(a => a.Type == DamageTypes.Fire).Amount);
            Assert.AreEqual(20, result.Total);
        }

        [Test]
        public void Penalties_CantTakeDamageBelow1()
        {
            var result = new DamageRoll(DiceExpression.Parse("1d4"), DamageTypes.Bludgeoning, new[] { new Modifier("enfeebled 4", -4, ModifierType.Status) })
                .Roll(new ScriptedDiceRoller(1));

            Assert.AreEqual(1, result.Total);
        }

        [Test]
        public void ResistanceAndWeakness_OnTheSameHit()
        {
            var defenses = new DamageDefenses().Weakness(DamageTypes.Fire, 5).Resistance(DamageTypes.Fire, 3);

            var outcome = DamageCalculator.ApplyDefenses(DamageRollResult.Flat(10, DamageTypes.Fire), defenses).Single();

            Assert.AreEqual(5, outcome.Weakness);
            Assert.AreEqual(3, outcome.Resistance);
            Assert.AreEqual(12, outcome.Final, "10 + 5 - 3");
        }

        [Test]
        public void OnlyTheHighestWeaknessAndResistanceApply()
        {
            var defenses = new DamageDefenses()
                .Weakness(DamageTypes.Fire, 5).Weakness(DamageTypes.All, 2)
                .Resistance(DamageTypes.Energy, 4).Resistance(DamageTypes.Fire, 1);

            var outcome = DamageCalculator.ApplyDefenses(DamageRollResult.Flat(10, DamageTypes.Fire), defenses).Single();

            Assert.AreEqual(11, outcome.Final, "10 + 5 - 4");
        }

        [Test]
        public void DefensesApplyToEachTypeSeparately()
        {
            var roll = new DamageRoll(new[]
            {
                new DamagePart(DiceExpression.Parse("8"), DamageTypes.Slashing),
                new DamagePart(DiceExpression.Parse("3"), DamageTypes.Fire),
            }).Roll(new ScriptedDiceRoller());
            var defenses = new DamageDefenses().Resistance(DamageTypes.Fire, 5).Resistance(DamageTypes.Physical, 2);

            var outcomes = DamageCalculator.ApplyDefenses(roll, defenses);

            Assert.AreEqual(6, outcomes.Single(o => o.Type == DamageTypes.Slashing).Final);
            Assert.AreEqual(0, outcomes.Single(o => o.Type == DamageTypes.Fire).Final, "Resistance can reduce a type to 0.");
        }

        [Test]
        public void Immunity_BlocksThatType()
        {
            var defenses = new DamageDefenses().Immune(DamageTypes.Poison);

            var outcome = DamageCalculator.ApplyDefenses(DamageRollResult.Flat(9, DamageTypes.Poison), defenses).Single();

            Assert.IsTrue(outcome.Immune);
            Assert.AreEqual(0, outcome.Final);
        }

        [Test]
        public void ImmunityToCriticalHits_UsesNormalDamage()
        {
            var defenses = new DamageDefenses().Immune(DamageTypes.CriticalHits);

            var outcome = DamageCalculator.ApplyDefenses(Roll("1d8+2", DamageTypes.Piercing, true, 6), defenses).Single();

            Assert.AreEqual(8, outcome.Final);
        }

        [Test]
        public void TemporaryHitPoints_AbsorbFirst()
        {
            var hero = MakeCharacter();
            hero.GainTemporaryHitPoints(5);

            var taken = hero.TakeDamage(8);

            Assert.AreEqual(5, taken.AbsorbedByTemporaryHitPoints);
            Assert.AreEqual(3, taken.HitPointsLost);
            Assert.AreEqual(0, hero.TemporaryHitPoints);
            Assert.AreEqual(17, hero.HitPoints);
        }

        [Test]
        public void TemporaryHitPoints_DontStack()
        {
            var hero = MakeCharacter();

            hero.GainTemporaryHitPoints(5);
            hero.GainTemporaryHitPoints(3);

            Assert.AreEqual(5, hero.TemporaryHitPoints);
        }

        [Test]
        public void ReachingZero_MakesDying1_ProneAndUnconscious()
        {
            var hero = MakeCharacter();

            hero.TakeDamage(25);

            Assert.AreEqual(0, hero.HitPoints);
            Assert.AreEqual(1, hero.Conditions.ValueOf(ConditionCatalog.Dying));
            Assert.IsTrue(hero.Conditions.Has(ConditionCatalog.Prone));
            Assert.IsTrue(hero.Conditions.IsAffectedBy(ConditionCatalog.Unconscious));
            Assert.IsFalse(hero.IsDead);
        }

        [Test]
        public void ReachingZero_FromACriticalHit_MakesDying2()
        {
            var hero = MakeCharacter();

            hero.TakeDamage(Roll("2d6+4", DamageTypes.Slashing, true, 3, 5)); // 24

            Assert.AreEqual(2, hero.Conditions.ValueOf(ConditionCatalog.Dying));
        }

        [Test]
        public void ReachingZero_AddsWounded()
        {
            var hero = MakeCharacter();
            hero.Conditions.Add(ConditionCatalog.Wounded, 1);

            hero.TakeDamage(20, critical: true);

            Assert.AreEqual(3, hero.Conditions.ValueOf(ConditionCatalog.Dying), "Dying 2 from the crit + wounded 1.");
        }

        [Test]
        public void DamageWhileDying_IncreasesDying()
        {
            var hero = MakeCharacter();
            hero.TakeDamage(20);

            hero.TakeDamage(3);
            Assert.AreEqual(2, hero.Conditions.ValueOf(ConditionCatalog.Dying));

            hero.TakeDamage(3, critical: true);
            Assert.IsTrue(hero.IsDead, "Dying 2 + 2 from a crit reaches 4.");
        }

        [Test]
        public void MassiveDamage_KillsOutright()
        {
            var hero = MakeCharacter();

            var taken = hero.TakeDamage(40);

            Assert.IsTrue(taken.Killed);
            Assert.IsTrue(hero.IsDead);
        }

        [Test]
        public void StatBlockCreature_DiesAtZero_UnlessKnockedOut()
        {
            var foe = new StatBlockCreature("test foe", 1, 15, 20);
            foe.TakeDamage(20);
            Assert.IsTrue(foe.IsDead);

            var captive = new StatBlockCreature("test captive", 1, 15, 20) { KnockedOutAtZeroHitPoints = true };
            captive.TakeDamage(20);
            Assert.IsFalse(captive.IsDead);
            Assert.IsTrue(captive.IsDying);
        }

        [Test]
        public void Healing_CapsAtMax()
        {
            var hero = MakeCharacter();
            hero.TakeDamage(5);

            var healed = hero.Heal(50);

            Assert.AreEqual(5, healed);
            Assert.AreEqual(20, hero.HitPoints);
        }

        [Test]
        public void Healing_ADyingCreature_WakesIt_AndAddsWounded()
        {
            var hero = MakeCharacter();
            hero.TakeDamage(20);

            hero.Heal(6);

            Assert.AreEqual(6, hero.HitPoints);
            Assert.IsFalse(hero.IsDying);
            Assert.IsFalse(hero.Conditions.IsAffectedBy(ConditionCatalog.Unconscious));
            Assert.AreEqual(1, hero.Conditions.ValueOf(ConditionCatalog.Wounded));
            Assert.IsTrue(hero.Conditions.Has(ConditionCatalog.Prone), "Still prone after waking.");
        }

        [Test]
        public void Drained_CostsCurrentHp()
        {
            var hero = MakeCharacter(level: 3); // 8 + 12 x 3 = 44

            hero.AddCondition(ConditionCatalog.Drained, 1);

            Assert.AreEqual(41, hero.MaxHitPoints);
            Assert.AreEqual(41, hero.HitPoints);
        }

        [Test]
        public void PersistentDamage_IsTakenThroughDefenses()
        {
            var hero = MakeCharacter();
            hero.Defenses.Resistance(DamageTypes.Fire, 2);
            hero.Conditions.AddPersistentDamage(DiceExpression.Parse("1d6"), DamageTypes.Fire);

            var tick = hero.EndTurn(new ScriptedDiceRoller(5, 3)).PersistentDamage.Single();

            Assert.AreEqual(3, tick.DamageTaken);
            Assert.AreEqual(17, hero.HitPoints);
        }

        [Test]
        public void WeaponDamage_AddsStrengthToMelee_AndEnfeebledReducesIt()
        {
            var hero = MakeCharacter();
            hero.Proficiencies[ProficiencyKeys.MartialWeapons] = ProficiencyRank.Trained;
            var sword = new WeaponProfile("test sword", ProficiencyKeys.MartialWeapons, damageDice: DiceExpression.Parse("1d8"), damageType: DamageTypes.Slashing);
            var bow = new WeaponProfile("test bow", ProficiencyKeys.MartialWeapons, isRanged: true, damageDice: DiceExpression.Parse("1d8"), damageType: DamageTypes.Piercing);

            Assert.AreEqual(4, hero.WeaponDamage(sword).Modifiers.Total);
            Assert.AreEqual(0, hero.WeaponDamage(bow).Modifiers.Total);

            hero.Conditions.Add(ConditionCatalog.Enfeebled, 2);

            Assert.AreEqual(2, hero.WeaponDamage(sword).Modifiers.Total);
            Assert.AreEqual(0, hero.WeaponDamage(bow).Modifiers.Total);
        }
    }
}
