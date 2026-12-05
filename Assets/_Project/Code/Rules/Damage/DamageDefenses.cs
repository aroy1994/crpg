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
        public int WeaknessTo(string damageType) => Highest(_weaknesses, damageType);

        /// <summary>Highest resistance covering this type (only one resistance applies), or 0.</summary>
        public int ResistanceTo(string damageType) => Highest(_resistances, damageType);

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
                var resistance = defenses.ResistanceTo(amount.Type);
                var final = Math.Max(0, rolled + weakness - resistance);
                outcomes.Add(new DamageTypeOutcome(amount.Type, rolled, false, weakness, resistance, final));
            }

            return outcomes;
        }
    }
}
