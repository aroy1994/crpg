using System.Collections.Generic;
using System.Linq;

namespace Crpg.Rules.Modifiers
{
    /// <summary>Whether a modifier counted toward the total, and why not if it didn't.</summary>
    public enum ModifierOutcome
    {
        Applied,

        /// <summary>A higher bonus of the same type already applies.</summary>
        IgnoredLowerBonus,

        /// <summary>A worse penalty of the same type already applies.</summary>
        IgnoredLesserPenalty,
    }

    public sealed class ModifierEntry
    {
        public ModifierEntry(Modifier modifier, ModifierOutcome outcome, bool flagged)
        {
            Modifier = modifier;
            Outcome = outcome;
            Flagged = flagged;
        }

        public Modifier Modifier { get; }

        public ModifierOutcome Outcome { get; }

        public bool Applied => Outcome == ModifierOutcome.Applied;

        /// <summary>
        /// True for untyped bonuses. They do stack, but they're rare enough in the rules that one showing up
        /// usually means a content entry is missing its type, so the breakdown calls them out.
        /// </summary>
        public bool Flagged { get; }
    }

    /// <summary>
    /// Applies the stacking rules to a set of modifiers. Per type, only the highest bonus and the worst
    /// penalty count (a bonus and a penalty of the same type both count). Untyped modifiers all count.
    /// </summary>
    public sealed class ModifierBreakdown
    {
        private ModifierBreakdown(IReadOnlyList<ModifierEntry> entries)
        {
            Entries = entries;
            Total = entries.Where(e => e.Applied).Sum(e => e.Modifier.Value);
        }

        public static ModifierBreakdown Empty { get; } = new ModifierBreakdown(new ModifierEntry[0]);

        /// <summary>Every modifier considered, in the order given, with its outcome.</summary>
        public IReadOnlyList<ModifierEntry> Entries { get; }

        public int Total { get; }

        public IEnumerable<Modifier> Applied => Entries.Where(e => e.Applied).Select(e => e.Modifier);

        public IEnumerable<Modifier> Ignored => Entries.Where(e => !e.Applied).Select(e => e.Modifier);

        public bool HasFlaggedModifiers => Entries.Any(e => e.Flagged);

        public static ModifierBreakdown Resolve(IEnumerable<Modifier> modifiers)
        {
            var list = modifiers?.Where(m => m != null).ToList() ?? new List<Modifier>();

            // Pick the one modifier per (type, bonus-or-penalty) that counts. Ties go to the first listed.
            var winners = new HashSet<Modifier>();
            foreach (var group in list.Where(IsTypedAndNonZero).GroupBy(m => (m.Type, m.IsBonus)))
            {
                var best = group.First();
                foreach (var candidate in group)
                {
                    var better = candidate.IsBonus ? candidate.Value > best.Value : candidate.Value < best.Value;
                    if (better)
                    {
                        best = candidate;
                    }
                }

                winners.Add(best);
            }

            var entries = new List<ModifierEntry>(list.Count);
            foreach (var modifier in list)
            {
                var outcome = ModifierOutcome.Applied;
                if (IsTypedAndNonZero(modifier) && !winners.Contains(modifier))
                {
                    outcome = modifier.IsBonus ? ModifierOutcome.IgnoredLowerBonus : ModifierOutcome.IgnoredLesserPenalty;
                }

                var flagged = modifier.Type == ModifierType.Untyped && modifier.IsBonus;
                entries.Add(new ModifierEntry(modifier, outcome, flagged));
            }

            return new ModifierBreakdown(entries);
        }

        private static bool IsTypedAndNonZero(Modifier modifier)
        {
            return modifier.Value != 0 && modifier.Type != ModifierType.Base && modifier.Type != ModifierType.Untyped;
        }
    }
}
