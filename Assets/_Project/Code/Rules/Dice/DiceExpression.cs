using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Crpg.Rules.Dice
{
    /// <summary>
    /// Dice notation: "1d20", "2d6+4", "3d8", "d4-1", or a flat number such as "5".
    /// Immutable; parse once (e.g. when content loads) and roll as often as needed.
    /// </summary>
    public sealed class DiceExpression
    {
        // Caps stop a content typo like "1000d6" turning into a runaway roll.
        public const int MaxDiceCount = 100;
        public const int MaxSides = 1000;

        private static readonly Regex DicePattern = new Regex(
            @"^(?<count>\d*)d(?<sides>\d+)(?:(?<sign>[+-])(?<mod>\d+))?$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex FlatPattern = new Regex(
            @"^(?<sign>[+-]?)(?<mod>\d+)$",
            RegexOptions.CultureInvariant);

        private static readonly Regex Whitespace = new Regex(@"\s+");

        public DiceExpression(int count, int sides, int modifier = 0)
        {
            if (count < 0 || count > MaxDiceCount)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, $"Dice count must be 0 to {MaxDiceCount}.");
            }

            if (count > 0 && (sides < 1 || sides > MaxSides))
            {
                throw new ArgumentOutOfRangeException(nameof(sides), sides, $"Dice sides must be 1 to {MaxSides}.");
            }

            Count = count;
            Sides = count > 0 ? sides : 0;
            Modifier = modifier;
        }

        /// <summary>Number of dice. Zero for a flat amount.</summary>
        public int Count { get; }

        public int Sides { get; }

        public int Modifier { get; }

        public int Minimum => Count + Modifier;

        public int Maximum => (Count * Sides) + Modifier;

        public static DiceExpression Parse(string text)
        {
            if (!TryParse(text, out var expression, out var error))
            {
                throw new FormatException($"Invalid dice expression \"{text}\": {error}");
            }

            return expression;
        }

        public static bool TryParse(string text, out DiceExpression expression)
        {
            return TryParse(text, out expression, out _);
        }

        public static bool TryParse(string text, out DiceExpression expression, out string error)
        {
            expression = null;
            if (string.IsNullOrWhiteSpace(text))
            {
                error = "it is empty";
                return false;
            }

            var compact = Whitespace.Replace(text, string.Empty);

            var flat = FlatPattern.Match(compact);
            if (flat.Success)
            {
                if (!TryReadInt(flat.Groups["mod"].Value, out var flatValue))
                {
                    error = "the number is too large";
                    return false;
                }

                expression = new DiceExpression(0, 0, flat.Groups["sign"].Value == "-" ? -flatValue : flatValue);
                error = null;
                return true;
            }

            var match = DicePattern.Match(compact);
            if (!match.Success)
            {
                error = "expected a form like 2d6+4";
                return false;
            }

            var countText = match.Groups["count"].Value;
            var count = 1;
            if (countText.Length > 0 && !TryReadInt(countText, out count))
            {
                error = "the dice count is too large";
                return false;
            }

            if (count < 1 || count > MaxDiceCount)
            {
                error = $"the dice count must be 1 to {MaxDiceCount}";
                return false;
            }

            if (!TryReadInt(match.Groups["sides"].Value, out var sides) || sides < 1 || sides > MaxSides)
            {
                error = $"a die must have 1 to {MaxSides} sides";
                return false;
            }

            var modifier = 0;
            if (match.Groups["mod"].Success)
            {
                if (!TryReadInt(match.Groups["mod"].Value, out modifier))
                {
                    error = "the modifier is too large";
                    return false;
                }

                if (match.Groups["sign"].Value == "-")
                {
                    modifier = -modifier;
                }
            }

            expression = new DiceExpression(count, sides, modifier);
            error = null;
            return true;
        }

        public DiceRollResult Roll(IDiceRoller roller)
        {
            if (roller == null)
            {
                throw new ArgumentNullException(nameof(roller));
            }

            var rolls = new List<int>(Count);
            for (var i = 0; i < Count; i++)
            {
                rolls.Add(roller.Roll(Sides));
            }

            return new DiceRollResult(this, rolls);
        }

        public override string ToString()
        {
            if (Count == 0)
            {
                return Modifier.ToString(CultureInfo.InvariantCulture);
            }

            var dice = $"{Count}d{Sides}";
            if (Modifier > 0)
            {
                return $"{dice}+{Modifier}";
            }

            return Modifier < 0 ? $"{dice}{Modifier}" : dice;
        }

        private static bool TryReadInt(string text, out int value)
        {
            return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }
    }

    /// <summary>The individual dice and total from rolling a <see cref="DiceExpression"/>.</summary>
    public sealed class DiceRollResult
    {
        public DiceRollResult(DiceExpression expression, IReadOnlyList<int> rolls)
        {
            Expression = expression;
            Rolls = rolls;
            var sum = 0;
            foreach (var roll in rolls)
            {
                sum += roll;
            }

            DiceTotal = sum;
        }

        public DiceExpression Expression { get; }

        public IReadOnlyList<int> Rolls { get; }

        public int DiceTotal { get; }

        public int Total => DiceTotal + Expression.Modifier;
    }
}
