using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Checks;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;

namespace Crpg.Rules.Statistics
{
    /// <summary>
    /// A computed statistic: the stacked modifiers and the result. The same number serves as a check
    /// modifier (d20 + Modifier) and as a DC (10 + Modifier), e.g. Will save vs Will DC, or AC.
    /// </summary>
    public sealed class StatisticValue
    {
        public const int DcBase = 10;

        public StatisticValue(string id, IReadOnlyCollection<string> tags, ModifierBreakdown breakdown)
        {
            Id = id;
            Tags = tags;
            Breakdown = breakdown;
        }

        public string Id { get; }

        public IReadOnlyCollection<string> Tags { get; }

        public ModifierBreakdown Breakdown { get; }

        /// <summary>The total added to a d20 roll.</summary>
        public int Modifier => Breakdown.Total;

        /// <summary>10 + modifier. For AC, class DC and spell DC this is the statistic's value.</summary>
        public int Dc => DcBase + Modifier;

        public CheckResult Roll(IDiceRoller roller, int dc)
        {
            return Check.Roll(roller, Breakdown.Entries.Select(e => e.Modifier), dc);
        }
    }
}
