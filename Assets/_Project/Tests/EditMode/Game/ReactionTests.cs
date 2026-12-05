using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Reactions;
using Crpg.Game.Movement;
using Crpg.Game.Party;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Dice;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>4-11 group 3: reactions (Reactive Strike, Shield Block, Nimble Dodge, Reactive Shield, You're Next) and Demoralize.</summary>
    public class ReactionTests
    {
        private const string Fighter = "build.quickstart-fighter"; // longsword, steel shield (Hardness 5, HP 20, BT 10)
        private const string Rogue = "build.tobs";

        /// <summary>The natural d20 the cutthroat needs to hit this target exactly (its shortsword is +9).</summary>
        private static int ExactHit(Encounter encounter, Combatant enemy, Combatant target)
        {
            return new StrikeAction(enemy.MeleeWeapon).Preview(encounter, enemy, target).ArmorClass.Dc - 9;
        }

        // ---- Reactive Strike ----

        [Test]
        public void ReactiveStrike_HitsAFoeStridingAway_AndCanDropIt()
        {
            var dice = new ScriptedDiceRoller();
            var enemy = Enemy(0, 5);
            var fighter = Party(Fighter, 0, 0);
            var encounter = StartWithFirstActing(dice, null, enemy, fighter);
            enemy.Creature.TakeDamage(15); // 4 HP left

            dice.Enqueue(20, 4); // a natural 20 crits; the longsword's d8 = 4
            encounter.Perform(CombatActions.Stride, ActionTarget.At(new GroundPoint(0, 30)));

            Assert.AreEqual(0, fighter.Creature.Turn.ReactionsRemaining, "the reaction is spent");
            Assert.IsFalse(enemy.CanFight);
            Assert.AreEqual(5f, enemy.Position.Z, 0.01f, "dropped before it moved");
        }

        [Test]
        public void ReactiveStrike_IgnoresTheMultipleAttackPenalty()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var enemy = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, fighter, enemy);
            var strike = new StrikeAction(fighter.MeleeWeapon);
            var normal = strike.Preview(encounter, fighter, enemy).Attack.Modifier;
            fighter.Creature.Turn.RecordAttack(2);

            var reactive = new ReactiveStrikeAttack(fighter.MeleeWeapon);
            Assert.AreEqual(normal, reactive.Preview(encounter, fighter, enemy).Attack.Modifier);
            Assert.Less(strike.Preview(encounter, fighter, enemy).Attack.Modifier, normal);
        }

        [Test]
        public void ReactiveStrike_NotOutsideReach_NorWhenSwitchedOff()
        {
            var dice = new ScriptedDiceRoller();
            var enemy = Enemy(0, 20);
            var fighter = Party(Fighter, 0, 0);
            var encounter = StartWithFirstActing(dice, null, enemy, fighter);

            encounter.Perform(CombatActions.Stride, ActionTarget.At(new GroundPoint(10, 20)));
            Assert.AreEqual(1, fighter.Creature.Turn.ReactionsRemaining, "out of reach");

            enemy.Position = new GroundPoint(0, 5);
            fighter.DisabledReactions.Add(CombatReactions.ReactiveStrike.Id);
            encounter.Perform(CombatActions.Stride, ActionTarget.At(new GroundPoint(0, 25)));
            Assert.AreEqual(1, fighter.Creature.Turn.ReactionsRemaining, "switched off");
        }

        [Test]
        public void Mobility_AShortStrideDoesntTriggerReactions_ALongOneDoes()
        {
            var dice = new ScriptedDiceRoller();
            var enemy = Enemy(0, 5);
            enemy.Feats.Add(StrideAction.MobilityFeatId);
            var fighter = Party(Fighter, 0, 0);
            var encounter = StartWithFirstActing(dice, null, enemy, fighter);

            encounter.Perform(CombatActions.Stride, ActionTarget.At(new GroundPoint(0, 10))); // 5 ft, half Speed is 12.5
            Assert.AreEqual(1, fighter.Creature.Turn.ReactionsRemaining);

            enemy.Position = new GroundPoint(0, 5);
            dice.Enqueue(1); // a miss
            encounter.Perform(CombatActions.Stride, ActionTarget.At(new GroundPoint(0, 25)));
            Assert.AreEqual(0, fighter.Creature.Turn.ReactionsRemaining);
        }

        [Test]
        public void ReactiveStrike_ACriticalHitDisruptsAManipulateAction_AndAnswersRangedAttacks()
        {
            var dice = new ScriptedDiceRoller();
            var hero = Party("build.hero", 0, 0);
            var guard = Enemy(0, 5);
            guard.Features.Add(ReactiveStrikeReaction.FeatureId);
            var encounter = StartWithFirstActing(dice, null, hero, guard);

            dice.Enqueue(20, 3);
            var trigger = encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.Manipulate, hero));
            Assert.IsTrue(trigger.Disrupted);

            guard.Creature.Turn.StartTurn();
            dice.Enqueue(10, 3); // not a critical: no disruption, but still a ranged-attack answer next
            Assert.IsFalse(encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.Manipulate, hero)).Disrupted);

            guard.Creature.Turn.StartTurn();
            dice.Enqueue(10, 3);
            encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.RangedAttack, hero, guard));
            Assert.AreEqual(0, guard.Creature.Turn.ReactionsRemaining);
        }

        // ---- Shield Block ----

        [Test]
        public void ShieldBlock_StopsHardness_AndTheShieldTakesTheRest_UntilItBreaks()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var enemy = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, fighter, enemy);
            fighter.DisabledReactions.Add(CombatReactions.ReactiveStrike.Id);
            encounter.Perform(CombatActions.RaiseShield, ActionTarget.None);
            encounter.EndTurn();
            var before = fighter.Creature.HitPoints;

            dice.Enqueue(20, 6); // critical: (6 + 2) x 2 = 16 piercing
            var result = encounter.Perform(new StrikeAction(enemy.MeleeWeapon), ActionTarget.For(fighter)).Strike;

            Assert.AreEqual(DegreeOfSuccess.CriticalSuccess, result.Degree);
            Assert.AreEqual(11, before - fighter.Creature.HitPoints, "16 - Hardness 5");
            Assert.AreEqual(9, fighter.Shield.HitPoints, "20 - 11");
            Assert.IsTrue(fighter.Shield.IsBroken, "at or below the Broken Threshold of 10");
            Assert.AreEqual(0, fighter.ShieldBonus, "a broken shield gives no AC");
        }

        [Test]
        public void ShieldBlock_OnlyWithTheShieldRaised()
        {
            var dice = new ScriptedDiceRoller();
            var enemy = Enemy(0, 5);
            var fighter = Party(Fighter, 0, 0);
            var encounter = StartWithFirstActing(dice, null, enemy, fighter);

            dice.Enqueue(20, 6);
            encounter.Perform(new StrikeAction(enemy.MeleeWeapon), ActionTarget.For(fighter));
            Assert.AreEqual(20, fighter.Shield.HitPoints);
            Assert.AreEqual(1, fighter.Creature.Turn.ReactionsRemaining);
        }

        [Test]
        public void ShieldDamage_CanBeCarriedBetweenFights()
        {
            var shield = new CombatShield("item.steel-shield", "steel shield", 2, 5, 20, 10) { Damage = 12 };
            Assert.AreEqual(8, shield.HitPoints);
            Assert.IsTrue(shield.IsBroken);
            shield.Damage = 0;
            Assert.IsFalse(shield.IsBroken);
        }

        [Test]
        public void PartyMember_KeepsShieldWearAndReactionSwitches_FromFightToFight()
        {
            var registry = TestContent.Loaded.Registry;
            var member = new PartyMember(registry.Get<BuildData>(Fighter).Clone(), registry);
            member.DisabledReactions.Add(CombatReactions.ReactiveStrike.Id);

            var first = CombatantFactory.FromBuild(member.Built, registry, 0);
            member.JoinFight(first);
            Assert.IsTrue(first.DisabledReactions.Contains(CombatReactions.ReactiveStrike.Id));
            member.DisabledReactions.Remove(CombatReactions.ReactiveStrike.Id);
            Assert.IsFalse(first.DisabledReactions.Contains(CombatReactions.ReactiveStrike.Id), "a switch flipped mid-fight applies at once");
            first.Shield.TakeDamage(7);
            member.LeaveFight(first);

            var second = CombatantFactory.FromBuild(member.Built, registry, 0);
            member.JoinFight(second);
            Assert.AreEqual(13, second.Shield.HitPoints);
        }

        // ---- Nimble Dodge and Reactive Shield ----

        [Test]
        public void NimbleDodge_TurnsAnExactHitIntoAMiss()
        {
            var dice = new ScriptedDiceRoller();
            var enemy = Enemy(0, 5);
            var rogue = Party(Rogue, 0, 0);
            rogue.Feats.Add(NimbleDodgeReaction.FeatId);
            var encounter = StartWithFirstActing(dice, null, enemy, rogue);

            dice.Enqueue(ExactHit(encounter, enemy, rogue));
            var result = encounter.Perform(new StrikeAction(enemy.MeleeWeapon), ActionTarget.For(rogue)).Strike;
            Assert.AreEqual(DegreeOfSuccess.Failure, result.Degree);
            Assert.AreEqual(0, rogue.Creature.Turn.ReactionsRemaining);
        }

        [Test]
        public void ReactiveShield_RaisesTheShieldWhenThatTurnsTheHitAside_ButNotWhenItWouldnt()
        {
            var dice = new ScriptedDiceRoller();
            var enemy = Enemy(0, 5);
            var fighter = Party(Fighter, 0, 0);
            fighter.Feats.Add(ReactiveShieldReaction.FeatId);
            var encounter = StartWithFirstActing(dice, null, enemy, fighter);
            var exact = ExactHit(encounter, enemy, fighter);

            dice.Enqueue(exact + 4, 3); // beats the shield too: no point reacting
            Assert.AreEqual(DegreeOfSuccess.Success, encounter.Perform(new StrikeAction(enemy.MeleeWeapon), ActionTarget.For(fighter)).Strike.Degree);
            Assert.IsFalse(fighter.ShieldRaised);

            dice.Enqueue(exact + 5); // +5 more makes up the agile multiple attack penalty (-4) and hits by 1
            var second = encounter.Perform(new StrikeAction(enemy.MeleeWeapon), ActionTarget.For(fighter)).Strike;
            Assert.AreEqual(DegreeOfSuccess.Failure, second.Degree);
            Assert.IsTrue(fighter.ShieldRaised);
        }

        // ---- Demoralize and You're Next ----

        [Test]
        public void Demoralize_FrightensOnASuccess_AndOnlyOncePerFoe()
        {
            var dice = new ScriptedDiceRoller();
            var hero = Party("build.hero", 0, 0);
            var enemy = Enemy(0, 20);
            var far = Enemy(0, 40, 1);
            var encounter = StartWithFirstActing(dice, null, hero, enemy, far);
            var demoralize = new DemoralizeAction();

            Assert.IsNotNull(demoralize.WhyNot(encounter, hero, ActionTarget.For(far)), "beyond 30 feet");
            dice.Enqueue(20);
            encounter.Perform(demoralize, ActionTarget.For(enemy));
            Assert.GreaterOrEqual(enemy.Creature.Conditions.ValueOf(ConditionCatalog.Frightened), 1);
            Assert.IsNotNull(demoralize.WhyNot(encounter, hero, ActionTarget.For(enemy)), "immune now");
        }

        [Test]
        public void Demoralize_ACriticalFailureDoesNothing()
        {
            var dice = new ScriptedDiceRoller();
            var hero = Party("build.hero", 0, 0);
            var enemy = Enemy(0, 20);
            var encounter = StartWithFirstActing(dice, null, hero, enemy);
            dice.Enqueue(1);
            encounter.Perform(new DemoralizeAction(), ActionTarget.For(enemy));
            Assert.AreEqual(0, enemy.Creature.Conditions.ValueOf(ConditionCatalog.Frightened));
        }

        [Test]
        public void YoureNext_DemoralizesTheNearestFoe_AfterADrop()
        {
            var dice = new ScriptedDiceRoller();
            var rogue = Party(Rogue, 0, 0);
            rogue.Feats.Add(YoureNextReaction.FeatId);
            var victim = Enemy(0, 5);
            var next = Enemy(0, 30, 1);
            var encounter = StartWithFirstActing(dice, null, rogue, victim, next);
            victim.Creature.TakeDamage(18); // 1 HP left

            dice.Enqueue(15, 4, 20); // hit; shortsword d6 (no flank, so no sneak attack); then the Intimidation roll
            encounter.Perform(new StrikeAction(rogue.Weapons.First(w => !w.IsRanged)), ActionTarget.For(victim));

            Assert.IsFalse(victim.CanFight);
            Assert.GreaterOrEqual(next.Creature.Conditions.ValueOf(ConditionCatalog.Frightened), 1);
            Assert.IsTrue(next.DemoralizedBy.Contains(rogue.Id));
            Assert.AreEqual(0, rogue.Creature.Turn.ReactionsRemaining);
        }
    }
}
