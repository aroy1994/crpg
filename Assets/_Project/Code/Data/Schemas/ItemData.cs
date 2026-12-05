using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Creatures;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Crpg.Data
{
    public enum ItemType
    {
        Weapon,
        Armor,
        Shield,
        Gear,
        Consumable,
        Rune,
    }

    /// <summary>Fields every item has. "itemType" picks the concrete class when loading.</summary>
    public abstract class ItemData : ContentItem
    {
        [JsonProperty(Required = Required.Always)]
        public ItemType ItemType { get; set; }

        /// <summary>Item level, 0 and up.</summary>
        [JsonProperty(Required = Required.Always)]
        public int Level { get; set; }

        /// <summary>Price in copper pieces (1 gp = 100 cp, 1 sp = 10 cp).</summary>
        [JsonProperty(Required = Required.Always)]
        public int PriceCopper { get; set; }

        /// <summary>"-" (negligible), "L" (light) or a whole number.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Bulk { get; set; }

        public static Type ClrTypeFor(JObject json)
        {
            var token = json["itemType"];
            if (token == null || token.Type != JTokenType.String)
            {
                throw new JsonSerializationException("Item needs an \"itemType\" (weapon, armor, shield, gear, consumable or rune).");
            }

            switch ((string)token)
            {
                case "weapon": return typeof(WeaponData);
                case "armor": return typeof(ArmorData);
                case "shield": return typeof(ShieldData);
                case "gear": return typeof(GearData);
                case "consumable": return typeof(ConsumableData);
                case "rune": return typeof(RuneData);
                default: throw new JsonSerializationException($"Unknown itemType \"{token}\".");
            }
        }

        public override IEnumerable<string> CheckFields()
        {
            if (Level < 0)
            {
                yield return "level can't be negative";
            }

            if (PriceCopper < 0)
            {
                yield return "priceCopper can't be negative";
            }

            if (!Known.IsBulk(Bulk))
            {
                yield return $"bulk \"{Bulk}\" must be \"-\", \"L\" or a whole number";
            }

            foreach (var m in CheckItemFields())
            {
                yield return m;
            }
        }

        protected virtual IEnumerable<string> CheckItemFields()
        {
            yield break;
        }
    }

    public enum WeaponCategory
    {
        Unarmed,
        Simple,
        Martial,
        Advanced,
    }

    public sealed class WeaponData : ItemData
    {
        [JsonProperty(Required = Required.Always)]
        public WeaponCategory Category { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Group { get; set; }

        /// <summary>Damage dice, e.g. "1d8".</summary>
        [JsonProperty(Required = Required.Always)]
        public string Damage { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string DamageType { get; set; }

        public int Hands { get; set; } = 1;

        /// <summary>Range increment in feet for ranged weapons; null for melee.</summary>
        public int? RangeFeet { get; set; }

        public int? Reload { get; set; }

        public bool IsRanged => RangeFeet.HasValue;

        /// <summary>The numbers the rules engine needs, with an optional item bonus from a potency rune.</summary>
        public WeaponProfile ToWeaponProfile(int potency = 0)
        {
            return new WeaponProfile(
                Name,
                ProficiencyKeyFor(Category),
                isRanged: IsRanged,
                isFinesse: Traits.Contains("trait.finesse"),
                isAgile: Traits.Contains("trait.agile"),
                itemBonus: potency,
                damageDice: DiceExpression.Parse(Damage),
                damageType: DamageType);
        }

        public static string ProficiencyKeyFor(WeaponCategory category)
        {
            switch (category)
            {
                case WeaponCategory.Unarmed: return ProficiencyKeys.UnarmedAttacks;
                case WeaponCategory.Simple: return ProficiencyKeys.SimpleWeapons;
                case WeaponCategory.Martial: return ProficiencyKeys.MartialWeapons;
                default: return ProficiencyKeys.AdvancedWeapons;
            }
        }

        protected override IEnumerable<string> CheckItemFields()
        {
            if (!Known.IsDice(Damage))
            {
                yield return $"damage \"{Damage}\" is not a dice expression";
            }

            if (!Known.IsDamageType(DamageType))
            {
                yield return $"unknown damageType \"{DamageType}\"";
            }

            if (Hands < 1 || Hands > 2)
            {
                yield return "hands must be 1 or 2";
            }

            if (RangeFeet.HasValue && RangeFeet.Value <= 0)
            {
                yield return "rangeFeet must be above 0";
            }
        }
    }

    public enum ArmorCategory
    {
        Unarmored,
        Light,
        Medium,
        Heavy,
    }

    public sealed class ArmorData : ItemData
    {
        [JsonProperty(Required = Required.Always)]
        public ArmorCategory Category { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int AcBonus { get; set; }

        /// <summary>Most Dexterity that counts toward AC; null for no cap.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public int? DexCap { get; set; }

        /// <summary>Penalty to Strength- and Dexterity-based skill checks (0 or negative).</summary>
        public int CheckPenalty { get; set; }

        /// <summary>Speed penalty in feet (0 or negative).</summary>
        public int SpeedPenalty { get; set; }

        /// <summary>Strength modifier needed to ignore the check penalty; null if none.</summary>
        public int? Strength { get; set; }

        public string Group { get; set; }

        public ArmorProfile ToArmorProfile(int potency = 0)
        {
            return new ArmorProfile(Name, ProficiencyKeyFor(Category), DexCap, AcBonus + potency);
        }

        public static string ProficiencyKeyFor(ArmorCategory category)
        {
            switch (category)
            {
                case ArmorCategory.Unarmored: return ProficiencyKeys.Unarmored;
                case ArmorCategory.Light: return ProficiencyKeys.LightArmor;
                case ArmorCategory.Medium: return ProficiencyKeys.MediumArmor;
                default: return ProficiencyKeys.HeavyArmor;
            }
        }

        protected override IEnumerable<string> CheckItemFields()
        {
            if (AcBonus < 0)
            {
                yield return "acBonus can't be negative";
            }

            if (CheckPenalty > 0 || SpeedPenalty > 0)
            {
                yield return "checkPenalty and speedPenalty are written as 0 or negative numbers";
            }
        }
    }

    public sealed class ShieldData : ItemData
    {
        [JsonProperty(Required = Required.Always)]
        public int AcBonus { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int Hardness { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int HitPoints { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int BreakThreshold { get; set; }

        public int SpeedPenalty { get; set; }

        protected override IEnumerable<string> CheckItemFields()
        {
            if (HitPoints <= 0 || BreakThreshold <= 0 || BreakThreshold > HitPoints)
            {
                yield return "shield needs hitPoints above 0 and a breakThreshold from 1 to hitPoints";
            }
        }
    }

    public sealed class GearData : ItemData
    {
        /// <summary>How it's carried or used, e.g. "held in 1 hand".</summary>
        public string Usage { get; set; }
    }

    public sealed class ConsumableData : ItemData
    {
        /// <summary>Kind of consumable, e.g. "potion", "scroll", "ammunition".</summary>
        [JsonProperty(Required = Required.Always)]
        public string ConsumableType { get; set; }

        /// <summary>Actions to use it: "1", "2", "3", "free" or "reaction".</summary>
        [JsonProperty(Required = Required.Always)]
        public string Activation { get; set; }

        /// <summary>HP restored, if it heals, e.g. "1d8".</summary>
        public string Healing { get; set; }

        protected override IEnumerable<string> CheckItemFields()
        {
            if (!Known.ActionCosts.Contains(Activation))
            {
                yield return $"activation \"{Activation}\" must be 1, 2, 3, free or reaction";
            }

            if (Healing != null && !Known.IsDice(Healing))
            {
                yield return $"healing \"{Healing}\" is not a dice expression";
            }
        }
    }

    public enum RuneKind
    {
        Fundamental,
        Property,
    }

    public enum RuneTarget
    {
        Weapon,
        Armor,
        Shield,
    }

    public sealed class RuneData : ItemData
    {
        [JsonProperty(Required = Required.Always)]
        public RuneKind RuneKind { get; set; }

        [JsonProperty(Required = Required.Always)]
        public RuneTarget AppliesTo { get; set; }

        /// <summary>Item bonus it grants (potency runes).</summary>
        public int? ItemBonus { get; set; }

        /// <summary>Property rune slots it opens up (potency runes).</summary>
        public int? PropertyRuneSlots { get; set; }
    }
}
