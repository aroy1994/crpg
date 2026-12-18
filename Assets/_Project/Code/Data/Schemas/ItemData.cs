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
        /// <summary>T-4: a readable this item can be read as (double-click it in the inventory), or null.</summary>
        public string Readable { get; set; }

        /// <summary>A-3: difficult terrain this lets its owner ignore (null for none).</summary>
        public TerrainIgnoreData IgnoresDifficultTerrain { get; set; }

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

        /// <summary>Bonuses (and penalties) the item gives all the time: a worn item's +1 to a skill, a toolkit's bonus.</summary>
        public List<ItemModifierData> ConstantModifiers { get; set; } = new List<ItemModifierData>();

        /// <summary>When the constant modifiers apply: "worn" (invested magic items) or "carried" (tools).</summary>
        public string ModifiersWhen { get; set; } = WhenWorn;

        public const string WhenWorn = "worn";
        public const string WhenCarried = "carried";

        /// <summary>Worn, it covers the Mark (gloves, a high collar) so townsfolk can't see it (M5).</summary>
        public bool HidesMark { get; set; }

        public const string MarkOnHands = "hands";
        public const string MarkOnNeck = "neck";
        public static readonly IReadOnlyCollection<string> MarkAreas = new[] { MarkOnHands, MarkOnNeck };

        /// <summary>
        /// Where it covers the Mark (B-7): "hands" (gloves) or "neck" (a high collar, a hood). Leave empty on a
        /// <see cref="HidesMark"/> item to mean "hands", as gloves did before stages mattered.
        /// </summary>
        public List<string> MarkCovers { get; set; } = new List<string>();

        /// <summary>The areas this item covers when worn: its list, or "hands" for an older <see cref="HidesMark"/> item.</summary>
        public IEnumerable<string> CoveredMarkAreas() => !HidesMark ? Enumerable.Empty<string>() : MarkCovers.Count > 0 ? MarkCovers : new[] { MarkOnHands };

        /// <summary>Held in a hand, it sheds bright light this far (feet), e.g. a torch: 20 (M7). 0 for no light.</summary>
        public int LightBrightFeet { get; set; }

        /// <summary>The outer edge of its dim light (feet), measured from the item: a torch's 20 + 20 = 40.</summary>
        public int LightDimFeet { get; set; }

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

            foreach (var area in MarkCovers.Where(a => !MarkAreas.Contains(a)))
            {
                yield return $"markCovers \"{area}\" must be hands or neck";
            }

            if (MarkCovers.Count > 0 && !HidesMark)
            {
                yield return "markCovers needs hidesMark";
            }

            foreach (var m in CheckItemFields())
            {
                yield return m;
            }

            if (ModifiersWhen != WhenWorn && ModifiersWhen != WhenCarried)
            {
                yield return $"modifiersWhen must be \"{WhenWorn}\" or \"{WhenCarried}\"";
            }

            foreach (var problem in ItemModifierData.CheckAll(ConstantModifiers))
            {
                yield return "constantModifiers: " + problem;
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
                damageType: DamageType).WithIdentity(Id, Traits, Group);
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

    /// <summary>
    /// An alchemical bomb (Player Core 2 / GM Core): a thrown martial weapon (20-foot range increment, no Strength to
    /// damage) with an item bonus to the attack, damage, persistent damage and splash, and maybe an effect on a hit.
    /// </summary>
    public sealed class BombData
    {
        public static readonly IReadOnlyCollection<string> EffectKinds = new[] { "slow", "glue", "offGuard", "frightened", "enfeebled", "bleedSlow", "deafen" };

        /// <summary>Item bonus to the attack roll.</summary>
        public int AttackBonus { get; set; }

        public int RangeIncrementFeet { get; set; } = 20;

        /// <summary>Damage on a hit, dice or flat ("1d8", "1"); null if it deals none (glue).</summary>
        public string Damage { get; set; }

        public string DamageType { get; set; }

        /// <summary>Persistent damage on a hit (doubled on a critical), e.g. "1d6"; its type is the damage type unless set.</summary>
        public string Persistent { get; set; }

        public string PersistentType { get; set; }

        /// <summary>Splash damage: to the target on anything but a critical failure, and to creatures within 5 feet on a hit.</summary>
        public int Splash { get; set; }

        /// <summary>What a hit does besides damage.</summary>
        public BombEffectData Effect { get; set; }

        /// <summary>The damage only hurts creatures with this trait (holy water: "trait.unholy").</summary>
        public string OnlyHarmsTrait { get; set; }

        public IEnumerable<string> Check()
        {
            if (Damage != null && !Known.IsDice(Damage))
            {
                yield return $"damage \"{Damage}\" is not a dice expression";
            }

            if (Persistent != null && !Known.IsDice(Persistent))
            {
                yield return $"persistent \"{Persistent}\" is not a dice expression";
            }

            if ((Damage != null || Splash > 0) && string.IsNullOrEmpty(DamageType))
            {
                yield return "damageType is needed with damage or splash";
            }

            if (Effect != null && !EffectKinds.Contains(Effect.Kind))
            {
                yield return $"effect kind \"{Effect.Kind}\" must be one of {string.Join(", ", EffectKinds)}";
            }
        }
    }

    /// <summary>
    /// A bomb's effect on a hit. Kinds: slow (−Value ft Speed, status, to the end of the target's next turn), glue (−Value ft
    /// for 1 minute), offGuard (until the start of the thrower's next turn), frightened (Value, CriticalValue on a
    /// critical), enfeebled (Value until the start of the thrower's next turn), bleedSlow (−Value ft while the persistent
    /// damage lasts), deafen (Fortitude save against Value or deafened; not modeled yet).
    /// </summary>
    public sealed class BombEffectData
    {
        public string Kind { get; set; }

        public int Value { get; set; }

        public int CriticalValue { get; set; }
    }

    /// <summary>
    /// An elixir or mutagen whose effect is a set of timed numbers: bonuses and penalties to statistics, a status bonus to
    /// Speed, temporary HP, and (quicksilver) damage to the drinker.
    /// </summary>
    public sealed class ElixirData
    {
        [JsonProperty(Required = Required.Always)]
        public int DurationMinutes { get; set; }

        /// <summary>FF-4: ends at the next rest instead (a saint's blessing "until your next rest").</summary>
        public bool EndsOnRest { get; set; }

        /// <summary>FF-5: temporary Hit Points equal to the character's level times this (being well fed); they go at the next rest with the effect.</summary>
        public int TemporaryHitPointsPerLevel { get; set; }

        public List<ItemModifierData> Modifiers { get; set; } = new List<ItemModifierData>();

        public int SpeedBonus { get; set; }

        public int TemporaryHitPoints { get; set; }

        /// <summary>Damage the drinker takes, per level (quicksilver mutagen: 2).</summary>
        public int DamagePerLevel { get; set; }

        /// <summary>A-4: sight it grants while it lasts ("darkvision", "low-light").</summary>
        public string Vision { get; set; }

        /// <summary>A-4: rules for saves while it lasts (Antidote: +2 item to Fortitude against poisons).</summary>
        public List<SaveRuleData> SaveRules { get; set; } = new List<SaveRuleData>();

        public IEnumerable<string> Check()
        {
            if (DurationMinutes <= 0)
            {
                yield return "durationMinutes must be positive";
            }

            foreach (var problem in ItemModifierData.CheckAll(Modifiers))
            {
                yield return problem;
            }
        }
    }

    /// <summary>A bonus or penalty to the statistics with these tags or IDs (e.g. "fortitude", "skill.stealth", "dex-based-attack").</summary>
    public sealed class ItemModifierData
    {
        public static readonly IReadOnlyCollection<string> ModifierTypes = new[] { "item", "status", "circumstance", "untyped" };

        public static IEnumerable<string> CheckAll(IEnumerable<ItemModifierData> modifiers)
        {
            foreach (var m in modifiers ?? Enumerable.Empty<ItemModifierData>())
            {
                if (!ModifierTypes.Contains(m.Type))
                {
                    yield return $"modifier type \"{m.Type}\" must be one of {string.Join(", ", ModifierTypes)}";
                }

                if (m.Targets == null || m.Targets.Count == 0)
                {
                    yield return "every modifier needs targets";
                }
            }
        }

        /// <summary>The engine modifier, credited to <paramref name="source"/> in breakdowns.</summary>
        public Crpg.Rules.Modifiers.Modifier ToModifier(string source)
        {
            return new Crpg.Rules.Modifiers.Modifier(source, Value, TypeOf(Type), Targets);
        }

        private static Crpg.Rules.Modifiers.ModifierType TypeOf(string type)
        {
            switch (type)
            {
                case "item": return Crpg.Rules.Modifiers.ModifierType.Item;
                case "status": return Crpg.Rules.Modifiers.ModifierType.Status;
                case "circumstance": return Crpg.Rules.Modifiers.ModifierType.Circumstance;
                default: return Crpg.Rules.Modifiers.ModifierType.Untyped;
            }
        }

        public int Value { get; set; }

        public string Type { get; set; } = "item";

        public List<string> Targets { get; set; } = new List<string>();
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

        /// <summary>For alchemical bombs: the thrown Strike and what a hit does.</summary>
        public BombData Bomb { get; set; }

        /// <summary>How many uses one inventory item holds (ammunition comes in bundles of 10).</summary>
        public int BundleSize { get; set; } = 1;

        /// <summary>For elixirs and mutagens that grant timed bonuses (and drawbacks).</summary>
        public ElixirData Elixir { get; set; }

        /// <summary>For poisons: the affliction a dose exposes its victim to (injury poisons coat a weapon first).</summary>
        public string Affliction { get; set; }

        /// <summary>A potion or other item that gives its user a spell's effect (Invisibility Potion: invisibility).</summary>
        public string CastsSpell { get; set; }

        /// <summary>The rank of <see cref="CastsSpell"/>.</summary>
        public int CastsSpellRank { get; set; } = 1;

        /// <summary>An item that leaves a lingering area where it's used (Smoke Ball: a concealing burst around you).</summary>
        public SpellZoneData Zone { get; set; }

        /// <summary>The radius of <see cref="Zone"/>'s burst, centred on the user.</summary>
        public int ZoneBurstFeet { get; set; }

        /// <summary>How long <see cref="Zone"/> lasts, in rounds.</summary>
        public int ZoneRounds { get; set; } = 10;

        public override IEnumerable<ContentReference> References()
        {
            var all = base.References();
            if (CastsSpell != null)
            {
                all = all.Concat(new[] { new ContentReference("castsSpell", CastsSpell, typeof(SpellData)) });
            }

            return Affliction == null ? all : all.Concat(new[] { new ContentReference("affliction", Affliction, typeof(AfflictionData)) });
        }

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

            if (Zone != null && ZoneBurstFeet <= 0)
            {
                yield return "zone needs a zoneBurstFeet";
            }

            if (Healing != null && !Known.IsDice(Healing))
            {
                yield return $"healing \"{Healing}\" is not a dice expression";
            }

            foreach (var problem in Bomb?.Check() ?? Enumerable.Empty<string>())
            {
                yield return "bomb: " + problem;
            }

            foreach (var problem in Elixir?.Check() ?? Enumerable.Empty<string>())
            {
                yield return "elixir: " + problem;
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
    public sealed class StaffSpellData
    {
        [JsonProperty(Required = Required.Always)]
        public string Spell { get; set; }

        public int Rank { get; set; }
    }

    /// <summary>Spellshapes items and feats can add to a spell.</summary>
    public static class SpellshapeIds
    {
        public const string Reach = "reach";
        public const string Widen = "widen";
    }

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

        /// <summary>For staves: the spells it holds and the rank each is cast at (0 for a cantrip).</summary>
        public List<StaffSpellData> StaffSpells { get; set; } = new List<StaffSpellData>();

        /// <summary>For special wands: the spellshape the wand adds when cast (e.g. "widen").</summary>
        public string Spellshape { get; set; }

        protected override IEnumerable<string> CheckItemFields()
        {
            if (SpellRank.HasValue && (SpellRank < 1 || SpellRank > 10))
            {
                yield return "spellRank must be 1 to 10";
            }

            foreach (var staffSpell in StaffSpells)
            {
                if (string.IsNullOrEmpty(staffSpell.Spell) || staffSpell.Rank < 0 || staffSpell.Rank > 10)
                {
                    yield return "staffSpells need a spell and a rank 0 to 10";
                }
            }

            if (Spellshape != null && Spellshape != SpellshapeIds.Widen && Spellshape != SpellshapeIds.Reach)
            {
                yield return $"unknown spellshape '{Spellshape}'";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            return base.References()
                .Concat(Runes.Select(r => new ContentReference("runes", r, typeof(RuneData))))
                .Concat(StaffSpells.Select(s => new ContentReference("staffSpells", s.Spell, typeof(SpellData))));
        }
    }
}
