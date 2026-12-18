using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Combat.Actions
{
    /// <summary>
    /// Demoralize (Player Core): 1 action, a creature within 30 feet. Intimidation against its Will DC; critical
    /// success frightened 2, success frightened 1. Whatever the result, the target can't be Demoralized by you again
    /// this fight (the rule says 10 minutes). Languages aren't modeled, so there's no penalty for not sharing one.
    /// </summary>
    public sealed class DemoralizeAction : ICombatAction
    {
        public const string IntimidationSkill = "skill.intimidation";
        public const float RangeFeet = 30f;

        public string Id => "action.demoralize";

        public string Name => "Demoralize";

        public ActionTargetKind TargetKind => ActionTargetKind.Enemy;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            return WhyNot(actor, target.Creature, RangeFeet);
        }

        public static string WhyNot(Combatant actor, Combatant foe, float range)
        {
            if (foe == null || !actor.IsFoeOf(foe) || foe.IsRemoved)
            {
                return "Pick an enemy.";
            }

            if (foe.DemoralizedBy.Contains(actor.Id))
            {
                return $"{foe.Name} has already shrugged off {actor.Name}'s threats.";
            }

            return CombatGeometry.Distance(actor, foe) <= range + CombatGeometry.ToleranceFeet ? null : $"Too far (within {range} ft).";
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            return Attempt(encounter, actor, target.Creature, null, Name);
        }

        /// <summary>Rolls Demoralize (also used by You're Next, with its +2 circumstance bonus).</summary>
        public static ActionOutcome Attempt(Encounter encounter, Combatant actor, Combatant foe, IEnumerable<Modifier> extra, string name)
        {
            var dc = foe.Creature.GetStatistic(StandardStatistics.Will).Dc;
            var check = CombatEffects.Roll(encounter, actor, actor.Creature.GetStatistic(IntimidationSkill, extra), dc, CombatEffects.SkillRoll);
            foe.DemoralizedBy.Add(actor.Id);
            ClassMoves.OnBravado(encounter, actor, ClassMoves.Braggart, check.Degree);
            var frightened = check.Degree == DegreeOfSuccess.CriticalSuccess ? 2 : check.Degree == DegreeOfSuccess.Success ? 1 : 0;
            if (frightened > 0)
            {
                Frighten(foe, frightened);
                encounter.Log.Float(foe, $"Frightened {foe.Creature.Conditions.ValueOf(ConditionCatalog.Frightened)}");
            }
            else
            {
                encounter.Log.Float(foe, "Not impressed");
            }

            var summary = $"{actor.Name} uses {name} on {foe.Name}: {CombatLog.DescribeDegree(check.Degree)}" + (frightened > 0 ? $", frightened {frightened}." : ".");
            encounter.Log.Add(summary, "Intimidation: " + CombatLog.DescribeCheck(check, "Will DC"));
            return new ActionOutcome(summary);
        }

        /// <summary>Frightened doesn't stack: a creature keeps the higher value.</summary>
        public static void Frighten(Combatant foe, int value)
        {
            var current = foe.Creature.Conditions.ValueOf(ConditionCatalog.Frightened);
            if (value > current)
            {
                foe.Creature.Conditions.SetValue(ConditionCatalog.Frightened, value);
            }
        }
    }
}
