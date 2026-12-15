using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Creatures;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Data
{
    /// <summary>Applies the engine-readable parts of a character's feats (bonuses, proficiencies, HP, Speed).</summary>
    public static class FeatEffects
    {
        /// <param name="chosen">What the player picked for the feat's choice; effects that use it are skipped without it.</param>
        public static void Apply(Character character, FeatData feat, IReadOnlyList<string> chosen = null)
        {
            if (character == null)
            {
                throw new ArgumentNullException(nameof(character));
            }

            foreach (var effect in feat?.Effects ?? new List<FeatEffect>())
            {
                if (character.Level < effect.MinLevel || !effect.Requires.All(r => Meets(character, r)))
                {
                    continue;
                }

                if (!effect.FromChoice)
                {
                    Apply(character, feat.Name, effect, effect.Key, effect.Targets);
                    continue;
                }

                foreach (var value in chosen ?? Array.Empty<string>())
                {
                    Apply(character, feat.Name, effect, value, new List<string> { value });
                }
            }
        }

        /// <summary>BB-7: whether the character meets an effect's requirement (an attribute modifier or a proficiency rank).</summary>
        private static bool Meets(Character character, FeatPrerequisite requirement)
        {
            if (requirement.Attribute != null && Enum.TryParse<CoreAttribute>(requirement.Attribute, true, out var attribute))
            {
                return character.Attributes[attribute] >= (requirement.Minimum ?? 0);
            }

            return requirement.Proficiency != null && character.Proficiencies[requirement.Proficiency] >= (requirement.Rank ?? ProficiencyRank.Trained);
        }

        private static void Apply(Character character, string source, FeatEffect effect, string key, List<string> targets)
        {
            switch (effect.Type)
            {
                case FeatEffectType.Modifier:
                    character.ConstantModifiers.Add(new Modifier(source, effect.Value, ToEngine(effect.BonusType), targets));
                    break;
                case FeatEffectType.Proficiency:
                    character.Proficiencies.RaiseTo(key, effect.Rank);
                    break;
                case FeatEffectType.HitPoints:
                    character.BonusHitPoints += effect.Value;
                    character.BonusHitPointsPerLevel += effect.PerLevel;
                    break;
                case FeatEffectType.Speed:
                    character.BaseSpeed += effect.Value;
                    break;
                case FeatEffectType.BulkLimit:
                    character.BulkLimitBonus += effect.Value;
                    break;
                case FeatEffectType.WeaponFamiliarity:
                    character.WeaponFamiliarities.UnionWith(targets);
                    break;
                case FeatEffectType.RecoveryCheckDc:
                    character.RecoveryCheckDcAdjustment += effect.Value;
                    break;
                case FeatEffectType.DeathThreshold:
                    character.DeathThresholdBonus += effect.Value;
                    break;
                case FeatEffectType.FrightenedRecovery:
                    character.FrightenedDecreasePerTurn = Math.Max(character.FrightenedDecreasePerTurn, effect.Value);
                    break;
                case FeatEffectType.UnburdenedSpeed:
                    character.IgnoresArmorSpeedPenalty = true;
                    character.SpeedPenaltyReduction = Math.Max(character.SpeedPenaltyReduction, effect.Value);
                    break;
                case FeatEffectType.NextArmorTraining:
                    TrainNextArmor(character);
                    break;
                case FeatEffectType.FastAfflictionRecovery:
                    character.FastAfflictionRecovery = true;
                    break;
                case FeatEffectType.UntrainedImprovisation:
                    character.UntrainedImprovisation = true;
                    break;
                case FeatEffectType.MartialWeaponTraining:
                    character.Proficiencies.RaiseTo(ProficiencyKeys.MartialWeapons, character.Level >= WeaponProficiencyExpertLevel ? ProficiencyRank.Expert : ProficiencyRank.Trained);
                    break;
            }
        }

        /// <summary>Armor Proficiency makes you an expert in the armor it trains you in from this level.</summary>
        public const int ArmorProficiencyExpertLevel = 13;

        /// <summary>Weapon Proficiency makes you an expert in its weapons from this level.</summary>
        public const int WeaponProficiencyExpertLevel = 11;

        private static readonly string[] ArmorOrder = { ProficiencyKeys.LightArmor, ProficiencyKeys.MediumArmor, ProficiencyKeys.HeavyArmor };

        /// <summary>The first armor category you aren't trained in becomes trained (or expert from level 13).</summary>
        private static void TrainNextArmor(Character character)
        {
            var next = ArmorOrder.FirstOrDefault(key => character.Proficiencies[key] == ProficiencyRank.Untrained);
            if (next != null)
            {
                character.Proficiencies.RaiseTo(next, character.Level >= ArmorProficiencyExpertLevel ? ProficiencyRank.Expert : ProficiencyRank.Trained);
            }
        }

        private static ModifierType ToEngine(ModifierTypeName type)
        {
            switch (type)
            {
                case ModifierTypeName.Circumstance:
                    return ModifierType.Circumstance;
                case ModifierTypeName.Status:
                    return ModifierType.Status;
                case ModifierTypeName.Item:
                    return ModifierType.Item;
                default:
                    return ModifierType.Untyped;
            }
        }
    }
}
