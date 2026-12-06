using System.Collections.Generic;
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
            combatant.HeldWeaponIds = DefaultHeld(combatant);
            var caster = new Crpg.Game.Spells.Spellcaster(built, registry);
            if (caster.IsCaster || caster.Focus.HasPool)
            {
                caster.CarryOver(null);
                combatant.Caster = caster;
            }

            combatant.Pack = new CombatPack(built.Gear.OfType<ConsumableData>().GroupBy(g => g.Id).Select(g => (g.First(), g.Count())));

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

        /// <summary>
        /// Without an inventory to ask (a bare build), the first weapon is in hand, and a second one-handed melee weapon
        /// goes in the other hand when the first is one-handed melee too and there's no shield.
        /// </summary>
        private static IList<string> DefaultHeld(Combatant combatant)
        {
            var held = new List<string>();
            var first = combatant.Weapons.FirstOrDefault();
            if (first == null)
            {
                return held;
            }

            held.Add(first.Id);
            var second = combatant.Weapons.Skip(1).FirstOrDefault();
            if (combatant.Shield == null && first.Hands == 1 && !first.IsRanged && second != null && second.Hands == 1 && !second.IsRanged)
            {
                held.Add(second.Id);
            }

            return held;
        }

        public static Combatant FromCreature(CreatureData data, string id, int order) => FromCreature(data, id, order, CombatSide.Enemies);

        /// <summary>A creature from its stat block, on the given side (B-1: allies use stat blocks too).</summary>
        public static Combatant FromCreature(CreatureData data, string id, int order, CombatSide side)
        {
            var creature = data.ToStatBlockCreature();
            var precision = data.Abilities.FirstOrDefault(a => a.PrecisionDiceVsOffGuard != null)?.PrecisionDiceVsOffGuard;
            return new Combatant(id, creature, side, data.Strikes.Select(CombatWeapon.From), order)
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
