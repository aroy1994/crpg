using System;
using Crpg.Game.Combat.Reactions;
using Crpg.Game.Movement;
using Crpg.Rules.Conditions;

namespace Crpg.Game.Combat.Actions
{
    /// <summary>
    /// A Stride that another action grants for free, right after it: Shove's Stride after the target (same distance,
    /// same direction) or Escape's critical-success 5 feet. It's lost as soon as the creature does anything else.
    /// </summary>
    public sealed class FreeStride
    {
        public FreeStride(string source, float maxFeet, GroundPoint? destination = null)
        {
            Source = source;
            MaxFeet = maxFeet;
            Destination = destination;
        }

        /// <summary>The action that granted it ("Shove", "Escape"), for the log.</summary>
        public string Source { get; }

        public float MaxFeet { get; }

        /// <summary>Set when the Stride has to end on one spot (following a Shoved creature).</summary>
        public GroundPoint? Destination { get; }
    }

    /// <summary>Shove's follow-up: Stride after the pushed creature, the same distance in the same direction. No action cost.</summary>
    public sealed class FollowShoveAction : ICombatAction
    {
        public string Id => "action.follow-shove";

        public string Name => "Follow";

        public ActionTargetKind TargetKind => ActionTargetKind.None;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 0;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var stride = actor.PendingStride;
            if (stride?.Destination == null)
            {
                return "Only right after a successful Shove.";
            }

            return FreeStrides.WhyNotMove(encounter, actor, stride.Destination.Value, stride.MaxFeet);
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            return FreeStrides.Move(encounter, actor, actor.PendingStride.Destination.Value, "follows up");
        }
    }

    /// <summary>Escape's critical success: Stride up to 5 feet, for free.</summary>
    public sealed class SlipAwayAction : ICombatAction
    {
        public string Id => "action.slip-away";

        public string Name => "Slip Away (5 ft)";

        public ActionTargetKind TargetKind => ActionTargetKind.Ground;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 0;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var stride = actor.PendingStride;
            if (stride == null || stride.Destination.HasValue)
            {
                return "Only right after a critical success on Escape.";
            }

            return target.Point.HasValue ? FreeStrides.WhyNotMove(encounter, actor, target.Point.Value, stride.MaxFeet) : "Pick a spot within 5 feet.";
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            return FreeStrides.Move(encounter, actor, target.Point.Value, "slips away");
        }
    }

    /// <summary>A-3: a whole free Stride that a spell grants (Unimpeded Stride). No action cost; lost once anything else is done.</summary>
    public sealed class GrantedStrideAction : ICombatAction
    {
        public string Id => "action.granted-stride";

        public string Name => "Stride (free)";

        public ActionTargetKind TargetKind => ActionTargetKind.Ground;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 0;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var stride = actor.PendingStride;
            if (stride == null || stride.Destination.HasValue)
            {
                return "Only right after the spell that grants it.";
            }

            return target.Point.HasValue ? FreeStrides.WhyNotMove(encounter, actor, target.Point.Value, stride.MaxFeet) : $"Pick a spot within {stride.MaxFeet} feet.";
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            return FreeStrides.Move(encounter, actor, target.Point.Value, "strides");
        }
    }

    internal static class FreeStrides
    {
        public static string WhyNotMove(Encounter encounter, Combatant actor, GroundPoint to, float maxFeet)
        {
            if (actor.Creature.MaxMovementFeet <= 0 || actor.Creature.Conditions.IsImmobilized)
            {
                return $"{actor.Name} can't move.";
            }

            if (actor.Creature.Conditions.Has(ConditionCatalog.Prone))
            {
                return $"{actor.Name} is prone.";
            }

            var path = StrideAction.PathFeet(encounter, actor, to);
            if (float.IsInfinity(path) || path > maxFeet + CombatGeometry.ToleranceFeet)
            {
                return $"Too far: up to {maxFeet} ft.";
            }

            foreach (var other in encounter.Combatants)
            {
                if (other != actor && !other.IsRemoved && CombatGeometry.Overlaps(actor, to, other, other.Position))
                {
                    return "Someone is in the way.";
                }
            }

            return null;
        }

        /// <summary>A Stride, so it can draw reactions like any other.</summary>
        public static ActionOutcome Move(Encounter encounter, Combatant actor, GroundPoint to, string verb)
        {
            var source = actor.PendingStride.Source;
            actor.PendingStride = null;
            if (encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.Move, actor)).ActorStopped)
            {
                var stopped = $"{actor.Name} is cut down while moving.";
                encounter.Log.Add(stopped);
                return new ActionOutcome(stopped);
            }

            var from = actor.Position;
            var feet = GroundPoint.Distance(from, to);
            actor.Position = to;
            actor.TakingCover = false;
            var summary = $"{actor.Name} {verb} {Math.Round(feet)} ft (free Stride from {source}).";
            encounter.Log.Add(summary);
            return new ActionOutcome(summary, from, to);
        }
    }

    /// <summary>Crawl: while prone (Speed at least 10 feet), move 5 feet and stay prone. A move action, so it can draw reactions.</summary>
    public sealed class CrawlAction : ICombatAction
    {
        public const float CrawlFeet = 5f;

        public string Id => "action.crawl";

        public string Name => "Crawl";

        public ActionTargetKind TargetKind => ActionTargetKind.Ground;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (!actor.Creature.Conditions.Has(ConditionCatalog.Prone))
            {
                return $"{actor.Name} isn't prone.";
            }

            if (actor.Creature.Speed < StepAction.MinimumSpeed || actor.Creature.MaxMovementFeet <= 0 || actor.Creature.Conditions.IsImmobilized)
            {
                return $"{actor.Name} can't crawl.";
            }

            if (!target.Point.HasValue)
            {
                return "Pick a spot within 5 feet.";
            }

            var path = StrideAction.PathFeet(encounter, actor, target.Point.Value);
            return path <= CrawlFeet + CombatGeometry.ToleranceFeet ? null : "Crawling only goes 5 feet.";
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.Move, actor)).ActorStopped)
            {
                var stopped = $"{actor.Name} is cut down while crawling.";
                encounter.Log.Add(stopped);
                return new ActionOutcome(stopped);
            }

            var from = actor.Position;
            actor.Position = target.Point.Value;
            var summary = $"{actor.Name} crawls 5 ft.";
            encounter.Log.Add(summary);
            return new ActionOutcome(summary, from, target.Point.Value);
        }
    }
}
