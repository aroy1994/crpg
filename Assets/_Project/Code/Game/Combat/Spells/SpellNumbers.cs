using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Spells;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;
using Crpg.Rules.Spells;

namespace Crpg.Game.Combat.Spells
{
    /// <summary>
    /// A spell's effect numbers at the rank it is cast and with the actions spent: base damage and healing plus
    /// everything its heightened entries add.
    /// </summary>
    public sealed class SpellNumbers
    {
        private SpellNumbers()
        {
        }

        public List<DamagePart> Damage { get; } = new List<DamagePart>();

        /// <summary>Which damage parts add the spellcasting attribute modifier.</summary>
        public bool DamageAddsAttribute { get; private set; }

        public int Instances { get; private set; } = 1;

        public DiceExpression Healing { get; private set; }

        public int HealingBonus { get; private set; }

        public int TempHp { get; private set; }

        public DamagePart Persistent { get; private set; }

        public int MaxTargets { get; private set; } = 1;

        /// <summary>A heightened replacement for condition values and bonuses, or 0 to keep the data's own.</summary>
        public int BonusValue { get; private set; }

        /// <summary>A-3: conditions the heightened spell can also counteract.</summary>
        public List<string> ExtraConditions { get; } = new List<string>();

        /// <summary>Added to valued outcomes by repeating heightened steps.</summary>
        public int ValueIncrease { get; private set; }

        public int? RangeFeet { get; private set; }

        public SpellAreaData Area { get; private set; }

        public string Defense { get; private set; }

        /// <summary>The numbers for a casting, with its spellshapes applied.</summary>
        public static SpellNumbers For(SpellCastOption option, int actions)
        {
            var numbers = For(option.Spell, option.Rank, actions);
            foreach (var shape in option.Spellshapes)
            {
                Spellshapes.Apply(option.Spell, numbers, shape);
            }

            return numbers;
        }

        internal void Reshape(int? rangeFeet, SpellAreaData area)
        {
            RangeFeet = rangeFeet;
            Area = area;
        }

        public static SpellNumbers For(SpellData spell, int castRank, int actions)
        {
            var effect = spell.Effect ?? new SpellEffectData();
            var numbers = new SpellNumbers
            {
                Instances = effect.Instances,
                HealingBonus = effect.HealingBonus,
                TempHp = effect.TempHp,
                MaxTargets = effect.MaxTargets,
                RangeFeet = spell.RangeFeet,
                Area = spell.Area,
                Defense = spell.Defense,
                DamageAddsAttribute = effect.Damage.Any(d => d.AddAttribute),
            };
            numbers.Damage.AddRange(effect.Damage.Select(d => new DamagePart(DiceExpression.Parse(d.Dice), d.Type)));
            numbers.Healing = effect.Healing != null ? DiceExpression.Parse(effect.Healing) : null;
            if (effect.Persistent != null)
            {
                numbers.Persistent = new DamagePart(DiceExpression.Parse(effect.Persistent.Dice), effect.Persistent.Type);
            }

            var variant = effect.ByActions.FirstOrDefault(v => v.Actions == actions);
            if (variant != null)
            {
                numbers.RangeFeet = variant.RangeFeet ?? numbers.RangeFeet;
                numbers.Area = variant.Area ?? (variant.RangeFeet.HasValue ? null : numbers.Area);
                numbers.HealingBonus = variant.HealingBonus ?? numbers.HealingBonus;
                numbers.Instances = variant.Instances ?? numbers.Instances;
                numbers.MaxTargets = variant.MaxTargets ?? numbers.MaxTargets;
                numbers.Defense = variant.Defense ?? numbers.Defense;
            }

            // Cantrips heighten from rank 1, like every other spell's first rank.
            var baseRank = System.Math.Max(1, spell.Rank);
            var steps = effect.Heighten.Select(h => (Data: h, Step: HeightenStep.Parse(h.Step))).ToList();
            var fixedRank = Heightening.FixedRankInForce(steps.Select(s => s.Step), castRank);
            foreach (var (data, step) in steps)
            {
                var times = step.IsRepeating ? Heightening.Repeats(step, baseRank, castRank) : (fixedRank == step.Rank ? 1 : 0);
                for (var i = 0; i < times; i++)
                {
                    numbers.Add(data, actions);
                }
            }

            // BB-7: a version that rolls more dice (Concordant Choir's 2 and 3 actions), heightened dice included.
            if (variant != null && variant.DamageDiceMultiplier > 1)
            {
                for (var i = 0; i < numbers.Damage.Count; i++)
                {
                    var dice = numbers.Damage[i].Dice;
                    numbers.Damage[i] = new DamagePart(new DiceExpression(dice.Count * variant.DamageDiceMultiplier, dice.Sides, dice.Modifier * variant.DamageDiceMultiplier), numbers.Damage[i].Type);
                }
            }

            return numbers;
        }

        private void Add(SpellHeightenEffectData step, int actions)
        {
            ExtraConditions.AddRange(step.Conditions.Where(c => !ExtraConditions.Contains(c)));
            foreach (var extra in step.Damage)
            {
                var dice = DiceExpression.Parse(extra.Dice);
                var type = extra.Type ?? Damage.FirstOrDefault()?.Type;
                var index = Damage.FindIndex(p => p.Type == type && p.Dice.Sides == dice.Sides);
                if (index >= 0)
                {
                    var old = Damage[index].Dice;
                    Damage[index] = new DamagePart(new DiceExpression(old.Count + dice.Count, old.Sides, old.Modifier + dice.Modifier), type);
                }
                else
                {
                    Damage.Add(new DamagePart(dice, type));
                }
            }

            if (step.Healing != null)
            {
                var dice = DiceExpression.Parse(step.Healing);
                Healing = Healing == null ? dice : new DiceExpression(Healing.Count + dice.Count, Healing.Sides, Healing.Modifier + dice.Modifier);
            }

            if (step.Persistent != null && Persistent != null)
            {
                var dice = DiceExpression.Parse(step.Persistent);
                Persistent = new DamagePart(new DiceExpression(Persistent.Dice.Count + dice.Count, Persistent.Dice.Sides, Persistent.Dice.Modifier + dice.Modifier), Persistent.Type);
            }

            // A healing bonus grows only on versions that have one (Heal's 2-action version, not its 1-action one).
            if (HealingBonus > 0)
            {
                HealingBonus += step.HealingBonus;
            }

            TempHp += step.TempHp;
            MaxTargets += step.MaxTargets;
            Instances += step.Instances + (step.InstancesPerAction * actions);
            if (step.BonusValue != 0)
            {
                BonusValue = step.BonusValue;
            }

            ValueIncrease += step.ValueIncrease;
        }
    }
}
