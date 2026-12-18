using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Movement;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>HH-1 (G1): actions whose rules are data: rage-like states, stances, marks on a foe.</summary>
    public class FeatStateActionTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static Combatant Fighter(int level = 1, float x = 0, float z = 0)
        {
            var build = Registry.Get<BuildData>("build.quickstart-fighter").Clone();
            build.Level = level;
            var combatant = CombatantFactory.FromBuild(CharacterFactory.Create(build, Registry), Registry, 0);
            combatant.Position = new GroundPoint(x, z);
            return combatant;
        }

        /// <summary>A Rage-shaped state: +2 melee Strike damage, −1 AC, temporary HP of level + Con, for the fight.</summary>
        private static FeatDataStateAction RageLike() => new FeatDataStateAction("feature.test.rage", "Test Rage", "1", new FeatActionData
        {
            Duration = FeatActionData.ForFight,
            OncePerTurn = true,
            BlockedByConditions = new List<string> { "condition.fatigued" },
            Bonuses = new List<SpellBonusData> { new SpellBonusData { Targets = new List<string> { "ac" }, Type = "untyped", Value = -1 } },
            StrikeDamage = new FeatActionDamageData { Value = 2, MeleeOnly = true },
            TempHp = new FeatActionTempHpData { PerLevel = 1, Attribute = "constitution" },
        });

        private static FeatDataStateAction Stance(string id, int acBonus) => new FeatDataStateAction(id, id, "1", new FeatActionData
        {
            Stance = true,
            Duration = FeatActionData.ForFight,
            Bonuses = new List<SpellBonusData> { new SpellBonusData { Targets = new List<string> { "ac" }, Type = "circumstance", Value = acBonus } },
        });

        [Test]
        public void ARageLikeState_AddsMeleeDamage_LowersAc_GivesTempHp_AndLastsTheFight()
        {
            foreach (var level in new[] { 1, 20 })
            {
                var dice = new ScriptedDiceRoller();
                var hero = Fighter(level);
                var rage = RageLike();
                hero.StateActions.Add(rage);
                var enemy = Enemy(0, 5);
                var encounter = StartWithFirstActing(dice, null, hero, enemy);
                Assert.Contains(rage, CombatActions.For(hero).ToList(), "the data action is on the bar");
                var ac = hero.Creature.ArmorClass().Dc;

                dice.Enqueue(15, 4);
                var before = encounter.Perform(new StrikeAction(hero.MeleeWeapon), ActionTarget.For(enemy)).Strike.Damage.Amounts.Sum(a => a.Amount);
                encounter.Perform(rage, ActionTarget.None);
                Assert.AreEqual(level + hero.Creature.AttributeModifier(CoreAttribute.Constitution), hero.Creature.TemporaryHitPoints, $"level {level}: temp HP = level + Con");
                Assert.AreEqual(ac - 1, hero.Creature.ArmorClass().Dc, "−1 AC");
                Assert.IsNotNull(rage.WhyNot(encounter, hero, ActionTarget.None), "once a turn");

                hero.Creature.Turn.StartTurn();
                dice.Enqueue(15, 4);
                var after = encounter.Perform(new StrikeAction(hero.MeleeWeapon), ActionTarget.For(enemy)).Strike.Damage.Amounts.Sum(a => a.Amount);
                if (level == 1)
                {
                    // (At level 20 the same roll is a critical hit, which doubles the +2 too.)
                    Assert.AreEqual(before + 2, after, "+2 to a melee Strike");
                }

                for (var i = 0; i < 6; i++)
                {
                    encounter.EndTurn();
                }

                Assert.IsTrue(FeatDataStateAction.HasState(hero, "feature.test.rage"), "lasts the fight");
            }
        }

        [Test]
        public void AStateIsBlockedByACondition_AndCanRequireAnotherState()
        {
            var hero = Fighter();
            var rage = RageLike();
            var follow = new FeatDataStateAction("feat.test.follow", "Follow-up", "1", new FeatActionData
            {
                RequiresState = new List<string> { "feature.test.rage" },
                Bonuses = new List<SpellBonusData> { new SpellBonusData { Targets = new List<string> { "attack" }, Value = 1 } },
            });
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, hero, Enemy(0, 5));
            Assert.IsNotNull(follow.WhyNot(encounter, hero, ActionTarget.None), "needs the rage first");
            hero.Creature.Conditions.SetValue("condition.fatigued", 1);
            Assert.IsNotNull(rage.WhyNot(encounter, hero, ActionTarget.None), "not while fatigued");
            hero.Creature.Conditions.Remove("condition.fatigued");
            encounter.Perform(rage, ActionTarget.None);
            Assert.IsNull(follow.WhyNot(encounter, hero, ActionTarget.None));
        }

        [Test]
        public void TakingAStance_EndsTheOtherStance()
        {
            var hero = Fighter();
            var first = Stance("feat.test.first-stance", 1);
            var second = Stance("feat.test.second-stance", 2);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, hero, Enemy(0, 5));
            var ac = hero.Creature.ArmorClass().Dc;
            encounter.Perform(first, ActionTarget.None);
            Assert.AreEqual(ac + 1, hero.Creature.ArmorClass().Dc);
            Assert.IsNotNull(first.WhyNot(encounter, hero, ActionTarget.None), "already in it");
            encounter.Perform(second, ActionTarget.None);
            Assert.AreEqual(ac + 2, hero.Creature.ArmorClass().Dc, "the second replaces the first");
            Assert.IsFalse(FeatDataStateAction.HasState(hero, "feat.test.first-stance"));
        }

        [Test]
        public void AFoeMark_NeedsAFoeInRange_AndEndsAfterItsRounds()
        {
            var hero = Fighter();
            var near = Enemy(0, 5);
            var far = Enemy(0, 200, 1);
            var mark = new FeatDataStateAction("feat.test.mark", "Mark", "1", new FeatActionData
            {
                Target = FeatActionData.Foe,
                RangeFeet = 100,
                Duration = FeatActionData.ForRounds,
                Rounds = 1,
                Conditions = new List<FeatActionConditionData> { new FeatActionConditionData { Id = "condition.off-guard" } },
            });
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, hero, near, far);
            Assert.AreEqual(ActionTargetKind.Enemy, mark.TargetKind);
            Assert.IsNotNull(mark.WhyNot(encounter, hero, ActionTarget.For(far)), "out of range");
            Assert.IsNotNull(mark.WhyNot(encounter, hero, ActionTarget.None), "needs a foe");
            encounter.Perform(mark, ActionTarget.For(near));
            Assert.IsTrue(FeatDataStateAction.HasState(near, "feat.test.mark"));
            Assert.IsTrue(near.Creature.Conditions.IsAffectedBy("condition.off-guard"));
            encounter.EndTurn();
            Assert.IsFalse(FeatDataStateAction.HasState(near, "feat.test.mark"), "one round, ending with the hero's turn");
            Assert.IsFalse(near.Creature.Conditions.Has("condition.off-guard"));
        }

        [Test]
        public void ActionRulesInData_AreChecked()
        {
            var bad = new FeatActionData { Target = "everyone", Duration = "forever" };
            var problems = bad.Problems().ToList();
            Assert.IsTrue(problems.Any(p => p.Contains("target")));
            Assert.IsTrue(problems.Any(p => p.Contains("duration")));
            Assert.IsTrue(problems.Any(p => p.Contains("does nothing")));
            Assert.IsTrue(new FeatActionData { Stance = true, Target = FeatActionData.Foe }.Problems().Any(p => p.Contains("stance")));
        }
    }
}
