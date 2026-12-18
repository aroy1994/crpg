using System;
using System.Collections.Generic;
using System.Linq;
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
        public DiceExpression DamageDice { get; private set; }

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

        /// <summary>The weapon's content ID (e.g. "item.warhammer"), for weapon familiarity and single-weapon training.</summary>
        public string WeaponId { get; private set; }

        /// <summary>The weapon's traits (e.g. "trait.dwarf"), for weapon familiarity.</summary>
        public IReadOnlyCollection<string> Traits { get; private set; } = Array.Empty<string>();

        /// <summary>The weapon group (e.g. "sword"), for a fighter's chosen group.</summary>
        public string Group { get; private set; }

        public WeaponProfile WithIdentity(string weaponId, IEnumerable<string> traits, string group = null)
        {
            var copy = (WeaponProfile)MemberwiseClone();
            copy.WeaponId = weaponId;
            copy.Traits = traits?.ToList() ?? new List<string>();
            copy.Group = group;
            return copy;
        }

        /// <summary>HH-1: the same weapon with other damage dice (fatal on a critical hit, two-hand grips).</summary>
        public WeaponProfile WithDamageDice(DiceExpression dice)
        {
            var copy = (WeaponProfile)MemberwiseClone();
            copy.DamageDice = dice;
            return copy;
        }

        public WeaponProfile WithFixedAttackBonus(int bonus)
        {
            var copy = (WeaponProfile)MemberwiseClone();
            copy.FixedAttackBonus = bonus;
            return copy;
        }
    }
}
