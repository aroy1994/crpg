using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Rules.Dice;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>HH-1 (G3): young animal companions (Player Core), checked against AoN.</summary>
    public class AnimalCompanionTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        [TestCase(1, 6 + (6 + 2) * 1, 10 + 3 + 3, 3 + 3, 2 + 3)]
        [TestCase(20, 6 + (6 + 2) * 20, 10 + 3 + 22, 3 + 22, 2 + 22)]
        public void AWolf_FollowsTheYoungCompanionNumbers(int level, int hp, int ac, int attack, int fortitude)
        {
            var wolf = Registry.Get<AnimalCompanionData>("animal-companion.wolf");
            var block = AnimalCompanions.StatBlock(wolf, level);
            Assert.AreEqual(hp, block.HitPoints, "type HP + (6 + Con) per level");
            Assert.AreEqual(ac, block.ArmorClass, "10 + Dex + level + 2");
            Assert.AreEqual(attack, block.Strikes[0].AttackBonus, "finesse jaws use Dex");
            Assert.AreEqual("1d8+2", block.Strikes[0].Damage, "jaws die + Str");
            Assert.AreEqual(fortitude, block.Saves.Fortitude);
            Assert.AreEqual(level, block.Level);
            CollectionAssert.Contains(block.Traits, AnimalCompanions.CompanionTrait);
        }

        [Test]
        public void EveryCompanionType_MakesAStatBlock()
        {
            var types = Registry.OfType<AnimalCompanionData>().ToList();
            Assert.GreaterOrEqual(types.Count, 12);
            foreach (var type in types)
            {
                var block = AnimalCompanions.StatBlock(type, 1);
                Assert.Greater(block.HitPoints, 0, type.Id);
                Assert.IsNotEmpty(block.Strikes, type.Id);
            }
        }

        [Test]
        public void TheCompanionJoinsTheFight_AndActsOnlyWhenCommanded()
        {
            var dice = new ScriptedDiceRoller();
            var hero = Party("build.quickstart-fighter", 0, 0);
            hero.CompanionTypeId = "animal-companion.wolf";
            hero.CompanionName = "Ash";
            var foe = Enemy(10, 0, 1);
            var encounter = StartWithFirstActing(dice, null, hero, foe);
            encounter.Registry = Registry;
            AnimalCompanions.JoinAll(encounter);
            var wolf = AnimalCompanions.CompanionOf(encounter, hero);
            Assert.IsNotNull(wolf, "the wolf joins");
            Assert.AreEqual("Ash", wolf.Name);
            Assert.AreEqual(CombatSide.Allies, wolf.Side);
            AnimalCompanions.JoinAll(encounter);
            Assert.AreEqual(1, encounter.Combatants.Count(c => c.CompanionOf == hero), "only once");

            var command = CombatActions.For(hero).OfType<CommandCompanionAction>().Single();
            Assert.IsNull(command.WhyNot(encounter, hero, ActionTarget.None));
            var foeHp = foe.Creature.HitPoints;
            for (var i = 0; i < 6; i++)
            {
                dice.Enqueue(19, 6);
            }

            encounter.Perform(command, ActionTarget.None);
            Assert.Less(foe.Creature.HitPoints, foeHp, "the wolf ran in and bit");
            Assert.IsNotNull(command.WhyNot(encounter, hero, ActionTarget.None), "once a turn");
            Assert.AreEqual(2, hero.Creature.Turn.ActionsRemaining, "Command costs 1 action");
        }

        [Test]
        public void TheAnimalCompanionFeat_PicksAType()
        {
            var feat = Registry.Get<FeatData>("feat.animal-companion");
            Assert.AreEqual(FeatChoiceKind.AnimalCompanion, feat.Choice.Kind);
            Assert.IsFalse(feat.NeedsEngineSupport);
        }
    }
}
