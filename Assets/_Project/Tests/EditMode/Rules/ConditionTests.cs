using System.Linq;
using Crpg.Rules.Conditions;
using Crpg.Rules.Creatures;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Rules
{
    public class ConditionTests
    {
        private static Character MakeCharacter(int level = 5)
        {
            var hero = new Character("Test Hero", level, new AttributeSet(4, 2, 2, 0, 1, 0), 8, 10, CoreAttribute.Strength);
            foreach (var id in new[] { StandardStatistics.Perception, StandardStatistics.Fortitude, StandardStatistics.Reflex, StandardStatistics.Will })
            {
                hero.Proficiencies[id] = ProficiencyRank.Trained;
            }

            hero.Proficiencies[ProficiencyKeys.Unarmored] = ProficiencyRank.Trained;
            hero.Proficiencies[ProficiencyKeys.MartialWeapons] = ProficiencyRank.Trained;
            return hero;
        }

        private static readonly WeaponProfile Sword = new WeaponProfile("test sword", ProficiencyKeys.MartialWeapons);
        private static readonly WeaponProfile Bow = new WeaponProfile("test bow", ProficiencyKeys.MartialWeapons, isRanged: true);

        private static int Will(Creature c) => c.GetStatistic(StandardStatistics.Will).Modifier;

        private static int Ac(Creature c) => c.ArmorClass().Dc;

        [Test]
        public void Catalog_HasEveryFirstReleaseCondition()
        {
            var expected = new[]
            {
                "frightened", "sickened", "clumsy", "enfeebled", "drained", "stupefied", "off-guard", "prone", "grabbed",
                "restrained", "slowed", "quickened", "stunned", "dying", "wounded", "unconscious", "persistent damage", "doomed", "encumbered",
                "blinded", "dazzled", "stunned", "fatigued", "immobilized", "concealed", "invisible", "deafened", "fascinated",
                "fleeing", "paralyzed",
            };

            CollectionAssert.AreEquivalent(expected, ConditionCatalog.All.Select(d => d.Name).ToList());
            Assert.IsTrue(ConditionCatalog.All.All(d => d.Id.StartsWith("condition.")));
        }

        [Test]
        public void Frightened2_PenalizesChecksAndDcs_ThenFades()
        {
            var hero = MakeCharacter();
            var will = Will(hero);
            var ac = Ac(hero);
            var roller = new ScriptedDiceRoller();

            hero.Conditions.Add(ConditionCatalog.Frightened, 2);

            Assert.AreEqual(will - 2, Will(hero), "Checks take -2.");
            Assert.AreEqual(ac - 2, Ac(hero), "DCs (AC) take -2.");
            Assert.AreEqual(ModifierType.Status, hero.ArmorClass().Breakdown.Applied.Single(m => m.Source == "frightened 2").Type);

            hero.EndTurn(roller);
            Assert.AreEqual(1, hero.Conditions.ValueOf(ConditionCatalog.Frightened));
            Assert.AreEqual(will - 1, Will(hero));

            hero.EndTurn(roller);
            Assert.IsFalse(hero.Conditions.Has(ConditionCatalog.Frightened));
            Assert.AreEqual(will, Will(hero));
        }

        [Test]
        public void TwoStatusPenalties_FromConditions_DontStack()
        {
            var hero = MakeCharacter();
            var will = Will(hero);

            hero.Conditions.Add(ConditionCatalog.Frightened, 1);
            hero.Conditions.Add(ConditionCatalog.Sickened, 2);

            Assert.AreEqual(will - 2, Will(hero));
            var ignored = hero.GetStatistic(StandardStatistics.Will).Breakdown.Ignored.Single();
            Assert.AreEqual("frightened 1", ignored.Source);
        }

        [Test]
        public void GainingAValueConditionAgain_KeepsTheHigherValue()
        {
            var conditions = new ConditionSet();

            conditions.Add(ConditionCatalog.Frightened, 1);
            conditions.Add(ConditionCatalog.Frightened, 3);
            conditions.Add(ConditionCatalog.Frightened, 2);

            Assert.AreEqual(3, conditions.ValueOf(ConditionCatalog.Frightened));
            Assert.AreEqual(1, conditions.Active.Count);
        }

        [Test]
        public void Slowed1_RemovesAnAction()
        {
            var hero = MakeCharacter();
            hero.Conditions.Add(ConditionCatalog.Slowed, 1);

            hero.StartTurn(new ScriptedDiceRoller());

            Assert.AreEqual(2, hero.Turn.ActionsRemaining);
            hero.StartTurn(new ScriptedDiceRoller());
            Assert.AreEqual(2, hero.Turn.ActionsRemaining, "Slowed doesn't fade on its own.");
        }

        [Test]
        public void Quickened_AddsAnAction()
        {
            var hero = MakeCharacter();
            hero.Conditions.Add(ConditionCatalog.Quickened);

            hero.StartTurn(new ScriptedDiceRoller());

            Assert.AreEqual(4, hero.Turn.ActionsRemaining);
        }

        [Test]
        public void Stunned_IsUsedUpByLostActions_AcrossTurns()
        {
            var hero = MakeCharacter();
            hero.Conditions.Add(ConditionCatalog.Stunned, 4);
            Assert.IsFalse(hero.CanAct);

            hero.StartTurn(new ScriptedDiceRoller());
            Assert.AreEqual(0, hero.Turn.ActionsRemaining);
            Assert.AreEqual(1, hero.Conditions.ValueOf(ConditionCatalog.Stunned));

            hero.StartTurn(new ScriptedDiceRoller());
            Assert.AreEqual(2, hero.Turn.ActionsRemaining);
            Assert.IsFalse(hero.Conditions.Has(ConditionCatalog.Stunned));
            Assert.IsTrue(hero.CanAct);
        }

        [Test]
        public void Stunned_OverridesSlowed_LostActionsCountTowardSlowed()
        {
            var hero = MakeCharacter();
            hero.Conditions.Add(ConditionCatalog.Stunned, 1);
            hero.Conditions.Add(ConditionCatalog.Slowed, 1);

            var report = hero.StartTurn(new ScriptedDiceRoller());

            Assert.AreEqual(1, report.ActionsLost, "Stunned 1 and slowed 1 lose 1 action, not 2.");
            Assert.AreEqual(2, hero.Turn.ActionsRemaining);

            hero.StartTurn(new ScriptedDiceRoller());
            Assert.AreEqual(2, hero.Turn.ActionsRemaining, "Once stunned is gone, slowed applies alone.");
        }

        [Test]
        public void Stunned2_WithSlowed1_Loses2()
        {
            var hero = MakeCharacter();
            hero.Conditions.Add(ConditionCatalog.Stunned, 2);
            hero.Conditions.Add(ConditionCatalog.Slowed, 1);

            hero.StartTurn(new ScriptedDiceRoller());

            Assert.AreEqual(1, hero.Turn.ActionsRemaining);
        }

        [Test]
        public void Clumsy_HitsDexterityBasedOnly()
        {
            var hero = MakeCharacter();
            var reflex = hero.GetStatistic(StandardStatistics.Reflex).Modifier;
            var athletics = hero.GetStatistic(StandardStatistics.SkillId("athletics")).Modifier;
            var ac = Ac(hero);
            var bow = hero.AttackRoll(Bow).Modifier;

            hero.Conditions.Add(ConditionCatalog.Clumsy, 2);

            Assert.AreEqual(reflex - 2, hero.GetStatistic(StandardStatistics.Reflex).Modifier);
            Assert.AreEqual(ac - 2, Ac(hero));
            Assert.AreEqual(bow - 2, hero.AttackRoll(Bow).Modifier);
            Assert.AreEqual(athletics, hero.GetStatistic(StandardStatistics.SkillId("athletics")).Modifier);
        }

        [Test]
        public void Enfeebled_HitsStrengthBased_NotRanged()
        {
            var hero = MakeCharacter();
            var sword = hero.AttackRoll(Sword).Modifier;
            var bow = hero.AttackRoll(Bow).Modifier;

            hero.Conditions.Add(ConditionCatalog.Enfeebled, 1);

            Assert.AreEqual(sword - 1, hero.AttackRoll(Sword).Modifier);
            Assert.AreEqual(bow, hero.AttackRoll(Bow).Modifier);
        }

        [Test]
        public void Stupefied_HitsMentalStatistics()
        {
            var hero = MakeCharacter();
            hero.SpellcastingAttribute = CoreAttribute.Charisma;
            var will = Will(hero);
            var spellDc = hero.GetStatistic(StandardStatistics.SpellDc).Dc;
            var fortitude = hero.GetStatistic(StandardStatistics.Fortitude).Modifier;

            hero.Conditions.Add(ConditionCatalog.Stupefied, 1);

            Assert.AreEqual(will - 1, Will(hero));
            Assert.AreEqual(spellDc - 1, hero.GetStatistic(StandardStatistics.SpellDc).Dc);
            Assert.AreEqual(fortitude, hero.GetStatistic(StandardStatistics.Fortitude).Modifier);
        }

        [Test]
        public void Drained_PenalizesFortitude_AndLowersMaxHp()
        {
            var hero = MakeCharacter(level: 5);
            var maxHp = hero.MaxHitPoints;
            var fortitude = hero.GetStatistic(StandardStatistics.Fortitude).Modifier;

            hero.Conditions.Add(ConditionCatalog.Drained, 2);

            Assert.AreEqual(fortitude - 2, hero.GetStatistic(StandardStatistics.Fortitude).Modifier);
            Assert.AreEqual(maxHp - 10, hero.MaxHitPoints, "Level 5 x drained 2.");

            hero.Conditions.DecreaseAfterRest();
            Assert.AreEqual(1, hero.Conditions.ValueOf(ConditionCatalog.Drained));
        }

        [Test]
        public void OffGuard_IsMinus2CircumstanceToAc()
        {
            var hero = MakeCharacter();
            var ac = Ac(hero);

            hero.Conditions.Add(ConditionCatalog.OffGuard);

            Assert.AreEqual(ac - 2, Ac(hero));
            Assert.AreEqual(Will(hero), hero.GetStatistic(StandardStatistics.Will).Modifier);
        }

        [Test]
        public void Prone_GivesOffGuard_AndAttackPenalty()
        {
            var hero = MakeCharacter();
            var ac = Ac(hero);
            var sword = hero.AttackRoll(Sword).Modifier;

            hero.Conditions.Add(ConditionCatalog.Prone);

            Assert.IsTrue(hero.Conditions.IsAffectedBy(ConditionCatalog.OffGuard));
            Assert.IsFalse(hero.Conditions.Has(ConditionCatalog.OffGuard), "Off-guard comes from prone, not applied directly.");
            Assert.AreEqual(ac - 2, Ac(hero));
            Assert.AreEqual(sword - 2, hero.AttackRoll(Sword).Modifier);
        }

        [Test]
        public void ProneAndGrabbed_OffGuardCountsOnce()
        {
            var hero = MakeCharacter();
            var ac = Ac(hero);

            hero.Conditions.Add(ConditionCatalog.Prone);
            hero.Conditions.Add(ConditionCatalog.Grabbed);

            Assert.AreEqual(ac - 2, Ac(hero));
        }

        [Test]
        public void GrabbedAndRestrained_Immobilize()
        {
            var hero = MakeCharacter();
            hero.Speed = 25;
            hero.StartTurn(new ScriptedDiceRoller());
            Assert.AreEqual(75, hero.MaxMovementFeet);

            hero.Conditions.Add(ConditionCatalog.Grabbed);
            Assert.AreEqual(0, hero.MaxMovementFeet);

            hero.Conditions.Remove(ConditionCatalog.Grabbed);
            hero.Conditions.Add(ConditionCatalog.Restrained);
            Assert.AreEqual(0, hero.MaxMovementFeet);
        }

        [Test]
        public void Unconscious_Minus4ToAcPerceptionReflex_OffGuard_NoActions()
        {
            var hero = MakeCharacter();
            var ac = Ac(hero);
            var perception = hero.GetStatistic(StandardStatistics.Perception).Modifier;
            var reflex = hero.GetStatistic(StandardStatistics.Reflex).Modifier;
            var will = Will(hero);

            hero.Conditions.Add(ConditionCatalog.Unconscious);
            hero.StartTurn(new ScriptedDiceRoller());

            Assert.AreEqual(ac - 6, Ac(hero), "-4 status and -2 circumstance from off-guard.");
            Assert.AreEqual(perception - 4, hero.GetStatistic(StandardStatistics.Perception).Modifier);
            Assert.AreEqual(reflex - 4, hero.GetStatistic(StandardStatistics.Reflex).Modifier);
            Assert.AreEqual(will, Will(hero));
            Assert.AreEqual(0, hero.Turn.ActionsRemaining);
            Assert.IsFalse(hero.TryUse(Crpg.Rules.Actions.ActionCost.Reaction));
        }

        [Test]
        public void GainDying_AddsWoundedValue()
        {
            var hero = MakeCharacter();
            hero.Conditions.Add(ConditionCatalog.Wounded, 1);

            hero.GainDying(1);

            Assert.AreEqual(2, hero.Conditions.ValueOf(ConditionCatalog.Dying));
            Assert.IsTrue(hero.Conditions.IsAffectedBy(ConditionCatalog.Unconscious));
            Assert.IsFalse(hero.IsDead);
        }

        [Test]
        public void GainDying_WhileDying_AddsOnlyTheAmount()
        {
            var hero = MakeCharacter();
            hero.Conditions.Add(ConditionCatalog.Wounded, 1);
            hero.GainDying(1);

            hero.GainDying(1);

            Assert.AreEqual(3, hero.Conditions.ValueOf(ConditionCatalog.Dying));
        }

        [Test]
        public void Dying4_Dies_AndDoomedLowersThreshold()
        {
            var hero = MakeCharacter();
            hero.GainDying(3);
            Assert.IsFalse(hero.IsDead);
            hero.GainDying(1);
            Assert.IsTrue(hero.IsDead);

            var doomedHero = MakeCharacter();
            doomedHero.Conditions.Add(ConditionCatalog.Doomed, 1);
            Assert.AreEqual(3, doomedHero.DeathThreshold);
            doomedHero.GainDying(3);
            Assert.IsTrue(doomedHero.IsDead);
        }

        [TestCase(20, 2, 0)] // nat 20: success (20 vs DC 12) improved to crit success: -2, stops dying
        [TestCase(12, 2, 1)] // success: -1
        [TestCase(11, 2, 3)] // failure: +1
        [TestCase(1, 1, 3)]  // nat 1 vs DC 11: total 1 is a crit failure: +2
        public void RecoveryCheck_ChangesDying(int roll, int startingDying, int expectedDying)
        {
            var hero = MakeCharacter();
            hero.GainDying(startingDying);

            var report = hero.StartTurn(new ScriptedDiceRoller(roll));

            Assert.AreEqual(10 + startingDying, report.RecoveryCheck.Dc);
            Assert.AreEqual(expectedDying, hero.Conditions.ValueOf(ConditionCatalog.Dying));
            Assert.AreEqual(0, hero.Turn.ActionsRemaining, "Dying creatures are unconscious and can't act.");
        }

        [Test]
        public void StoppingDying_GivesWounded_AndStaysUnconscious()
        {
            var hero = MakeCharacter();
            hero.GainDying(1);

            hero.StartTurn(new ScriptedDiceRoller(15)); // success vs DC 11: dying 1 -> 0

            Assert.IsFalse(hero.IsDying);
            Assert.AreEqual(1, hero.Conditions.ValueOf(ConditionCatalog.Wounded));
            Assert.IsTrue(hero.Conditions.Has(ConditionCatalog.Unconscious));
        }

        [Test]
        public void RecoveryCheckCritFailure_AtDying3_Kills()
        {
            var hero = MakeCharacter();
            hero.GainDying(2);

            hero.StartTurn(new ScriptedDiceRoller(2)); // total 2 vs DC 12: crit failure, dying 2 -> 4

            Assert.IsTrue(hero.IsDead);
        }

        [Test]
        public void PersistentDamage_RollsAtEndOfTurn_AndEndsOnDc15FlatCheck()
        {
            var hero = MakeCharacter();
            hero.Conditions.AddPersistentDamage(DiceExpression.Parse("1d6"), "fire");

            var first = hero.EndTurn(new ScriptedDiceRoller(4, 14)).PersistentDamage.Single();
            Assert.AreEqual(4, first.Roll.Total);
            Assert.AreEqual(15, first.FlatCheck.Dc);
            Assert.IsFalse(first.Ended);
            Assert.AreEqual(1, hero.Conditions.PersistentDamage.Count());

            var second = hero.EndTurn(new ScriptedDiceRoller(2, 15)).PersistentDamage.Single();
            Assert.IsTrue(second.Ended);
            Assert.AreEqual(0, hero.Conditions.PersistentDamage.Count());
        }

        [Test]
        public void PersistentDamage_SameType_KeepsHigher_DifferentTypes_Coexist()
        {
            var conditions = new ConditionSet();

            conditions.AddPersistentDamage(DiceExpression.Parse("1d6"), "fire");
            conditions.AddPersistentDamage(DiceExpression.Parse("2d6"), "fire");
            conditions.AddPersistentDamage(DiceExpression.Parse("1d4"), "fire");
            conditions.AddPersistentDamage(DiceExpression.Parse("1d6"), "bleed");

            var fire = conditions.PersistentDamage.Single(p => p.DamageType == "fire");
            Assert.AreEqual("2d6", fire.PersistentDamage.ToString());
            Assert.AreEqual(2, conditions.PersistentDamage.Count());
        }
    }
}
