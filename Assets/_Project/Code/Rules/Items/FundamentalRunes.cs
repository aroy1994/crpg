using System;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Rules.Items
{
    /// <summary>
    /// What fundamental runes do to the numbers. Potency (+1 to +3) is an item bonus to attack rolls (weapons) or AC
    /// (armor) and opens that many property rune slots; striking adds weapon damage dice (1, 2 or 3 more); resilient
    /// is an item bonus to all saving throws.
    /// </summary>
    public static class FundamentalRunes
    {
        public const int MaxPotency = 3;
        public const int MaxStriking = 3;
        public const int MaxResilient = 3;

        /// <summary>Weapon damage dice with striking: one die becomes two (striking), three (greater) or four (major).</summary>
        public static DiceExpression WeaponDamageDice(DiceExpression baseDice, int strikingDice)
        {
            if (baseDice == null)
            {
                throw new ArgumentNullException(nameof(baseDice));
            }

            Check(strikingDice, MaxStriking, nameof(strikingDice));
            return strikingDice == 0 ? baseDice : new DiceExpression(baseDice.Count + strikingDice, baseDice.Sides, baseDice.Modifier);
        }

        /// <summary>Property runes an item can hold: one per point of potency.</summary>
        public static int PropertyRuneSlots(int potency)
        {
            Check(potency, MaxPotency, nameof(potency));
            return potency;
        }

        /// <summary>The resilient rune's item bonus to Fortitude, Reflex and Will saves.</summary>
        public static Modifier ResilientModifier(string source, int resilient)
        {
            Check(resilient, MaxResilient, nameof(resilient));
            return new Modifier(source, resilient, ModifierType.Item, new[] { StatTags.Save });
        }

        private static void Check(int value, int max, string name)
        {
            if (value < 0 || value > max)
            {
                throw new ArgumentOutOfRangeException(name, $"must be 0 to {max}");
            }
        }
    }
}
