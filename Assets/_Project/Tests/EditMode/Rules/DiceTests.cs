using System;
using Crpg.Rules.Dice;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Rules
{
    public class DiceTests
    {
        [TestCase("1d20", 1, 20, 0)]
        [TestCase("2d6+4", 2, 6, 4)]
        [TestCase("3d8", 3, 8, 0)]
        [TestCase("d4", 1, 4, 0)]
        [TestCase("1d6-1", 1, 6, -1)]
        [TestCase(" 2d6 + 4 ", 2, 6, 4)]
        [TestCase("4D12", 4, 12, 0)]
        public void Parse_ReadsCountSidesAndModifier(string text, int count, int sides, int modifier)
        {
            var expression = DiceExpression.Parse(text);

            Assert.AreEqual(count, expression.Count);
            Assert.AreEqual(sides, expression.Sides);
            Assert.AreEqual(modifier, expression.Modifier);
        }

        [TestCase("5", 5)]
        [TestCase("+3", 3)]
        [TestCase("-2", -2)]
        public void Parse_FlatNumber_HasNoDice(string text, int value)
        {
            var expression = DiceExpression.Parse(text);

            Assert.AreEqual(0, expression.Count);
            Assert.AreEqual(value, expression.Modifier);
            Assert.AreEqual(value, expression.Roll(new ScriptedDiceRoller()).Total);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("abc")]
        [TestCase("0d6")]
        [TestCase("2d0")]
        [TestCase("d")]
        [TestCase("2d6+")]
        [TestCase("2d6+1d4")]
        [TestCase("101d6")]
        [TestCase("1d1001")]
        [TestCase("99999999999d6")]
        public void Parse_RejectsInvalidText(string text)
        {
            Assert.IsFalse(DiceExpression.TryParse(text, out _));
            Assert.Throws<FormatException>(() => DiceExpression.Parse(text));
        }

        [TestCase("2d6+4", "2d6+4")]
        [TestCase("d8", "1d8")]
        [TestCase("1d6 - 1", "1d6-1")]
        [TestCase("7", "7")]
        public void ToString_WritesCanonicalForm(string text, string expected)
        {
            Assert.AreEqual(expected, DiceExpression.Parse(text).ToString());
        }

        [Test]
        public void Roll_SumsDiceAndAddsModifier()
        {
            var result = DiceExpression.Parse("2d6+4").Roll(new ScriptedDiceRoller(3, 5));

            CollectionAssert.AreEqual(new[] { 3, 5 }, result.Rolls);
            Assert.AreEqual(8, result.DiceTotal);
            Assert.AreEqual(12, result.Total);
        }

        [Test]
        public void MinimumAndMaximum_CoverTheRange()
        {
            var expression = DiceExpression.Parse("3d8+2");

            Assert.AreEqual(5, expression.Minimum);
            Assert.AreEqual(26, expression.Maximum);
        }

        [Test]
        public void RandomRoller_StaysWithinRange_AndHitsBothEnds()
        {
            var roller = new RandomDiceRoller(12345);
            var sawOne = false;
            var sawTwenty = false;
            for (var i = 0; i < 2000; i++)
            {
                var roll = roller.Roll(20);
                Assert.That(roll, Is.InRange(1, 20));
                sawOne |= roll == 1;
                sawTwenty |= roll == 20;
            }

            Assert.IsTrue(sawOne && sawTwenty, "2000 seeded d20 rolls should include both a 1 and a 20.");
        }

        [Test]
        public void RandomRoller_SameSeed_SameSequence()
        {
            var a = new RandomDiceRoller(7);
            var b = new RandomDiceRoller(7);
            for (var i = 0; i < 50; i++)
            {
                Assert.AreEqual(a.Roll(6), b.Roll(6));
            }
        }

        [Test]
        public void ScriptedRoller_ThrowsWhenEmpty_OrWhenRollIsImpossible()
        {
            Assert.Throws<InvalidOperationException>(() => new ScriptedDiceRoller().Roll(20));
            Assert.Throws<InvalidOperationException>(() => new ScriptedDiceRoller(7).Roll(6));
            Assert.Throws<InvalidOperationException>(() => new ScriptedDiceRoller(0).Roll(6));
        }
    }
}
