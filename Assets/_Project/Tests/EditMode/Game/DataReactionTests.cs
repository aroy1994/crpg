using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Reactions;
using Crpg.Game.Movement;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>HH-1: reactions (G5) and counted resources (G2) set in data.</summary>
    public class DataReactionTests
    {
        private const string Fighter = "build.quickstart-fighter";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        /// <summary>Shaped like the champion's Retributive Strike: an ally within 15 ft is damaged; it resists 2 + level and the reactor Strikes if it can reach.</summary>
        private static FeatReactionData Retributive => new FeatReactionData
        {
            Triggers = new List<string> { "strikeDamage" },
            Target = FeatReactionData.Ally,
            RangeFeet = 15,
            ResistanceFlat = 2,
            ResistancePerLevel = 1,
            Strike = true,
        };

        private static Combatant AtLevel(int level, float x, float z, int order)
        {
            var build = Registry.Get<BuildData>(Fighter).Clone();
            build.Level = level;
            var combatant = CombatantFactory.FromBuild(CharacterFactory.Create(build, Registry), Registry, order);
            combatant.Position = new GroundPoint(x, z);
            return combatant;
        }

        private static DamageRollResult Damage(int amount) =>
            new DamageRollResult(new[] { new DamageAmount("slashing", amount, amount) }, new DiceRollResult[0], Crpg.Rules.Modifiers.ModifierBreakdown.Empty, false);

        [TestCase(1, 3)]
        [TestCase(20, 22)]
        public void ARetributiveReaction_ResistsForTheAlly_AndStrikesInReach(int level, int resistance)
        {
            var enemy = Enemy(0, 15);
            var ally = AtLevel(level, 5, 15, 1);
            var reactor = AtLevel(level, 0, 10, 2);
            ally.DisabledReactions.Add(CombatReactions.ReactiveStrike.Id);
            reactor.DisabledReactions.Add(CombatReactions.ReactiveStrike.Id);
            var reaction = new DataReaction("feat.test-retribution", "Test Retribution", Retributive);
            reactor.DataReactions.Add(reaction);
            var dice = new ScriptedDiceRoller();
            var encounter = StartWithFirstActing(dice, null, ally, reactor, enemy);
            while (encounter.Active != enemy)
            {
                encounter.EndTurn();
            }

            dice.Enqueue(System.Linq.Enumerable.Repeat(4, 40).Prepend(1).ToArray()); // the reactor's Strike (a natural 1), then plenty of damage dice
            var trigger = encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.StrikeDamage, enemy, ally) { Damage = Damage(30) });
            Assert.Less(dice.Remaining, 41, "it Strikes the foe in reach (the d20 is rolled)");
            Assert.AreEqual(30 - resistance, trigger.Damage.Amounts[0].Amount);
            Assert.IsTrue(encounter.Log.Entries.Any(e => e.Summary.Contains("Test Retribution")));
            Assert.AreEqual("reaction.test-retribution", reaction.Id);
        }

        [Test]
        public void ARetributiveReaction_DoesntAnswerForItself_OrBeyondItsRange()
        {
            var enemy = Enemy(0, 45);
            var far = AtLevel(1, 0, 40, 1);
            var reactor = AtLevel(1, 0, 0, 2);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, far, reactor, enemy);
            var reaction = new DataReaction("feat.test-retribution", "Test Retribution", Retributive);
            Assert.IsFalse(reaction.CanReact(encounter, reactor, new ReactionTrigger(ReactionTriggerKind.StrikeDamage, enemy, far) { Damage = Damage(10) }), "40 feet away");
            Assert.IsFalse(reaction.CanReact(encounter, reactor, new ReactionTrigger(ReactionTriggerKind.StrikeDamage, enemy, reactor) { Damage = Damage(10) }), "not for itself");
        }

        [TestCase(1, 2)]
        [TestCase(20, 6)]
        public void ACountedResource_RunsOut_AndComesBackEachDay(int level, int expected)
        {
            var pool = new ResourcePoolData
            {
                Id = "resource.test-vials",
                Counts = new List<ResourceCountData> { new ResourceCountData { Level = 1, Count = 2 }, new ResourceCountData { Level = 5, Count = 4 }, new ResourceCountData { Level = 17, Count = 6 } },
            };
            var hero = AtLevel(level, 0, 0, 0);
            hero.ResourceMax[pool.Id] = ResourcePools.CountAt(pool, level, _ => 0);
            Assert.AreEqual(expected, ResourcePools.Left(hero, pool.Id));
            for (var i = 0; i < expected; i++)
            {
                ResourcePools.Spend(hero, pool.Id);
            }

            Assert.AreEqual(0, ResourcePools.Left(hero, pool.Id));
            hero.DailyUses.Clear();
            Assert.AreEqual(expected, ResourcePools.Left(hero, pool.Id), "a rest refills it");
            Assert.AreEqual(4, ResourcePools.CountAt(pool, 9, _ => 0), "rows apply from their level");
        }

        [Test]
        public void EveryDataReaction_NamesRealTriggers()
        {
            var reactions = Registry.OfType<FeatData>().Select(f => f.Reaction).Concat(Registry.OfType<ClassFeatureData>().Select(f => f.Reaction)).Where(r => r != null);
            foreach (var trigger in reactions.SelectMany(r => r.Triggers))
            {
                Assert.IsTrue(DataReaction.IsTrigger(trigger), trigger);
            }
        }
    }
}
