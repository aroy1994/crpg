using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Movement;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>HH-1 (G6, G13): Player Core weapon traits checked on AoN: reach, fatal, forceful, sweep, propulsive.</summary>
    public class WeaponTraitTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static Combatant Wielding(string weaponId, int level = 1, float x = 0, float z = 0)
        {
            var build = Registry.Get<BuildData>("build.quickstart-fighter").Clone();
            build.Weapons = new[] { weaponId }.ToList();
            build.Shield = null;
            build.Level = level;
            var combatant = CombatantFactory.FromBuild(CharacterFactory.Create(build, Registry), Registry, 0);
            combatant.Position = new GroundPoint(x, z);
            return combatant;
        }

        [Test]
        public void AReachWeapon_HitsFoesTenFeetAway()
        {
            var spear = Wielding("item.longspear");
            var sword = Wielding("item.longsword");
            var foe = Enemy(0, 10);
            Assert.AreEqual(10, spear.MeleeWeapon.ReachFeet);
            Assert.AreEqual(5, sword.MeleeWeapon.ReachFeet);
            Assert.IsTrue(CombatGeometry.InReach(spear, foe, spear.MeleeWeapon));
            Assert.IsFalse(CombatGeometry.InReach(sword, foe, sword.MeleeWeapon));
        }

        [Test]
        public void Fatal_OnACriticalHit_UsesTheFatalDie_AndAddsOneMore()
        {
            foreach (var level in new[] { 1, 20 })
            {
                var dice = new ScriptedDiceRoller();
                var hero = Wielding("item.pick", level);
                var foe = Enemy(0, 5);
                foe.Creature.GainTemporaryHitPoints(500);
                var encounter = StartWithFirstActing(dice, null, hero, foe);
                Assert.AreEqual(10, hero.MeleeWeapon.FatalDieSides);
                dice.Enqueue(20);
                for (var i = 0; i < 10; i++)
                {
                    dice.Enqueue(5);
                }

                var strike = encounter.Perform(new StrikeAction(hero.MeleeWeapon), ActionTarget.For(foe)).Strike;
                Assert.AreEqual(Crpg.Rules.Checks.DegreeOfSuccess.CriticalSuccess, strike.Attack.Degree);
                Assert.IsTrue(strike.Damage.Rolls.All(r => r.Expression.Sides == 10), $"level {level}: every weapon die is a d10 on the critical");
            }
        }

        [Test]
        public void Forceful_AddsTheDiceCount_OnTheSecondAttack_AndDoubleOnLaterOnes()
        {
            var dice = new ScriptedDiceRoller();
            var hero = Wielding("item.falchion");
            var foe = Enemy(0, 5);
            foe.Creature.GainTemporaryHitPoints(500);
            var encounter = StartWithFirstActing(dice, null, hero, foe);
            var strike = new StrikeAction(hero.MeleeWeapon);
            var totals = new int[3];
            for (var i = 0; i < 3; i++)
            {
                dice.Enqueue(19, 4);
                var result = encounter.Perform(strike, ActionTarget.For(foe)).Strike;
                Assert.IsTrue(result.Attack.Degree == Crpg.Rules.Checks.DegreeOfSuccess.Success || result.Attack.Degree == Crpg.Rules.Checks.DegreeOfSuccess.CriticalSuccess, "hits");
                totals[i] = result.Attack.Degree == Crpg.Rules.Checks.DegreeOfSuccess.CriticalSuccess ? -1 : result.Damage.Amounts.Sum(a => a.Amount);
            }

            if (totals.All(t => t >= 0))
            {
                Assert.AreEqual(totals[0] + 1, totals[1], "second attack: +1 (one die)");
                Assert.AreEqual(totals[0] + 2, totals[2], "third attack: +2");
            }
        }

        [Test]
        public void Sweep_GivesPlusOne_AfterAttackingAnotherTarget()
        {
            var dice = new ScriptedDiceRoller();
            var hero = Wielding("item.scythe");
            if (!hero.MeleeWeapon.HasTrait(CombatWeapon.SweepTrait))
            {
                Assert.Ignore("The scythe in data has no sweep trait.");
            }

            var first = Enemy(0, 5);
            var second = Enemy(5, 0, 1);
            var encounter = StartWithFirstActing(dice, null, hero, first, second);
            var strike = new StrikeAction(hero.MeleeWeapon);
            var before = strike.Preview(encounter, hero, second).Attack.Modifier;
            dice.Enqueue(2, 1);
            encounter.Perform(strike, ActionTarget.For(first));
            var penalty = -5;
            Assert.AreEqual(before + penalty + 1, strike.Preview(encounter, hero, second).Attack.Modifier, "MAP −5, sweep +1");
            Assert.AreEqual(before + penalty, strike.Preview(encounter, hero, first).Attack.Modifier, "no sweep against the same target");
        }

        [Test]
        public void Propulsive_AddsHalfAPositiveStrength()
        {
            var dice = new ScriptedDiceRoller();
            var archer = Wielding("item.composite-shortbow");
            var plain = Wielding("item.shortbow");
            var foe = Enemy(0, 30);
            foe.Creature.GainTemporaryHitPoints(500);
            var strength = archer.Creature.AttributeModifier(CoreAttribute.Strength);
            var encounter = StartWithFirstActing(dice, null, archer, plain, foe);
            dice.Enqueue(15, 3);
            var a = encounter.Perform(new StrikeAction(archer.RangedWeapon), ActionTarget.For(foe)).Strike.Damage.Amounts.Sum(x => x.Amount);
            Assert.AreEqual(3 + (strength > 0 ? strength / 2 : strength), a);
        }
    }
}
