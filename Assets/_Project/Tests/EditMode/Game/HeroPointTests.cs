using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Dialogue;
using Crpg.Game.Party;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>4-9: hero points (Player Core): rerolls, Heroic Recovery, gaining them, and dialogue checks.</summary>
    public class HeroPointTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        /// <summary>Says yes (or no) to every offer and remembers what it was asked.</summary>
        private sealed class Choices : IHeroPointChoices
        {
            public bool Answer { get; set; } = true;

            public List<CheckResult> RerollsOffered { get; } = new List<CheckResult>();

            public List<int> RecoveriesOffered { get; } = new List<int>();

            /// <summary>Overrides <see cref="Answer"/> for rerolls only, when set.</summary>
            public bool? RerollAnswer { get; set; }

            public List<StatisticValue> RerollStatistics { get; } = new List<StatisticValue>();

            public bool Reroll(Combatant who, StatisticValue statistic, CheckResult result)
            {
                RerollsOffered.Add(result);
                RerollStatistics.Add(statistic);
                return RerollAnswer ?? Answer;
            }

            public bool HeroicRecovery(Combatant who, int dyingWouldBe)
            {
                RecoveriesOffered.Add(dyingWouldBe);
                return Answer;
            }
        }

        private static Combatant HeroAtLevel(int level, int heroPoints)
        {
            var build = Registry.Get<BuildData>("build.quickstart-fighter").Clone();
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

        // ---- The pool ----

        [Test]
        public void Pool_HoldsZeroToThree_SpendOneOrAll()
        {
            var points = new HeroPoints { Current = 5 };
            Assert.AreEqual(3, points.Current, "capped at 3");
            Assert.IsTrue(points.SpendOne());
            Assert.AreEqual(2, points.Current);
            Assert.AreEqual(2, points.SpendAll());
            Assert.AreEqual(0, points.Current);
            Assert.IsFalse(points.SpendOne());
            Assert.IsFalse(points.CanOffer);
        }

        [Test]
        public void NewPartyMembers_StartWithOne_RestTopsUpToOne_MilestonesAddOne()
        {
            var party = new PartyState(Registry);
            var hero = party.Add(Registry.Get<BuildData>("build.hero").Clone());
            var tobs = party.Add(Registry.Get<BuildData>("build.tobs").Clone());
            Assert.AreEqual(1, hero.HeroPoints.Current);

            hero.HeroPoints.Current = 0;
            tobs.HeroPoints.Current = 3;
            PartyCare.Rest(party);
            Assert.AreEqual(1, hero.HeroPoints.Current, "topped up to 1");
            Assert.AreEqual(3, tobs.HeroPoints.Current, "a rest never lowers them");

            new DialogueApi(party).AwardHeroPoints(HeroPoints.SettingsFrom(Registry).Milestone);
            Assert.AreEqual(2, hero.HeroPoints.Current);
            Assert.AreEqual(3, tobs.HeroPoints.Current, "never past 3");
        }

        [Test]
        public void Settings_ComeFromData()
        {
            var settings = HeroPoints.SettingsFrom(Registry);
            Assert.AreEqual(3, settings.Max);
            Assert.AreEqual(1, settings.Starting);
            Assert.AreEqual(1, settings.AfterRest);
            Assert.AreEqual(1, settings.Milestone);
        }

        // ---- Rerolls ----

        [TestCase(1)]
        [TestCase(20)]
        public void FailedSave_OffersAReroll_AndTheSecondResultStands(int level)
        {
            var hero = HeroAtLevel(level, 1);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice, choices) = Fight(hero, enemy);
            var fortitude = hero.Creature.GetStatistic(StandardStatistics.Fortitude);
            var dc = fortitude.Modifier + 12;

            dice.Enqueue(2, 15);
            var result = fortitude.Roll(encounter.Roller, dc);

            Assert.AreEqual(1, choices.RerollsOffered.Count);
            Assert.AreEqual(DegreeOfSuccess.Success, result.Degree);
            Assert.AreEqual(15, result.NaturalRoll);
            Assert.AreEqual(0, hero.HeroPoints.Current);
        }

        [Test]
        public void FailedStrike_OffersAReroll_AndTheRerollCanHit()
        {
            var hero = HeroAtLevel(1, 1);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice, choices) = Fight(hero, enemy);
            var hp = enemy.Creature.HitPoints;

            dice.Enqueue(1, 20, 8); // natural 1 misses; the reroll's natural 20 hits; damage 8
            encounter.Perform(new StrikeAction(hero.MeleeWeapon), ActionTarget.For(enemy));

            Assert.AreEqual(1, choices.RerollsOffered.Count);
            Assert.AreEqual(0, hero.HeroPoints.Current);
            Assert.Less(enemy.Creature.HitPoints, hp);
            StringAssert.Contains("hero point", encounter.Log.Entries.Last(e => e.Summary.Contains("hero point")).Summary);
        }

        [Test]
        public void Reroll_KeepsTheSecondResult_EvenWhenWorse()
        {
            var hero = HeroAtLevel(1, 2);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice, _) = Fight(hero, enemy);
            var fortitude = hero.Creature.GetStatistic(StandardStatistics.Fortitude);
            var dc = fortitude.Modifier + 12; // a 10 fails, a 1 critically fails

            dice.Enqueue(10, 1);
            var result = fortitude.Roll(encounter.Roller, dc);
            Assert.AreEqual(DegreeOfSuccess.CriticalFailure, result.Degree);
            Assert.AreEqual(1, hero.HeroPoints.Current);
        }

        [Test]
        public void NoOffer_OnSuccess_WithoutPoints_WithAskingOff_OrForCreatures()
        {
            var hero = HeroAtLevel(1, 1);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice, choices) = Fight(hero, enemy);

            dice.Enqueue(20, 4);
            encounter.Perform(new StrikeAction(hero.MeleeWeapon), ActionTarget.For(enemy));
            Assert.IsEmpty(choices.RerollsOffered, "a hit isn't offered");

            hero.HeroPoints.Ask = false;
            dice.Enqueue(1);
            encounter.Perform(new StrikeAction(hero.MeleeWeapon), ActionTarget.For(enemy));
            Assert.IsEmpty(choices.RerollsOffered, "asking switched off on the sheet");

            dice.Enqueue(1);
            enemy.Creature.GetStatistic(StandardStatistics.Will).Roll(encounter.Roller, 30);
            Assert.IsEmpty(choices.RerollsOffered, "creatures have no hero points");
            Assert.AreEqual(1, hero.HeroPoints.Current);
        }

        [Test]
        public void SayingKeep_SpendsNothing()
        {
            var hero = HeroAtLevel(1, 1);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice, choices) = Fight(hero, enemy);
            choices.Answer = false;
            dice.Enqueue(1);
            encounter.Perform(new StrikeAction(hero.MeleeWeapon), ActionTarget.For(enemy));
            Assert.AreEqual(1, choices.RerollsOffered.Count);
            Assert.AreEqual(1, hero.HeroPoints.Current);
        }

        // ---- Heroic Recovery ----

        [TestCase(1)]
        [TestCase(20)]
        public void HeroicRecovery_WhenDyingWouldStart_SpendsAll_StableAtZeroWithoutWounded(int level)
        {
            var hero = HeroAtLevel(level, 2);
            var enemy = Enemy(0, 5, 1);
            var (_, _, choices) = Fight(hero, enemy);
            hero.Creature.Conditions.SetValue(ConditionCatalog.Wounded, 1);

            hero.Creature.TakeDamage(hero.Creature.HitPoints);

            Assert.AreEqual(new[] { 2 }, choices.RecoveriesOffered, "dying 1 + wounded 1");
            Assert.AreEqual(0, hero.HeroPoints.Current, "all of them");
            Assert.IsFalse(hero.Creature.IsDying);
            Assert.AreEqual(0, hero.Creature.HitPoints);
            Assert.IsTrue(hero.Creature.Conditions.Has(ConditionCatalog.Unconscious), "stable at 0 HP is still unconscious");
            Assert.AreEqual(1, hero.Creature.Conditions.ValueOf(ConditionCatalog.Wounded), "wounded neither rises nor goes away");
            Assert.IsFalse(hero.Creature.IsDead);
        }

        [Test]
        public void HeroicRecovery_OnAFailedRecoveryCheck()
        {
            var hero = HeroAtLevel(1, 1);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice, choices) = Fight(hero, enemy);
            choices.Answer = false;
            hero.Creature.TakeDamage(hero.Creature.HitPoints);
            Assert.AreEqual(1, hero.Creature.Conditions.ValueOf(ConditionCatalog.Dying));

            choices.Answer = true;
            choices.RerollAnswer = false; // keep the failed recovery check rather than reroll it
            dice.Enqueue(2); // recovery check fails: dying would be 2
            hero.Creature.RecoveryCheck(encounter.Roller);
            Assert.AreEqual(2, choices.RecoveriesOffered.Last());
            Assert.IsFalse(hero.Creature.IsDying);
            Assert.AreEqual(0, hero.HeroPoints.Current);
        }

        [Test]
        public void FailedRecoveryCheck_IsOfferedAReroll_AsAFlatCheck()
        {
            var hero = HeroAtLevel(1, 2);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice, choices) = Fight(hero, enemy);
            choices.Answer = false;
            hero.Creature.TakeDamage(hero.Creature.HitPoints);

            var offeredBefore = choices.RecoveriesOffered.Count;
            choices.RerollAnswer = true;
            dice.Enqueue(2);  // fails (dying 1: DC 11)
            dice.Enqueue(15); // the reroll succeeds
            hero.Creature.RecoveryCheck(encounter.Roller);
            Assert.IsNull(choices.RerollStatistics.Last(), "a flat check has no statistic");
            Assert.AreEqual(1, hero.HeroPoints.Current);
            Assert.AreEqual(offeredBefore, choices.RecoveriesOffered.Count, "the reroll succeeded, so dying never rose");
        }

        [Test]
        public void Success_IsOfferedOnlyWithTheOption()
        {
            try
            {
                Crpg.Game.Settings.GameplayOptions.HeroPointRerollOnSuccess = false;
                Assert.IsFalse(HeroPointDice.Offers(DegreeOfSuccess.Success));
                Assert.IsTrue(HeroPointDice.Offers(DegreeOfSuccess.Failure));
                Crpg.Game.Settings.GameplayOptions.HeroPointRerollOnSuccess = true;
                Assert.IsTrue(HeroPointDice.Offers(DegreeOfSuccess.Success));
                Assert.IsFalse(HeroPointDice.Offers(DegreeOfSuccess.CriticalSuccess), "never worth rerolling a critical success");
            }
            finally
            {
                Crpg.Game.Settings.GameplayOptions.HeroPointRerollOnSuccess = false;
            }
        }

        [Test]
        public void Declining_HeroicRecovery_LeavesDying()
        {
            var hero = HeroAtLevel(1, 3);
            var enemy = Enemy(0, 5, 1);
            var (_, _, choices) = Fight(hero, enemy);
            choices.Answer = false;
            hero.Creature.TakeDamage(hero.Creature.HitPoints);
            Assert.AreEqual(1, hero.Creature.Conditions.ValueOf(ConditionCatalog.Dying));
            Assert.AreEqual(3, hero.HeroPoints.Current);
        }

        [Test]
        public void Detach_RemovesTheHooks()
        {
            var hero = HeroAtLevel(1, 1);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice, choices) = Fight(hero, enemy);
            HeroPointDice.Detach(encounter);
            Assert.AreSame(dice, encounter.Roller);
            hero.Creature.TakeDamage(hero.Creature.HitPoints);
            Assert.IsEmpty(choices.RecoveriesOffered);
        }

        // ---- Dialogue ----

        [Test]
        public void DialogueCheck_FailedRoll_CanBeRerolledOnce_WithAHeroPoint()
        {
            var party = new PartyState(Registry);
            var hero = party.Add(Registry.Get<BuildData>("build.hero").Clone());
            var dice = new ScriptedDiceRoller();
            var api = new DialogueApi(party, dice);
            var check = DialogueCheck.FromTags(new[] { "check:diplomacy:15" }, "line:hp_test");

            dice.Enqueue(2);
            var first = api.Roll(check, hero);
            Assert.IsFalse(first.Succeeded);
            Assert.AreSame(hero, api.HeroPointRerollFor(first));

            dice.Enqueue(20);
            var second = api.RerollWithHeroPoint(check);
            Assert.IsTrue(second.Succeeded);
            Assert.IsTrue(second.HeroPointReroll);
            Assert.AreEqual(0, hero.HeroPoints.Current);
            Assert.That(api.CheckResult(), Is.EqualTo(DialogueApi.Success).Or.EqualTo(DialogueApi.CritSuccess));

            hero.HeroPoints.Current = 3;
            dice.Enqueue(1, 1);
            var third = DialogueCheck.FromTags(new[] { "check:diplomacy:15" }, "line:hp_test_2");
            api.Roll(third, hero);
            api.RerollWithHeroPoint(third);
            Assert.IsNull(api.HeroPointRerollFor(api.LastCheck), "only one hero point per check (fortune)");
        }
    }
}
