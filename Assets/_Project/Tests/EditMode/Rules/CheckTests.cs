using Crpg.Rules.Checks;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Rules
{
    public class CheckTests
    {
        private const int Dc = 20;

        // A natural 10 never shifts the degree, so these isolate the total-vs-DC boundaries.
        [TestCase(30, DegreeOfSuccess.CriticalSuccess)] // exactly DC + 10
        [TestCase(29, DegreeOfSuccess.Success)]
        [TestCase(20, DegreeOfSuccess.Success)] // exactly DC
        [TestCase(19, DegreeOfSuccess.Failure)]
        [TestCase(11, DegreeOfSuccess.Failure)]
        [TestCase(10, DegreeOfSuccess.CriticalFailure)] // exactly DC - 10
        [TestCase(0, DegreeOfSuccess.CriticalFailure)]
        public void DegreeBoundaries(int total, DegreeOfSuccess expected)
        {
            var result = Check.Resolve(10, new[] { new Modifier("test", total - 10) }, Dc);

            Assert.AreEqual(total, result.Total);
            Assert.AreEqual(expected, result.Degree);
        }

        [TestCase(-15, DegreeOfSuccess.CriticalFailure, DegreeOfSuccess.Failure)] // total 5: would crit fail
        [TestCase(-5, DegreeOfSuccess.Failure, DegreeOfSuccess.Success)] // total 15
        [TestCase(0, DegreeOfSuccess.Success, DegreeOfSuccess.CriticalSuccess)] // total 20
        [TestCase(10, DegreeOfSuccess.CriticalSuccess, DegreeOfSuccess.CriticalSuccess)] // can't go higher
        public void Natural20_ImprovesOneStep(int modifier, DegreeOfSuccess byTotal, DegreeOfSuccess expected)
        {
            var result = Check.Resolve(20, new[] { new Modifier("test", modifier) }, Dc);

            Assert.AreEqual(byTotal, result.DegreeBeforeDieAdjustment);
            Assert.AreEqual(expected, result.Degree);
            Assert.IsTrue(result.IsNatural20);
        }

        [TestCase(30, DegreeOfSuccess.CriticalSuccess, DegreeOfSuccess.Success)] // total 31: would crit succeed
        [TestCase(20, DegreeOfSuccess.Success, DegreeOfSuccess.Failure)] // total 21
        [TestCase(10, DegreeOfSuccess.Failure, DegreeOfSuccess.CriticalFailure)] // total 11
        [TestCase(0, DegreeOfSuccess.CriticalFailure, DegreeOfSuccess.CriticalFailure)] // can't go lower
        public void Natural1_WorsensOneStep(int modifier, DegreeOfSuccess byTotal, DegreeOfSuccess expected)
        {
            var result = Check.Resolve(1, new[] { new Modifier("test", modifier) }, Dc);

            Assert.AreEqual(byTotal, result.DegreeBeforeDieAdjustment);
            Assert.AreEqual(expected, result.Degree);
            Assert.IsTrue(result.IsNatural1);
        }

        [Test]
        public void Roll_UsesRoller_AndKeepsModifierBreakdown()
        {
            var modifiers = new[]
            {
                new Modifier("Dexterity", 4),
                new Modifier("trained", 3),
                new Modifier("frightened 1", -1),
            };

            var result = Check.Roll(new ScriptedDiceRoller(12), modifiers, 18);

            Assert.AreEqual(12, result.NaturalRoll);
            Assert.AreEqual(3, result.Modifiers.Count);
            Assert.AreEqual("frightened 1", result.Modifiers[2].Source);
            Assert.AreEqual(6, result.TotalModifier);
            Assert.AreEqual(18, result.Total);
            Assert.AreEqual(18, result.Dc);
            Assert.AreEqual(DegreeOfSuccess.Success, result.Degree);
        }

        [Test]
        public void FlatCheck_HasNoModifiers()
        {
            var result = Check.Flat(new ScriptedDiceRoller(14), 15);

            Assert.AreEqual(0, result.Modifiers.Count);
            Assert.AreEqual(14, result.Total);
            Assert.AreEqual(DegreeOfSuccess.Failure, result.Degree);
        }

        [Test]
        public void ImproveAndWorsen_ClampAtEnds()
        {
            Assert.AreEqual(DegreeOfSuccess.CriticalSuccess, DegreeOfSuccessRules.Improve(DegreeOfSuccess.CriticalSuccess));
            Assert.AreEqual(DegreeOfSuccess.CriticalFailure, DegreeOfSuccessRules.Worsen(DegreeOfSuccess.CriticalFailure));
            Assert.IsTrue(DegreeOfSuccess.Success.IsSuccess());
            Assert.IsFalse(DegreeOfSuccess.Failure.IsSuccess());
        }
    }
}
