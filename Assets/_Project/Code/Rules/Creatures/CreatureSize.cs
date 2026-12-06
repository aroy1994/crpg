using System;

namespace Crpg.Rules.Creatures
{
    /// <summary>A creature's size category (Player Core, Size, Space and Reach), smallest first so sizes compare by order.</summary>
    public enum CreatureSize
    {
        Tiny,
        Small,
        Medium,
        Large,
        Huge,
        Gargantuan,
    }

    /// <summary>Space and the size rules that maneuvers check.</summary>
    public static class CreatureSizes
    {
        /// <summary>The size words used in content data ("tiny" ... "gargantuan").</summary>
        public static CreatureSize Parse(string text)
        {
            return Enum.TryParse<CreatureSize>(text ?? string.Empty, ignoreCase: true, out var size) ? size : CreatureSize.Medium;
        }

        /// <summary>
        /// Feet on a side the creature fills: Small and Medium 5, Large 10, Huge 15, Gargantuan 20. Tiny creatures fill less
        /// than 5 feet; with free movement we still give them a 5-foot footprint so they can't stack on others.
        /// </summary>
        public static int SpaceFeet(CreatureSize size)
        {
            switch (size)
            {
                case CreatureSize.Large: return 10;
                case CreatureSize.Huge: return 15;
                case CreatureSize.Gargantuan: return 20;
                default: return 5;
            }
        }

        /// <summary>How many size categories bigger <paramref name="other"/> is than <paramref name="self"/> (negative if smaller).</summary>
        public static int StepsLarger(CreatureSize self, CreatureSize other) => (int)other - (int)self;

        /// <summary>Grapple, Shove and Trip need a target no more than one size larger than you.</summary>
        public static bool CanManeuver(CreatureSize actor, CreatureSize target, int maxStepsLarger = 1) => StepsLarger(actor, target) <= maxStepsLarger;
    }
}
