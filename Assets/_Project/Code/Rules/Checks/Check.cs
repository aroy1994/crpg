using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;

namespace Crpg.Rules.Checks
{
    /// <summary>A d20 check: d20 + modifiers against a DC.</summary>
    public static class Check
    {
        public const int DieSides = 20;

        public static CheckResult Roll(IDiceRoller roller, IEnumerable<Modifier> modifiers, int dc)
        {
            if (roller == null)
            {
                throw new ArgumentNullException(nameof(roller));
            }

            return Resolve(roller.Roll(DieSides), modifiers, dc);
        }

        /// <summary>A flat check: a bare d20 against a DC, with no modifiers.</summary>
        public static CheckResult Flat(IDiceRoller roller, int dc)
        {
            return Roll(roller, Enumerable.Empty<Modifier>(), dc);
        }

        /// <summary>Resolves a check for a die face that has already been rolled.</summary>
        public static CheckResult Resolve(int naturalRoll, IEnumerable<Modifier> modifiers, int dc)
        {
            if (naturalRoll < 1 || naturalRoll > DieSides)
            {
                throw new ArgumentOutOfRangeException(nameof(naturalRoll), naturalRoll, "A d20 roll must be 1 to 20.");
            }

            var list = (modifiers ?? Enumerable.Empty<Modifier>()).ToList();
            return new CheckResult(naturalRoll, list, dc);
        }
    }

    /// <summary>Everything about a resolved check, so the UI can show the full breakdown.</summary>
    public sealed class CheckResult
    {
        public CheckResult(int naturalRoll, IReadOnlyList<Modifier> modifiers, int dc)
        {
            NaturalRoll = naturalRoll;
            Modifiers = modifiers;
            Dc = dc;
            TotalModifier = modifiers.Sum(m => m.Value);
            Total = naturalRoll + TotalModifier;
            DegreeBeforeDieAdjustment = DegreeOfSuccessRules.FromTotal(Total, dc);
            Degree = DegreeOfSuccessRules.Determine(Total, dc, naturalRoll);
        }

        public int NaturalRoll { get; }

        public IReadOnlyList<Modifier> Modifiers { get; }

        public int TotalModifier { get; }

        public int Total { get; }

        public int Dc { get; }

        /// <summary>The degree the total alone earned; differs from <see cref="Degree"/> only on a natural 20 or 1.</summary>
        public DegreeOfSuccess DegreeBeforeDieAdjustment { get; }

        public DegreeOfSuccess Degree { get; }

        public bool IsNatural20 => NaturalRoll == 20;

        public bool IsNatural1 => NaturalRoll == 1;
    }
}
