using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Rules.Dice;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>HH-3: Hunt Prey and the hunter's edges (Player Core, checked on AoN).</summary>
    public class HuntPreyTests
    {
        private static (Encounter, Combatant, Combatant, Combatant, ScriptedDiceRoller) Setup(string edge)
        {
            var dice = new ScriptedDiceRoller();
            var ranger = Party("build.quickstart-fighter", 0, 0);
            ranger.HuntersEdge = edge;
            var prey = Enemy(0, 5, 1);
            var other = Enemy(5, 0, 2);
            var encounter = StartWithFirstActing(dice, null, ranger, prey, other);
            var hunt = new RangerHuntPreyAction();
            Assert.IsNull(hunt.WhyNot(encounter, ranger, ActionTarget.For(prey)));
            encounter.Perform(hunt, ActionTarget.For(prey));
            Assert.AreSame(prey, ranger.Prey);
            return (encounter, ranger, prey, other, dice);
        }

        [Test]
        public void Flurry_LowersTheMultipleAttackPenalty_AgainstThePreyOnly()
        {
            var (encounter, ranger, prey, other, dice) = Setup(HuntPrey.Flurry);
            var strike = new StrikeAction(ranger.MeleeWeapon);
            var first = strike.Preview(encounter, ranger, prey).Attack.Modifier;
            dice.Enqueue(2, 1);
            encounter.Perform(strike, ActionTarget.For(other));
            var agile = ranger.MeleeWeapon.IsAgile;
            Assert.AreEqual(first + (agile ? -2 : -3), strike.Preview(encounter, ranger, prey).Attack.Modifier, "−3 (agile −2) against the prey");
            Assert.AreEqual(first + (agile ? -4 : -5), strike.Preview(encounter, ranger, other).Attack.Modifier, "the usual penalty against anyone else");
        }

        [Test]
        public void Precision_AddsADieToTheFirstHitEachRound()
        {
            var (encounter, ranger, prey, _, dice) = Setup(HuntPrey.Precision);
            prey.Creature.GainTemporaryHitPoints(500);
            var strike = new StrikeAction(ranger.MeleeWeapon);
            dice.Enqueue(15, 4, 8);
            var first = encounter.Perform(strike, ActionTarget.For(prey)).Strike;
            Assert.IsTrue(first.Damage.Rolls.Any(r => r.Expression.Sides == 8 && r.Expression.Count == 1 && r.Total == 8), "1d8 precision");
            dice.Enqueue(19, 4);
            var second = encounter.Perform(strike, ActionTarget.For(prey)).Strike;
            Assert.AreEqual(1, second.Damage.Rolls.Count, "only once a round");
        }

        [Test]
        public void Outwit_GivesPlusOneAcAgainstThePrey()
        {
            var (encounter, ranger, prey, other, _) = Setup(HuntPrey.Outwit);
            var fromPrey = new StrikeAction(prey.MeleeWeapon).Preview(encounter, prey, ranger).ArmorClass.Dc;
            var fromOther = new StrikeAction(other.MeleeWeapon).Preview(encounter, other, ranger).ArmorClass.Dc;
            Assert.AreEqual(fromOther + 1, fromPrey);
        }

        [Test]
        public void ANewPrey_ReplacesTheOld()
        {
            var (encounter, ranger, prey, other, _) = Setup(null);
            encounter.Perform(new RangerHuntPreyAction(), ActionTarget.For(other));
            Assert.AreSame(other, ranger.Prey);
            Assert.IsFalse(HuntPrey.IsPrey(ranger, prey));
        }
    }
}
