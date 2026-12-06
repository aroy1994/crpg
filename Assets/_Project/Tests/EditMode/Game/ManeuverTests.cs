using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Ai;
using Crpg.Game.Movement;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Creatures;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>4-2h: Grapple, Escape, Trip, Shove and Stand, and the conditions they bring (Player Core).</summary>
    public class ManeuverTests
    {
        private const string Fighter = "build.quickstart-fighter";

        /// <summary>A stand-in manipulate action (drinking, using a tool...) for the grabbed flat check.</summary>
        private sealed class FiddleAction : ICombatAction, ITraitedAction
        {
            public int Used { get; private set; }

            public string Id => "test.fiddle";

            public string Name => "Fiddle";

            public ActionTargetKind TargetKind => ActionTargetKind.None;

            public bool IsAttack => false;

            public bool IsManipulate => true;

            public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

            public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target) => null;

            public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
            {
                Used++;
                return new ActionOutcome("fiddles");
            }
        }

        private static Combatant PartyAtLevel(string buildId, int level, float x, float z)
        {
            var registry = TestContent.Loaded.Registry;
            var build = registry.Get<BuildData>(buildId).Clone();
            build.Level = level;
            var combatant = CombatantFactory.FromBuild(CharacterFactory.Create(build, registry), registry, 0);
            combatant.Position = new GroundPoint(x, z);

            // The quickstart fighter carries a shield; set it down so a hand is free for Athletics attacks.
            combatant.Shield = null;
            return combatant;
        }

        /// <summary>A die that gives this degree on the actor's Athletics check (with its current attack penalty) against the DC.</summary>
        private static int AthleticsDie(Combatant actor, int dc, DegreeOfSuccess wanted)
        {
            var penalty = actor.Creature.Turn.NextAttackPenalty(false);
            var stat = actor.Creature.GetStatistic(AthleticsManeuver.AthleticsSkill, penalty != null ? new[] { penalty } : null);
            foreach (var die in Enumerable.Range(2, 18).Concat(new[] { 20, 1 }))
            {
                if (Check.Resolve(die, stat.Breakdown.Applied, dc).Degree == wanted)
                {
                    return die;
                }
            }

            Assert.Fail($"No die gives {wanted}.");
            return 0;
        }

        private static int Dc(Combatant c, string save) => c.Creature.GetStatistic(save).Dc;

        private static (Encounter encounter, ScriptedDiceRoller dice) Fight(params Combatant[] combatants)
        {
            var dice = new ScriptedDiceRoller();
            return (StartWithFirstActing(dice, null, combatants), dice);
        }

        // ---- Grapple ----

        [TestCase(1)]
        [TestCase(20)]
        public void Grapple_Success_GrabsUntilTheEndOfTheGrapplersNextTurn(int level)
        {
            var fighter = PartyAtLevel(Fighter, level, 0, 0);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice) = Fight(fighter, enemy);
            dice.Enqueue(AthleticsDie(fighter, Dc(enemy, StandardStatistics.Fortitude), DegreeOfSuccess.Success));
            Assert.IsNotNull(encounter.Perform(CombatActions.Grapple, ActionTarget.For(enemy)));

            var conditions = enemy.Creature.Conditions;
            Assert.IsTrue(conditions.Has(ConditionCatalog.Grabbed));
            Assert.IsTrue(conditions.IsAffectedBy(ConditionCatalog.OffGuard));
            Assert.IsTrue(conditions.IsImmobilized);
            Assert.AreEqual(1, fighter.Creature.Turn.AttacksThisTurn, "Grapple has the attack trait");

            encounter.EndTurn();          // fighter's turn ends: still held
            Assert.IsTrue(conditions.Has(ConditionCatalog.Grabbed));
            encounter.EndTurn();          // enemy's turn (it may try to Escape; here it just waits)
            Assert.IsTrue(conditions.Has(ConditionCatalog.Grabbed));
            encounter.EndTurn();          // the end of the fighter's next turn lets go
            Assert.IsFalse(conditions.Has(ConditionCatalog.Grabbed));
        }

        [Test]
        public void Grapple_NeedsAFreeHand()
        {
            var fighter = Party(Fighter, 0, 0);
            var enemy = Enemy(0, 5, 1);
            var (encounter, _) = Fight(fighter, enemy);
            Assert.IsNotNull(fighter.Shield);
            StringAssert.Contains("free hand", CombatActions.Grapple.WhyNot(encounter, fighter, ActionTarget.For(enemy)));
        }

        [Test]
        public void Grapple_CriticalSuccess_Restrains_AndRestrainedOnlyAllowsEscape()
        {
            var enemy = Enemy(0, 0, 1);
            var fighter = PartyAtLevel(Fighter, 1, 0, 5);
            var (encounter, dice) = Fight(enemy, fighter);
            encounter.EndTurn();
            dice.Enqueue(AthleticsDie(fighter, Dc(enemy, StandardStatistics.Fortitude), DegreeOfSuccess.CriticalSuccess));
            encounter.Perform(CombatActions.Grapple, ActionTarget.For(enemy));
            Assert.IsTrue(enemy.Creature.Conditions.Has(ConditionCatalog.Restrained));
            encounter.EndTurn();

            Assert.IsNull(encounter.Perform(new StrikeAction(enemy.MeleeWeapon), ActionTarget.For(fighter), out var whyNot));
            StringAssert.Contains("restrained", whyNot);
            Assert.IsNull(encounter.Perform(new FiddleAction(), ActionTarget.None, out whyNot));
            StringAssert.Contains("restrained", whyNot);
            Assert.IsNull(CombatActions.Escape.WhyNot(encounter, enemy, ActionTarget.None));
            Assert.Contains(CombatActions.Escape, CombatActions.For(enemy).ToList());
        }

        [Test]
        public void Grapple_Failure_LetsGo_CriticalFailure_GrapplerFallsProne()
        {
            var fighter = PartyAtLevel(Fighter, 1, 0, 0);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice) = Fight(fighter, enemy);
            var dc = Dc(enemy, StandardStatistics.Fortitude);
            dice.Enqueue(AthleticsDie(fighter, dc, DegreeOfSuccess.Success));
            encounter.Perform(CombatActions.Grapple, ActionTarget.For(enemy));
            dice.Enqueue(AthleticsDie(fighter, dc, DegreeOfSuccess.Failure));
            encounter.Perform(CombatActions.Grapple, ActionTarget.For(enemy));
            Assert.IsFalse(enemy.Creature.Conditions.Has(ConditionCatalog.Grabbed));

            // Critical failure: a target that could Grapple back grabs the grappler instead of tripping them.
            dice.Enqueue(1);
            encounter.Perform(CombatActions.Grapple, ActionTarget.For(enemy));
            Assert.IsTrue(fighter.Creature.Conditions.Has(ConditionCatalog.Grabbed));
            Assert.IsTrue(Grapples.IsHeldBy(fighter, enemy));
            Assert.IsFalse(fighter.Creature.Conditions.Has(ConditionCatalog.Prone));
        }

        [Test]
        public void Grapple_CriticalFailure_TargetTooSmallToGrabBack_TripsInstead()
        {
            var fighter = PartyAtLevel(Fighter, 1, 0, 0);
            var enemy = Enemy(0, 5, 1);
            enemy.Creature.Size = CreatureSize.Tiny; // a Medium grappler is two sizes larger than it
            var (encounter, dice) = Fight(fighter, enemy);
            dice.Enqueue(1);
            encounter.Perform(CombatActions.Grapple, ActionTarget.For(enemy));
            Assert.IsTrue(fighter.Creature.Conditions.Has(ConditionCatalog.Prone));
            Assert.IsFalse(fighter.Creature.Conditions.Has(ConditionCatalog.Grabbed));
        }

        [Test]
        public void Grappler_WhoMovesAway_LetsGo()
        {
            var fighter = PartyAtLevel(Fighter, 1, 0, 0);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice) = Fight(fighter, enemy);
            dice.Enqueue(AthleticsDie(fighter, Dc(enemy, StandardStatistics.Fortitude), DegreeOfSuccess.Success));
            encounter.Perform(CombatActions.Grapple, ActionTarget.For(enemy));
            encounter.Perform(CombatActions.Step, ActionTarget.At(new GroundPoint(-5, 0)));
            Assert.IsFalse(enemy.Creature.Conditions.Has(ConditionCatalog.Grabbed));
        }

        [Test]
        public void Grabbed_ManipulateActions_NeedADc5FlatCheck_RolledAfterSpendingTheAction()
        {
            var enemy = Enemy(0, 0, 1);
            var fighter = PartyAtLevel(Fighter, 1, 0, 5);
            var (encounter, dice) = Fight(fighter, enemy);
            dice.Enqueue(AthleticsDie(enemy, Dc(fighter, StandardStatistics.Fortitude), DegreeOfSuccess.Success));
            // The fighter is the one held here: let the enemy grab first by swapping turns.
            encounter.EndTurn();
            encounter.Perform(CombatActions.Grapple, ActionTarget.For(fighter));
            encounter.EndTurn();

            var fiddle = new FiddleAction();
            var before = fighter.Creature.Turn.ActionsRemaining;
            dice.Enqueue(4); // fails DC 5
            Assert.IsNotNull(encounter.Perform(fiddle, ActionTarget.None));
            Assert.AreEqual(0, fiddle.Used);
            Assert.AreEqual(before - 1, fighter.Creature.Turn.ActionsRemaining);

            dice.Enqueue(5); // meets DC 5
            encounter.Perform(fiddle, ActionTarget.None);
            Assert.AreEqual(1, fiddle.Used);
        }

        // ---- Sizes ----

        [Test]
        public void Sizes_ComeFromData_AndBigCreaturesFillMoreSpace()
        {
            Assert.AreEqual(CreatureSize.Large, TestContent.Loaded.Registry.Get<CreatureData>("creature.giant-bat").ToStatBlockCreature().Size);
            Assert.AreEqual(CreatureSize.Small, CreatureSizes.Parse("small"));
            Assert.AreEqual(10, CreatureSizes.SpaceFeet(CreatureSize.Large));
            Assert.AreEqual(20, CreatureSizes.SpaceFeet(CreatureSize.Gargantuan));

            var fighter = PartyAtLevel(Fighter, 1, 0, 0);
            var enemy = Enemy(0, 10, 1);
            Assert.IsFalse(CombatGeometry.InReach(fighter, enemy, 5f), "a Medium creature 10 ft away is out of 5-ft reach");
            enemy.Creature.Size = CreatureSize.Large;
            Assert.IsTrue(CombatGeometry.InReach(fighter, enemy, 5f), "a Large creature's space comes 5 ft closer");
        }

        [Test]
        public void Strikes_UseTheirListedReach()
        {
            var strike = new StrikeData { Name = "tentacle", AttackBonus = 5, Damage = "1d6", DamageType = "bludgeoning", ReachFeet = 10 };
            Assert.AreEqual(10, CombatWeapon.From(strike).ReachFeet);
            strike.ReachFeet = null;
            Assert.AreEqual(5, CombatWeapon.From(strike).ReachFeet);
        }

        [TestCase(1)]
        [TestCase(20)]
        public void Maneuvers_NeedATargetNoMoreThanOneSizeLarger(int level)
        {
            var fighter = PartyAtLevel(Fighter, level, 0, 0);
            var enemy = Enemy(0, 5, 1);
            var (encounter, _) = Fight(fighter, enemy);
            enemy.Creature.Size = CreatureSize.Large;
            Assert.IsNull(CombatActions.Grapple.WhyNot(encounter, fighter, ActionTarget.For(enemy)));
            enemy.Creature.Size = CreatureSize.Huge;
            foreach (var maneuver in new AthleticsManeuver[] { CombatActions.Grapple, CombatActions.Shove, CombatActions.Trip })
            {
                StringAssert.Contains("too big", maneuver.WhyNot(encounter, fighter, ActionTarget.For(enemy)));
            }
        }

        // ---- Free Strides and Crawl ----

        [TestCase(1)]
        [TestCase(20)]
        public void Shove_OffersAFreeFollowUpStride_SameDistanceAndDirection(int level)
        {
            var fighter = PartyAtLevel(Fighter, level, 0, 0);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice) = Fight(fighter, enemy);
            dice.Enqueue(AthleticsDie(fighter, Dc(enemy, StandardStatistics.Fortitude), DegreeOfSuccess.Success));
            encounter.Perform(CombatActions.Shove, ActionTarget.For(enemy));
            Assert.IsTrue(CombatActions.For(fighter).Contains(CombatActions.FollowShove));

            var before = fighter.Creature.Turn.ActionsRemaining;
            Assert.IsNotNull(encounter.Perform(CombatActions.FollowShove, ActionTarget.None));
            Assert.AreEqual(5f, fighter.Position.Z, 0.01f);
            Assert.AreEqual(before, fighter.Creature.Turn.ActionsRemaining, "the follow-up costs no action");
            Assert.IsNull(fighter.PendingStride);
        }

        [Test]
        public void FreeStride_IsLost_WhenAnythingElseIsDone()
        {
            var fighter = PartyAtLevel(Fighter, 1, 0, 0);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice) = Fight(fighter, enemy);
            dice.Enqueue(AthleticsDie(fighter, Dc(enemy, StandardStatistics.Fortitude), DegreeOfSuccess.Success));
            encounter.Perform(CombatActions.Shove, ActionTarget.For(enemy));
            encounter.Perform(CombatActions.Step, ActionTarget.At(new GroundPoint(-5, 0)));
            Assert.IsNull(fighter.PendingStride);
            Assert.IsNotNull(CombatActions.FollowShove.WhyNot(encounter, fighter, ActionTarget.None));
        }

        [Test]
        public void Escape_BreaksOneHoldAtATime_TheEasiestUnlessATargetIsPicked()
        {
            var weak = Enemy(-5, 0, 1);
            var strong = Enemy(5, 0, 2);
            var hero = PartyAtLevel(Fighter, 20, 0, 0);
            var (encounter, dice) = Fight(hero, weak, strong);
            Grapples.Hold(encounter, weak, hero, ConditionCatalog.Grabbed);
            Grapples.Hold(encounter, strong, hero, ConditionCatalog.Grabbed);
            var holds = Grapples.Holds(hero).ToList();
            holds.Single(h => h.Source == strong).EscapeDc = 40;

            dice.Enqueue(15); // a level 20 fighter beats the cutthroat's Athletics DC
            encounter.Perform(CombatActions.Escape, ActionTarget.None);
            Assert.IsFalse(Grapples.IsHeldBy(hero, weak));
            Assert.IsTrue(Grapples.IsHeldBy(hero, strong));
            Assert.IsTrue(hero.Creature.Conditions.Has(ConditionCatalog.Grabbed), "still grabbed by the other one");
            Assert.AreSame(holds.Single(h => h.Source == strong), EscapeAction.Chosen(hero, ActionTarget.For(strong)));
        }

        [Test]
        public void Escape_CriticalSuccess_OffersAFree5FootStride()
        {
            var enemy = Enemy(0, 5, 1);
            var hero = PartyAtLevel(Fighter, 20, 0, 0);
            var (encounter, dice) = Fight(hero, enemy);
            Grapples.Hold(encounter, enemy, hero, ConditionCatalog.Grabbed);
            dice.Enqueue(20);
            encounter.Perform(CombatActions.Escape, ActionTarget.None);
            Assert.IsFalse(hero.Creature.Conditions.Has(ConditionCatalog.Grabbed));
            Assert.IsTrue(CombatActions.For(hero).Contains(CombatActions.SlipAway));
            StringAssert.Contains("Too far", CombatActions.SlipAway.WhyNot(encounter, hero, ActionTarget.At(new GroundPoint(0, -10))));

            var before = hero.Creature.Turn.ActionsRemaining;
            encounter.Perform(CombatActions.SlipAway, ActionTarget.At(new GroundPoint(0, -5)));
            Assert.AreEqual(-5f, hero.Position.Z, 0.01f);
            Assert.AreEqual(before, hero.Creature.Turn.ActionsRemaining);
        }

        [Test]
        public void Crawl_MovesFiveFeet_AndStaysProne()
        {
            var hero = PartyAtLevel(Fighter, 1, 0, 0);
            var enemy = Enemy(20, 20, 1);
            var (encounter, _) = Fight(hero, enemy);
            StringAssert.Contains("isn't prone", CombatActions.Crawl.WhyNot(encounter, hero, ActionTarget.At(new GroundPoint(0, 5))));
            hero.Creature.Conditions.Add(ConditionCatalog.Prone);
            Assert.IsTrue(CombatActions.For(hero).Contains(CombatActions.Crawl));
            StringAssert.Contains("5 feet", CombatActions.Crawl.WhyNot(encounter, hero, ActionTarget.At(new GroundPoint(0, 10))));

            var before = hero.Creature.Turn.ActionsRemaining;
            encounter.Perform(CombatActions.Crawl, ActionTarget.At(new GroundPoint(0, 5)));
            Assert.AreEqual(5f, hero.Position.Z, 0.01f);
            Assert.IsTrue(hero.Creature.Conditions.Has(ConditionCatalog.Prone));
            Assert.AreEqual(before - 1, hero.Creature.Turn.ActionsRemaining);
        }

        // ---- Escape ----

        [TestCase(1)]
        [TestCase(20)]
        public void Escape_Success_FreesYou_AgainstTheGrapplersAthleticsDc(int level)
        {
            var enemy = Enemy(0, 0, 1);
            var hero = PartyAtLevel(Fighter, level, 0, 5);
            var (encounter, dice) = Fight(hero, enemy);
            encounter.EndTurn();
            Grapples.Hold(encounter, enemy, hero, ConditionCatalog.Restrained);
            Assert.IsTrue(hero.Creature.Conditions.IsImmobilized);
            encounter.EndTurn();

            var dc = enemy.Creature.GetStatistic(AthleticsManeuver.AthleticsSkill).Dc;
            var hold = Grapples.Holds(hero).Single();
            Assert.AreEqual(dc, Grapples.EscapeDc(hold));
            var best = EscapeAction.Options(hero, null).Max(o => o.Value.Modifier);
            var die = Enumerable.Range(2, 18).First(d => d + best >= dc);
            dice.Enqueue(die);
            encounter.Perform(CombatActions.Escape, ActionTarget.None);

            Assert.IsFalse(hero.Creature.Conditions.IsImmobilized);
            Assert.AreEqual(1, hero.Creature.Turn.AttacksThisTurn, "Escape has the attack trait");
        }

        [Test]
        public void Escape_CriticalFailure_NoRetryUntilNextTurn()
        {
            var enemy = Enemy(0, 0, 1);
            var hero = PartyAtLevel(Fighter, 1, 0, 5);
            var (encounter, dice) = Fight(enemy, hero);
            dice.Enqueue(19);
            encounter.Perform(CombatActions.Grapple, ActionTarget.For(hero));
            encounter.EndTurn();
            dice.Enqueue(1);
            encounter.Perform(CombatActions.Escape, ActionTarget.None);
            Assert.IsNotNull(CombatActions.Escape.WhyNot(encounter, hero, ActionTarget.None));
        }

        [Test]
        public void Escape_IsOffered_OnlyWhileHeld()
        {
            var hero = PartyAtLevel(Fighter, 1, 0, 5);
            Assert.IsFalse(CombatActions.For(hero).Contains(CombatActions.Escape));
            Assert.IsTrue(CombatActions.For(hero).Contains(CombatActions.Grapple));
            Assert.IsTrue(CombatActions.For(hero).Contains(CombatActions.Trip));
            Assert.IsTrue(CombatActions.For(hero).Contains(CombatActions.Shove));
        }

        // ---- Trip and Stand ----

        [TestCase(1)]
        [TestCase(20)]
        public void Trip_Success_KnocksProne_AndProneBlocksStrideUntilStand(int level)
        {
            var fighter = PartyAtLevel(Fighter, level, 0, 0);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice) = Fight(fighter, enemy);
            dice.Enqueue(AthleticsDie(fighter, Dc(enemy, StandardStatistics.Reflex), DegreeOfSuccess.Success));
            encounter.Perform(CombatActions.Trip, ActionTarget.For(enemy));
            Assert.IsTrue(enemy.Creature.Conditions.Has(ConditionCatalog.Prone));
            Assert.IsTrue(enemy.Creature.Conditions.IsAffectedBy(ConditionCatalog.OffGuard));

            Assert.IsNotNull(CombatActions.Stride.WhyNot(encounter, enemy, ActionTarget.At(new GroundPoint(0, 20))));
            Assert.IsNotNull(CombatActions.Step.WhyNot(encounter, enemy, ActionTarget.At(new GroundPoint(0, 10))));
            Assert.AreEqual(CombatActions.Stand, CombatActions.For(enemy).First());
            Assert.IsNull(CombatActions.Stand.WhyNot(encounter, enemy, ActionTarget.None));
        }

        [Test]
        public void Trip_CriticalSuccess_AddsD6Bludgeoning_CriticalFailure_TripperFalls()
        {
            var fighter = PartyAtLevel(Fighter, 1, 0, 0);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice) = Fight(fighter, enemy);
            var hp = enemy.Creature.HitPoints;
            dice.Enqueue(AthleticsDie(fighter, Dc(enemy, StandardStatistics.Reflex), DegreeOfSuccess.CriticalSuccess), 4);
            encounter.Perform(CombatActions.Trip, ActionTarget.For(enemy));
            Assert.IsTrue(enemy.Creature.Conditions.Has(ConditionCatalog.Prone));
            Assert.AreEqual(hp - 4, enemy.Creature.HitPoints);

            dice.Enqueue(1);
            encounter.Perform(CombatActions.Trip, ActionTarget.For(enemy));
            Assert.IsTrue(fighter.Creature.Conditions.Has(ConditionCatalog.Prone));
        }

        [Test]
        public void Stand_EndsProne_ButNotWhileHeld()
        {
            var fighter = PartyAtLevel(Fighter, 1, 0, 0);
            var enemy = Enemy(0, 5, 1);
            var (encounter, _) = Fight(fighter, enemy);
            fighter.Creature.Conditions.Add(ConditionCatalog.Prone);
            fighter.Creature.Conditions.Add(ConditionCatalog.Grabbed);
            Assert.IsNotNull(CombatActions.Stand.WhyNot(encounter, fighter, ActionTarget.None));

            fighter.Creature.Conditions.Remove(ConditionCatalog.Grabbed);
            encounter.Perform(CombatActions.Stand, ActionTarget.None);
            Assert.IsFalse(fighter.Creature.Conditions.Has(ConditionCatalog.Prone));
        }

        [Test]
        public void EnemyAi_StandsUpFirst_AndEscapesWhenNobodyIsInReach()
        {
            var enemy = Enemy(0, 0, 1);
            var hero = PartyAtLevel(Fighter, 1, 0, 5);
            var (encounter, _) = Fight(enemy, hero);
            var brain = new SimpleEnemyBrain();
            enemy.Creature.Conditions.Add(ConditionCatalog.Prone);
            Assert.AreEqual(CombatActions.Stand, brain.Decide(encounter, enemy).Action);

            enemy.Creature.Conditions.Remove(ConditionCatalog.Prone);
            encounter.AddEffect(enemy, new CombatEffect(Grapples.EffectName, CombatEffectKind.Condition, hero) { ConditionId = ConditionCatalog.Grabbed }.ForRounds(hero, 1));
            Assert.IsInstanceOf<StrikeAction>(brain.Decide(encounter, enemy).Action, "a held creature with a foe in reach still fights");
            hero.Position = new GroundPoint(0, 30);
            Assert.AreEqual(CombatActions.Escape, brain.Decide(encounter, enemy).Action);
        }

        // ---- Shove ----

        [TestCase(1, DegreeOfSuccess.Success, 5f)]
        [TestCase(1, DegreeOfSuccess.CriticalSuccess, 10f)]
        [TestCase(20, DegreeOfSuccess.CriticalSuccess, 10f)]
        public void Shove_PushesStraightAway(int level, DegreeOfSuccess degree, float feet)
        {
            var fighter = PartyAtLevel(Fighter, level, 0, 0);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice) = Fight(fighter, enemy);
            dice.Enqueue(AthleticsDie(fighter, Dc(enemy, StandardStatistics.Fortitude), degree));
            var outcome = encounter.Perform(CombatActions.Shove, ActionTarget.For(enemy));

            Assert.AreEqual(5f + feet, enemy.Position.Z, 0.01f);
            Assert.AreEqual(0f, enemy.Position.X, 0.01f);
            Assert.AreSame(enemy, outcome.Pushed);
        }

        [Test]
        public void Shove_StopsAtAWall_AndTriggersNoReactions()
        {
            var fighter = PartyAtLevel(Fighter, 1, 0, 0);
            var ally = PartyAtLevel(Fighter, 1, 5, 5);
            var enemy = Enemy(0, 5, 1);
            var terrain = new FakeTerrain();
            terrain.Walls.Add((new GroundPoint(-10, 12), new GroundPoint(10, 12)));
            var dice = new ScriptedDiceRoller();
            var encounter = StartWithFirstActing(dice, terrain, fighter, enemy, ally);
            dice.Enqueue(AthleticsDie(fighter, Dc(enemy, StandardStatistics.Fortitude), DegreeOfSuccess.CriticalSuccess));
            var hp = enemy.Creature.HitPoints;
            encounter.Perform(CombatActions.Shove, ActionTarget.For(enemy));

            Assert.AreEqual(10f, enemy.Position.Z, 0.01f, "10 ft would cross the wall, so it stops after 5");
            Assert.AreEqual(hp, enemy.Creature.HitPoints, "leaving the ally's reach by force draws no Reactive Strike");
            Assert.AreEqual(0, dice.Remaining);
        }

        // ---- Blinded, dazzled, stunned ----

        [TestCase(ConditionCatalog.Dazzled, 5)]
        [TestCase(ConditionCatalog.Blinded, 11)]
        public void Targeting_WhileDazzledOrBlinded_NeedsAFlatCheck(string condition, int dc)
        {
            var fighter = PartyAtLevel(Fighter, 1, 0, 0);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice) = Fight(fighter, enemy);
            fighter.Creature.Conditions.Add(condition);
            var hp = enemy.Creature.HitPoints;

            dice.Enqueue(dc - 1);
            Assert.IsNotNull(encounter.Perform(new StrikeAction(fighter.MeleeWeapon), ActionTarget.For(enemy)));
            Assert.AreEqual(hp, enemy.Creature.HitPoints);
            Assert.AreEqual(1, fighter.Creature.Turn.AttacksThisTurn, "the lost Strike still counts for the multiple attack penalty");

            dice.Enqueue(dc, 20, 8);
            encounter.Perform(new StrikeAction(fighter.MeleeWeapon), ActionTarget.For(enemy));
            Assert.Less(enemy.Creature.HitPoints, hp);
        }

        [Test]
        public void Blinded_OverridesDazzled_IsOffGuard_AndLowersPerception()
        {
            var conditions = new ConditionSet();
            conditions.Add(ConditionCatalog.Dazzled);
            conditions.Add(ConditionCatalog.Blinded);
            Assert.AreEqual(11, conditions.TargetingFlatCheckDc);
            Assert.IsTrue(conditions.IsAffectedBy(ConditionCatalog.OffGuard));
            Assert.IsTrue(conditions.Modifiers().Any(m => m.Value == -4 && m.Targets.Contains(StandardStatistics.Perception)));
        }

        [Test]
        public void Unconscious_IncludesBlinded()
        {
            var conditions = new ConditionSet();
            conditions.Add(ConditionCatalog.Unconscious);
            Assert.IsTrue(conditions.IsAffectedBy(ConditionCatalog.Blinded));
            Assert.AreEqual(11, conditions.TargetingFlatCheckDc);
        }

        [Test]
        public void StunnedForATime_TakesEveryAction_AndOverridesSlowed()
        {
            var conditions = new ConditionSet();
            conditions.Add(ConditionCatalog.StunnedTimed);
            conditions.Add(ConditionCatalog.Slowed, 1);
            Assert.AreEqual(3, conditions.AdjustActionsAtTurnStart().ActionsLost);
            Assert.AreEqual(3, conditions.AdjustActionsAtTurnStart().ActionsLost, "it lasts until its effect ends, not by value");

            conditions.Remove(ConditionCatalog.StunnedTimed);
            Assert.AreEqual(1, conditions.AdjustActionsAtTurnStart().ActionsLost);
        }

        [Test]
        public void StunnedForATime_HeldByAnEffect_EndsWithIt()
        {
            var fighter = PartyAtLevel(Fighter, 1, 0, 0);
            var enemy = Enemy(0, 5, 1);
            var (encounter, _) = Fight(fighter, enemy);
            encounter.AddEffect(enemy, new CombatEffect("test", CombatEffectKind.Condition, fighter) { ConditionId = ConditionCatalog.StunnedTimed }.ForRounds(enemy, 1));
            encounter.EndTurn();
            Assert.AreEqual(0, enemy.Creature.Turn.ActionsRemaining);
            encounter.EndTurn();
            Assert.IsFalse(enemy.Creature.Conditions.Has(ConditionCatalog.StunnedTimed));
        }

        // ---- Favored weapon and chosen group ----

        [Test]
        public void FavoredWeapon_UsesTheFavoredWeaponRank_WhenHigher()
        {
            var character = new Character("Test", 1, AttributeSet.Zero(), 8, 8, CoreAttribute.Wisdom);
            var hammer = new WeaponProfile("warhammer", ProficiencyKeys.MartialWeapons).WithIdentity("item.warhammer", null, "hammer");
            Assert.AreEqual(ProficiencyRank.Untrained, character.WeaponRank(hammer));

            character.Proficiencies.RaiseTo(ProficiencyKeys.DeityFavoredWeapon, ProficiencyRank.Trained);
            Assert.AreEqual(ProficiencyRank.Untrained, character.WeaponRank(hammer), "only for the saint's own weapon");
            character.FavoredWeaponId = "item.warhammer";
            Assert.AreEqual(ProficiencyRank.Trained, character.WeaponRank(hammer));
        }

        [Test]
        public void ClericBuild_GetsTheSaintsFavoredWeapon()
        {
            var registry = TestContent.Loaded.Registry;
            var build = registry.Get<BuildData>("build.quickstart-cleric");
            var built = CharacterFactory.Create(build, registry);
            Assert.AreEqual(registry.Get<SaintData>(build.SaintId).FavoredWeapon, built.Character.FavoredWeaponId);
        }

        /// <summary>
        /// Fighter Weapon Mastery (5) and Weapon Legend (13) rank the chosen group above other weapons; at 19 Versatile
        /// Legend makes every simple and martial weapon legendary, so level 20 is checked with advanced weapons.
        /// </summary>
        [TestCase(1, "item.longsword", "item.warhammer", ProficiencyRank.Expert, ProficiencyRank.Expert)]
        [TestCase(1, "item.sawtooth-saber", "item.dwarven-waraxe", ProficiencyRank.Trained, ProficiencyRank.Trained)]
        [TestCase(13, "item.longsword", "item.warhammer", ProficiencyRank.Legendary, ProficiencyRank.Master)]
        [TestCase(20, "item.sawtooth-saber", "item.dwarven-waraxe", ProficiencyRank.Legendary, ProficiencyRank.Master)]
        public void FighterChosenGroup_RanksWeaponsInTheGroup(int level, string inGroup, string outside, ProficiencyRank groupRank, ProficiencyRank otherRank)
        {
            var registry = TestContent.Loaded.Registry;
            var build = registry.Get<BuildData>(Fighter).Clone();
            build.Level = level;
            build.WeaponGroup = "sword";
            var character = CharacterFactory.Create(build, registry).Character;

            Assert.AreEqual(groupRank, character.WeaponRank(registry.Get<WeaponData>(inGroup).ToWeaponProfile()));
            Assert.AreEqual(otherRank, character.WeaponRank(registry.Get<WeaponData>(outside).ToWeaponProfile()));
        }
    }
}
