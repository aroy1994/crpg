using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Spells;
using Crpg.Rules.Conditions;
using Crpg.Rules.Dice;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>B-5: spell effects added in pass 2 (concealment, invisibility, fortune, Sanctuary, Command, resistances, Strike effects).</summary>
    public class SpellEffectsPass2Tests
    {
        private const string Fighter = "build.quickstart-fighter";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        /// <summary>Puts a spell's effect on targets as if cast by <paramref name="caster"/> (nothing spent, no reactions).</summary>
        private static void Affect(Encounter encounter, Combatant caster, string spellId, params Combatant[] targets)
        {
            var spell = Registry.Get<SpellData>(spellId);
            var option = new SpellCastOption(SpellSourceKind.Cantrip, spell, System.Math.Max(1, spell.Rank)) { Dc = 17 };
            SpellResolver.Affect(encounter, caster, option, targets, "test");
        }

        [Test]
        public void Blur_ConcealsTheTarget()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, foe, fighter);
            Affect(encounter, fighter, "spell.blur", fighter);

            Assert.AreEqual(5, Encounter.TargetConcealmentDc(foe, fighter));
            dice.Enqueue(4); // the DC 5 flat check fails
            var outcome = encounter.Perform(new StrikeAction(foe.MeleeWeapon), ActionTarget.For(fighter));
            StringAssert.Contains("goes astray", outcome.Summary);
        }

        [Test]
        public void Invisibility_HidesTheTarget_UntilItAttacks_AndSeeTheUnseenSoftensIt()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            Affect(encounter, fighter, "spell.invisibility", fighter);

            Assert.AreEqual(11, Encounter.TargetConcealmentDc(foe, fighter));
            Assert.IsTrue(encounter.IsUnseenBy(fighter, foe), "the foe is off-guard to it");
            Affect(encounter, foe, "spell.see-the-unseen", foe);
            Assert.AreEqual(5, Encounter.TargetConcealmentDc(foe, fighter), "seen as concealed");

            dice.Enqueue(1, 1); // a miss is still hostile
            encounter.Perform(new StrikeAction(fighter.MeleeWeapon), ActionTarget.For(foe));
            Assert.IsFalse(fighter.Creature.Conditions.Has(ConditionCatalog.Invisible));
        }

        [Test]
        public void Sanctuary_AFailedWillSaveWastesTheAttack_ForTheWholeTurn()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, foe, fighter);
            Affect(encounter, fighter, "spell.sanctuary", fighter);

            dice.Enqueue(2); // Will +4 + 2 = 6 vs DC 17: failure
            var first = encounter.Perform(new StrikeAction(foe.MeleeWeapon), ActionTarget.For(fighter));
            StringAssert.Contains("can't bring itself", first.Summary);
            var second = encounter.Perform(new StrikeAction(foe.MeleeWeapon), ActionTarget.For(fighter));
            StringAssert.Contains("can't bring itself", second.Summary);
            Assert.AreEqual(0, dice.Remaining, "no second save this turn");
            Assert.AreEqual(fighter.Creature.MaxHitPoints, fighter.Creature.HitPoints);
        }

        [Test]
        public void SureStrike_RollsTwice_KeepsTheBetter()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            Affect(encounter, fighter, "spell.sure-strike", fighter);

            dice.Enqueue(2, 15, 4); // 2 misses, 15 hits; d8 damage 4
            encounter.Perform(new StrikeAction(fighter.MeleeWeapon), ActionTarget.For(foe));

            Assert.Less(foe.Creature.HitPoints, foe.Creature.MaxHitPoints);
            Assert.IsFalse(fighter.Effects.Any(e => e.Kind == CombatEffectKind.Fortune), "used up");
        }

        [Test]
        public void Command_DropsProne_AndCostsAnActionNextTurn()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            dice.Enqueue(5); // Will +4 + 5 = 9 vs 17: failure
            Affect(encounter, fighter, "spell.command", foe);

            Assert.IsTrue(foe.Creature.Conditions.Has(ConditionCatalog.Prone));
            encounter.EndTurn();
            Assert.AreEqual(foe, encounter.Active);
            Assert.AreEqual(2, foe.Creature.Turn.ActionsRemaining);
        }

        [Test]
        public void ResistEnergy_AndOakenResilience_ComeAndGo()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            Affect(encounter, fighter, "spell.resist-energy", fighter);
            Affect(encounter, fighter, "spell.oaken-resilience", fighter);

            var defenses = fighter.Creature.Defenses;
            Assert.AreEqual(5, defenses.ResistanceTo("fire"), "no foe deals energy: fire");
            Assert.AreEqual(2, defenses.ResistanceTo("piercing"));
            Assert.AreEqual(3, defenses.WeaknessTo("fire"));

            foreach (var effect in fighter.Effects.ToList())
            {
                CombatEffects.Remove(fighter, effect);
            }

            Assert.AreEqual(0, defenses.ResistanceTo("fire"));
            Assert.AreEqual(0, defenses.WeaknessTo("fire"));
        }

        [Test]
        public void RunicWeapon_GivesAnItemBonusAndASecondDie()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            var strike = new StrikeAction(fighter.MeleeWeapon);
            var before = strike.Preview(encounter, fighter, foe).Attack.Modifier;
            Affect(encounter, fighter, "spell.runic-weapon", fighter);

            Assert.AreEqual(before + 1, strike.Preview(encounter, fighter, foe).Attack.Modifier);
            dice.Enqueue(15, 1, 1); // hit; two d8s at 1
            encounter.Perform(strike, ActionTarget.For(foe));
            StringAssert.Contains("1d8 (1) + 1d8 (1)", string.Join(" ", encounter.Log.Entries.Last().Details));
        }

        [Test]
        public void IllOmen_FailedSave_MakesTheNextAttackRollTwiceTakingTheWorse()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, foe, fighter);
            dice.Enqueue(5); // Will failure
            Affect(encounter, fighter, "spell.ill-omen", foe);

            dice.Enqueue(19, 2); // 19 would hit; 2 misses
            encounter.Perform(new StrikeAction(foe.MeleeWeapon), ActionTarget.For(fighter));

            Assert.AreEqual(fighter.Creature.MaxHitPoints, fighter.Creature.HitPoints);
            Assert.IsFalse(foe.Effects.Any(e => e.Kind == CombatEffectKind.Misfortune));
        }
    }
}
