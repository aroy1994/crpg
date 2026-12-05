using System;
using System.Collections.Generic;
using Crpg.Rules.Creatures;
using Crpg.Rules.Modifiers;

namespace Crpg.Data
{
    /// <summary>Applies the engine-readable parts of a character's feats (bonuses, proficiencies, HP, Speed).</summary>
    public static class FeatEffects
    {
        public static void Apply(Character character, FeatData feat)
        {
            if (character == null)
            {
                throw new ArgumentNullException(nameof(character));
            }

            foreach (var effect in feat?.Effects ?? new List<FeatEffect>())
            {
                Apply(character, feat.Name, effect);
            }
        }

        private static void Apply(Character character, string source, FeatEffect effect)
        {
            switch (effect.Type)
            {
                case FeatEffectType.Modifier:
                    character.ConstantModifiers.Add(new Modifier(source, effect.Value, ToEngine(effect.BonusType), effect.Targets));
                    break;
                case FeatEffectType.Proficiency:
                    character.Proficiencies.RaiseTo(effect.Key, effect.Rank);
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
