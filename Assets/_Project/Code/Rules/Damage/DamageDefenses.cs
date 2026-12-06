using System;
using System.Collections.Generic;
using System.Linq;

namespace Crpg.Rules.Damage
{
    /// <summary>A creature's immunities, weaknesses and resistances, keyed by damage type or group.</summary>
    public sealed class DamageDefenses
    {
        private readonly HashSet<string> _immunities = new HashSet<string>();
        private readonly Dictionary<string, int> _weaknesses = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _resistances = new Dictionary<string, int>();

        public IReadOnlyCollection<string> Immunities => _immunities;

        public IReadOnlyDictionary<string, int> Weaknesses => _weaknesses;

        public IReadOnlyDictionary<string, int> Resistances => _resistances;

        /// <summary>Resistances and weaknesses that come and go (spells): each tagged with what gave it, so it can be taken away.</summary>
        private readonly List<(object Source, string Type, int Value, bool Weak)> _temporary = new List<(object, string, int, bool)>();

        public void AddTemporary(object source, string type, int value, bool weakness)
        {
            _temporary.Add((source, type, value, weakness));
        }

        public void RemoveTemporary(object source)
        {
            _temporary.RemoveAll(t => ReferenceEquals(t.Source, source));
        }

        /// <summary>Damage types a resistance to all damage doesn't cover (an incorporeal creature's force, spirit, vitality).</summary>
        public ISet<string> ResistanceExceptions { get; } = new HashSet<string>();

        /// <summary>Resistances count double against non-magical damage (incorporeal creatures).</summary>
        public bool DoubleResistanceAgainstNonMagical { get; set; }

        /// <summary>
        /// Immune to a condition (constructs: sickened, paralyzed...) when the immunity list names it, e.g. "sickened" for
        /// "condition.sickened".
        /// </summary>
        public bool IsImmuneToCondition(string conditionId)
        {
            var key = conditionId.StartsWith(ConditionPrefix, StringComparison.Ordinal) ? conditionId.Substring(ConditionPrefix.Length) : conditionId;
            return _immunities.Contains(key);
        }

        /// <summary>Immune to effects with this trait ("mental", "visual", "death-effects"...), given as a trait ID or bare key.</summary>
        public bool IsImmuneToTrait(string trait)
        {
            var key = trait.StartsWith(TraitPrefix, StringComparison.Ordinal) ? trait.Substring(TraitPrefix.Length) : trait;
            return _immunities.Contains(key) || (key == "death" && _immunities.Contains(DamageTypes.DeathEffects));
        }

        /// <summary>Immune to precision damage (oozes, incorporeal and constructs often are).</summary>
        public bool IsImmuneToPrecision => _immunities.Contains(DamageTypes.Precision);

        private const string ConditionPrefix = "condition.";
        private const string TraitPrefix = "trait.";

        public DamageDefenses Immune(string key)
        {
            _immunities.Add(key);
            return this;
        }

        public DamageDefenses Weakness(string key, int value)
        {
            _weaknesses[key] = Math.Max(value, _weaknesses.TryGetValue(key, out var v) ? v : 0);
            return this;
        }

        public DamageDefenses Resistance(string key, int value)
        {
            _resistances[key] = Math.Max(value, _resistances.TryGetValue(key, out var v) ? v : 0);
            return this;
        }

        public bool IsImmuneTo(string damageType) => _immunities.Any(key => key != DamageTypes.CriticalHits && DamageTypes.Covers(key, damageType));

        public bool IsImmuneToCriticalHits => _immunities.Contains(DamageTypes.CriticalHits);

        /// <summary>Highest weakness covering this type (only one weakness applies), or 0.</summary>
        public int WeaknessTo(string damageType)
        {
            return Math.Max(Highest(_weaknesses, damageType), _temporary.Where(t => t.Weak && DamageTypes.Covers(t.Type, damageType)).Select(t => t.Value).DefaultIfEmpty(0).Max());
        }

        /// <summary>Highest resistance covering this type (only one resistance applies), or 0.</summary>
        public int ResistanceTo(string damageType) => ResistanceTo(damageType, nonMagical: false);

        /// <summary>Highest resistance covering this type, doubled against non-magical damage when the creature's rules say so.</summary>
        public int ResistanceTo(string damageType, bool nonMagical)
        {
            var value = _resistances
                .Where(kv => DamageTypes.Covers(kv.Key, damageType) && !(kv.Key == DamageTypes.All && ResistanceExceptions.Contains(damageType)))
                .Select(kv => kv.Value).DefaultIfEmpty(0).Max();
            value = Math.Max(value, _temporary.Where(t => !t.Weak && DamageTypes.Covers(t.Type, damageType)).Select(t => t.Value).DefaultIfEmpty(0).Max());
            return nonMagical && DoubleResistanceAgainstNonMagical ? value * 2 : value;
        }

        private static int Highest(Dictionary<string, int> values, string damageType)
        {
            return values.Where(kv => DamageTypes.Covers(kv.Key, damageType)).Select(kv => kv.Value).DefaultIfEmpty(0).Max();
        }
    }

    /// <summary>What a creature's defenses did to one damage type.</summary>
    public sealed class DamageTypeOutcome
    {
        public DamageTypeOutcome(string type, int rolled, bool immune, int weakness, int resistance, int final)
        {
            Type = type;
            Rolled = rolled;
            Immune = immune;
            Weakness = weakness;
            Resistance = resistance;
            Final = final;
        }

        public string Type { get; }

        public int Rolled { get; }

        public bool Immune { get; }

        public int Weakness { get; }

        public int Resistance { get; }

        public int Final { get; }
    }

    public static class DamageCalculator
    {
        /// <summary>
        /// Applies defenses to each damage type separately: immunity first, then weakness (added), then
        /// resistance (subtracted, not below 0).
        /// </summary>
        public static IReadOnlyList<DamageTypeOutcome> ApplyDefenses(DamageRollResult damage, DamageDefenses defenses)
        {
            if (damage == null)
            {
                throw new ArgumentNullException(nameof(damage));
            }

            defenses = defenses ?? new DamageDefenses();
            var outcomes = new List<DamageTypeOutcome>();
            foreach (var amount in damage.Amounts)
            {
                var rolled = damage.Critical && defenses.IsImmuneToCriticalHits ? amount.BeforeCritical : amount.Amount;
                if (rolled <= 0)
                {
                    outcomes.Add(new DamageTypeOutcome(amount.Type, rolled, false, 0, 0, 0));
                    continue;
                }

                if (defenses.IsImmuneTo(amount.Type))
                {
                    outcomes.Add(new DamageTypeOutcome(amount.Type, rolled, true, 0, 0, 0));
                    continue;
                }

                var weakness = defenses.WeaknessTo(amount.Type);
                var resistance = defenses.ResistanceTo(amount.Type, damage.NonMagical);
                var final = Math.Max(0, rolled + weakness - resistance);
                outcomes.Add(new DamageTypeOutcome(amount.Type, rolled, false, weakness, resistance, final));
            }

            return outcomes;
        }
    }
}
