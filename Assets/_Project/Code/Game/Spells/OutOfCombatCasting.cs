using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Party;
using Crpg.Rules.Dice;
using Crpg.Rules.Spells;

namespace Crpg.Game.Spells
{
    /// <summary>
    /// Casting from the character sheet between fights. Only spells that help a party member (healing, temporary HP,
    /// removing conditions) can be quick-cast; range doesn't matter, since the party is gathered together.
    /// </summary>
    public static class OutOfCombatCasting
    {
        /// <summary>True for spells worth casting on a party member outside a fight.</summary>
        public static bool CanQuickCast(SpellCastOption option)
        {
            var effect = option.Spell.Effect;
            if (effect == null || option.Spell.CastActions.Count == 0 || effect.Target == SpellEffectData.Enemy)
            {
                return false;
            }

            return effect.Healing != null || effect.HealingBonus > 0 || effect.TempHp > 0 || effect.RemoveConditions.Count > 0;
        }

        /// <summary>The most actions that still aim at one creature (Heal's 2-action version rather than its 3-action burst).</summary>
        public static int BestActions(SpellCastOption option)
        {
            var single = option.Spell.CastActions.Where(a => SpellNumbers.For(option.Spell, option.Rank, a).Area == null).ToList();
            return single.Count > 0 ? single.Max() : option.Spell.CastActions.Min();
        }

        /// <summary>Why this caster can't cast it on that patient now, or null.</summary>
        public static string WhyNot(PartyMember caster, SpellCastOption option, PartyMember patient)
        {
            if (!CanQuickCast(option))
            {
                return $"{option.Spell.Name} can't be cast outside combat here.";
            }

            if (!option.Usable)
            {
                return option.Kind == SpellSourceKind.Focus ? "No Focus Points left." : "That slot is spent.";
            }

            if (caster.Character.IsDead || !caster.Character.CanAct)
            {
                return $"{caster.Name} can't cast right now.";
            }

            if (patient.Character.IsDead)
            {
                return $"{patient.Name} is dead.";
            }

            var effect = option.Spell.Effect;
            if (effect.Target == SpellEffectData.Self && patient != caster)
            {
                return $"{option.Spell.Name} only targets the caster.";
            }

            if (effect.ExcludeSelf && patient == caster)
            {
                return $"{option.Spell.Name} can't target the caster.";
            }

            // A heal spell that harms the living (Harm) does nothing useful to a living patient.
            if (effect.HealingHarms != null && (effect.HealingHarms == "undead") == patient.Character.HarmedByVitality)
            {
                return $"{option.Spell.Name} would hurt {patient.Name}.";
            }

            return null;
        }

        /// <summary>Casts the spell on the patient, spending the slot or Focus Point. Returns what happened, for the message line.</summary>
        public static string Cast(PartyMember caster, SpellCastOption option, PartyMember patient, IDiceRoller roller)
        {
            var whyNot = WhyNot(caster, option, patient);
            if (whyNot != null)
            {
                return whyNot;
            }

            var rank = caster.Spells.Spend(option);
            var actions = BestActions(option);
            var numbers = SpellNumbers.For(option.WithRank(rank), actions);
            var effect = option.Spell.Effect;
            var parts = new List<string>();
            if (numbers.Healing != null || numbers.HealingBonus > 0)
            {
                var potency = caster.Character.Features.Contains(SpellResolver.SorcerousPotencyFeature)
                    ? SorcerousPotency.Bonus(rank, option.Kind == SpellSourceKind.SpontaneousSlot || option.Kind == SpellSourceKind.PreparedSlot)
                    : 0;
                var rolled = (SpellResolver.HealingDice(numbers.Healing, caster.SpellRulesFor(option.Spell.Id))?.Roll(roller).Total ?? 0) + numbers.HealingBonus + potency;
                var healed = patient.Character.Heal(rolled);
                parts.Add($"restores {healed} HP");
            }

            if (numbers.TempHp > 0)
            {
                patient.Character.GainTemporaryHitPoints(numbers.TempHp);
                parts.Add($"grants {numbers.TempHp} temporary HP");
            }

            foreach (var condition in effect.RemoveConditions.Where(c => patient.Character.Conditions.IsAffectedBy(c)))
            {
                patient.Character.Conditions.Remove(condition);
                parts.Add($"removes {condition.Replace("condition.", string.Empty)}");
            }

            var heightened = option.IsHeightened ? $" (rank {rank})" : string.Empty;
            var target = patient == caster ? "themselves" : patient.Name;
            return $"{caster.Name} casts {option.Spell.Name}{heightened} on {target}: {(parts.Count > 0 ? string.Join(", ", parts) : "no effect")}.";
        }

        /// <summary>Spends 10 minutes to regain 1 Focus Point. Returns the message line.</summary>
        public static string Refocus(PartyState party, PartyMember member)
        {
            var focus = member.Spells.Focus;
            if (focus == null || !focus.HasPool)
            {
                return $"{member.Name} has no focus pool.";
            }

            if (!focus.Refocus())
            {
                return $"{member.Name}'s focus pool is already full.";
            }

            party.Clock.Advance(FocusPool.RefocusMinutes);
            return $"{member.Name} refocuses for {FocusPool.RefocusMinutes} minutes: {focus.Current}/{focus.Max} Focus Points.";
        }
    }
}
