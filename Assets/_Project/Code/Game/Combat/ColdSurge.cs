using System;
using System.Linq;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;

namespace Crpg.Game.Combat
{
    /// <summary>
    /// 4c-2: Cold Surge, one of the Mark's favors. Once per fight (where the story allows it), when the marked hero's
    /// Strike or spell hits, the player is asked whether to let the cold surge: +1d6 void damage, and the Mark grows.
    /// Void damage harms only living creatures, so against undead (the Vigil's wardens) it does nothing, and the Mark
    /// says so. The fight's story glue decides where it's offered and what accepting costs.
    /// </summary>
    public sealed class ColdSurge
    {
        public static readonly DiceExpression Dice = new DiceExpression(1, 6);

        public ColdSurge(Combatant holder, Func<Combatant, Combatant, bool> ask)
        {
            Holder = holder ?? throw new ArgumentNullException(nameof(holder));
            Ask = ask ?? throw new ArgumentNullException(nameof(ask));
        }

        /// <summary>The one who carries the Mark (the main character).</summary>
        public Combatant Holder { get; }

        /// <summary>Asks the player (holder, target): surge? Called at most once a fight; false also means "not offered".</summary>
        public Func<Combatant, Combatant, bool> Ask { get; }

        /// <summary>Accepted: (holder, target, harmless). The story glue raises the Mark here.</summary>
        public event Action<Combatant, Combatant, bool> Surged;

        public bool Used { get; private set; }

        /// <summary>Void does nothing to undead and creatures with void healing.</summary>
        public static bool IsHarmless(Combatant target) => target.Creature.HarmedByVitality;

        /// <summary>
        /// A hit from <paramref name="actor"/> on <paramref name="target"/>: offers the surge once per fight. Returns the
        /// extra void damage part when accepted, else null.
        /// </summary>
        public DamagePart Offer(Combatant actor, Combatant target)
        {
            if (Used || actor != Holder || target == null || target == actor)
            {
                return null;
            }

            // Once per fight: offered once, whatever the answer.
            Used = true;
            if (!Ask(actor, target))
            {
                return null;
            }

            Surged?.Invoke(actor, target, IsHarmless(target));
            return new DamagePart(Dice, DamageTypes.Void);
        }

        /// <summary>Adds the surge to damage already rolled (a spell's), doubling it on a critical hit.</summary>
        public static DamageRollResult AddTo(DamageRollResult damage, DamagePart surge, IDiceRoller roller, bool critical)
        {
            var extra = new DamageRoll(new[] { surge }).Roll(roller, critical);
            var amounts = damage.Amounts.Concat(extra.Amounts).GroupBy(a => a.Type)
                .Select(g => new DamageAmount(g.Key, g.Sum(a => a.BeforeCritical), g.Sum(a => a.Amount))).ToList();
            return new DamageRollResult(amounts, damage.Rolls.Concat(extra.Rolls).ToList(), damage.Modifiers, damage.Critical) { NonMagical = damage.NonMagical };
        }
    }
}
