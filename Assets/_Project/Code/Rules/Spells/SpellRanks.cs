using System;

namespace Crpg.Rules.Spells
{
    /// <summary>Spell rank rules shared by every caster.</summary>
    public static class SpellRanks
    {
        public const int Max = 10;

        /// <summary>
        /// Cantrips and focus spells are cast at half the caster's level, rounded up (Player Core), which for a
        /// typical caster matches their highest spell slot.
        /// </summary>
        public static int AutoHeightened(int level)
        {
            if (level < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, "Level must be at least 1.");
            }

            return Math.Min(Max, (level + 1) / 2);
        }
    }
}
