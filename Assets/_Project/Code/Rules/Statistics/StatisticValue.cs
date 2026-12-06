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

        /// <summary>The creature this statistic belongs to (null for ad-hoc statistics).</summary>
        public Creatures.Creature Owner { get; internal set; }

        /// <summary>Rolls the check. A roller that reviews checks (hero points) may swap in a reroll.</summary>
        public CheckResult Roll(IDiceRoller roller, int dc)
        {
            var modifiers = Breakdown.Entries.Select(e => e.Modifier).ToList();
            var result = Check.Roll(roller, modifiers, dc);
            return roller is ICheckReviewer reviewer ? reviewer.Review(this, result, () => Check.Roll(roller, modifiers, dc)) : result;
        }
    }
}
