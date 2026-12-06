using System.Linq;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Spells;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Combat
{
    /// <summary>
    /// Spell effects that react to what creatures do: Sanctuary's Will save before an attack, effects that end when
    /// their owner turns hostile (Invisibility, Sanctuary), fascinated breaking on hostility, and Command's lost actions.
    /// </summary>
    public static class SpellWards
    {
        /// <summary>An attack, or anything aimed at a foe, or a harmful spell: what ends Invisibility and fascinated.</summary>
        public static bool IsHostile(ICombatAction action, Combatant actor, ActionTarget target)
        {
            if (ActionTraits.IsAttack(action))
            {
                return true;
            }

            if (target.Creature != null && target.Creature != actor && actor.IsFoeOf(target.Creature))
            {
                return true;
            }

            if (action is CastSpellAction cast && cast.Spell.Effect is var effect && effect != null)
            {
                return effect.Damage.Count > 0 || effect.Affliction != null || effect.Persistent != null
                    || effect.Outcomes.Any(o => o.On.Contains("failure") || o.On.Contains("criticalFailure"));
            }

            return false;
        }

        /// <summary>
        /// Sanctuary (Player Core): a creature attacking the warded target attempts a Will save each time. Critical
        /// success ends the spell; success lets it attack the target this turn; failure wastes the action and bars attacks
        /// on the target this turn; critical failure bars them for the rest of the spell. Returns the summary when the
        /// action is wasted, or null to go ahead.
        /// </summary>
        public static string SanctuaryStops(Encounter encounter, ICombatAction action, Combatant actor, Combatant foe)
        {
            if (foe == null || foe == actor || !ActionTraits.IsAttack(action))
            {
                return null;
            }

            var ward = foe.Effects.FirstOrDefault(e => e.Kind == CombatEffectKind.Sanctuary);
            if (ward == null)
            {
                return null;
            }

            if (ward.Rulings.TryGetValue(actor, out var ruling))
            {
                if (ruling.Round == -1 || (ruling.Round == encounter.Round && !ruling.Allowed))
                {
                    return $"{actor.Name} can't bring itself to attack {foe.Name} ({ward.Name}).";
                }

                if (ruling.Round == encounter.Round && ruling.Allowed)
                {
                    return null;
                }
            }

            var will = actor.Creature.GetStatistic(StandardStatistics.Will, CombatEffects.StatisticModifiers(actor, StandardStatistics.Will));
            var save = CombatEffects.Roll(encounter, actor, will, ward.Dc, CombatEffects.SaveRoll);
            var detail = $"Will save {CombatLog.DescribeCheck(save, "spell DC")}";
            switch (save.Degree)
            {
                case DegreeOfSuccess.CriticalSuccess:
                    CombatEffects.Remove(foe, ward);
                    encounter.Log.Add($"{actor.Name} shrugs off {foe.Name}'s {ward.Name}; it ends.", detail);
                    return null;
                case DegreeOfSuccess.Success:
                    ward.Rulings[actor] = (encounter.Round, true);
                    encounter.Log.Add($"{actor.Name} pushes past {foe.Name}'s {ward.Name} this turn.", detail);
                    return null;
                case DegreeOfSuccess.Failure:
                    ward.Rulings[actor] = (encounter.Round, false);
                    break;
                default:
                    ward.Rulings[actor] = (-1, false);
                    break;
            }

            encounter.Log.Add($"{actor.Name} is turned aside by {foe.Name}'s {ward.Name}.", detail);
            return $"{actor.Name} can't bring itself to attack {foe.Name} ({ward.Name}).";
        }

        /// <summary>After a hostile action: the actor's own "until you turn hostile" effects end, and its foes stop being fascinated.</summary>
        public static void AfterHostile(Encounter encounter, ICombatAction action, Combatant actor, ActionTarget target)
        {
            if (!IsHostile(action, actor, target))
            {
                return;
            }

            foreach (var effect in actor.Effects.Where(e => e.EndsOnHostileAction).ToList())
            {
                CombatEffects.Remove(actor, effect);
                encounter.Log.Add($"{actor.Name}'s {effect.Name} ends.");
            }

            foreach (var foe in encounter.Combatants.Where(c => actor.IsFoeOf(c) && c.Creature.Conditions.Has(ConditionCatalog.Fascinated)).ToList())
            {
                foreach (var hold in foe.Effects.Where(e => e.ConditionId == ConditionCatalog.Fascinated).ToList())
                {
                    CombatEffects.Remove(foe, hold);
                }

                foe.Creature.Conditions.Remove(ConditionCatalog.Fascinated);
                encounter.Log.Add($"{foe.Name} is no longer fascinated.");
            }
        }

        /// <summary>At the start of a turn: actions lost to Command and similar effects.</summary>
        public static void StartOfTurn(Encounter encounter, Combatant actor)
        {
            foreach (var effect in actor.Effects.Where(e => e.Kind == CombatEffectKind.LoseActions).ToList())
            {
                actor.Creature.Turn.LoseActions(effect.Value);
                CombatEffects.Remove(actor, effect);
                encounter.Log.Add($"{actor.Name} spends {effect.Value} action(s) obeying {effect.Name}.");
            }
        }
    }
}
