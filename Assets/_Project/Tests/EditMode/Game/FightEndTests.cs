using Crpg.Game.Combat;
using Crpg.Rules.Conditions;
using Crpg.Rules.Dice;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// Q-8 (owner, 2026-12-19): an enemy that is only asleep, stunned or paralysed keeps the fight going. The fight is
    /// won when every enemy is at 0 Hit Points, has fled or is gone.
    /// </summary>
    public class FightEndTests
    {
        // Paralysed isn't "can't act" in the engine (it still allows purely mental actions), so it never ended a
        // fight; it is here because the owner named it.
        [TestCase(ConditionCatalog.Unconscious, 0, true)]
        [TestCase(ConditionCatalog.Stunned, 3, true)]
        [TestCase(ConditionCatalog.Paralyzed, 0, false)]
        public void AnEnemyThatOnlyCantAct_KeepsTheFightGoing(string condition, int value, bool outOfActions)
        {
            var hero = Party("build.hero", 0, 0);
            var enemy = Enemy(0, 5);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, hero, enemy);

            if (value > 0)
            {
                enemy.Creature.Conditions.Add(condition, value);
            }
            else
            {
                enemy.Creature.Conditions.Add(condition);
            }

            encounter.CheckForEnd();

            Assert.AreEqual(!outOfActions, enemy.CanFight, "whether the enemy can still act");
            Assert.IsTrue(enemy.InTheFight, "but it is still in the fight");
            Assert.IsTrue(encounter.IsActive, "so the fight goes on");
        }

        [Test]
        public void ASleepingEnemyDroppedTo0HitPoints_EndsTheFightInVictory()
        {
            var hero = Party("build.hero", 0, 0);
            var enemy = Enemy(0, 5);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, hero, enemy);
            enemy.Creature.Conditions.Add(ConditionCatalog.Unconscious);
            encounter.CheckForEnd();
            Assert.IsTrue(encounter.IsActive);

            enemy.Creature.TakeDamage(enemy.Creature.HitPoints + 100);
            encounter.CheckForEnd();

            Assert.IsFalse(enemy.InTheFight);
            Assert.AreEqual(EncounterState.Victory, encounter.State);
        }

        [Test]
        public void OneEnemyDownAndOneStunned_TheFightGoesOn()
        {
            var hero = Party("build.hero", 0, 0);
            var down = Enemy(0, 5, 1);
            var stunned = Enemy(5, 5, 2);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, hero, down, stunned);

            down.Creature.TakeDamage(down.Creature.HitPoints + 100);
            stunned.Creature.Conditions.Add(ConditionCatalog.Stunned, 2);
            encounter.CheckForEnd();

            Assert.IsTrue(encounter.IsActive);
        }

        [Test]
        public void ThePartySide_IsUnchanged_ALoneHeroWhoCantActLoses()
        {
            // The owner's decision is about enemies; a party with nobody able to act still loses the fight.
            var hero = Party("build.hero", 0, 0);
            var enemy = Enemy(0, 5);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, hero, enemy);

            hero.Creature.Conditions.Add(ConditionCatalog.Unconscious);
            encounter.CheckForEnd();

            Assert.AreEqual(EncounterState.Defeat, encounter.State);
        }
    }
}
