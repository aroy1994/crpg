using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Ai;
using Crpg.Game.Movement;
using Crpg.Rules.Dice;
using Crpg.Rules.Encounters;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>B-1: creatures in an encounter can be enemies, allies or neutral onlookers.</summary>
    public sealed class AllyEncounterTests
    {
        private const string AllyTest = "encounter.test-grey-company-ally";
        private const string Veteran = "creature.grey-company-veteran";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        [Test]
        public void TheAllyTestEncounter_LoadsCleanly_WithTheVeteranOnTheParty_sSide()
        {
            var encounter = Registry.Get<EncounterData>(AllyTest);
            CollectionAssert.IsEmpty(encounter.CheckFields());
            Assert.AreEqual(EncounterSides.Ally, encounter.Creatures.Single(c => c.CreatureId == Veteran).Side);
            Assert.IsTrue(encounter.Creatures.Where(c => c.CreatureId != Veteran).All(c => c.IsEnemy), "enemy is the default side");
        }

        [Test]
        public void Allies_DontCountTowardTheBudget_AndArentScaledOrAdjusted()
        {
            var plan = EncounterPlanner.Plan(Registry.Get<EncounterData>(AllyTest), Registry, 1, 4, Difficulty.Hard);
            // Thug (level 2) 60 + cutthroat (level 1) 40 = 100: moderate for four level-1 heroes; the level-4 veteran costs nothing.
            Assert.AreEqual(100, plan.Xp);
            Assert.AreEqual(Threat.Moderate, EncounterBudget.ThreatOf(plan.Xp, 4));
            var veteran = plan.Creatures.Single(c => c.CreatureId == Veteran);
            Assert.AreEqual(EncounterSides.Ally, veteran.Side);
            Assert.AreEqual(Adjustment.Normal, veteran.Final, "Hard difficulty makes enemies elite, not the ally");
            Assert.IsTrue(plan.Creatures.Where(c => c.IsEnemy).All(c => c.Final == Adjustment.Elite));
        }

        [Test]
        public void AnEncounterOfOnlyAllies_IsAContentError()
        {
            var encounter = new EncounterData
            {
                Id = "encounter.test-only-allies",
                Name = "test",
                LevelType = EncounterData.Fixed,
                Threat = "low",
                Creatures = { new EncounterCreatureData { CreatureId = Veteran, Side = EncounterSides.Ally } },
            };
            CollectionAssert.Contains(encounter.CheckFields().ToList(), "an encounter needs at least one enemy");
            encounter.Creatures[0].Side = "friendly";
            Assert.IsTrue(encounter.CheckFields().Any(e => e.Contains("must be enemy, ally or neutral")));
        }

        [Test]
        public void AnAlly_IsAFoeOfEnemies_AndOnThePartysTeam()
        {
            var hero = CombatTestKit.Party("build.hero", 0, 0, 0);
            var ally = Ally(5, 0, 1);
            var enemy = CombatTestKit.Enemy(0, 10, 2);
            Assert.IsTrue(ally.IsFoeOf(enemy));
            Assert.IsTrue(enemy.IsFoeOf(ally));
            Assert.IsFalse(ally.IsFoeOf(hero));
            Assert.IsTrue(ally.IsOnTeamOf(hero));
            Assert.IsFalse(ally.IsPlayerControlled);
            Assert.IsTrue(hero.IsPlayerControlled);
        }

        [Test]
        public void AnAlly_OnItsAiTurn_GoesForTheEnemy_AndEnemiesTargetItToo()
        {
            var hero = CombatTestKit.Party("build.hero", -30, -30, 2);
            var ally = Ally(0, 0, 0);
            var enemy = CombatTestKit.Enemy(0, 5, 1);
            var encounter = CombatTestKit.StartWithFirstActing(new ScriptedDiceRoller(), null, ally, enemy, hero);
            var brain = new SimpleEnemyBrain();

            var decision = brain.Decide(encounter, ally);
            Assert.AreSame(enemy, decision.Target.Creature, "the veteran strikes the bandit beside it");
            CollectionAssert.Contains(encounter.FoesOf(enemy).ToList(), ally);
            CollectionAssert.DoesNotContain(encounter.Party.ToList(), ally, "allies aren't party members");
            CollectionAssert.Contains(encounter.AlliesOf(hero).ToList(), ally);
        }

        [Test]
        public void AlliesGiveNoXp_AndDontEarnIt_AndTheFightIsWonWhenTheEnemiesFall()
        {
            var hero = CombatTestKit.Party("build.quickstart-fighter", 0, 0, 0);
            var ally = Ally(5, 0, 1);
            var enemy = CombatantFactory.FromCreature(Registry.Get<CreatureData>("creature.hollow-banner-cutthroat"), "cutthroat#0", 2);
            enemy.Position = new GroundPoint(0, 5);
            var encounter = CombatTestKit.StartWithFirstActing(new ScriptedDiceRoller(), null, hero, ally, enemy);
            enemy.Creature.TakeDamage(enemy.Creature.HitPoints + 100);
            encounter.EndTurn();
            Assert.AreEqual(EncounterState.Victory, encounter.State);
            Assert.AreEqual(40, encounter.ExperienceAwarded, "a level-1 cutthroat for a level-1 party; the level-4 veteran adds nothing");
            CollectionAssert.DoesNotContain(encounter.ExperienceEarners.ToList(), ally);
        }

        private static Combatant Ally(float x, float z, int order)
        {
            var ally = CombatantFactory.FromCreature(Registry.Get<CreatureData>(Veteran), "veteran#0", order, CombatSide.Allies);
            ally.Position = new GroundPoint(x, z);
            return ally;
        }
    }
}
