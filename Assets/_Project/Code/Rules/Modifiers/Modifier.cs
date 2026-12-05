using System;

namespace Crpg.Rules.Modifiers
{
    /// <summary>A bonus (positive) or penalty (negative) to a roll, with the source shown in the breakdown.</summary>
    public sealed class Modifier
    {
        public Modifier(string source, int value)
        {
            if (string.IsNullOrWhiteSpace(source))
            {
                throw new ArgumentException("Every modifier needs a source for the breakdown.", nameof(source));
            }

            Source = source;
            Value = value;
        }

        /// <summary>Where it comes from, e.g. "Dexterity", "trained", "frightened 2".</summary>
        public string Source { get; }

        public int Value { get; }

        public override string ToString()
        {
            return Value >= 0 ? $"+{Value} {Source}" : $"{Value} {Source}";
        }
    }
}
