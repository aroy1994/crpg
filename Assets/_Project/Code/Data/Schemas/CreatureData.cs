using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Creatures;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>A stat-block creature: finished numbers, as in a bestiary entry.</summary>
    public sealed class CreatureData : ContentItem
    {
        /// <summary>Any level (stat blocks run from −1 to 25 and beyond).</summary>
        [JsonProperty(Required = Required.Always)]
        public int Level { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Size { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int Perception { get; set; }

        public List<string> Senses { get; set; } = new List<string>();

        public List<string> Languages { get; set; } = new List<string>();

        /// <summary>Attribute modifiers by name, e.g. "dexterity": 4.</summary>
        [JsonProperty(Required = Required.Always)]
        public Dictionary<string, int> Attributes { get; set; }

        /// <summary>Skill modifiers by statistic ID, e.g. "skill.stealth": 7.</summary>
        public Dictionary<string, int> Skills { get; set; } = new Dictionary<string, int>();

        [JsonProperty(Required = Required.Always)]
        public int ArmorClass { get; set; }

        [JsonProperty(Required = Required.Always)]
        public SavesData Saves { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int HitPoints { get; set; }

        /// <summary>Land Speed in feet.</summary>
        [JsonProperty(Required = Required.Always)]
        public int Speed { get; set; }

        /// <summary>Other movement in feet: "climb", "fly", "swim", "burrow". Shown, not yet used by combat movement.</summary>
        public Dictionary<string, int> OtherSpeeds { get; set; } = new Dictionary<string, int>();

        public static readonly IReadOnlyCollection<string> OtherSpeedKinds = new[] { "climb", "fly", "swim", "burrow" };

        /// <summary>Item IDs the creature drops when defeated (its gear); repeat an ID for more than one.</summary>
        public List<string> Loot { get; set; } = new List<string>();

        /// <summary>Coins it carries, in copper.</summary>
        public int LootCopper { get; set; }

        public List<string> Immunities { get; set; } = new List<string>();

        public Dictionary<string, int> Weaknesses { get; set; } = new Dictionary<string, int>();

        public Dictionary<string, int> Resistances { get; set; } = new Dictionary<string, int>();

        public List<StrikeData> Strikes { get; set; } = new List<StrikeData>();

        public List<AbilityData> Abilities { get; set; } = new List<AbilityData>();

        /// <summary>Faction the creature belongs to, if any.</summary>
        public string FactionId { get; set; }

        public const string UndeadTrait = "trait.undead";

        public StatBlockCreature ToStatBlockCreature()
        {
            var creature = new StatBlockCreature(Name, Level, ArmorClass, HitPoints) { Speed = Speed, HarmedByVitality = Traits.Contains(UndeadTrait), Size = CreatureSizes.Parse(Size) };
            creature.With(StandardStatistics.Perception, Perception)
                .With(StandardStatistics.Fortitude, Saves.Fortitude)
                .With(StandardStatistics.Reflex, Saves.Reflex)
                .With(StandardStatistics.Will, Saves.Will);

            foreach (var attribute in Attributes)
            {
                Known.TryParseAttribute(attribute.Key, out var parsed);
                creature.With(StatBlockCreature.AttributeKey(parsed), attribute.Value);
            }

            foreach (var skill in Skills)
            {
                creature.With(skill.Key, skill.Value);
            }

            foreach (var immunity in Immunities)
            {
                creature.Defenses.Immune(immunity);
            }

            foreach (var weakness in Weaknesses)
            {
                creature.Defenses.Weakness(weakness.Key, weakness.Value);
            }

            foreach (var resistance in Resistances)
            {
                creature.Defenses.Resistance(resistance.Key, resistance.Value);
            }

            return creature;
        }

        public override IEnumerable<string> CheckFields()
        {
            if (!Known.Sizes.Contains(Size))
            {
                yield return $"unknown size \"{Size}\"";
            }

            if (HitPoints <= 0 || Speed < 0 || ArmorClass <= 0)
            {
                yield return "hitPoints and armorClass must be above 0, and speed can't be negative";
            }

            foreach (var m in Checks.Each(Attributes.Keys, Known.IsAttribute, a => $"attributes: \"{a}\" is not an attribute"))
            {
                yield return m;
            }

            foreach (var m in Checks.Each(Skills.Keys, Known.IsSkill, s => $"skills: \"{s}\" is not a skill"))
            {
                yield return m;
            }

            foreach (var m in Checks.Each(OtherSpeeds.Keys, k => OtherSpeedKinds.Contains(k), k => $"otherSpeeds: \"{k}\" must be climb, fly, swim or burrow"))
            {
                yield return m;
            }

            var defenseKeys = Immunities.Concat(Weaknesses.Keys).Concat(Resistances.Keys);
            foreach (var m in Checks.Each(defenseKeys, Known.IsDefenseKey, k => $"\"{k}\" is not a damage type or group"))
            {
                yield return m;
            }

            foreach (var strike in Strikes)
            {
                if (Checks.IsBlank(strike.Name))
                {
                    yield return "every strike needs a name";
                }

                if (!Known.IsDice(strike.Damage))
                {
                    yield return $"strike \"{strike.Name}\": damage \"{strike.Damage}\" is not a dice expression";
                }

                if (!Known.IsDamageType(strike.DamageType))
                {
                    yield return $"strike \"{strike.Name}\": unknown damageType \"{strike.DamageType}\"";
                }

                if (strike.ReachFeet.HasValue && (strike.Ranged || strike.ReachFeet.Value <= 0 || strike.ReachFeet.Value % 5 != 0))
                {
                    yield return $"strike \"{strike.Name}\": reachFeet is for melee strikes and must be a positive multiple of 5";
                }

                if (strike.Ranged != strike.RangeFeet.HasValue)
                {
                    yield return $"strike \"{strike.Name}\": ranged strikes need rangeFeet, melee strikes don't have one";
                }
            }

            foreach (var ability in Abilities)
            {
                if (Checks.IsBlank(ability.Name) || Checks.IsBlank(ability.Description))
                {
                    yield return "every ability needs a name and description";
                }

                if (ability.PrecisionDiceVsOffGuard != null && !Known.IsDice(ability.PrecisionDiceVsOffGuard))
                {
                    yield return $"ability \"{ability.Name}\": precisionDiceVsOffGuard \"{ability.PrecisionDiceVsOffGuard}\" is not a dice expression";
                }

                if (ability.NeedsEngineSupport && Checks.IsBlank(ability.EngineSupportReason))
                {
                    yield return $"ability \"{ability.Name}\": needsEngineSupport needs an engineSupportReason";
                }

                if (ability.Actions != null && !Known.ActionCosts.Contains(ability.Actions))
                {
                    yield return $"ability \"{ability.Name}\": actions \"{ability.Actions}\" must be 1, 2, 3, free or reaction";
                }
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            foreach (var spec in Loot)
            {
                yield return new ContentReference("loot", ItemSpec.ItemId(spec), typeof(ItemData));
                if (ItemSpec.SpellId(spec) != null)
                {
                    yield return new ContentReference("loot spell", ItemSpec.SpellId(spec), typeof(SpellData));
                }
            }

            foreach (var strike in Strikes.Where(s => s.Affliction != null))
            {
                yield return new ContentReference($"strikes[{strike.Name}].affliction", strike.Affliction, typeof(AfflictionData));
            }

            foreach (var strike in Strikes)
            {
                foreach (var trait in strike.Traits)
                {
                    yield return new ContentReference($"strikes[{strike.Name}].traits", trait, typeof(TraitData));
                }
            }

            foreach (var ability in Abilities)
            {
                foreach (var trait in ability.Traits)
                {
                    yield return new ContentReference($"abilities[{ability.Name}].traits", trait, typeof(TraitData));
                }
            }

            if (FactionId != null)
            {
                yield return new ContentReference("factionId", FactionId, typeof(FactionData));
            }
        }
    }

    public sealed class SavesData
    {
        [JsonProperty(Required = Required.Always)]
        public int Fortitude { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int Reflex { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int Will { get; set; }
    }

    public sealed class StrikeData
    {
        [JsonProperty(Required = Required.Always)]
        public string Name { get; set; }

        public bool Ranged { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int AttackBonus { get; set; }

        /// <summary>Damage including the modifier, e.g. "1d6+2".</summary>
        [JsonProperty(Required = Required.Always)]
        public string Damage { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string DamageType { get; set; }

        public List<string> Traits { get; set; } = new List<string>();

        public int? RangeFeet { get; set; }

        /// <summary>An affliction a hit exposes the target to ("plus giant centipede venom"), optional.</summary>
        public string Affliction { get; set; }

        /// <summary>Melee reach in feet when it isn't 5 (stat blocks list "reach 10 feet" on the Strike).</summary>
        public int? ReachFeet { get; set; }

        public WeaponProfile ToWeaponProfile()
        {
            return new WeaponProfile(
                Name,
                ProficiencyKeys.UnarmedAttacks,
                isRanged: Ranged,
                isFinesse: Traits.Contains("trait.finesse"),
                isAgile: Traits.Contains("trait.agile"),
                damageDice: DiceExpression.Parse(Damage),
                damageType: DamageType).WithFixedAttackBonus(AttackBonus);
        }
    }

    /// <summary>A special ability, described in words until abilities get structured effects.</summary>
    public sealed class AbilityData
    {
        [JsonProperty(Required = Required.Always)]
        public string Name { get; set; }

        /// <summary>"1", "2", "3", "free" or "reaction"; null for passive abilities.</summary>
        public string Actions { get; set; }

        public List<string> Traits { get; set; } = new List<string>();

        [JsonProperty(Required = Required.Always)]
        public string Description { get; set; }

        /// <summary>
        /// Extra precision damage dice (e.g. "1d6") the creature adds when it Strikes an off-guard target with an agile
        /// or finesse melee weapon or a ranged weapon: sneak attack. Null for abilities without this effect.
        /// </summary>
        public string PrecisionDiceVsOffGuard { get; set; }

        /// <summary>True when the ability's rules aren't applied in combat yet; the reason says what's missing.</summary>
        public bool NeedsEngineSupport { get; set; }

        public string EngineSupportReason { get; set; }
    }
}
