using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Ai;
using Crpg.Game.Movement;
using Crpg.Rules.Dice;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    public class EnemyAiTests
    {
        private readonly SimpleEnemyBrain _brain = new SimpleEnemyBrain();

        [Test]
        public void StrikesWhenAFoeIsInReach()
        {
            var enemy = Enemy(0, 0);
            var hero = Party("build.hero", 0, 5);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, enemy, hero);

            var decision = _brain.Decide(encounter, enemy);

            Assert.IsInstanceOf<StrikeAction>(decision.Action);
            Assert.AreEqual(hero, decision.Target.Creature);
        }

        [Test]
        public void MovesToTheFlankingSpot_WhenAnAllyIsAlreadyOnTheTarget()
        {
            var enemy = Enemy(15, -10, 0);
            var ally = Enemy(0, 5, 1);
            var hero = Party("build.hero", 0, 0);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, enemy, ally, hero);

            var decision = _brain.Decide(encounter, enemy);

            Assert.AreSame(CombatActions.Stride, decision.Action);
            Assert.AreEqual(new GroundPoint(0, -5), decision.Target.Point.Value);
            enemy.Position = decision.Target.Point.Value;
            Assert.IsTrue(CombatGeometry.IsFlanking(enemy, ally, hero));
        }

        [Test]
        public void PrefersTheWoundedTarget()
        {
            var enemy = Enemy(0, 0);
            var hero = Party("build.hero", -5, 0);
            var wren = Party("build.wren-ashby", 5, 0);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, enemy, hero, wren);
            wren.Creature.TakeDamage(12);

            Assert.AreEqual(wren, _brain.Decide(encounter, enemy).Target.Creature);
        }

        [Test]
        public void SkipsALongOddsAttack()
        {
            var enemy = Enemy(0, 0);
            var wren = Party("build.wren-ashby", 0, 5);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, enemy, wren);
            wren.ShieldRaised = true;                  // AC 20
            enemy.Creature.Turn.RecordAttack(2);       // third attack: +9 - 8 (agile) = +1, needs a 19: 10%

            var decision = _brain.Decide(encounter, enemy);

            Assert.IsNotInstanceOf<StrikeAction>(decision.Action);
        }

        [Test]
        public void ShootsWhenTheTargetIsTooFarToReachThisAction()
        {
            var enemy = Enemy(0, 0);
            var vance = Party("build.vance", 0, 40);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, enemy, vance);

            var decision = _brain.Decide(encounter, enemy);

            Assert.IsInstanceOf<StrikeAction>(decision.Action);
            Assert.IsTrue(((StrikeAction)decision.Action).Weapon.IsRanged);
        }

        [Test]
        public void ClosesInWhenOneStrideGetsThere()
        {
            var enemy = Enemy(0, 0);
            var hero = Party("build.hero", 0, 25);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, enemy, hero);

            var decision = _brain.Decide(encounter, enemy);

            Assert.AreSame(CombatActions.Stride, decision.Action);
            Assert.AreEqual(20f, decision.Target.Point.Value.Z, 0.01f, "stops adjacent, 5 ft short");
        }

        [Test]
        public void FleesBelowAQuarterHp_AndIsGoneAtTheEndOfItsTurn()
        {
            var enemy = Enemy(0, 0);
            var hero = Party("build.hero", 0, 5);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, enemy, hero, Enemy(50, 50, 1));
            enemy.Creature.TakeDamage(15); // 4 of 19 HP
            hero.DisabledReactions.Add(Crpg.Game.Combat.Reactions.CombatReactions.ReactiveStrike.Id); // this test is about fleeing

            var decision = _brain.Decide(encounter, enemy);
            Assert.AreSame(CombatActions.Stride, decision.Action);
            Assert.Less(decision.Target.Point.Value.Z, 0f, "runs away from the hero");

            encounter.Perform(decision.Action, decision.Target);
            encounter.EndTurn();

            Assert.IsTrue(enemy.HasFled);
            Assert.IsFalse(enemy.CanFight);
        }

        [Test]
        public void EndsTheTurnWhenOutOfActions()
        {
            var enemy = Enemy(0, 0);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, enemy, Party("build.hero", 0, 5));
            enemy.Creature.Turn.Use(Crpg.Rules.Actions.ActionCost.Three);

            Assert.IsTrue(_brain.Decide(encounter, enemy).EndsTurn);
        }
    }
}
