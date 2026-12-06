using System.Linq;
using Crpg.Game.Combat.Reactions;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Combat.Actions
{
    /// <summary>Raise a Shield: 1 action; the shield's circumstance bonus to AC until the start of your next turn.</summary>
    public sealed class RaiseShieldAction : ICombatAction
    {
        public string Id => "action.raise-a-shield";

        public string Name => "Raise a Shield";

        public ActionTargetKind TargetKind => ActionTargetKind.None;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (actor.ShieldBonus <= 0)
            {
                return "Needs a shield.";
            }

            return actor.ShieldRaised ? "The shield is already raised." : null;
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            actor.ShieldRaised = true;
            var summary = $"{actor.Name} raises a shield (+{actor.ShieldBonus} AC until their next turn).";
            encounter.Log.Add(summary);
            encounter.Log.Float(actor, "Shield raised");
            return new ActionOutcome(summary);
        }
    }

    /// <summary>
    /// Take Cover: 1 action, next to a wall or obstacle (or already behind standard cover). Standard cover becomes
    /// greater (+4), and otherwise you get standard cover (+2). Ends when you move or attack.
    /// </summary>
    public sealed class TakeCoverAction : ICombatAction
    {
        public string Id => "action.take-cover";

        public string Name => "Take Cover";

        public ActionTargetKind TargetKind => ActionTargetKind.None;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (actor.TakingCover)
            {
                return "Already taking cover.";
            }

            var hasStandardCover = encounter.FoesOf(actor).Where(f => !f.IsRemoved)
                .Any(f => CombatGeometry.CoverAgainst(f, actor, encounter.Combatants, encounter.Terrain) >= CoverLevel.Standard);
            var prone = actor.Creature.Conditions.Has(ConditionCatalog.Prone);
            return hasStandardCover || prone || encounter.Terrain.IsNearCoverFeature(actor.Position) ? null : "Nothing to take cover behind here.";
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            actor.TakingCover = true;
            var summary = $"{actor.Name} takes cover.";
            encounter.Log.Add(summary, "Standard cover becomes greater cover (+4 AC); with less than that, standard cover (+2 AC). Ends on moving or attacking.");
            encounter.Log.Float(actor, "Taking cover");
            return new ActionOutcome(summary);
        }
    }

    /// <summary>
    /// Administer First Aid to stabilize (Player Core): 2 actions, manipulate, needs a healer's toolkit and an adjacent
    /// dying ally. Medicine check against DC 5 + the ally's recovery DC (15 + dying). Success or better: the ally stops
    /// dying (still unconscious, wounded goes up). Critical failure: dying +1.
    /// </summary>
    public sealed class AdministerFirstAidAction : ICombatAction
    {
        public const string MedicineSkill = "skill.medicine";
        public const int DcAboveRecoveryDc = 5;

        public string Id => "action.administer-first-aid";

        public string Name => "Administer First Aid";

        public ActionTargetKind TargetKind => ActionTargetKind.Ally;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 2;

        public static int DcFor(Combatant patient)
        {
            return DcAboveRecoveryDc + patient.Creature.RecoveryCheckDc;
        }

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (!actor.HasHealersToolkit)
            {
                return "Needs a healer's toolkit.";
            }

            var patient = target.Creature;
            if (patient == null || !patient.IsOnTeamOf(actor) || patient == actor)
            {
                return "Pick a dying ally.";
            }

            if (!patient.IsDying)
            {
                return $"{patient.Name} isn't dying.";
            }

            return CombatGeometry.Distance(actor, patient) <= CombatGeometry.SpaceFeet + CombatGeometry.HalfSpace + CombatGeometry.ToleranceFeet ? null : "Move next to them first.";
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var patient = target.Creature;
            if (encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.Manipulate, actor, patient)) is var trigger && (trigger.Disrupted || trigger.ActorStopped))
            {
                var stopped = $"{actor.Name}'s first aid is interrupted.";
                encounter.Log.Add(stopped);
                return new ActionOutcome(stopped);
            }

            var dc = DcFor(patient);
            var check = actor.Creature.GetStatistic(MedicineSkill).Roll(encounter.Roller, dc);
            string result;
            if (check.Degree.IsSuccess())
            {
                patient.Creature.LoseDying();
                result = $"{patient.Name} is stabilized (unconscious, wounded {patient.Creature.Conditions.ValueOf(ConditionCatalog.Wounded)}).";
                encounter.Log.Float(patient, "Stabilized", FloatingTextKind.Heal);
            }
            else if (check.Degree == DegreeOfSuccess.CriticalFailure)
            {
                patient.Creature.GainDying(1);
                result = patient.Creature.IsDead ? $"{patient.Name} dies." : $"{patient.Name} gets worse: dying {patient.Creature.Conditions.ValueOf(ConditionCatalog.Dying)}.";
                encounter.Log.Float(patient, patient.Creature.IsDead ? "Dead" : "Worse!");
            }
            else
            {
                result = "No effect.";
                encounter.Log.Float(patient, "First aid failed");
            }

            var summary = $"{actor.Name} gives first aid to {patient.Name}: {CombatLog.DescribeDegree(check.Degree)}. {result}";
            encounter.Log.Add(summary, "Medicine: " + CombatLog.DescribeCheck(check, "DC"), $"DC {dc} = 5 + recovery DC (10 + dying).");
            encounter.CheckForEnd();
            return new ActionOutcome(summary);
        }
    }
}
