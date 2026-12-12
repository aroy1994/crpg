using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Rules.Checks;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>B-6: Recall Knowledge, Combat Assessment, Assurance and Halfling Luck.</summary>
    public class FeatsPass2Tests
    {
        private const string Fighter = "build.quickstart-fighter";

        /// <summary>Turns down hero points; says yes to feat rerolls and Assurance unless told otherwise.</summary>
        private sealed class Choices : IHeroPointChoices
        {
            public bool Luck { get; set; } = true;

            public bool Reroll(Combatant who, StatisticValue statistic, CheckResult result) => false;

            public bool HeroicRecovery(Combatant who, int dyingWouldBe) => false;

            public bool FeatReroll(Combatant who, string feat, StatisticValue statistic, CheckResult result) => Luck;
        }

        [Test]
        public void LevelBasedDc_FollowsGmCore()
        {
            Assert.AreEqual(14, LevelBasedDc.ForLevel(0));
            Assert.AreEqual(15, LevelBasedDc.ForLevel(1));
            Assert.AreEqual(18, LevelBasedDc.ForLevel(3));
            Assert.AreEqual(40, LevelBasedDc.ForLevel(20));
            Assert.AreEqual(50, LevelBasedDc.ForLevel(25));
        }

        [Test]
        public void RecallKnowledge_UsesSocietyForHumanoids_AndACriticalSuccessRevealsTwoFacts()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 30);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);

            CollectionAssert.AreEqual(new[] { "skill.society" }, RecallKnowledgeAction.SkillsFor(foe));
            Assert.AreEqual(15, RecallKnowledgeAction.DcFor(foe), "level 1");
            dice.Enqueue(20);
            encounter.Perform(CombatActions.RecallKnowledge, ActionTarget.For(foe));

            Assert.AreEqual(2, foe.KnownFacts.Count);
            // T-5: the bestiary lore comes first, in the world's words (docs/world/bestiary-lore.md), then the numbers.
            Assert.AreEqual(foe.StatBlock.LoreFacts[0], foe.KnownFacts[0]);
            Assert.AreEqual(foe.StatBlock.LoreFacts[1], foe.KnownFacts[1]);
            CollectionAssert.Contains(RecallKnowledgeAction.TrueFacts(foe).ToList(), "weakest save: Will");
            Assert.IsNotNull(CombatActions.RecallKnowledge.WhyNot(encounter, fighter, ActionTarget.For(foe)), "one try per fight");
        }

        [Test]
        public void RecallKnowledge_CriticalFailure_GivesAFalseFact()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 30);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);

            dice.Enqueue(1);
            encounter.Perform(CombatActions.RecallKnowledge, ActionTarget.For(foe));
            CollectionAssert.AreEqual(new[] { "weakest save: Reflex" }, foe.KnownFacts);
        }

        [Test]
        public void Assurance_TakesTheFixedResult_WhenItSucceeds_WithoutRolling()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 30);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            fighter.FeatChoices[FeatRolls.AssuranceFeatId] = new List<string> { "skill.athletics" };
            var athletics = fighter.Creature.GetStatistic("skill.athletics");
            var assured = FeatRolls.AssuranceTotal(fighter, athletics).Value;
            Assert.AreEqual(10 + 3, assured, "trained at level 1: +3");

            var easy = CombatEffects.Roll(encounter, fighter, athletics, 12, CombatEffects.SkillRoll);
            Assert.AreEqual(13, easy.Total);
            Assert.AreEqual(0, dice.Remaining, "no die was rolled");

            dice.Enqueue(10);
            var hard = CombatEffects.Roll(encounter, fighter, athletics, 20, CombatEffects.SkillRoll);
            Assert.AreEqual(10 + athletics.Modifier, hard.Total, "a sure failure isn't worth it: it rolls");
        }

        [Test]
        public void TitanWrestler_ReachesTwoSizesLarger()
        {
            var fighter = Party(Fighter, 0, 0);
            Assert.AreEqual(1, AthleticsManeuver.SizeLimit(fighter));
            fighter.Feats.Add(TitanWrestler.FeatId);
            Assert.AreEqual(2, AthleticsManeuver.SizeLimit(fighter));
            Assert.IsTrue(Crpg.Rules.Creatures.CreatureSizes.CanManeuver(Crpg.Rules.Creatures.CreatureSize.Medium, Crpg.Rules.Creatures.CreatureSize.Huge, 2));
            Assert.IsFalse(Crpg.Rules.Creatures.CreatureSizes.CanManeuver(Crpg.Rules.Creatures.CreatureSize.Medium, Crpg.Rules.Creatures.CreatureSize.Huge));
        }

        [Test]
        public void HalflingLuck_RerollsAFailedSave_OnceADay()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 30);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            HeroPointDice.Attach(encounter, new Choices());
            fighter.Feats.Add(FeatRolls.HalflingLuckFeatId);
            var will = fighter.Creature.GetStatistic(StandardStatistics.Will);

            dice.Enqueue(1, 19);
            var first = CombatEffects.Roll(encounter, fighter, will, 15, CombatEffects.SaveRoll);
            Assert.IsTrue(first.Degree.IsSuccess(), "rerolled");
            Assert.IsTrue(fighter.DailyUses.Contains(FeatRolls.HalflingLuckFeatId));

            dice.Enqueue(1);
            var second = CombatEffects.Roll(encounter, fighter, will, 15, CombatEffects.SaveRoll);
            Assert.AreEqual(DegreeOfSuccess.CriticalFailure, second.Degree, "used up for today");
        }
    }
}
