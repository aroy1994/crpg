using System.Linq;
using Crpg.Rules.Checks;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Rules
{
    public class ModifierStackingTests
    {
        private static Modifier Mod(string source, int value, ModifierType type)
        {
            return new Modifier(source, value, type);
        }

        [Test]
        public void TwoStatusBonuses_OnlyHighestApplies()
        {
            var low = Mod("heroism", 1, ModifierType.Status);
            var high = Mod("inspire", 2, ModifierType.Status);

            var breakdown = ModifierBreakdown.Resolve(new[] { low, high });

            Assert.AreEqual(2, breakdown.Total);
            CollectionAssert.AreEqual(new[] { high }, breakdown.Applied.ToList());
            Assert.AreEqual(ModifierOutcome.IgnoredLowerBonus, breakdown.Entries[0].Outcome);
        }

        [Test]
        public void StatusBonusAndStatusPenalty_BothApply()
        {
            var bonus = Mod("bless", 1, ModifierType.Status);
            var penalty = Mod("frightened 2", -2, ModifierType.Status);

            var breakdown = ModifierBreakdown.Resolve(new[] { bonus, penalty });

            Assert.AreEqual(-1, breakdown.Total);
            Assert.IsTrue(breakdown.Entries.All(e => e.Applied));
        }

        [Test]
        public void TwoStatusPenalties_OnlyWorstApplies()
        {
            var frightened = Mod("frightened 1", -1, ModifierType.Status);
            var sickened = Mod("sickened 2", -2, ModifierType.Status);

            var breakdown = ModifierBreakdown.Resolve(new[] { frightened, sickened });

            Assert.AreEqual(-2, breakdown.Total);
            Assert.AreEqual(ModifierOutcome.IgnoredLesserPenalty, breakdown.Entries[0].Outcome);
            Assert.IsTrue(breakdown.Entries[1].Applied);
        }

        [Test]
        public void MultipleUntypedPenalties_AllStack()
        {
            var breakdown = ModifierBreakdown.Resolve(new[]
            {
                new Modifier("multiple attack penalty", -5),
                new Modifier("range increment", -2),
                new Modifier("cover", -1),
            });

            Assert.AreEqual(-8, breakdown.Total);
            Assert.IsTrue(breakdown.Entries.All(e => e.Applied));
            Assert.IsFalse(breakdown.HasFlaggedModifiers, "Untyped penalties are normal and not flagged.");
        }

        [Test]
        public void UntypedBonuses_StackButAreFlagged()
        {
            var breakdown = ModifierBreakdown.Resolve(new[]
            {
                new Modifier("odd effect A", 1),
                new Modifier("odd effect B", 2),
            });

            Assert.AreEqual(3, breakdown.Total);
            Assert.IsTrue(breakdown.Entries.All(e => e.Applied && e.Flagged));
        }

        [Test]
        public void BaseModifiers_AlwaysApply_AndAreNotFlagged()
        {
            var breakdown = ModifierBreakdown.Resolve(new[]
            {
                Mod("Dexterity", 4, ModifierType.Base),
                Mod("trained", 3, ModifierType.Base),
            });

            Assert.AreEqual(7, breakdown.Total);
            Assert.IsFalse(breakdown.HasFlaggedModifiers);
        }

        [Test]
        public void MixedStack_AppliesEachRuleTogether()
        {
            var modifiers = new[]
            {
                Mod("Strength", 4, ModifierType.Base),           // applies
                Mod("trained", 3, ModifierType.Base),            // applies
                Mod("flanking aid", 1, ModifierType.Circumstance), // ignored: lower circumstance bonus
                Mod("aid", 2, ModifierType.Circumstance),        // applies
                Mod("bless", 1, ModifierType.Status),            // applies
                Mod("+1 weapon potency", 1, ModifierType.Item),  // applies
                Mod("frightened 1", -1, ModifierType.Status),    // ignored: lesser status penalty
                Mod("sickened 2", -2, ModifierType.Status),      // applies
                Mod("off-target", -2, ModifierType.Circumstance), // applies: penalties don't compete with bonuses
                new Modifier("multiple attack penalty", -5),     // applies
                new Modifier("range increment", -2),             // applies: untyped penalties stack
            };

            var breakdown = ModifierBreakdown.Resolve(modifiers);

            // 4 + 3 + 2 + 1 + 1 - 2 - 2 - 5 - 2
            Assert.AreEqual(0, breakdown.Total);
            CollectionAssert.AreEquivalent(new[] { modifiers[2], modifiers[6] }, breakdown.Ignored.ToList());
        }

        [Test]
        public void EqualTypedBonuses_FirstListedApplies()
        {
            var first = Mod("first", 2, ModifierType.Item);
            var second = Mod("second", 2, ModifierType.Item);

            var breakdown = ModifierBreakdown.Resolve(new[] { first, second });

            Assert.AreEqual(2, breakdown.Total);
            Assert.IsTrue(breakdown.Entries[0].Applied);
            Assert.IsFalse(breakdown.Entries[1].Applied);
        }

        [Test]
        public void Check_UsesStacking_AndShowsIgnoredModifiers()
        {
            var ignored = Mod("frightened 1", -1, ModifierType.Status);
            var modifiers = new[]
            {
                Mod("Wisdom", 3, ModifierType.Base),
                ignored,
                Mod("sickened 2", -2, ModifierType.Status),
            };

            var result = Check.Roll(new ScriptedDiceRoller(10), modifiers, 15);

            Assert.AreEqual(1, result.TotalModifier);
            Assert.AreEqual(11, result.Total);
            Assert.AreEqual(3, result.Modifiers.Count);
            CollectionAssert.AreEqual(new[] { ignored }, result.Breakdown.Ignored.ToList());
        }

        [Test]
        public void Targets_LimitWhichStatisticsAModifierAffects()
        {
            var everything = new Modifier("frightened 1", -1, ModifierType.Status);
            var acOnly = new Modifier("off-guard", -2, ModifierType.Circumstance, new[] { "ac" });

            Assert.IsTrue(everything.AppliesTo(new[] { "reflex" }));
            Assert.IsTrue(acOnly.AppliesTo(new[] { "ac", "dex-based" }));
            Assert.IsFalse(acOnly.AppliesTo(new[] { "reflex", "dex-based" }));
        }
    }
}
