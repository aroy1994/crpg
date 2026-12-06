using Crpg.Game.Movement;

namespace Crpg.Game.Combat.Actions
{
    public enum ActionTargetKind
    {
        None,
        Ground,
        Enemy,
        Ally,
    }

    /// <summary>What an action is aimed at: a creature, a spot on the ground, or nothing.</summary>
    public readonly struct ActionTarget
    {
        private ActionTarget(Combatant creature, GroundPoint? point)
        {
            Creature = creature;
            Point = point;
        }

        public Combatant Creature { get; }

        public GroundPoint? Point { get; }

        public static ActionTarget None => default;

        public static ActionTarget For(Combatant creature) => new ActionTarget(creature, null);

        public static ActionTarget At(GroundPoint point) => new ActionTarget(null, point);
    }

    /// <summary>What happened when an action was used.</summary>
    public sealed class ActionOutcome
    {
        public ActionOutcome(string summary, GroundPoint? movedFrom = null, GroundPoint? movedTo = null, StrikeResult strike = null)
        {
            Summary = summary;
            MovedFrom = movedFrom;
            MovedTo = movedTo;
            Strike = strike;
        }

        public string Summary { get; }

        public GroundPoint? MovedFrom { get; }

        /// <summary>Set by movement actions so the scene can walk the character there.</summary>
        public GroundPoint? MovedTo { get; }

        public StrikeResult Strike { get; }

        /// <summary>A creature the action moved by force (Shove), so the scene can slide it there.</summary>
        public Combatant Pushed { get; set; }

        public GroundPoint? PushedFrom { get; set; }

        public GroundPoint? PushedTo { get; set; }
    }

    /// <summary>
    /// An action a combatant can use on its turn. Each action is its own class, so later milestones add spells,
    /// items and skill actions as new classes without changing the turn system.
    /// </summary>
    public interface ICombatAction
    {
        /// <summary>Stable key, e.g. "action.stride" or "action.strike:item.longsword".</summary>
        string Id { get; }

        string Name { get; }

        ActionTargetKind TargetKind { get; }

        /// <summary>Actions it would cost against this target (may depend on distance or reloading).</summary>
        int Cost(Encounter encounter, Combatant actor, ActionTarget target);

        /// <summary>Why the action can't be used right now, or null if it can.</summary>
        string WhyNot(Encounter encounter, Combatant actor, ActionTarget target);

        /// <summary>Does the action. The encounter has already checked <see cref="WhyNot"/> and spent the actions.</summary>
        ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target);
    }
}
