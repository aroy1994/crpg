using System.Linq;
using Crpg.Data;
using Crpg.Rules.Creatures;
using Crpg.Rules.Dice;

namespace Crpg.Game.Combat
{
    /// <summary>Turns content data (a character build or a creature stat block) into a combatant.</summary>
    public static class CombatantFactory
    {
        public const string HealersToolkitId = "item.healers-toolkit";

        public static Combatant FromBuild(BuiltCharacter built, ContentRegistry registry, int order)
        {
            var combatant = new Combatant(built.Build.Id, built.Character, CombatSide.Party, built.Weapons.Select(CombatWeapon.From), order)
            {
                Shield = built.Shield != null ? new CombatShield(built.Shield.Id, built.Shield.Name, built.Shield.AcBonus, built.Shield.Hardness, built.Shield.HitPoints, built.Shield.BreakThreshold) : null,
                HasHealersToolkit = built.HasGear(HealersToolkitId),
                PrecisionDiceVsOffGuard = SneakAttackDice(built.Character, registry),
            };

            foreach (var feat in built.Feats)
            {
                combatant.Feats.Add(feat);
            }

            foreach (var feature in built.Character.Features)
            {
                combatant.Features.Add(feature);
            }

            return combatant;
        }

        public static Combatant FromCreature(CreatureData data, string id, int order)
        {
            var creature = data.ToStatBlockCreature();
            var precision = data.Abilities.FirstOrDefault(a => a.PrecisionDiceVsOffGuard != null)?.PrecisionDiceVsOffGuard;
            return new Combatant(id, creature, CombatSide.Enemies, data.Strikes.Select(CombatWeapon.From), order)
            {
                PrecisionDiceVsOffGuard = precision != null ? DiceExpression.Parse(precision) : null,
            };
        }

        /// <summary>Sneak attack dice from any class feature that gives them, at the character's level.</summary>
        private static DiceExpression SneakAttackDice(Character character, ContentRegistry registry)
        {
            return character.Features
                .Select(id => registry.TryGet<ClassFeatureData>(id, out var feature) ? feature.PrecisionDiceAt(character.Level) : null)
                .FirstOrDefault(d => d != null);
        }
    }
}
