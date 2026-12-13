using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Movement;
using Crpg.Game.Spells;
using Crpg.Rules.Checks;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>U-5: the rules report each visual beat of combat (hits, misses, spells) for the game to show.</summary>
    public class CombatFxTests
    {
        private const string Fighter = "build.quickstart-fighter";

        [TestCase(20, DegreeOfSuccess.CriticalSuccess)]
        [TestCase(1, DegreeOfSuccess.CriticalFailure)]
        public void Strike_ReportsItsDegreeAndDamage(int roll, DegreeOfSuccess expected)
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 5, 1);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            encounter.Log.DrainFx();
            dice.Enqueue(roll);
            dice.Enqueue(Enumerable.Repeat(1, 12).ToArray());

            encounter.Perform(new StrikeAction(fighter.Weapons.First()), ActionTarget.For(foe), out var why);
            Assert.IsNull(why, why);

            var fx = encounter.Log.DrainFx().Single(f => f.Kind == CombatFxKind.Strike);
            Assert.AreSame(fighter, fx.Source);
            Assert.AreSame(foe, fx.Target);
            Assert.AreEqual(expected, fx.Degree);
            Assert.AreEqual(fx.IsHit, fx.Amount > 0);
            Assert.AreEqual(expected == DegreeOfSuccess.CriticalSuccess, fx.IsHeavy, "a critical hit is heavy (the camera shakes)");
            Assert.IsEmpty(encounter.Log.DrainFx(), "draining empties the queue");
        }

        [Test]
        public void ConeSpell_ReportsItsAreaThenEachCreatureItHits()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var foe = Enemy(0, 10, 1);
            var encounter = StartWithFirstActing(dice, null, vance, foe);
            encounter.Log.DrainFx();
            dice.Enqueue(Enumerable.Repeat(1, 20).ToArray());
            var option = new SpellCastOption(SpellSourceKind.Cantrip, TestContent.Loaded.Registry.Get<SpellData>("spell.breathe-fire"), 1) { Dc = 17 };

            SpellResolver.Cast(encounter, vance, option, 2, ActionTarget.At(new GroundPoint(0, 10)));

            var beats = encounter.Log.DrainFx();
            var cast = beats.First();
            Assert.AreEqual(CombatFxKind.SpellCast, cast.Kind);
            Assert.AreEqual("fire", cast.DamageType);
            Assert.IsNotNull(cast.Area);
            Assert.AreEqual(AreaShape.Cone, cast.Area.Shape);
            var hit = beats.Single(b => b.Kind == CombatFxKind.SpellHit);
            Assert.AreSame(foe, hit.Target);
            Assert.AreEqual(DegreeOfSuccess.CriticalFailure, hit.Degree);
            Assert.Greater(hit.Amount, 0);
            Assert.IsTrue(hit.IsHeavy, "a critically failed save that still hurt is heavy");
        }

        [Test]
        public void Heal_IsReportedAsHealing()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var fighter = Party(Fighter, 0, 5, 1);
            var foe = Enemy(0, 60, 2);
            var encounter = StartWithFirstActing(dice, null, vance, fighter, foe);
            fighter.Creature.TakeDamage(new DamageRoll(new DiceExpression(1, 4), "slashing").Roll(new ScriptedDiceRoller(4)));
            encounter.Log.DrainFx();
            dice.Enqueue(Enumerable.Repeat(1, 10).ToArray());
            var option = new SpellCastOption(SpellSourceKind.Cantrip, TestContent.Loaded.Registry.Get<SpellData>("spell.heal"), 1);

            SpellResolver.Cast(encounter, vance, option, 1, ActionTarget.For(fighter));

            var beats = encounter.Log.DrainFx();
            Assert.IsTrue(beats.First(b => b.Kind == CombatFxKind.SpellCast).Healing);
            Assert.IsTrue(beats.Single(b => b.Kind == CombatFxKind.SpellHit).Healing);
        }
    }
}
