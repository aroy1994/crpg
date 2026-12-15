using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Spells;
using Crpg.Rules.Damage;

namespace Crpg.Game.Combat.Reactions
{
    /// <summary>
    /// BB-7: spells cast as a reaction (Player Core). Which spells these are, and what sets each off, is in the spell's
    /// data (<see cref="SpellReactionData"/>); a caster has one reaction for each such spell it can cast right now.
    /// </summary>
    public static class SpellReactions
    {
        public static IEnumerable<IReaction> For(Combatant combatant)
        {
            if (combatant.Caster == null)
            {
                return Enumerable.Empty<IReaction>();
            }

            // One per spell: the first usable way to cast it (the lowest slot for a spontaneous caster).
            return combatant.Caster.CastOptions()
                .Where(o => o.Usable && o.Spell.Effect?.Reaction != null)
                .GroupBy(o => o.Spell.Id)
                .Select(g => (IReaction)new SpellReaction(g.First()));
        }
    }

    /// <summary>One reaction spell, ready to cast: it spends its slot or Focus Point when the trigger comes.</summary>
    public sealed class SpellReaction : IReaction
    {
        private readonly SpellCastOption _option;
        private readonly SpellReactionData _reaction;

        public SpellReaction(SpellCastOption option)
        {
            _option = option;
            _reaction = option.Spell.Effect.Reaction;
            Kinds = new[] { KindFor(_reaction.Trigger) };
        }

        public string Id => "reaction.spell:" + _option.Spell.Id;

        public string Name => _option.Spell.Name;

        public IReadOnlyCollection<ReactionTriggerKind> Kinds { get; }

        private static ReactionTriggerKind KindFor(string trigger)
        {
            switch (trigger)
            {
                case SpellReactionData.AllyDamaged:
                    return ReactionTriggerKind.Damage;
                case SpellReactionData.DamagedBy:
                    return ReactionTriggerKind.DamagedBy;
                default:
                    return ReactionTriggerKind.CriticalFailedSave;
            }
        }

        /// <summary>How much damage the reaction moves from the ally to the caster at this rank.</summary>
        public static int Redirected(SpellCastOption option)
        {
            return option.Spell.Effect.Reaction.RedirectDamage + SpellNumbers.For(option, 0).ValueIncrease;
        }

        public bool CanReact(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            var range = (_option.Spell.RangeFeet ?? 0) + CombatGeometry.SpaceFeet + CombatGeometry.ToleranceFeet;
            if (_reaction.Trigger == SpellReactionData.AllyDamaged)
            {
                var ally = trigger.Target;
                if (ally == null || ally == reactor || reactor.IsFoeOf(ally) || trigger.Damage == null || CombatGeometry.Distance(reactor, ally) > range)
                {
                    return false;
                }

                // Worth the slot only when it stops its full amount or keeps the ally standing, and never when taking
                // that damage would drop the caster.
                var incoming = trigger.Damage.Total;
                var moved = Redirected(_option);
                return incoming > 0 && reactor.Creature.HitPoints > moved && (incoming >= moved || incoming >= ally.Creature.HitPoints);
            }

            // The other triggers answer a foe: the reactor is the one it hurt or beat, and the foe is the spell's target.
            var foe = trigger.Actor;
            if (reactor != trigger.Target || foe == null || !reactor.IsFoeOf(foe) || foe.IsRemoved || CombatGeometry.Distance(reactor, foe) > range)
            {
                return false;
            }

            if (_reaction.Trigger == SpellReactionData.DamagedBy && _reaction.DamageTypes.Count > 0)
            {
                return trigger.Damage != null && trigger.Damage.Amounts.Any(a => a.Amount > 0 && _reaction.DamageTypes.Contains(a.Type));
            }

            return true;
        }

        public void React(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            encounter.Log.Float(reactor, Name);
            if (_reaction.Trigger != SpellReactionData.AllyDamaged)
            {
                SpellResolver.Cast(encounter, reactor, _option, 0, ActionTarget.For(trigger.Actor));
                return;
            }

            // The caster takes part of the ally's damage. It ignores the caster's resistances, weaknesses and
            // immunities, and nothing else the attack does carries over.
            reactor.Caster.Spend(_option);
            var ally = trigger.Target;
            var moved = System.Math.Min(Redirected(_option), trigger.Damage.Total);
            var left = moved;
            var amounts = new List<DamageAmount>();
            foreach (var amount in trigger.Damage.Amounts)
            {
                var cut = System.Math.Min(left, amount.Amount);
                left -= cut;
                amounts.Add(new DamageAmount(amount.Type, amount.BeforeCritical, amount.Amount - cut));
            }

            trigger.Damage = new DamageRollResult(amounts, trigger.Damage.Rolls, trigger.Damage.Modifiers, trigger.Damage.Critical) { NonMagical = trigger.Damage.NonMagical };
            reactor.Creature.TakeDamage(moved);
            encounter.Log.Add($"{reactor.Name} casts {Name}: {moved} of the damage to {ally.Name} falls on {reactor.Name} instead.");
        }
    }
}
