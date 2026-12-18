using Crpg.Game.Combat.Actions;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;

namespace Crpg.Game.Combat
{
    /// <summary>
    /// HH-3: the ranger's Hunt Prey and hunter's edge (Player Core, checked on AoN). One prey at a time. Against it:
    /// no penalty in the second range increment; flurry lowers the multiple attack penalty to −3/−6 (agile −2/−4);
    /// precision adds 1d8 precision damage to the first hit each round (2d8 at 11th, 3d8 at 19th); outwit gives +1
    /// circumstance to AC against the prey's attacks. Masterful Hunter (17th) improvements come with later releases.
    /// </summary>
    public static class HuntPrey
    {
        public const string FeatureId = "feature.ranger.hunt-prey";
        public const string Flurry = "subclass.ranger.flurry";
        public const string Precision = "subclass.ranger.precision";
        public const string Outwit = "subclass.ranger.outwit";

        public static bool IsPrey(Combatant hunter, Combatant target) => hunter?.Prey != null && hunter.Prey == target && !target.IsRemoved;

        /// <summary>Flurry: the multiple attack penalty against the prey.</summary>
        public static Modifier AdjustPenalty(Combatant actor, Combatant target, Modifier penalty, bool agile)
        {
            if (penalty == null || penalty.Value == 0 || actor.HuntersEdge != Flurry || !IsPrey(actor, target))
            {
                return penalty;
            }

            var later = actor.Creature.Turn.AttacksThisTurn >= 2;
            var value = agile ? (later ? -4 : -2) : (later ? -6 : -3);
            return new Modifier("multiple attack penalty (flurry)", value, penalty.Type);
        }

        /// <summary>Hunt Prey: the second range increment carries no penalty against the prey.</summary>
        public static bool IgnoresRangePenalty(Combatant actor, Combatant target, int increment) => increment == 2 && IsPrey(actor, target);

        /// <summary>Outwit: +1 circumstance AC when the prey attacks the ranger.</summary>
        public static Modifier OutwitArmorClass(Combatant attacker, Combatant defender) =>
            defender.HuntersEdge == Outwit && IsPrey(defender, attacker) ? new Modifier("outwit", 1, ModifierType.Circumstance) : null;

        /// <summary>Precision: the precision dice for this hit, or null (once a round).</summary>
        public static DiceExpression PrecisionDice(Encounter encounter, Combatant actor, Combatant foe)
        {
            if (actor.HuntersEdge != Precision || !IsPrey(actor, foe) || actor.PreyPrecisionRound == encounter.Round)
            {
                return null;
            }

            var level = actor.Creature.Level;
            return new DiceExpression(level >= 19 ? 3 : level >= 11 ? 2 : 1, 8);
        }
    }

    /// <summary>Hunt Prey (1 action, concentrate): mark one foe as your prey, ending any earlier prey.</summary>
    public sealed class RangerHuntPreyAction : ICombatAction
    {
        public string Id => "action.hunt-prey";

        public string Name => "Hunt Prey";

        public ActionTargetKind TargetKind => ActionTargetKind.Enemy;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (target.Creature == null || !target.Creature.IsFoeOf(actor) || target.Creature.IsRemoved)
            {
                return "Choose a foe.";
            }

            return HuntPrey.IsPrey(actor, target.Creature) ? "It's already your prey." : null;
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            actor.Prey = target.Creature;
            var summary = $"{actor.Name} hunts {target.Creature.Name}.";
            encounter.Log.Add(summary);
            encounter.Log.Float(target.Creature, "Hunted");
            return new ActionOutcome(summary);
        }
    }
}
