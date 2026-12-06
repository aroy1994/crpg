using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Spells;

namespace Crpg.Game.Combat
{
    /// <summary>
    /// The parts of creature abilities that run on their own (Monster Core): auras on creatures that start their turn
    /// in them or walk into them, Sloth's rolled actions, and effects when a creature drops (Bursting Death).
    /// </summary>
    public static class CreatureHooks
    {
        /// <summary>Most actions a creature can roll for (Sloth: "to a maximum of 3").</summary>
        public const int MaxRolledActions = 3;

        public static void StartOfTurn(Encounter encounter, Combatant actor)
        {
            SpellWards.StartOfTurn(encounter, actor);
            Spells.SpellZones.StartOfTurn(encounter, actor);
            var dice = actor.Abilities?.ActionsPerTurn;
            if (dice != null)
            {
                var rolled = Math.Min(MaxRolledActions, dice.Roll(encounter.Roller).Total);
                actor.Creature.Turn.LoseActions(MaxRolledActions - rolled);
                encounter.Log.Add($"{actor.Name} can manage only {actor.Creature.Turn.ActionsRemaining} action(s) this turn.", $"Rolled {rolled} on {dice}.");
            }

            foreach (var (source, ability) in AurasAround(encounter, actor))
            {
                ApplyAura(encounter, source, ability, actor);
            }

            Remember(encounter, actor);
        }

        /// <summary>After any action: creatures that walked into an aura, and creatures that dropped with a death effect.</summary>
        public static void AfterAction(Encounter encounter, Combatant actor)
        {
            if (!actor.IsRemoved)
            {
                var before = Inside(encounter, actor);
                foreach (var (source, ability) in AurasAround(encounter, actor).Where(a => !before.Contains((a.Source, a.Ability))))
                {
                    ApplyAura(encounter, source, ability, actor);
                }

                Remember(encounter, actor);
            }

            foreach (var fallen in encounter.Combatants.Where(c => c.Abilities != null && !c.Abilities.DeathTriggered && c.Creature.HitPoints == 0).ToList())
            {
                fallen.Abilities.DeathTriggered = true;
                foreach (var ability in fallen.StatBlock.Abilities.Where(a => a.OnDeath != null))
                {
                    var spell = CreatureAbilities.AsSpell(fallen.StatBlock, ability);
                    var option = new SpellCastOption(SpellSourceKind.Ability, spell, spell.Rank) { Dc = ability.OnDeath.Dc, Source = ability };
                    var numbers = SpellNumbers.For(option, 1);
                    var area = SpellResolver.AreaFor(fallen, numbers, fallen.Position);
                    var victims = encounter.Combatants.Where(c => c != fallen && !c.IsRemoved && (area == null || area.Contains(c.Position))).ToList();
                    SpellResolver.Affect(encounter, fallen, option, victims, $"{fallen.Name}: {ability.Name}!");
                }
            }
        }

        /// <summary>Active auras whose area covers this creature (not its own, and only ones its effect would touch).</summary>
        private static IEnumerable<(Combatant Source, AbilityData Ability)> AurasAround(Encounter encounter, Combatant creature)
        {
            foreach (var source in encounter.Combatants.Where(c => c != creature && c.Abilities != null && !c.IsRemoved))
            {
                foreach (var ability in source.Abilities.Auras.Where(source.Abilities.AuraActive))
                {
                    var effect = ability.Aura.Save?.Effect;
                    if (CombatGeometry.Distance(source, creature) <= ability.Aura.RadiusFeet + CombatGeometry.ToleranceFeet
                        && (effect == null || SpellResolver.Fits(effect, source, creature, area: true)))
                    {
                        yield return (source, ability);
                    }
                }
            }
        }

        private static void ApplyAura(Encounter encounter, Combatant source, AbilityData ability, Combatant target)
        {
            var save = ability.Aura.Save;
            var key = (source, ability, target);
            if (save == null || target.IsRemoved || encounter.AuraImmunity.Contains(key))
            {
                return;
            }

            if (ability.Aura.ImmuneAfterSave)
            {
                // The aura's save makes the creature immune to it for a minute, about the length of a fight.
                encounter.AuraImmunity.Add(key);
            }

            var spell = CreatureAbilities.AsSpell(source.StatBlock, ability);
            var option = new SpellCastOption(SpellSourceKind.Ability, spell, spell.Rank) { Dc = save.Dc, Source = ability };
            SpellResolver.Affect(encounter, source, option, new[] { target }, $"{target.Name} is caught in {source.Name}'s {ability.Name}.");
        }

        private static ISet<(Combatant Source, AbilityData Ability)> Inside(Encounter encounter, Combatant creature)
        {
            return encounter.AurasInside.TryGetValue(creature, out var set) ? set : new HashSet<(Combatant, AbilityData)>();
        }

        private static void Remember(Encounter encounter, Combatant creature)
        {
            encounter.AurasInside[creature] = new HashSet<(Combatant, AbilityData)>(AurasAround(encounter, creature));
        }
    }
}
