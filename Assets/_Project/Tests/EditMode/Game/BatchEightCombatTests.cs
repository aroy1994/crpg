using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Ai;
using Crpg.Game.Movement;
using Crpg.Game.Party;
using Crpg.Game.Settings;
using Crpg.Rules.Actions;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Creatures;
using Crpg.Rules.Dice;
using Crpg.Rules.Encounters;
using Crpg.Rules.Statistics;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// Batch 8, Z-2 (combat): when a hero point is offered, how a failed flat check reads, one short name per creature,
    /// the enemy AI's shortest Stride, the part-way Stride, the "MAP next" readout and the two-click option.
    /// </summary>
    public class BatchEightCombatTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        /// <summary>Says no to every offer and remembers what it was asked about.</summary>
        private sealed class Choices : IHeroPointChoices
        {
            public List<CheckResult> Offered { get; } = new List<CheckResult>();

            public List<StatisticValue> Statistics { get; } = new List<StatisticValue>();

            public bool Reroll(Combatant who, StatisticValue statistic, CheckResult result)
            {
                Offered.Add(result);
                Statistics.Add(statistic);
                return false;
            }

            public bool HeroicRecovery(Combatant who, int dyingWouldBe) => false;
        }

        private static Combatant Hero(int level, int heroPoints, string buildId = "build.quickstart-fighter")
        {
            var build = Registry.Get<BuildData>(buildId).Clone();
            build.Level = level;
            var combatant = CombatantFactory.FromBuild(CharacterFactory.Create(build, Registry), Registry, 0);
            combatant.HeroPoints = new HeroPoints { Current = heroPoints };
            return combatant;
        }

        private static (Encounter, ScriptedDiceRoller, Choices) Fight(Combatant hero, Combatant enemy)
        {
            var dice = new ScriptedDiceRoller();
            var encounter = StartWithFirstActing(dice, null, hero, enemy);
            var choices = new Choices();
            HeroPointDice.Attach(encounter, choices);
            return (encounter, dice, choices);
        }

        // ---- Z-2.2: the hero-point offer rule ----

        [Test]
        public void AHeroPoint_IsOfferedOnTheFirstAttack_ButNeverAtAMultipleAttackPenalty()
        {
            // Level 1: a natural 1 misses the cutthroat. (At level 20 it would still hit; the rule itself doesn't look
            // at level, and TheOfferRule_ReadsThePenaltyFromTheRoll covers it without a creature.)
            var hero = Hero(1, 3);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice, choices) = Fight(hero, enemy);
            var strike = new StrikeAction(hero.MeleeWeapon);

            dice.Enqueue(1);
            encounter.Perform(strike, ActionTarget.For(enemy));
            Assert.AreEqual(1, choices.Offered.Count, "the first attack has no penalty: offered");
            Assert.IsFalse(HeroPointDice.HasMultipleAttackPenalty(choices.Offered[0]));

            dice.Enqueue(1);
            var second = encounter.Perform(strike, ActionTarget.For(enemy)).Strike;
            Assert.IsTrue(HeroPointDice.HasMultipleAttackPenalty(second.Attack), "the second attack carries the penalty");
            Assert.AreEqual(1, choices.Offered.Count, "the second attack isn't offered");

            dice.Enqueue(1);
            var third = encounter.Perform(strike, ActionTarget.For(enemy)).Strike;
            Assert.IsFalse(HeroPointDice.OffersHeroPoint(third.Attack));
            Assert.AreEqual(1, choices.Offered.Count, "nor the third");
            Assert.AreEqual(3, hero.HeroPoints.Current, "nothing was spent");
        }

        [TestCase(1)]
        [TestCase(20)]
        public void AHeroPoint_IsStillOfferedOnSavesAndSkillChecks_EvenAfterAttacking(int level)
        {
            var hero = Hero(level, 1);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice, choices) = Fight(hero, enemy);
            hero.Creature.Turn.RecordAttack(2); // two attacks made: the next one would be at the full penalty

            dice.Enqueue(2);
            var fortitude = hero.Creature.GetStatistic(StandardStatistics.Fortitude);
            fortitude.Roll(encounter.Roller, fortitude.Modifier + 12);
            Assert.AreEqual(1, choices.Offered.Count, "a failed saving throw is offered");

            dice.Enqueue(2);
            var athletics = hero.Creature.GetStatistic("skill.athletics");
            athletics.Roll(encounter.Roller, athletics.Modifier + 12);
            Assert.AreEqual(2, choices.Offered.Count, "a failed skill check is offered");
        }

        [Test]
        public void TheOfferRule_ReadsThePenaltyFromTheRoll()
        {
            var none = Check.Resolve(3, new[] { new Crpg.Rules.Modifiers.Modifier("Strength", 4) }, 20);
            Assert.IsTrue(HeroPointDice.OffersHeroPoint(none));

            foreach (var agile in new[] { false, true })
            {
                foreach (var attacksMade in new[] { 1, 2 })
                {
                    var penalty = MultipleAttackPenalty.AsModifier(attacksMade, agile);
                    var roll = Check.Resolve(3, new[] { new Crpg.Rules.Modifiers.Modifier("Strength", 4), penalty }, 20);
                    Assert.IsFalse(HeroPointDice.OffersHeroPoint(roll), $"attack {attacksMade + 1}, agile {agile}: {penalty.Value}");
                }
            }

            var critical = Check.Resolve(20, Enumerable.Empty<Crpg.Rules.Modifiers.Modifier>(), 5);
            Assert.IsFalse(HeroPointDice.OffersHeroPoint(critical), "a critical success is never offered");
        }

        [Test]
        public void TheRerollQuestion_SaysAcForAnAttack_AndDcForEverythingElse()
        {
            var hero = Hero(1, 1);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice, choices) = Fight(hero, enemy);

            dice.Enqueue(1);
            encounter.Perform(new StrikeAction(hero.MeleeWeapon), ActionTarget.For(enemy));
            var attackLine = HeroPointDice.RollLine(hero.Name, choices.Statistics[0], null, choices.Offered[0]);
            StringAssert.Contains(" vs AC ", attackLine);
            StringAssert.DoesNotContain(" vs DC ", attackLine);

            dice.Enqueue(2);
            var fortitude = hero.Creature.GetStatistic(StandardStatistics.Fortitude);
            var save = fortitude.Roll(encounter.Roller, fortitude.Modifier + 12);
            var saveLine = HeroPointDice.RollLine(hero.Name, fortitude, null, save);
            StringAssert.Contains(" vs DC ", saveLine);
            StringAssert.Contains("Fortitude", saveLine);
        }

        // ---- Z-2.2: a failed flat check is a "failure" ----

        [Test]
        public void AFailedFlatCheck_ReadsFailure_NeverCriticalFailure()
        {
            // A natural 1 against DC 11 is ten under the DC: the general rules would call it a critical failure.
            var flat = Check.Flat(new ScriptedDiceRoller(1), 11);
            Assert.AreEqual(DegreeOfSuccess.CriticalFailure, flat.Degree, "the engine's degree is unchanged (the recovery check needs it)");
            Assert.AreEqual("failure", CombatLog.DescribeFlatDegree(flat.Degree));
            Assert.AreEqual("success", CombatLog.DescribeFlatDegree(DegreeOfSuccess.CriticalSuccess));

            Assert.AreEqual("failure", HeroPointDice.DescribeOutcome("the flat check to target", DegreeOfSuccess.CriticalFailure));
            Assert.AreEqual("critical failure", HeroPointDice.DescribeOutcome(Creature.RecoveryCheckName, DegreeOfSuccess.CriticalFailure), "a recovery check's critical failure is real: dying +2");
            Assert.AreEqual("critical failure", HeroPointDice.DescribeOutcome(null, DegreeOfSuccess.CriticalFailure), "ordinary checks keep all four degrees");

            var line = HeroPointDice.RollLine("Kira", null, "the flat check to target", flat);
            StringAssert.Contains("the flat check to target", line);
            StringAssert.EndsWith(", failure.", line);
            StringAssert.DoesNotContain("critical", line);
        }

        [Test]
        public void ADazzledStrike_ThatFailsItsFlatCheck_IsLoggedAsAFailure()
        {
            var hero = Hero(1, 0);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice, _) = Fight(hero, enemy);
            hero.Creature.Conditions.Add(ConditionCatalog.Dazzled);

            dice.Enqueue(1); // the DC 5 flat check to target: a natural 1, which the general rules would make a critical failure
            encounter.Perform(new StrikeAction(hero.MeleeWeapon), ActionTarget.For(enemy));

            var entry = encounter.Log.Entries.Last(e => e.Details.Any(d => d.StartsWith("Flat check")));
            var detail = entry.Details.First(d => d.StartsWith("Flat check"));
            StringAssert.EndsWith(": failure", detail);
            StringAssert.DoesNotContain("critical", detail);
        }

        // ---- Z-2.3: one short display name; weak and elite are a tag ----

        [TestCase("Tunnel Rat", 1, "Tunnel Rat 1")]
        [TestCase("Tunnel Rat", 0, "Tunnel Rat")]
        [TestCase("Rubble Crawler", 0, "Rubble Crawler")]
        [TestCase("Rubble Crawler", 2, "Rubble Crawler 2")]
        [TestCase("Hollow Banner Cutthroat", 2, "Cutthroat 2")]
        [TestCase("Hollow Banner Cutthroat", 0, "Cutthroat")]
        [TestCase("the brood-mother", 0, "the brood-mother")]
        public void ACreature_GoesByOneShortName(string name, int number, string expected)
        {
            Assert.AreEqual(expected, TurnOrderNames.Display(name, number));
        }

        [Test]
        public void TheDisplayName_IsTheSameOnTheTileAndInTheLog()
        {
            var rat = CombatantFactory.FromCreature(Registry.Get<CreatureData>("creature.giant-rat"), "rat#0", 0);
            rat.DisplayName = TurnOrderNames.Display(rat.Creature.Name, 1);
            Assert.AreEqual("Tunnel Rat 1", rat.Name);
            Assert.AreEqual(rat.Name, rat.TileName);
            Assert.AreEqual(rat.Name, rat.ToString());
        }

        [TestCase(Adjustment.Elite, "Elite")]
        [TestCase(Adjustment.Weak, "Weak")]
        [TestCase(Adjustment.Normal, null)]
        public void WeakAndElite_AreATag_NotPartOfTheName(Adjustment adjustment, string tag)
        {
            var normal = Registry.Get<CreatureData>("creature.giant-rat");
            var adjusted = CreatureAdjuster.Adjusted(normal, adjustment);
            Assert.AreEqual(normal.Name, adjusted.Name);
            Assert.AreEqual(tag, CreatureAdjuster.Tag(adjustment));
        }

        [Test]
        public void TheCrawlersPoison_IsNamedForTheCrawler()
        {
            foreach (var id in new[] { "creature.giant-centipede", "creature.touched-crawler" })
            {
                var crawler = Registry.Get<CreatureData>(id);
                var names = crawler.Abilities.Select(a => a.Name).Concat(crawler.Strikes.Where(s => s.Affliction != null).Select(s => Registry.Get<AfflictionData>(s.Affliction).Name)).ToList();
                Assert.IsNotEmpty(names);
                Assert.IsFalse(names.Any(n => n.ToLowerInvariant().Contains("centipede")), $"{id}: {string.Join(", ", names)}");
            }

            Assert.AreEqual("Crawler Venom", Registry.Get<AfflictionData>("affliction.giant-centipede-bite").Name);
        }

        // ---- Z-2.4: the enemy AI never Strides less than 5 feet ----

        [Test]
        public void TheAi_StepsRatherThanStridingUnderFiveFeet()
        {
            var enemy = Enemy(0, 0);
            var hero = Party("build.hero", 0, 9); // one foot out of reach: the spot beside the hero is 4 ft away
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, enemy, hero);

            var decision = new SimpleEnemyBrain().Decide(encounter, enemy);

            Assert.IsNotInstanceOf<StrideAction>(decision.Action, decision.Reason);
            Assert.AreSame(CombatActions.Step, decision.Action);
            Assert.IsNull(decision.Action.WhyNot(encounter, enemy, decision.Target), "the Step is a legal one");
        }

        [Test]
        public void TheAi_NeverStridesLessThanFiveFeet_WhateverTheGap()
        {
            var brain = new SimpleEnemyBrain();
            for (var gap = 8.5f; gap <= 40f; gap += 0.5f)
            {
                var enemy = Enemy(0, 0);
                var hero = Party("build.hero", 0, gap);
                var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, enemy, hero);

                var decision = brain.Decide(encounter, enemy);

                if (decision.Action is StrideAction)
                {
                    var feet = StrideAction.PathFeet(encounter, enemy, decision.Target.Point.Value);
                    Assert.IsFalse(StrideAction.IsTooShort(feet), $"gap {gap} ft: a Stride of {feet} ft");
                    Assert.GreaterOrEqual(feet, StrideAction.MinimumFeet - CombatGeometry.ToleranceFeet);
                }
            }
        }

        [Test]
        public void TheAi_StillStridesFiveFeetOrMore()
        {
            var enemy = Enemy(0, 0);
            var hero = Party("build.hero", 0, 10); // the spot beside the hero is exactly 5 ft away
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, enemy, hero);

            var decision = new SimpleEnemyBrain().Decide(encounter, enemy);

            Assert.AreSame(CombatActions.Stride, decision.Action);
            Assert.AreEqual(5f, decision.Target.Point.Value.Z, 0.01f);
        }

        [Test]
        public void TheAisMove_IsNull_WhenTheWalkIsShortAndAStepIsNotAllowed()
        {
            var enemy = Enemy(0, 0);
            var hero = Party("build.hero", 0, 30);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, enemy, hero);
            enemy.Creature.Conditions.Add(ConditionCatalog.Prone); // no Step while prone

            Assert.IsNull(SimpleEnemyBrain.Move(encounter, enemy, new GroundPoint(0, 3), "test"));
            Assert.AreEqual(5f, StrideAction.MinimumFeet);
        }

        // ---- Z-2.5: a Stride that is too far goes part of the way ----

        [TestCase(3)]
        [TestCase(1)]
        public void AStrideTooFar_FindsTheFarthestSpotOnTheWay(int actionsLeft)
        {
            var hero = Party("build.quickstart-fighter", 0, 0);
            var enemy = Enemy(200, 200);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, hero, enemy);
            if (actionsLeft < TurnState.ActionsPerTurn)
            {
                hero.Creature.Turn.Use(ActionCost.OfActions(TurnState.ActionsPerTurn - actionsLeft));
            }

            var speed = hero.Creature.MoveSpeed;
            var far = new GroundPoint(0, (speed * 3) + 40);

            Assert.AreEqual(StrideAction.TooFar, CombatActions.Stride.WhyNot(encounter, hero, ActionTarget.At(far)));

            var spot = StrideAction.FarthestReachable(encounter, hero, far);

            Assert.IsTrue(spot.HasValue);
            Assert.AreEqual(speed * actionsLeft, spot.Value.Z, CombatGeometry.ToleranceFeet, "as far as the actions left allow");
            Assert.AreEqual(0f, spot.Value.X, 0.01f, "on the way to the spot clicked");
            Assert.IsNull(CombatActions.Stride.WhyNot(encounter, hero, ActionTarget.At(spot.Value)), "and that Stride is allowed");
            Assert.AreEqual(actionsLeft, CombatActions.Stride.Cost(encounter, hero, ActionTarget.At(spot.Value)));
        }

        [Test]
        public void AStrideTooFar_GoesNowhere_WithNoActionsLeft()
        {
            var hero = Party("build.quickstart-fighter", 0, 0);
            var enemy = Enemy(200, 200);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, hero, enemy);
            hero.Creature.Turn.Use(ActionCost.OfActions(TurnState.ActionsPerTurn));

            Assert.IsNull(StrideAction.FarthestReachable(encounter, hero, new GroundPoint(0, 300)));
            Assert.AreEqual(0f, StrideAction.ReachFeet(hero));
        }

        // ---- Z-2.6: the "MAP next" readout ----

        [Test]
        public void MapNext_ShowsTheRealPenalty_ForTheWeaponInHand()
        {
            var hero = Party("build.hero", 0, 0); // a greatsword: not agile
            Assert.IsFalse(AttackPenaltyText.WeaponInHand(hero).IsAgile);
            Assert.AreEqual("0", AttackPenaltyText.Next(hero));
            hero.Creature.Turn.StartTurn();
            hero.Creature.Turn.RecordAttack();
            Assert.AreEqual("−5", AttackPenaltyText.Next(hero));
            hero.Creature.Turn.RecordAttack();
            Assert.AreEqual("−10", AttackPenaltyText.Next(hero));
        }

        [Test]
        public void MapNext_SaysAgile_OnlyWithAnAgileWeaponInHand()
        {
            var tobs = Party("build.tobs", 0, 0);
            var shortsword = tobs.Weapons.Single(w => w.Id == "item.shortsword");
            Assert.IsTrue(shortsword.IsAgile);
            tobs.HeldWeaponIds = new List<string> { shortsword.Id };
            tobs.Creature.Turn.StartTurn();
            Assert.AreEqual("0", AttackPenaltyText.Next(tobs));
            tobs.Creature.Turn.RecordAttack();
            Assert.AreEqual("−4 agile", AttackPenaltyText.Next(tobs));
            tobs.Creature.Turn.RecordAttack();
            Assert.AreEqual("−8 agile", AttackPenaltyText.Next(tobs));
        }

        // ---- Z-2.7: "Confirm moves with a second click" ----

        [Test]
        public void ConfirmMoves_IsOnByDefault_AndForAnOldOptionsFile()
        {
            Assert.IsTrue(new GameplayOptionsData().ConfirmMoves);
            Assert.IsTrue(PlayerOptions.Parse("{}").Gameplay.ConfirmMoves, "an options file from before the option");
            Assert.IsTrue(PlayerOptions.Parse("{\"Gameplay\":{\"Autosave\":false}}").Gameplay.ConfirmMoves, "a gameplay block without it");
            Assert.IsFalse(PlayerOptions.Parse("{\"Gameplay\":{\"ConfirmMoves\":false}}").Gameplay.ConfirmMoves, "switched off stays off");
        }

        [Test]
        public void ConfirmMoves_IsCopiedIntoEffect()
        {
            try
            {
                GameplayOptions.Apply(new GameplayOptionsData { ConfirmMoves = false });
                Assert.IsFalse(GameplayOptions.ConfirmMoves);
                GameplayOptions.Apply(new GameplayOptionsData());
                Assert.IsTrue(GameplayOptions.ConfirmMoves);
            }
            finally
            {
                GameplayOptions.Apply(new GameplayOptionsData());
            }
        }
    }
}
