using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Spells;
using Crpg.Rules.Dice;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>B-6: item activations (holy water, invisibility potion, smoke ball).</summary>
    public class ItemsPass2Tests
    {
        private const string Fighter = "build.quickstart-fighter";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static ConsumableData Item(string id) => Registry.Get<ConsumableData>(id);

        [Test]
        public void HolyWater_HurtsOnlyUnholyCreatures()
        {
            Assert.AreEqual(0, ThrowHolyWaterAt(Registry.Get<CreatureData>(Cutthroat)), "a human isn't unholy");
            Assert.Greater(ThrowHolyWaterAt(Registry.Get<CreatureData>("creature.bone-sentry")), 0, "a skeleton is");
        }

        /// <summary>A hit with holy water (a 6 on the die); returns the damage the target took.</summary>
        private static int ThrowHolyWaterAt(CreatureData creature)
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = CombatantFactory.FromCreature(creature, "foe", 1);
            foe.Position = new Crpg.Game.Movement.GroundPoint(0, 10);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            fighter.Pack = new CombatPack(new[] { (Item("item.holy-water"), 1) });

            var before = foe.Creature.HitPoints;
            dice.Enqueue(19, 6);
            encounter.Perform(new BombStrikeAction(Item("item.holy-water"), fighter), ActionTarget.For(foe));
            return before - foe.Creature.HitPoints;
        }

        [Test]
        public void InvisibilityPotion_MakesTheDrinkerInvisible()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 30);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            encounter.Registry = Registry;
            fighter.Pack = new CombatPack(new[] { (Item("item.invisibility-potion"), 1) });

            encounter.Perform(new UseConsumableAction(Item("item.invisibility-potion")), ActionTarget.None);
            Assert.AreEqual(11, Encounter.TargetConcealmentDc(foe, fighter));
            Assert.AreEqual(0, fighter.Pack.Count("item.invisibility-potion"));
        }

        [Test]
        public void SmokeBall_ConcealsTheUser()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 30);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            fighter.Pack = new CombatPack(new[] { (Item("item.smoke-ball-lesser"), 1) });

            encounter.Perform(new UseConsumableAction(Item("item.smoke-ball-lesser")), ActionTarget.None);
            Assert.AreEqual(1, encounter.Zones.Count);
            Assert.AreEqual(5, SpellZones.TargetingDc(encounter, foe, fighter));
        }
    }
}
