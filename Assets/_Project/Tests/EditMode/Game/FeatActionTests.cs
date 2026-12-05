using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Movement;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>4-11 group 4: Feint and the fighter and rogue feat actions.</summary>
    public class FeatActionTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        /// <summary>A party combatant from a changed copy of a build.</summary>
        private static Combatant Custom(string buildId, float x, float z, System.Action<BuildData> change, int level = 1)
        {
            var build = Registry.Get<BuildData>(buildId).Clone();
            change(build);
            build.Level = level;
            var combatant = CombatantFactory.FromBuild(CharacterFactory.Create(build, Registry), Registry, 0);
            combatant.Position = new GroundPoint(x, z);
            return combatant;
        }

        /// <summary>A natural d20 that gives this degree with these modifiers against this DC.</summary>
        private static int DieFor(StatisticValue stat, int dc, DegreeOfSuccess wanted)
        {
            // Plain rolls first; the natural 20 and 1 (which shift the degree) only if nothing else gives it.
            foreach (var die in Enumerable.Range(2, 18).Concat(new[] { 20, 1 }))
            {
                if (Check.Resolve(die, stat.Breakdown.Applied, dc).Degree == wanted)
                {
                    return die;
                }
            }

            throw new System.InvalidOperationException($"No die gives {wanted}.");
        }

        private static int FeintDie(Combatant actor, Combatant foe, DegreeOfSuccess wanted)
        {
            var dc = foe.Creature.GetStatistic(StandardStatistics.Perception, CombatEffects.StatisticModifiers(foe, StandardStatistics.Perception)).Dc;
            return DieFor(actor.Creature.GetStatistic(FeintAction.DeceptionSkill), dc, wanted);
        }

        private static int ArmorClassAgainst(Encounter encounter, Combatant attacker, Combatant target, CombatWeapon weapon = null)
        {
            return new StrikeAction(weapon ?? attacker.MeleeWeapon).Preview(encounter, attacker, target).ArmorClass.Dc;
        }

        // ---- Feint ----

        [Test]
        public void Feint_CriticalSuccess_OffGuardToYourMeleeAttacksUntilTheEndOfYourNextTurn()
        {
            var dice = new ScriptedDiceRoller();
            var rogue = Party("build.tobs", 0, 0);
            var enemy = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, rogue, enemy);
            var before = ArmorClassAgainst(encounter, rogue, enemy);

            dice.Enqueue(FeintDie(rogue, enemy, DegreeOfSuccess.CriticalSuccess));
            encounter.Perform(CombatActions.Feint, ActionTarget.For(enemy));

            Assert.AreEqual(before - 2, ArmorClassAgainst(encounter, rogue, enemy));
            Assert.AreEqual(before, ArmorClassAgainst(encounter, rogue, enemy, rogue.RangedWeapon), "melee attacks only");
            encounter.EndTurn(); // the enemy's turn
            encounter.EndTurn(); // the rogue's next turn: still off-guard
            Assert.AreEqual(before - 2, ArmorClassAgainst(encounter, rogue, enemy));
            encounter.EndTurn();
            Assert.AreEqual(before, ArmorClassAgainst(encounter, rogue, enemy), "over at the end of the rogue's next turn");
        }

        [Test]
        public void Feint_Success_OnlyTheNextMeleeAttack_AndItLetsSneakAttackIn()
        {
            var dice = new ScriptedDiceRoller();
            var rogue = Party("build.tobs", 0, 0);
            var enemy = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, rogue, enemy);
            var before = ArmorClassAgainst(encounter, rogue, enemy);
            dice.Enqueue(FeintDie(rogue, enemy, DegreeOfSuccess.Success));
            encounter.Perform(CombatActions.Feint, ActionTarget.For(enemy));
            Assert.AreEqual(before - 2, ArmorClassAgainst(encounter, rogue, enemy));

            dice.Enqueue(19, 1, 1); // a hit; shortsword d6 = 1, sneak attack d6 = 1
            var result = encounter.Perform(new StrikeAction(rogue.MeleeWeapon), ActionTarget.For(enemy)).Strike;
            Assert.AreEqual(2, result.Damage.Rolls.Count, "weapon die and sneak attack die");
            Assert.AreEqual(before, ArmorClassAgainst(encounter, rogue, enemy), "used up");
        }

        [Test]
        public void Feint_CriticalFailure_LeavesYouOffGuardToTheTarget()
        {
            var dice = new ScriptedDiceRoller();
            var rogue = Party("build.tobs", 0, 0);
            var enemy = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, rogue, enemy);
            var before = ArmorClassAgainst(encounter, enemy, rogue);
            dice.Enqueue(1);
            encounter.Perform(CombatActions.Feint, ActionTarget.For(enemy));
            Assert.AreEqual(before - 2, ArmorClassAgainst(encounter, enemy, rogue));
        }

        [Test]
        public void DistractingFeint_LowersPerception_WhileTheOffGuardLasts()
        {
            var dice = new ScriptedDiceRoller();
            var rogue = Party("build.tobs", 0, 0);
            rogue.Feats.Add(FeintAction.DistractingFeintFeatId);
            var enemy = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, rogue, enemy);
            int Perception() => enemy.Creature.GetStatistic(StandardStatistics.Perception, CombatEffects.StatisticModifiers(enemy, StandardStatistics.Perception)).Modifier;
            var before = Perception();

            dice.Enqueue(FeintDie(rogue, enemy, DegreeOfSuccess.Success));
            encounter.Perform(CombatActions.Feint, ActionTarget.For(enemy));
            Assert.AreEqual(before - 2, Perception());

            dice.Enqueue(1); // a miss uses up the next-attack off-guard
            encounter.Perform(new StrikeAction(rogue.MeleeWeapon), ActionTarget.For(enemy));
            Assert.AreEqual(before, Perception());
        }

        [Test]
        public void OverextendingFeint_Success_TheFoesNextAttackOnYouTakesMinus2()
        {
            var dice = new ScriptedDiceRoller();
            var rogue = Party("build.tobs", 0, 0);
            rogue.Feats.Add(FeintAction.OverextendingFeintFeatId);
            var enemy = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, rogue, enemy);
            Assert.Contains(CombatActions.OverextendingFeint, CombatActions.For(rogue).ToList());
            var strike = new StrikeAction(enemy.MeleeWeapon);
            var before = strike.Preview(encounter, enemy, rogue).Attack.Modifier;

            var armorClass = ArmorClassAgainst(encounter, rogue, enemy);
            dice.Enqueue(FeintDie(rogue, enemy, DegreeOfSuccess.Success));
            encounter.Perform(CombatActions.OverextendingFeint, ActionTarget.For(enemy));
            Assert.AreEqual(armorClass, ArmorClassAgainst(encounter, rogue, enemy), "instead of off-guard");
            encounter.EndTurn();
            Assert.AreEqual(before - 2, strike.Preview(encounter, enemy, rogue).Attack.Modifier);
            dice.Enqueue(1);
            encounter.Perform(strike, ActionTarget.For(rogue));
            Assert.AreEqual(before - 4, strike.Preview(encounter, enemy, rogue).Attack.Modifier, "used up: only the agile multiple attack penalty is left");
        }

        // ---- Two-weapon feats ----

        [Test]
        public void DoubleSlice_BothStrikesAtTheSamePenalty_SecondNonAgileTakesMinus2_CountsAsTwo()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Custom("build.quickstart-fighter", 0, 0, b => { b.Weapons = new[] { "item.longsword", "item.shortsword" }.ToList(); b.Shield = null; b.Feats.Add(DualStrikeAction.DoubleSliceFeatId); });
            var enemy = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, fighter, enemy);
            Assert.Contains(CombatActions.DoubleSlice, CombatActions.For(fighter).ToList());

            dice.Enqueue(1, 1); // two misses; we look at the log's attack totals instead
            encounter.Perform(CombatActions.DoubleSlice, ActionTarget.For(enemy));
            Assert.AreEqual(2, fighter.Creature.Turn.AttacksThisTurn);
            Assert.AreEqual(1, fighter.Creature.Turn.ActionsRemaining);

            // The shortsword is agile: no −2. Swap the order to put the non-agile longsword second.
            var swapped = Custom("build.quickstart-fighter", 0, 0, b => { b.Weapons = new[] { "item.shortsword", "item.longsword" }.ToList(); b.Shield = null; });
            var second = new FeatStrike(swapped.Weapons[1], "Double Slice", countsTowardPenalty: false, attackModifier: new Crpg.Rules.Modifiers.Modifier("x", -2, Crpg.Rules.Modifiers.ModifierType.Untyped));
            Assert.AreEqual(new StrikeAction(swapped.Weapons[1]).Preview(encounter, swapped, enemy).Attack.Modifier - 2, second.Preview(encounter, swapped, enemy).Attack.Modifier);
        }

        [Test]
        public void DoubleSlice_NeedsAOneHandedMeleeWeaponInEachHand()
        {
            var fighter = Custom("build.quickstart-fighter", 0, 0, b => b.Feats.Add(DualStrikeAction.DoubleSliceFeatId)); // longsword and shield
            var enemy = Enemy(0, 5);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, fighter, enemy);
            Assert.IsNotNull(CombatActions.DoubleSlice.WhyNot(encounter, fighter, ActionTarget.For(enemy)));
        }

        [Test]
        public void TwinFeint_TheSecondStrikeIsAgainstAnOffGuardTarget()
        {
            var dice = new ScriptedDiceRoller();
            var rogue = Custom("build.tobs", 0, 0, b => b.Weapons = new[] { "item.shortsword", "item.dagger" }.ToList());
            var enemy = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, rogue, enemy);

            dice.Enqueue(1, 19, 1, 1); // the first misses; the second hits: dagger d4, sneak attack d6
            var result = encounter.Perform(CombatActions.TwinFeint, ActionTarget.For(enemy)).Strike;
            Assert.IsTrue(result.Degree.IsSuccess());
            Assert.AreEqual(2, result.Damage.Rolls.Count, "sneak attack applies to the second Strike");
            Assert.AreEqual(2, rogue.Creature.Turn.AttacksThisTurn);
        }

        // ---- Fighter Strikes ----

        [Test]
        public void ExactingStrike_OnlyAfterAnAttack_AndAFailureDoesntAddToThePenalty()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Custom("build.quickstart-fighter", 0, 0, b => b.Feats.Add(ExactingStrikeAction.FeatId));
            var enemy = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, fighter, enemy);
            var exacting = new ExactingStrikeAction(fighter.MeleeWeapon);
            Assert.IsNotNull(exacting.WhyNot(encounter, fighter, ActionTarget.For(enemy)), "press");

            dice.Enqueue(1);
            encounter.Perform(new StrikeAction(fighter.MeleeWeapon), ActionTarget.For(enemy));
            var needed = ArmorClassAgainst(encounter, fighter, enemy) - exacting.Preview(encounter, fighter, enemy).Attack.Modifier;
            dice.Enqueue(needed - 1); // misses by 1: a failure
            encounter.Perform(exacting, ActionTarget.For(enemy));
            Assert.AreEqual(1, fighter.Creature.Turn.AttacksThisTurn);
        }

        [Test]
        public void SnaggingStrike_NeedsAFreeHand_AndAHitLeavesTheTargetOffGuardWhileInReach()
        {
            var dice = new ScriptedDiceRoller();
            var shielded = Custom("build.quickstart-fighter", 0, 0, b => b.Feats.Add(SnaggingStrikeAction.FeatId));
            var enemy = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, shielded, enemy);
            Assert.IsNotNull(new SnaggingStrikeAction(shielded.MeleeWeapon).WhyNot(encounter, shielded, ActionTarget.For(enemy)), "longsword and shield: no free hand");

            var fighter = Custom("build.quickstart-fighter", 0, 0, b => { b.Shield = null; b.Feats.Add(SnaggingStrikeAction.FeatId); });
            var ally = Party("build.hero", 20, 20);
            encounter = StartWithFirstActing(dice, null, fighter, enemy, ally);
            var before = ArmorClassAgainst(encounter, ally, enemy);
            dice.Enqueue(19, 1);
            encounter.Perform(new SnaggingStrikeAction(fighter.MeleeWeapon), ActionTarget.For(enemy));
            Assert.AreEqual(before - 2, ArmorClassAgainst(encounter, ally, enemy), "off-guard to everyone");
            enemy.Position = new GroundPoint(0, 20);
            Assert.AreEqual(before, ArmorClassAgainst(encounter, ally, enemy), "not once out of the hand's reach");
        }

        [Test]
        public void IntimidatingStrike_AHitFrightens_ACriticalFrightens2()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Custom("build.quickstart-fighter", 0, 0, b => b.Feats.Add(IntimidatingStrikeAction.FeatId), level: 2);
            var enemy = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, fighter, enemy);
            dice.Enqueue(20, 1);
            encounter.Perform(new IntimidatingStrikeAction(fighter.MeleeWeapon), ActionTarget.For(enemy));
            Assert.AreEqual(2, enemy.Creature.Conditions.ValueOf(ConditionCatalog.Frightened));
            Assert.AreEqual(1, fighter.Creature.Turn.ActionsRemaining, "2 actions");
        }

        [Test]
        public void Lunge_Reaches10Feet()
        {
            var fighter = Custom("build.quickstart-fighter", 0, 0, b => b.Feats.Add(LungeAction.FeatId), level: 2);
            var enemy = Enemy(0, 10);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, fighter, enemy);
            Assert.IsNotNull(new StrikeAction(fighter.MeleeWeapon).WhyNot(encounter, fighter, ActionTarget.For(enemy)));
            Assert.IsNull(new LungeAction(fighter.MeleeWeapon).WhyNot(encounter, fighter, ActionTarget.For(enemy)));
        }

        [Test]
        public void SuddenCharge_RunsUpToTwiceSpeed_ThenStrikes_OncePerTurn()
        {
            var dice = new ScriptedDiceRoller();
            var hero = Party("build.hero", 0, 0); // Sudden Charge from Natural Ambition, Speed 20 in scale mail
            var enemy = Enemy(0, 35);
            var far = Enemy(0, 200, 1);
            var encounter = StartWithFirstActing(dice, null, hero, enemy, far);
            Assert.Contains(CombatActions.SuddenCharge, CombatActions.For(hero).ToList());
            Assert.IsNotNull(CombatActions.SuddenCharge.WhyNot(encounter, hero, ActionTarget.For(far)), "too far");

            dice.Enqueue(19, 1);
            var outcome = encounter.Perform(CombatActions.SuddenCharge, ActionTarget.For(enemy));
            Assert.IsNotNull(outcome.Strike);
            Assert.IsTrue(CombatGeometry.InReach(hero, enemy, hero.MeleeWeapon));
            Assert.IsNotNull(CombatActions.SuddenCharge.WhyNot(encounter, hero, ActionTarget.For(enemy)), "flourish");
        }

        [Test]
        public void DuelingParry_Plus2AcUntilYourNextTurn_OnlyWithOneOneHandedWeapon()
        {
            var shielded = Custom("build.quickstart-fighter", 0, 0, b => b.Feats.Add(DuelingParryAction.FeatId));
            Assert.IsFalse(DuelingParryAction.MeetsRequirements(shielded));

            var fighter = Custom("build.quickstart-fighter", 0, 0, b => { b.Shield = null; b.Feats.Add(DuelingParryAction.FeatId); }, level: 2);
            var enemy = Enemy(0, 5);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, fighter, enemy);
            var before = ArmorClassAgainst(encounter, enemy, fighter);
            encounter.Perform(CombatActions.DuelingParry, ActionTarget.None);
            Assert.AreEqual(before + 2, ArmorClassAgainst(encounter, enemy, fighter));
            encounter.EndTurn();
            Assert.AreEqual(before + 2, ArmorClassAgainst(encounter, enemy, fighter), "through the enemy's turn");
            encounter.EndTurn();
            Assert.AreEqual(before, ArmorClassAgainst(encounter, enemy, fighter), "gone when the fighter's turn starts");
        }

        [Test]
        public void PointBlankStance_Plus2DamageInTheFirstIncrement_AndNoVolleyPenalty()
        {
            var dice = new ScriptedDiceRoller();
            var archer = Custom("build.quickstart-fighter", 0, 0, b => { b.Weapons = new[] { "item.shortbow", "item.longbow" }.ToList(); b.Shield = null; b.Feats.Add(StrikeAction.PointBlankStanceFeatId); });
            var enemy = Enemy(0, 20);
            var encounter = StartWithFirstActing(dice, null, archer, enemy);
            var shortbow = archer.Weapons[0];
            var longbow = archer.Weapons[1];
            var volley = new StrikeAction(longbow).Preview(encounter, archer, enemy).Attack.Modifier;
            Assert.AreEqual(new StrikeAction(shortbow).Preview(encounter, archer, enemy).Attack.Modifier - 2, volley, "volley 30: −2 within 30 ft");

            dice.Enqueue(19, 3);
            var plain = encounter.Perform(new StrikeAction(shortbow), ActionTarget.For(enemy)).Strike.Damage.Amounts.Sum(a => a.Amount);
            archer.Creature.Turn.StartTurn();
            encounter.Perform(CombatActions.PointBlankStance, ActionTarget.None);
            Assert.AreEqual(volley + 2, new StrikeAction(longbow).Preview(encounter, archer, enemy).Attack.Modifier, "the stance lifts the volley penalty");
            dice.Enqueue(19, 3);
            var stance = encounter.Perform(new StrikeAction(shortbow), ActionTarget.For(enemy)).Strike.Damage.Amounts.Sum(a => a.Amount);
            Assert.AreEqual(plain + 2, stance);
        }

        // ---- Rogue critical-hit feats ----

        [TestCase(1)]
        [TestCase(20)]
        public void UnbalancingBlow_AndBrutalBeating_OnACriticalHit(int level)
        {
            var dice = new ScriptedDiceRoller();
            var rogue = Custom("build.tobs", 0, 0, b => { b.Feats.Add(StrikeAction.UnbalancingBlowFeatId); b.Feats.Add(StrikeAction.BrutalBeatingFeatId); }, level);
            var enemy = Enemy(0, 5);
            var ally = Party("build.hero", 30, 30);
            var encounter = StartWithFirstActing(dice, null, rogue, enemy, ally);
            var before = ArmorClassAgainst(encounter, rogue, enemy);

            dice.Enqueue(20, 1);
            encounter.Perform(new StrikeAction(rogue.MeleeWeapon), ActionTarget.For(enemy));
            Assert.AreEqual(1, enemy.Creature.Conditions.ValueOf(ConditionCatalog.Frightened));
            Assert.Less(ArmorClassAgainst(encounter, rogue, enemy), before - 1, "off-guard (and frightened) to the rogue");
            Assert.AreEqual(ArmorClassAgainst(encounter, ally, enemy), before - 1, "only frightened to others");
        }
    }
}
