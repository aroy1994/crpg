using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Modifiers;

namespace Crpg.Game.Combat
{
    public enum CombatEffectKind
    {
        /// <summary>The owner is off-guard (−2 circumstance AC) to the source's attacks.</summary>
        OffGuardToSource,

        /// <summary>The owner is off-guard (−2 circumstance AC) to everyone (Snagging Strike).</summary>
        OffGuard,

        /// <summary>The owner's attack rolls against the source take a penalty (Overextending Feint).</summary>
        AttackPenaltyAgainstSource,

        /// <summary>The owner gets a bonus (or penalty) to AC against everyone (Dueling Parry).</summary>
        ArmorClass,

        /// <summary>The owner gets a bonus (or penalty) to Perception and Reflex (Distracting Feint).</summary>
        PerceptionAndReflex,

        /// <summary>A status penalty of Value feet to the owner's Speed (frost vial, glue bomb); only the largest counts.</summary>
        SpeedPenalty,

        /// <summary>Holds a condition on the owner; when the effect ends, so does the condition (ghost charge: enfeebled).</summary>
        Condition,

        /// <summary>Holds a bonus or penalty (<see cref="CombatEffect.Bonus"/>) on the owner's statistics while it lasts (a spell).</summary>
        Modifier,

        /// <summary>A status bonus of Value feet to the owner's Speed (a spell); only the largest counts.</summary>
        SpeedBonus,
    }

    /// <summary>
    /// A short-lived effect one combatant put on another (or itself): "off-guard to my melee attacks until the end of my
    /// next turn". It runs on someone's turns (the clock) and ends at the start or end of that creature's turn after a
    /// set number of turns, or after one attack if it's "the next attack".
    /// </summary>
    public sealed class CombatEffect
    {
        public CombatEffect(string name, CombatEffectKind kind, Combatant source, int value = 0)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Kind = kind;
            Source = source;
            Value = value;
        }

        public string Name { get; }

        public CombatEffectKind Kind { get; }

        public Combatant Source { get; }

        public int Value { get; }

        /// <summary>Only against melee attacks (Feint).</summary>
        public bool MeleeOnly { get; set; }

        /// <summary>Used up by the next attack it applies to.</summary>
        public bool NextAttackOnly { get; set; }

        /// <summary>For <see cref="CombatEffectKind.Condition"/>: the condition it holds.</summary>
        public string ConditionId { get; set; }

        /// <summary>For <see cref="CombatEffectKind.Modifier"/>: the bonus or penalty.</summary>
        public Modifier Bonus { get; set; }

        /// <summary>For a grabbed or restrained hold: the DC to Escape it, if not the holder's Athletics or spell DC.</summary>
        public int? EscapeDc { get; set; }

        /// <summary>The spell that made it (sustaining the spell keeps it going).</summary>
        public string SpellId { get; set; }

        /// <summary>Extra condition that must still hold (Snagging Strike: still within reach of the free hand).</summary>
        public Func<Combatant, bool> StillApplies { get; set; }

        /// <summary>Whose turns count down this effect.</summary>
        public Combatant Clock { get; private set; }

        /// <summary>True: ends at the start of a clock turn; false: at the end of one.</summary>
        public bool EndsAtStart { get; private set; }

        /// <summary>Clock turn boundaries still to pass before it ends.</summary>
        public int TurnsLeft { get; private set; }

        /// <summary>
        /// Ends at the end of <paramref name="who"/>'s current turn (<paramref name="next"/> false) or next turn. If it's
        /// not their turn now, "current" means the end of their next one.
        /// </summary>
        public CombatEffect UntilEndOfTurn(Encounter encounter, Combatant who, bool next)
        {
            Clock = who;
            EndsAtStart = false;
            TurnsLeft = next && encounter.Active == who ? 2 : 1;
            return this;
        }

        /// <summary>Rounds in a minute (6 seconds a round).</summary>
        public const int RoundsPerMinute = 10;

        /// <summary>Lasts this many of <paramref name="who"/>'s turns, ending at the end of the last.</summary>
        public CombatEffect ForRounds(Combatant who, int rounds)
        {
            Clock = who;
            EndsAtStart = false;
            TurnsLeft = rounds;
            return this;
        }

        /// <summary>Ends when <paramref name="who"/>'s next turn starts.</summary>
        public CombatEffect UntilStartOfNextTurn(Combatant who)
        {
            Clock = who;
            EndsAtStart = true;
            TurnsLeft = 1;
            return this;
        }

        /// <summary>Sustaining a spell: the effect now lasts until the end of the clock's next turn (not stacking past that).</summary>
        public void Sustain(Encounter encounter)
        {
            EndsAtStart = false;
            TurnsLeft = Math.Max(TurnsLeft, encounter.Active == Clock ? 2 : 1);
        }

        /// <summary>Counts one turn boundary of the clock; true when the effect is over.</summary>
        internal bool Tick(Combatant turnOf, bool atStart)
        {
            if (turnOf != Clock || atStart != EndsAtStart)
            {
                return false;
            }

            TurnsLeft--;
            return TurnsLeft <= 0;
        }

        internal bool Holds(Combatant owner) => StillApplies == null || StillApplies(owner);
    }

    /// <summary>Reading the effects on combatants for attacks and checks.</summary>
    public static class CombatEffects
    {
        public const int OffGuardPenalty = -2;

        /// <summary>Effects on <paramref name="owner"/> that make it off-guard to this attacker's attack.</summary>
        public static IEnumerable<CombatEffect> OffGuardTo(Combatant owner, Combatant attacker, bool melee)
        {
            return owner.Effects.Where(e => (e.Kind == CombatEffectKind.OffGuard || (e.Kind == CombatEffectKind.OffGuardToSource && e.Source == attacker)) && (melee || !e.MeleeOnly) && e.Holds(owner));
        }

        /// <summary>AC modifiers for an attack by <paramref name="attacker"/> against <paramref name="target"/>.</summary>
        public static IEnumerable<Modifier> ArmorClassModifiers(Combatant target, Combatant attacker, bool melee)
        {
            var offGuard = OffGuardTo(target, attacker, melee).FirstOrDefault();
            if (offGuard != null)
            {
                yield return new Modifier($"off-guard ({offGuard.Name})", OffGuardPenalty, ModifierType.Circumstance);
            }

            foreach (var effect in target.Effects.Where(e => e.Kind == CombatEffectKind.ArmorClass && e.Holds(target)))
            {
                yield return new Modifier(effect.Name, effect.Value, ModifierType.Circumstance);
            }
        }

        /// <summary>Attack roll modifiers for <paramref name="attacker"/>'s attack on <paramref name="target"/>.</summary>
        public static IEnumerable<Modifier> AttackModifiers(Combatant attacker, Combatant target)
        {
            return attacker.Effects
                .Where(e => e.Kind == CombatEffectKind.AttackPenaltyAgainstSource && e.Source == target && e.Holds(attacker))
                .Select(e => new Modifier(e.Name, e.Value, ModifierType.Circumstance));
        }

        /// <summary>Modifiers to a statistic (Perception, Reflex) from effects on the owner.</summary>
        public static IEnumerable<Modifier> StatisticModifiers(Combatant owner, string statistic)
        {
            if (statistic != Rules.Statistics.StandardStatistics.Perception && statistic != Rules.Statistics.StandardStatistics.Reflex)
            {
                return Enumerable.Empty<Modifier>();
            }

            return owner.Effects
                .Where(e => e.Kind == CombatEffectKind.PerceptionAndReflex && e.Holds(owner))
                .Select(e => new Modifier(e.Name, e.Value, ModifierType.Circumstance));
        }

        /// <summary>After an attack: "next attack" effects that applied to it are used up.</summary>
        public static void UseUpAfterAttack(Combatant attacker, Combatant target, bool melee)
        {
            target.Effects.RemoveAll(e => e.NextAttackOnly && e.Kind == CombatEffectKind.OffGuardToSource && e.Source == attacker && (melee || !e.MeleeOnly));
            attacker.Effects.RemoveAll(e => e.NextAttackOnly && e.Kind == CombatEffectKind.AttackPenaltyAgainstSource && e.Source == target);
        }

        /// <summary>Counts down every combatant's effects at a turn boundary.</summary>
        public static void Tick(IEnumerable<Combatant> combatants, Combatant turnOf, bool atStart)
        {
            foreach (var combatant in combatants)
            {
                var ended = combatant.Effects.Where(e => e.Tick(turnOf, atStart)).ToList();
                foreach (var effect in ended)
                {
                    combatant.Effects.Remove(effect);
                    End(combatant, effect);
                }

                Refresh(combatant);
            }
        }

        /// <summary>Starts an effect's side (a condition) and updates the owner's Speed.</summary>
        public static void Begin(Combatant owner, CombatEffect effect)
        {
            if (effect.Kind == CombatEffectKind.Condition && effect.ConditionId != null && owner.Creature.Conditions.ValueOf(effect.ConditionId) < Math.Max(1, effect.Value))
            {
                owner.Creature.Conditions.SetValue(effect.ConditionId, Math.Max(1, effect.Value));
            }

            if (effect.Kind == CombatEffectKind.Modifier && effect.Bonus != null)
            {
                owner.Creature.ConstantModifiers.Add(effect.Bonus);
            }

            Refresh(owner);
        }

        /// <summary>The status Speed penalty is the largest from the effects that still hold.</summary>
        public static void Refresh(Combatant owner)
        {
            owner.Creature.StatusSpeedPenalty = owner.Effects.Where(e => e.Kind == CombatEffectKind.SpeedPenalty && e.Holds(owner)).Select(e => e.Value).DefaultIfEmpty(0).Max();

            // Status bonuses to Speed don't stack: a spell's counts only if it beats an elixir's.
            var spellSpeed = owner.Effects.Where(e => e.Kind == CombatEffectKind.SpeedBonus && e.Holds(owner)).Select(e => e.Value).DefaultIfEmpty(0).Max();
            owner.Creature.StatusSpeedBonus = Math.Max(owner.Buffs?.SpeedBonus ?? 0, spellSpeed);
        }

        /// <summary>Ends one effect early (a sustained spell lapses, a spell is dismissed).</summary>
        public static void Remove(Combatant owner, CombatEffect effect)
        {
            if (owner.Effects.Remove(effect))
            {
                End(owner, effect);
                Refresh(owner);
            }
        }

        private static void End(Combatant owner, CombatEffect effect)
        {
            if (effect.Kind == CombatEffectKind.Modifier && effect.Bonus != null)
            {
                owner.Creature.ConstantModifiers.Remove(effect.Bonus);
            }

            // Only take the condition away if no other effect still holds it.
            if (effect.Kind == CombatEffectKind.Condition && effect.ConditionId != null && !owner.Effects.Any(e => e.ConditionId == effect.ConditionId))
            {
                owner.Creature.Conditions.Remove(effect.ConditionId);
            }
        }
    }
}
