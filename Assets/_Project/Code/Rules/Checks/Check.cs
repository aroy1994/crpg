using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;

namespace Crpg.Rules.Checks
{
    /// <summary>A d20 check: d20 + modifiers (after stacking) against a DC.</summary>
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

        /// <summary>A flat check someone attempts, which a fortune effect (a hero point) may reroll.</summary>
        public static CheckResult Flat(IDiceRoller roller, int dc, Creatures.Creature owner, string what)
        {
            var result = Flat(roller, dc);
            return roller is IFlatCheckReviewer reviewer && owner != null ? reviewer.ReviewFlat(owner, what, result, () => Flat(roller, dc)) : result;
        }

        /// <summary>Resolves a check for a die face that has already been rolled.</summary>
        public static CheckResult Resolve(int naturalRoll, IEnumerable<Modifier> modifiers, int dc)
        {
            if (naturalRoll < 1 || naturalRoll > DieSides)
            {
                throw new ArgumentOutOfRangeException(nameof(naturalRoll), naturalRoll, "A d20 roll must be 1 to 20.");
            }

            return new CheckResult(naturalRoll, ModifierBreakdown.Resolve(modifiers), dc);
        }
    }

    /// <summary>Everything about a resolved check, so the UI can show the full breakdown.</summary>
    public sealed class CheckResult
    {
        public CheckResult(int naturalRoll, ModifierBreakdown breakdown, int dc)
        {
            NaturalRoll = naturalRoll;
            Breakdown = breakdown ?? ModifierBreakdown.Empty;
            Dc = dc;
            Total = naturalRoll + TotalModifier;
            DegreeBeforeDieAdjustment = DegreeOfSuccessRules.FromTotal(Total, dc);
            Degree = DegreeOfSuccessRules.Determine(Total, dc, naturalRoll);
        }

        public int NaturalRoll { get; }

        /// <summary>Every modifier considered, which ones applied, and which were ignored by stacking.</summary>
        public ModifierBreakdown Breakdown { get; }

        /// <summary>All modifiers considered, in order (applied and ignored). See <see cref="Breakdown"/> for outcomes.</summary>
        public IReadOnlyList<Modifier> Modifiers => Breakdown.Entries.Select(e => e.Modifier).ToList();

        public int TotalModifier => Breakdown.Total;

        public int Total { get; }

        public int Dc { get; }

        /// <summary>The degree the total alone earned; differs from <see cref="Degree"/> only on a natural 20 or 1.</summary>
        public DegreeOfSuccess DegreeBeforeDieAdjustment { get; }

        public DegreeOfSuccess Degree { get; }

        public bool IsNatural20 => NaturalRoll == 20;

        public bool IsNatural1 => NaturalRoll == 1;
    }
}
