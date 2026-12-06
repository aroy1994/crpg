using System.Collections.Generic;

namespace Crpg.Rules.Damage
{
    /// <summary>
    /// Damage type names, plus the group names resistances, weaknesses and immunities may use
    /// ("physical", "energy", "all"). Types are plain strings so content can add new ones.
    /// </summary>
    public static class DamageTypes
    {
        public const string Bludgeoning = "bludgeoning";
        public const string Piercing = "piercing";
        public const string Slashing = "slashing";

        public const string Acid = "acid";
        public const string Cold = "cold";
        public const string Electricity = "electricity";
        public const string Fire = "fire";
        public const string Sonic = "sonic";
        public const string Force = "force";
        public const string Vitality = "vitality";
        public const string Void = "void";

        public const string Spirit = "spirit";
        public const string Mental = "mental";
        public const string Poison = "poison";
        public const string Bleed = "bleed";

        public const string Physical = "physical";
        public const string Energy = "energy";
        public const string All = "all";

        /// <summary>Immunity to critical hits: crits deal normal damage.</summary>
        public const string CriticalHits = "critical-hits";

        private static readonly HashSet<string> PhysicalTypes = new HashSet<string> { Bludgeoning, Piercing, Slashing };
        private static readonly HashSet<string> EnergyTypes = new HashSet<string> { Acid, Cold, Electricity, Fire, Sonic, Force, Vitality, Void };

        public static bool IsPhysical(string type) => PhysicalTypes.Contains(type);

        public static bool IsEnergy(string type) => EnergyTypes.Contains(type);

        /// <summary>True if a resistance/weakness/immunity keyed by <paramref name="key"/> covers this damage type.</summary>
        /// <summary>Immunity keys that aren't damage types.</summary>
        public const string DeathEffects = "death-effects";
        public const string Precision = "precision";

        public static bool Covers(string key, string damageType)
        {
            if (key == damageType || key == All)
            {
                return true;
            }

            return (key == Physical && IsPhysical(damageType)) || (key == Energy && IsEnergy(damageType));
        }
    }
}
