using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Text;
using Crpg.Rules.Dice;
using Crpg.Rules.Encounters;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>P-2: the combat playtest fixes that are plain rules (the weak floor, the tutorial turn order, short names).</summary>
    public class CombatPlaytestFixTests
    {
        [TestCase(-1, 8, 4, TestName = "A weak giant rat (level -1, 8 HP) keeps 4 HP")]
        [TestCase(1, 15, 7, TestName = "Level 1, 15 HP: half (7) beats 15 - 10")]
        [TestCase(1, 20, 10, TestName = "Level 1, 20 HP: the normal -10 already leaves half")]
        [TestCase(1, 3, 3, TestName = "A 3 HP creature isn't raised to 4")]
        [TestCase(20, 300, 280, TestName = "Level 20, 300 HP: the normal -20")]
        [TestCase(20, 30, 15, TestName = "Level 20, 30 HP: half")]
        public void TheWeakAdjustment_NeverGoesBelowHalfOr4(int level, int hitPoints, int expected)
        {
            Assert.AreEqual(expected, CreatureAdjustment.AdjustedHitPoints(level, hitPoints, Adjustment.Weak));
        }

        [Test]
        public void TheEliteAdjustment_IsUnchanged()
        {
            Assert.AreEqual(30, CreatureAdjustment.AdjustedHitPoints(1, 20, Adjustment.Elite));
            Assert.AreEqual(330, CreatureAdjustment.AdjustedHitPoints(20, 300, Adjustment.Elite));
            Assert.AreEqual(20, CreatureAdjustment.AdjustedHitPoints(20, 20, Adjustment.Normal));
        }

        [Test]
        public void TheTutorialFight_LetsThePartyActFirst_WhateverItRolls()
        {
            var hero = CombatTestKit.Party("build.quickstart-fighter", 0, 0);
            var enemy = CombatTestKit.Enemy(0, 30);
            var dice = new ScriptedDiceRoller();
            var encounter = new Encounter(new[] { enemy, hero }, new FakeTerrain(), dice) { PartyActsFirst = true };
            dice.Enqueue(20, 1);
            encounter.Start("test");
            Assert.AreSame(hero, encounter.Active);
            Assert.Greater(enemy.Initiative, hero.Initiative, "the enemy rolled higher");
            StringAssert.Contains("acts first", encounter.Log.Entries.First().Summary);
        }

        [Test]
        public void ANormalFight_FollowsTheRolls()
        {
            var hero = CombatTestKit.Party("build.quickstart-fighter", 0, 0);
            var enemy = CombatTestKit.Enemy(0, 30);
            var dice = new ScriptedDiceRoller();
            var encounter = new Encounter(new[] { enemy, hero }, new FakeTerrain(), dice);
            dice.Enqueue(20, 1);
            encounter.Start("test");
            Assert.AreSame(enemy, encounter.Active);
        }

        [Test]
        public void AStride_NeverEndsInsideAnotherCreature()
        {
            var hero = CombatTestKit.Party("build.quickstart-fighter", 0, 0);
            var enemy = CombatTestKit.Enemy(0, 30);
            var encounter = CombatTestKit.StartWithFirstActing(new ScriptedDiceRoller(), null, enemy, hero);
            var outcome = encounter.Perform(Crpg.Game.Combat.Actions.CombatActions.Stride, Crpg.Game.Combat.Actions.ActionTarget.At(hero.Position));
            Assert.IsFalse(CombatGeometry.Overlaps(enemy, enemy.Position, hero, hero.Position), $"the enemy stopped at {enemy.Position}");
            Assert.Less(Crpg.Game.Movement.GroundPoint.Distance(enemy.Position, hero.Position), 30f, "it still moved up");
            Assert.IsNotNull(outcome);
        }

        [Test]
        public void ANumberedCreature_KeepsItsNumberWithItsName()
        {
            var candidates = ShortNames.Candidates("Weak Tunnel Rat 1").ToList();
            Assert.AreEqual("Weak T. Rat 1", candidates[0]);
            Assert.IsTrue(candidates.Take(2).All(c => c.EndsWith("Rat 1")));
        }
    }
}
