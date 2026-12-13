using System;

namespace Crpg.Rules.Encounters
{
    /// <summary>The Monster Core elite and weak adjustments: a creature made a little stronger or weaker.</summary>
    public enum Adjustment
    {
        Weak = -1,
        Normal = 0,
        Elite = 1,
    }

    public static class CreatureAdjustment
    {
        /// <summary>Added to AC, attacks, DCs, saves, Perception, skills and Strike damage.</summary>
        public const int Bonus = 2;

        /// <summary>
        /// The creature's level after the adjustment: elite is one higher (two from level −1 or 0, so it skips 0),
        /// weak one lower (two from level 1, so a level 1 creature becomes −1).
        /// </summary>
        public static int Level(int level, Adjustment adjustment)
        {
            switch (adjustment)
            {
                case Adjustment.Elite: return level <= 0 ? level + 2 : level + 1;
                case Adjustment.Weak: return level == 1 ? -1 : level - 1;
                default: return level;
            }
        }

        /// <summary>The change to the four numbers that move (AC, attacks, saves...): +2, 0 or −2.</summary>
        public static int Modifier(Adjustment adjustment) => (int)adjustment * Bonus;

        /// <summary>Hit point change by the creature's starting level.</summary>
        public static int HitPoints(int level, Adjustment adjustment)
        {
            switch (adjustment)
            {
                case Adjustment.Elite:
                    return level <= 1 ? 10 : level <= 4 ? 15 : level <= 19 ? 20 : 30;
                case Adjustment.Weak:
                    return -(level <= 2 ? 10 : level <= 5 ? 15 : level <= 20 ? 20 : 30);
                default:
                    return 0;
            }
        }

        /// <summary>
        /// A creature's Hit Points after the adjustment. House rule (owner, playtest round 4): the weak adjustment never
        /// takes a creature below half its Hit Points or 4, whichever is higher, so weak low-level creatures still last a hit.
        /// </summary>
        public static int AdjustedHitPoints(int level, int hitPoints, Adjustment adjustment)
        {
            var adjusted = hitPoints + HitPoints(level, adjustment);
            if (adjustment == Adjustment.Weak)
            {
                var floor = Math.Min(hitPoints, Math.Max(hitPoints / 2, 4));
                adjusted = Math.Max(adjusted, floor);
            }

            return Math.Max(1, adjusted);
        }

        /// <summary>One step up or down, staying between weak and elite.</summary>
        public static Adjustment Step(Adjustment adjustment, int steps)
        {
            return (Adjustment)Math.Max(-1, Math.Min(1, (int)adjustment + steps));
        }
    }
}
