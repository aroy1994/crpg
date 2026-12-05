using System;
using System.Collections.Generic;
using System.Linq;

namespace Crpg.Rules.Modifiers
{
    /// <summary>
    /// How a modifier stacks. Base covers the parts of a statistic that aren't bonuses at all
    /// (attribute modifier, proficiency): they always apply and never compete.
    /// </summary>
    public enum ModifierType
    {
        Base,
        Untyped,
        Circumstance,
        Status,
        Item,
    }

    /// <summary>A bonus (positive) or penalty (negative) to a roll, with the source shown in the breakdown.</summary>
    public sealed class Modifier
    {
        private static readonly IReadOnlyCollection<string> NoTargets = Array.Empty<string>();

        public Modifier(string source, int value)
            : this(source, value, ModifierType.Untyped)
        {
        }

        public Modifier(string source, int value, ModifierType type, IEnumerable<string> targets = null)
        {
            if (string.IsNullOrWhiteSpace(source))
            {
                throw new ArgumentException("Every modifier needs a source for the breakdown.", nameof(source));
            }

            Source = source;
            Value = value;
            Type = type;
            Targets = targets == null ? NoTargets : targets.Distinct().ToArray();
        }

        /// <summary>Where it comes from, e.g. "Dexterity", "trained", "frightened 2".</summary>
        public string Source { get; }

        public int Value { get; }

        public ModifierType Type { get; }

        /// <summary>
        /// Statistic tags this modifier affects (see <c>StatTags</c>). Empty means every check and DC,
        /// which is what conditions like frightened need.
        /// </summary>
        public IReadOnlyCollection<string> Targets { get; }

        public bool IsBonus => Value > 0;

        public bool IsPenalty => Value < 0;

        public bool AppliesTo(IEnumerable<string> statisticTags)
        {
            if (Targets.Count == 0)
            {
                return true;
            }

            return statisticTags != null && statisticTags.Any(tag => Targets.Contains(tag));
        }

        public override string ToString()
        {
            var sign = Value >= 0 ? "+" : string.Empty;
            var type = Type == ModifierType.Base || Type == ModifierType.Untyped ? string.Empty : $" ({Type.ToString().ToLowerInvariant()})";
            return $"{sign}{Value} {Source}{type}";
        }
    }
}
