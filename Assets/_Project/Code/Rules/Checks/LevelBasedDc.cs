using System;

namespace Crpg.Rules.Checks
{
    /// <summary>
    /// GM Core's DCs by level (0 to 25), used to identify a creature with Recall Knowledge and for counteracting effects
    /// whose source isn't tracked. Level −1 isn't in the table; we use 13, one below level 0.
    /// </summary>
    public static class LevelBasedDc
    {
        private static readonly int[] ByLevel = { 13, 14, 15, 16, 18, 19, 20, 22, 23, 24, 26, 27, 28, 30, 31, 32, 34, 35, 36, 38, 39, 40, 42, 44, 46, 48, 50 };

        /// <summary>GM Core's adjustments for rarity: uncommon +2 (hard), rare +5 (very hard), unique +10 (incredibly hard).</summary>
        public const int Uncommon = 2;
        public const int Rare = 5;
        public const int Unique = 10;

        public static int ForLevel(int level)
        {
            // Past level 25 the table keeps climbing by 2 a level.
            if (level > 25)
            {
                return ByLevel[ByLevel.Length - 1] + ((level - 25) * 2);
            }

            return ByLevel[Math.Max(0, level + 1)];
        }
    }
}
