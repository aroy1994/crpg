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

        /// <summary>Permanent magic items that aren't plain weapons or armor: worn, held, staves, wands, specific magic weapons...</summary>
        MagicItem,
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

        /// <summary>Width in the grid inventory, in cells.</summary>
        [JsonProperty(Required = Required.Always)]
        public int GridWidth { get; set; }

        /// <summary>Height in the grid inventory, in cells.</summary>
        [JsonProperty(Required = Required.Always)]
        public int GridHeight { get; set; }

        /// <summary>
        /// Trade goods that sell for their full price instead of half: art objects, gems and raw materials (GM Core).
        /// </summary>
        public bool SellsAtFullPrice { get; set; }

        /// <summary>True when the description has rules the engine doesn't apply yet (activations, special abilities...).</summary>
        public bool NeedsEngineSupport { get; set; }

        /// <summary>The Bulk as an engine value.</summary>
        public Crpg.Rules.Items.Bulk BulkValue => Crpg.Rules.Items.Bulk.Parse(Bulk);

        public static Type ClrTypeFor(JObject json)
        {
            var token = json["itemType"];
            if (token == null || token.Type != JTokenType.String)
            {
                throw new JsonSerializationException("Item needs an \"itemType\" (weapon, armor, shield, gear, consumable, rune or magicItem).");
            }

            switch ((string)token)
            {
                case "weapon": return typeof(WeaponData);
                case "armor": return typeof(ArmorData);
                case "shield": return typeof(ShieldData);
                case "gear": return typeof(GearData);
                case "consumable": return typeof(ConsumableData);
                case "rune": return typeof(RuneData);
                case "magicItem": return typeof(MagicItemData);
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

            if (GridWidth < 1 || GridHeight < 1 || GridWidth > 4 || GridHeight > 6)
            {
                yield return "gridWidth must be 1 to 4 and gridHeight 1 to 6";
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

        /// <summary>The ammunition item it fires, if any.</summary>
        public string Ammunition { get; set; }

        public bool IsRanged => RangeFeet.HasValue;

        public override IEnumerable<ContentReference> References()
        {
            var all = base.References();
            return Ammunition == null ? all : all.Append(new ContentReference("ammunition", Ammunition, typeof(ItemData)));
        }

        /// <summary>The numbers the rules engine needs, with an optional item bonus from a potency rune.</summary>
        public WeaponProfile ToWeaponProfile(int potency = 0, int strikingDice = 0)
        {
            return new WeaponProfile(
                Name,
                ProficiencyKeyFor(Category),
                isRanged: IsRanged,
                isFinesse: Traits.Contains("trait.finesse"),
                isAgile: Traits.Contains("trait.agile"),
                itemBonus: potency,
                damageDice: Crpg.Rules.Items.FundamentalRunes.WeaponDamageDice(DiceExpression.Parse(Damage), strikingDice),
                damageType: DamageType).WithIdentity(Id, Traits);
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
            return new ArmorProfile(Name, ProficiencyKeyFor(Category), DexCap, AcBonus + potency, CheckPenalty, Strength);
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

        /// <summary>Hands needed to use it, if it says (0 when it's worn or set down).</summary>
        public int? Hands { get; set; }
    }

    public sealed class ConsumableData : ItemData
    {
        /// <summary>Kind of consumable, e.g. "potion", "scroll", "ammunition".</summary>
        [JsonProperty(Required = Required.Always)]
        public string ConsumableType { get; set; }

        /// <summary>Actions to use it ("1", "2", "3", "free", "reaction" or a range); null when it's used another way (ammunition is fired).</summary>
        public string Activation { get; set; }

        /// <summary>For scrolls: the spell rank it holds. The spell itself is chosen per copy.</summary>
        public int? SpellRank { get; set; }

        /// <summary>HP restored, if it heals, e.g. "1d8".</summary>
        public string Healing { get; set; }

        protected override IEnumerable<string> CheckItemFields()
        {
            if (Activation != null && !Known.ActionCosts.Contains(Activation))
            {
                yield return $"activation \"{Activation}\" must be one of {string.Join(", ", Known.ActionCosts)}";
            }

            if (SpellRank.HasValue && (SpellRank < 1 || SpellRank > 10))
            {
                yield return "spellRank must be 1 to 10";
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

        /// <summary>Extra weapon damage dice (striking 1, greater 2, major 3).</summary>
        public int? StrikingDice { get; set; }

        /// <summary>Item bonus to saving throws (resilient runes).</summary>
        public int? SaveBonus { get; set; }

        /// <summary>Which fundamental rune this is, if any: potency, striking or resilient (only one of each per item).</summary>
        public string FundamentalSlot => RuneKind != RuneKind.Fundamental ? null : StrikingDice.HasValue ? "striking" : SaveBonus.HasValue ? "resilient" : ItemBonus.HasValue ? "potency" : "other";
    }

    /// <summary>
    /// A permanent magic item: worn and held items, staves, wands, specific magic weapons and armor, precious-material
    /// gear. Most of their rules are text for now (needsEngineSupport); basic magic weapons and armor list their runes.
    /// </summary>
    public sealed class MagicItemData : ItemData
    {
        /// <summary>worn, held, staff, wand, weapon, armor, shield, cursed...</summary>
        [JsonProperty(Required = Required.Always)]
        public string Category { get; set; }

        /// <summary>How it's carried or used, e.g. "worn cloak" or "held in 1 hand".</summary>
        public string Usage { get; set; }

        /// <summary>Fundamental and property runes it comes with (rune item IDs).</summary>
        public List<string> Runes { get; set; } = new List<string>();

        /// <summary>For wands: the spell rank it holds. The spell itself is chosen per copy.</summary>
        public int? SpellRank { get; set; }

        protected override IEnumerable<string> CheckItemFields()
        {
            if (SpellRank.HasValue && (SpellRank < 1 || SpellRank > 10))
            {
                yield return "spellRank must be 1 to 10";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            return base.References().Concat(Runes.Select(r => new ContentReference("runes", r, typeof(RuneData))));
        }
    }
}
