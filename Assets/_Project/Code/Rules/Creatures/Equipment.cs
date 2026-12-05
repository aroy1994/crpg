using System;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;

namespace Crpg.Rules.Creatures
{
    /// <summary>The armor numbers the rules need. Item content (4-3) fills these in.</summary>
    public sealed class ArmorProfile
    {
        public static readonly ArmorProfile None = new ArmorProfile("unarmored", ProficiencyKeys.Unarmored, null, 0);

        public ArmorProfile(string name, string proficiencyKey, int? dexterityCap, int itemBonus, int checkPenalty = 0, int? strengthRequirement = null)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            ProficiencyKey = proficiencyKey ?? throw new ArgumentNullException(nameof(proficiencyKey));
            DexterityCap = dexterityCap;
            ItemBonus = itemBonus;
            CheckPenalty = Math.Min(0, checkPenalty);
            StrengthRequirement = strengthRequirement;
        }

        /// <summary>Penalty (0 or negative) to Strength- and Dexterity-based skill checks unless the wearer is strong enough.</summary>
        public int CheckPenalty { get; }

        /// <summary>Strength modifier that removes the check penalty (and 5 ft of Speed penalty); null if none.</summary>
        public int? StrengthRequirement { get; }

        public string Name { get; }

        /// <summary>Armor category key, e.g. <see cref="ProficiencyKeys.LightArmor"/>.</summary>
        public string ProficiencyKey { get; }

        /// <summary>Most Dexterity that counts toward AC in this armor. Null means no cap.</summary>
        public int? DexterityCap { get; }

        /// <summary>Armor's item bonus to AC, including any potency rune.</summary>
        public int ItemBonus { get; }
    }

    /// <summary>The weapon numbers an attack roll needs. Damage is added in 4-2f.</summary>
    public sealed class WeaponProfile
    {
        public WeaponProfile(
            string name,
            string proficiencyKey,
            bool isRanged = false,
            bool isFinesse = false,
            bool isAgile = false,
            int itemBonus = 0,
            DiceExpression damageDice = null,
            string damageType = null)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            ProficiencyKey = proficiencyKey ?? throw new ArgumentNullException(nameof(proficiencyKey));
            IsRanged = isRanged;
            IsFinesse = isFinesse;
            IsAgile = isAgile;
            ItemBonus = itemBonus;
            DamageDice = damageDice;
            DamageType = damageType;
        }

        /// <summary>Damage dice (for stat blocks, including the damage modifier, e.g. "1d8+4").</summary>
        public DiceExpression DamageDice { get; }

        public string DamageType { get; }

        public string Name { get; }

        /// <summary>Weapon category key, e.g. <see cref="ProficiencyKeys.MartialWeapons"/>.</summary>
        public string ProficiencyKey { get; }

        public bool IsRanged { get; }

        /// <summary>Melee weapon that may use Dexterity instead of Strength for attack rolls.</summary>
        public bool IsFinesse { get; }

        /// <summary>Smaller multiple attack penalty (see 4-2d).</summary>
        public bool IsAgile { get; }

        /// <summary>Item bonus to attack rolls, e.g. from a potency rune.</summary>
        public int ItemBonus { get; }

        /// <summary>Stat-block creatures give a total attack bonus instead of attribute + proficiency.</summary>
        public int? FixedAttackBonus { get; private set; }

        public WeaponProfile WithFixedAttackBonus(int bonus)
        {
            var copy = (WeaponProfile)MemberwiseClone();
            copy.FixedAttackBonus = bonus;
            return copy;
        }
    }
}
