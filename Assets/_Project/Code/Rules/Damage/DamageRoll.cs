using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;

namespace Crpg.Rules.Damage
{
    /// <summary>One part of a damage roll: dice of a single type, e.g. "1d8 slashing" or "1d6 fire" from a rune.</summary>
    public sealed class DamagePart
    {
        public DamagePart(DiceExpression dice, string type)
        {
            Dice = dice ?? throw new ArgumentNullException(nameof(dice));
            Type = string.IsNullOrWhiteSpace(type) ? throw new ArgumentException("Damage needs a type.", nameof(type)) : type;
        }

        public DiceExpression Dice { get; }

        public string Type { get; }
    }

    /// <summary>
    /// A damage roll before it's rolled. Modifiers (e.g. Strength, after stacking) add to the first part, which
    /// is the attack's main damage type.
    /// </summary>
    public sealed class DamageRoll
    {
        public DamageRoll(IEnumerable<DamagePart> parts, IEnumerable<Modifier> modifiers = null)
        {
            Parts = parts?.ToArray() ?? throw new ArgumentNullException(nameof(parts));
            if (Parts.Count == 0)
            {
                throw new ArgumentException("A damage roll needs at least one part.", nameof(parts));
            }

            Modifiers = ModifierBreakdown.Resolve(modifiers);
        }

        public DamageRoll(DiceExpression dice, string type, IEnumerable<Modifier> modifiers = null)
            : this(new[] { new DamagePart(dice, type) }, modifiers)
        {
        }

        public IReadOnlyList<DamagePart> Parts { get; }

        public ModifierBreakdown Modifiers { get; }

        /// <summary>
        /// Rolls the damage. Combined penalties can't take the roll below 1. A critical hit then doubles
        /// every part, which doubles the total.
        /// </summary>
        public DamageRollResult Roll(IDiceRoller roller, bool critical = false)
        {
            var amounts = new List<int>();
            var rolls = new List<DiceRollResult>();
            foreach (var part in Parts)
            {
                var roll = part.Dice.Roll(roller);
                rolls.Add(roll);
                amounts.Add(roll.Total);
            }

            amounts[0] += Modifiers.Total;

            var total = amounts.Sum();
            if (total < 1)
            {
                amounts[0] += 1 - total;
            }

            var results = new List<DamageAmount>();
            for (var i = 0; i < Parts.Count; i++)
            {
                var amount = Math.Max(0, amounts[i]);
                results.Add(new DamageAmount(Parts[i].Type, amount, critical ? amount * 2 : amount));
            }

            return new DamageRollResult(MergeByType(results), rolls, Modifiers, critical);
        }

        private static IReadOnlyList<DamageAmount> MergeByType(IEnumerable<DamageAmount> amounts)
        {
            return amounts
                .GroupBy(a => a.Type)
                .Select(g => new DamageAmount(g.Key, g.Sum(a => a.BeforeCritical), g.Sum(a => a.Amount)))
                .ToList();
        }
    }

    /// <summary>Rolled damage of one type.</summary>
    public sealed class DamageAmount
    {
        public DamageAmount(string type, int beforeCritical, int amount)
        {
            Type = type;
            BeforeCritical = beforeCritical;
            Amount = amount;
        }

        public string Type { get; }

        /// <summary>The amount without critical doubling (used if the target is immune to critical hits).</summary>
        public int BeforeCritical { get; }

        public int Amount { get; }
    }

    public sealed class DamageRollResult
    {
        public DamageRollResult(IReadOnlyList<DamageAmount> amounts, IReadOnlyList<DiceRollResult> rolls, ModifierBreakdown modifiers, bool critical)
        {
            Amounts = amounts;
            Rolls = rolls;
            Modifiers = modifiers;
            Critical = critical;
        }

        /// <summary>Damage per type (parts of the same type are combined).</summary>
        public IReadOnlyList<DamageAmount> Amounts { get; }

        public IReadOnlyList<DiceRollResult> Rolls { get; }

        public ModifierBreakdown Modifiers { get; }

        public bool Critical { get; }

        /// <summary>From a weapon with no magic (no potency rune): incorporeal creatures resist it doubly.</summary>
        public bool NonMagical { get; set; }

        public int Total => Amounts.Sum(a => a.Amount);

        /// <summary>A single-type amount, for persistent damage and effects that deal flat damage.</summary>
        public static DamageRollResult Flat(int amount, string type)
        {
            return new DamageRollResult(new[] { new DamageAmount(type, amount, amount) }, new DiceRollResult[0], ModifierBreakdown.Empty, false);
        }
    }
}
