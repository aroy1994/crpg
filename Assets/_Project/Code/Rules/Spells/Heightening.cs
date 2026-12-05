using System;
using System.Collections.Generic;
using System.Linq;

namespace Crpg.Rules.Spells
{
    /// <summary>
    /// One heightened entry of a spell: either a repeating step ("+1", "+2": applies once per that many ranks above
    /// the spell's own rank) or a fixed rank ("3": applies when cast at that rank or higher).
    /// </summary>
    public readonly struct HeightenStep
    {
        private HeightenStep(int interval, int rank)
        {
            Interval = interval;
            Rank = rank;
        }

        /// <summary>Ranks per repeat for a "+N" entry; 0 for a fixed-rank entry.</summary>
        public int Interval { get; }

        /// <summary>The rank of a fixed entry; 0 for a "+N" entry.</summary>
        public int Rank { get; }

        public bool IsRepeating => Interval > 0;

        public static HeightenStep Every(int interval) => new HeightenStep(interval, 0);

        public static HeightenStep AtRank(int rank) => new HeightenStep(0, rank);

        /// <summary>Reads the data form: "+1" to "+4", or a rank "1" to "10".</summary>
        public static HeightenStep Parse(string step)
        {
            if (string.IsNullOrWhiteSpace(step))
            {
                throw new FormatException("A heightened step can't be blank.");
            }

            var repeating = step.StartsWith("+", StringComparison.Ordinal);
            if (!int.TryParse(repeating ? step.Substring(1) : step, out var n) || n < 1 || n > SpellRanks.Max)
            {
                throw new FormatException($"\"{step}\" isn't a heightened step (\"+N\" or a rank).");
            }

            return repeating ? Every(n) : AtRank(n);
        }

        public override string ToString() => IsRepeating ? "+" + Interval : Rank.ToString();
    }

    public static class Heightening
    {
        /// <summary>How many times a "+N" entry applies when a spell of <paramref name="baseRank"/> is cast at <paramref name="castRank"/>.</summary>
        public static int Repeats(HeightenStep step, int baseRank, int castRank)
        {
            if (!step.IsRepeating)
            {
                throw new ArgumentException("Only a \"+N\" step repeats.", nameof(step));
            }

            return castRank <= baseRank ? 0 : (castRank - baseRank) / step.Interval;
        }

        /// <summary>
        /// The fixed-rank entry in force at <paramref name="castRank"/>: the highest one at or below it, because each
        /// fixed entry states the whole effect at that rank rather than adding to the last one. Null when none applies.
        /// </summary>
        public static int? FixedRankInForce(IEnumerable<HeightenStep> steps, int castRank)
        {
            var applicable = steps.Where(s => !s.IsRepeating && s.Rank <= castRank).Select(s => s.Rank).ToList();
            return applicable.Count == 0 ? (int?)null : applicable.Max();
        }
    }
}
