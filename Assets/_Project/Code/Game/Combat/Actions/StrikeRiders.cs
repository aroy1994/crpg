using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Checks;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;

namespace Crpg.Game.Combat.Actions
{
    /// <summary>
    /// What a stat-block Strike does beyond its own damage (Monster Core): another damage type in the same hit
    /// ("plus 1d4 acid"), persistent damage, splash, a critical-only rider (Vicious Criticals), and conditions on a hit
    /// (a web's immobilized, held until the target Escapes).
    /// </summary>
    public static class StrikeRiders
    {
        /// <summary>Extra dice that are part of the hit itself (doubled on a critical like the rest).</summary>
        public static IEnumerable<DamagePart> ExtraParts(CombatWeapon weapon)
        {
            var strike = weapon.Strike;
            if (strike == null)
            {
                return Enumerable.Empty<DamagePart>();
            }

            return strike.ExtraDamage
                .Where(e => !e.Persistent && !e.Splash && !e.CriticalOnly)
                .Select(e => new DamagePart(DiceExpression.Parse(e.Damage), e.DamageType));
        }

        /// <summary>
        /// Phantom Touch: a Strike that may deal another damage type uses whichever one the target resists least (or is
        /// weakest to).
        /// </summary>
        public static DamageRollResult WithBestDamageType(DamageRollResult damage, CombatWeapon weapon, Combatant target)
        {
            if (weapon.AlternateDamageTypes.Count == 0)
            {
                return damage;
            }

            var own = weapon.Profile.DamageType;
            var defenses = target.Creature.Defenses;
            int Score(string type) => defenses.IsImmuneTo(type) ? -1000 : defenses.WeaknessTo(type) - defenses.ResistanceTo(type, damage.NonMagical);
            var best = weapon.AlternateDamageTypes.Concat(new[] { own }).OrderByDescending(Score).First();
            if (best == own)
            {
                return damage;
            }

            var amounts = damage.Amounts.Select(a => a.Type == own ? new DamageAmount(best, a.BeforeCritical, a.Amount) : a).ToList();
            return new DamageRollResult(amounts, damage.Rolls, damage.Modifiers, damage.Critical) { NonMagical = damage.NonMagical };
        }

        /// <summary>After a Strike: persistent and splash damage, and on-hit conditions. Returns lines for the log.</summary>
        public static IEnumerable<string> AfterStrike(Encounter encounter, Combatant actor, CombatWeapon weapon, Combatant target, DegreeOfSuccess degree)
        {
            var strike = weapon.Strike;
            if (strike == null || !degree.IsSuccess() || target.IsRemoved)
            {
                yield break;
            }

            var critical = degree == DegreeOfSuccess.CriticalSuccess;
            foreach (var extra in strike.ExtraDamage.Where(e => e.Persistent && (!e.CriticalOnly || critical)))
            {
                // Persistent damage from a Strike is doubled on a critical hit, unless it's a critical-only rider.
                var dice = DiceExpression.Parse(extra.Damage);
                if (critical && !extra.CriticalOnly)
                {
                    dice = new DiceExpression(dice.Count * 2, dice.Sides, dice.Modifier * 2);
                }

                if (!target.Creature.Defenses.IsImmuneTo(extra.DamageType))
                {
                    target.Creature.Conditions.AddPersistentDamage(dice, extra.DamageType);
                    yield return $"{target.Name} takes {dice} persistent {extra.DamageType} damage.";
                }
            }

            foreach (var extra in strike.ExtraDamage.Where(e => e.CriticalOnly && !e.Persistent && critical))
            {
                var taken = target.Creature.TakeDamage(DamageRollResult.Flat(DiceExpression.Parse(extra.Damage).Roll(encounter.Roller).Total, extra.DamageType));
                yield return $"{target.Name} takes {taken.Amount} extra {extra.DamageType} damage (critical).";
            }

            foreach (var splash in strike.ExtraDamage.Where(e => e.Splash))
            {
                var amount = DiceExpression.Parse(splash.Damage).Roll(encounter.Roller).Total;
                foreach (var near in encounter.Combatants.Where(c => !c.IsRemoved && c != actor && (c == target || CombatGeometry.Distance(c, target) <= 5f + CombatGeometry.ToleranceFeet)).ToList())
                {
                    var taken = near.Creature.TakeDamage(DamageRollResult.Flat(amount, splash.DamageType));
                    yield return $"{near.Name} takes {taken.Amount} {splash.DamageType} splash damage.";
                }
            }

            if (strike.OnHit != null && !target.IsRemoved)
            {
                foreach (var condition in strike.OnHit.Conditions)
                {
                    if (target.Creature.Defenses.IsImmuneToCondition(condition.Id))
                    {
                        yield return $"{target.Name} is immune to {condition.Id.Replace("condition.", string.Empty)}.";
                        continue;
                    }

                    if (strike.OnHit.EscapeDc > 0)
                    {
                        var hold = new CombatEffect(strike.Name, CombatEffectKind.Condition, actor) { ConditionId = condition.Id, EscapeDc = strike.OnHit.EscapeDc };
                        encounter.AddEffect(target, hold);
                        yield return $"{target.Name} is {condition.Id.Replace("condition.", string.Empty)} by the {strike.Name} (Escape DC {strike.OnHit.EscapeDc}).";
                    }
                    else
                    {
                        target.Creature.Conditions.Add(condition.Id, condition.Value > 0 ? condition.Value : 1);
                        yield return $"{target.Name} is {condition.Id.Replace("condition.", string.Empty)}{(condition.Value > 0 ? " " + condition.Value : string.Empty)}.";
                    }
                }
            }
        }
    }
}
