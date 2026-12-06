using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Ai;
using Crpg.Game.Movement;
using Crpg.Rules.Dice;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// 4-3g: every creature in the content can be put in a fight and play its turns. Two of each face a level-3 fighter
    /// and cleric for a few rounds with real dice; both sides use the enemy brain. Catches stat blocks the combat code
    /// can't handle (a strike it can't parse, a missing statistic) rather than balance.
    /// </summary>
    public class CreatureSmokeTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static IEnumerable<string> CreatureIds() => TestContent.Loaded.Registry.OfType<CreatureData>().Select(c => c.Id).OrderBy(id => id);

        [Test]
        public void TheRosterIsThere()
        {
            Assert.GreaterOrEqual(CreatureIds().Count(), 20);
        }

        [TestCaseSource(nameof(CreatureIds))]
        public void SpawnsAndFights(string id)
        {
            var data = Registry.Get<CreatureData>(id);
            var fighters = new List<Combatant>
            {
                Hero("build.quickstart-fighter", 0, 0, 0),
                Hero("build.quickstart-cleric", 5, 0, 1),
            };
            for (var i = 0; i < 2; i++)
            {
                var creature = CombatantFactory.FromCreature(data, $"{id}#{i}", 2 + i, CombatSide.Enemies, Registry);
                creature.Position = new GroundPoint(5 * i, 30);
                fighters.Add(creature);
            }

            var encounter = new Encounter(fighters, new FakeTerrain(), new RandomDiceRoller(id.GetHashCode()));
            encounter.Start("smoke test");
            var brain = new SimpleEnemyBrain();
            var creatureActions = 0;
            for (var turn = 0; turn < 24 && encounter.IsActive; turn++)
            {
                var active = encounter.Active;
                for (var step = 0; step < 6 && encounter.IsActive && encounter.Active == active; step++)
                {
                    var decision = brain.Decide(encounter, active);
                    if (decision.EndsTurn || encounter.Perform(decision.Action, decision.Target, out _) == null)
                    {
                        break;
                    }

                    if (active.Side == CombatSide.Enemies)
                    {
                        creatureActions++;
                    }
                }

                if (encounter.IsActive && encounter.Active == active)
                {
                    encounter.EndTurn();
                }
            }

            Assert.Greater(creatureActions, 0, $"{data.Name} never acted");
        }

        private static Combatant Hero(string buildId, float x, float z, int order)
        {
            var build = Registry.Get<BuildData>(buildId).Clone();
            build.Level = 3;
            var combatant = CombatantFactory.FromBuild(CharacterFactory.Create(build, Registry), Registry, order);
            combatant.Position = new GroundPoint(x, z);
            return combatant;
        }
    }
}
