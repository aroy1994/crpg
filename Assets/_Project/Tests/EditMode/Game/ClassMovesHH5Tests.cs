using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Movement;
using Crpg.Rules.Dice;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>HH-5: the newer classes' level-1 moves, with their numbers at levels 1 and 20.</summary>
    public class ClassMovesHH5Tests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        [TestCase(1, 1, 2, 1)]
        [TestCase(20, 5, 12, 11)]
        public void TheNumbers_GrowWithLevel(int level, int blastDice, int antithesis, int armor)
        {
            Assert.AreEqual(blastDice, ClassMovesHH5.BlastDice(level));
            Assert.AreEqual(antithesis, ClassMovesHH5.AntithesisWeakness(level));
            Assert.AreEqual(armor, ClassMovesHH5.GuardiansArmorResistance(level));
        }

        private static Combatant Hero(string buildId, int level = 1)
        {
            var build = Registry.Get<BuildData>(buildId).Clone();
            build.Level = level;
            return CombatantFactory.FromBuild(CharacterFactory.Create(build, Registry), Registry, 0);
        }

        private static (Encounter, Combatant, Combatant) Fight(Combatant hero, params Combatant[] more)
        {
            hero.Position = new GroundPoint(0, 0);
            var rat = CombatantFactory.FromCreature(Registry.Get<CreatureData>("creature.giant-rat"), "creature.giant-rat#1", 1, CombatSide.Enemies, Registry);
            rat.Position = new GroundPoint(0, 5);
            var all = new List<Combatant> { hero, rat };
            all.AddRange(more);
            var encounter = new Encounter(all, new FakeTerrain(), new RandomDiceRoller(3)) { Registry = Registry };
            encounter.Start("hh5");
            while (encounter.Active != hero)
            {
                encounter.EndTurn();
            }

            return (encounter, hero, rat);
        }

        [Test]
        public void AKineticist_MustChannelBeforeBlasting()
        {
            var (encounter, hero, rat) = Fight(Hero("build.quickstart-kineticist"));
            var blast = CombatActions.For(hero).OfType<ElementalBlastAction>().First();
            Assert.AreEqual("Channel Elements first.", blast.WhyNot(encounter, hero, ActionTarget.For(rat)));
            Assert.IsNotNull(encounter.Perform(CombatActions.For(hero).OfType<ChannelElementsAction>().First(), ActionTarget.None, out _));
            Assert.IsNull(blast.WhyNot(encounter, hero, ActionTarget.For(rat)));
        }

        [TestCase(1, 1)]
        [TestCase(20, 11)]
        public void AGuardianInHeavyArmor_ResistsPhysicalDamage(int level, int resistance)
        {
            var hero = Hero("build.quickstart-guardian", level);
            Assert.AreEqual(resistance, hero.Creature.Defenses.ResistanceTo(Crpg.Rules.Damage.DamageTypes.Slashing));
            Assert.AreEqual(0, hero.Creature.Defenses.ResistanceTo(Crpg.Rules.Damage.DamageTypes.Fire));
        }

        [Test]
        public void ATauntedFoe_TakesMinusOneAgainstOthers()
        {
            var guardian = Hero("build.quickstart-guardian");
            var ally = Hero("build.quickstart-fighter");
            ally.Position = new GroundPoint(5, 5);
            var (encounter, hero, rat) = Fight(guardian, ally);
            Assert.IsNotNull(encounter.Perform(CombatActions.For(hero).OfType<TauntAction>().First(), ActionTarget.For(rat), out _));
            Assert.AreEqual(-1, CombatEffects.AttackModifiers(rat, ally).Sum(m => m.Value));
            Assert.AreEqual(0, CombatEffects.AttackModifiers(rat, hero).Sum(m => m.Value));
        }

        [Test]
        public void StrikeHard_LetsAnAllyStrike()
        {
            var commander = Hero("build.quickstart-commander");
            var ally = Hero("build.quickstart-fighter");
            ally.Position = new GroundPoint(0, 10);
            var (encounter, hero, rat) = Fight(commander, ally);
            var action = CombatActions.For(hero).OfType<StrikeHardAction>().First();
            Assert.IsNull(action.WhyNot(encounter, hero, ActionTarget.For(ally)), "the ally is next to the rat");
            var before = encounter.Log.Entries.Count;
            Assert.IsNotNull(encounter.Perform(action, ActionTarget.For(ally), out _));
            Assert.AreEqual(0, ally.Creature.Turn.ReactionsRemaining);
            Assert.Greater(encounter.Log.Entries.Count, before + 1);
        }
    }
}
