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

        /// <summary>
        /// Spirit Link: the target regains up to Value HP (no more than it's missing) and the caster loses as many; it
        /// ignores temporary HP and bonuses. Ends if the caster is at 0 HP.
        /// </summary>
        public static string SpiritTransfer(Encounter encounter, Combatant caster, Combatant target, CombatEffect link)
        {
            if (caster.Creature.HitPoints == 0)
            {
                CombatEffects.Remove(target, link);
                return "the link breaks";
            }

            var amount = System.Math.Min(link.Value, System.Math.Min(target.Creature.MaxHitPoints - target.Creature.HitPoints, caster.Creature.HitPoints));
            if (amount <= 0 || target == caster)
            {
                return "linked";
            }

            target.Creature.Heal(amount);
            caster.Creature.LoseHitPoints(amount);
            return $"linked: {amount} HP passes from {caster.Name}";
        }

        /// <summary>
        /// Jealous Hex: the condition for the target's highest attribute modifier. On a tie the creature would choose; we
        /// take the first in the order Strength, Dexterity, Constitution, then the mental attributes.
        /// </summary>
        public static string ConditionForHighestAttribute(Crpg.Rules.Creatures.Creature creature)
        {
            var order = new[]
            {
                (Crpg.Rules.Statistics.CoreAttribute.Strength, Crpg.Rules.Conditions.ConditionCatalog.Enfeebled),
                (Crpg.Rules.Statistics.CoreAttribute.Dexterity, Crpg.Rules.Conditions.ConditionCatalog.Clumsy),
                (Crpg.Rules.Statistics.CoreAttribute.Constitution, Crpg.Rules.Conditions.ConditionCatalog.Drained),
                (Crpg.Rules.Statistics.CoreAttribute.Intelligence, Crpg.Rules.Conditions.ConditionCatalog.Stupefied),
                (Crpg.Rules.Statistics.CoreAttribute.Wisdom, Crpg.Rules.Conditions.ConditionCatalog.Stupefied),
                (Crpg.Rules.Statistics.CoreAttribute.Charisma, Crpg.Rules.Conditions.ConditionCatalog.Stupefied),
            };
            var best = order[0];
            foreach (var pair in order)
            {
                if (creature.AttributeModifier(pair.Item1) > creature.AttributeModifier(best.Item1))
                {
                    best = pair;
                }
            }

            return best.Item2;
        }

        /// <summary>
        /// Extra HP from a healing vitality spell: Healer's Blessing on the target (once per casting), and Angelic Halo
        /// (double the rank of heal) for an ally within 15 feet of the halo's bearer.
        /// </summary>
        public static int ExtraHealing(Encounter encounter, Crpg.Data.SpellData spell, int rank, Combatant target)
        {
            var extra = 0;
            if (spell.Traits.Contains("trait.healing") && spell.Traits.Contains("trait.vitality"))
            {
                extra += target.Effects.Where(e => e.Kind == CombatEffectKind.HealingBonus).Select(e => e.Value).DefaultIfEmpty(0).Max();
            }

            if (spell.Id == HealSpellId)
            {
                var halo = encounter.Combatants.Any(c => !c.IsRemoved && !c.IsFoeOf(target) && c.Effects.Any(e => e.Kind == CombatEffectKind.HealingHalo && e.Source == c)
                    && CombatGeometry.Distance(c, target) <= HaloFeet + CombatGeometry.ToleranceFeet);
                extra += halo ? rank * 2 : 0;
            }

            return extra;
        }

        public const string HealSpellId = "spell.heal";
        public const float HaloFeet = 15f;

        /// <summary>At the start of a turn: actions lost to Command and similar effects.</summary>
        public static void StartOfTurn(Encounter encounter, Combatant actor)
        {
            foreach (var held in encounter.Combatants.Where(c => !c.IsRemoved).ToList())
            {
                foreach (var hex in held.Effects.Where(e => e.SaveToEnd != null && e.Source == actor && e.Dc > 0).ToList())
                {
                    var check = CombatEffects.Roll(encounter, held, held.Creature.GetStatistic(hex.SaveToEnd), hex.Dc, CombatEffects.SaveRoll);
                    var ended = check.Degree.IsSuccess();
                    if (ended)
                    {
                        CombatEffects.Remove(held, hex);
                    }

                    encounter.Log.Add($"{held.Name} fights off {hex.Name}: {CombatLog.DescribeCheck(check, "DC")} — " + (ended ? "it ends." : "it holds."));
                }
            }

            foreach (var linked in encounter.Combatants.ToList())
            {
                foreach (var link in linked.Effects.Where(e => e.Kind == CombatEffectKind.SpiritLink && e.Source == actor).ToList())
                {
                    var line = SpiritTransfer(encounter, actor, linked, link);
                    encounter.Log.Add($"{link.Name}: {linked.Name} — {line}.");
                }
            }

            foreach (var effect in actor.Effects.Where(e => e.Kind == CombatEffectKind.LoseActions).ToList())
            {
                actor.Creature.Turn.LoseActions(effect.Value);
                CombatEffects.Remove(actor, effect);
                encounter.Log.Add($"{actor.Name} spends {effect.Value} action(s) obeying {effect.Name}.");
            }
        }
    }
}
