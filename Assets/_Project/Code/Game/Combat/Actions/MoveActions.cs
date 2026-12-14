using System;
using System.Linq;
using Crpg.Game.Combat.Reactions;
using Crpg.Game.Movement;

namespace Crpg.Game.Combat.Actions
{
    /// <summary>
    /// Stride: move up to your Speed for 1 action. Clicking farther spends one Stride per Speed's worth of path
    /// (up to 3), measured along the walking path, not in a straight line.
    /// </summary>
    public sealed class StrideAction : ICombatAction
    {
        /// <summary>Rogue feat: a Stride of half your Speed or less doesn't trigger reactions.</summary>
        public const string MobilityFeatId = "feat.mobility";

        /// <summary>
        /// Z-2 (R5-13): nobody Strides less than this many feet. A shorter move isn't worth an action: the player's click
        /// is ignored, and the enemy AI Steps or does something else (see <see cref="IsTooShort"/>).
        /// </summary>
        public const float MinimumFeet = 5f;

        /// <summary>True when a walk of this many feet is too short to be a Stride (a hair under 5 feet still counts as 5).</summary>
        public static bool IsTooShort(float pathFeet) => pathFeet < MinimumFeet - CombatGeometry.ToleranceFeet;

        /// <summary>
        /// Z-2 (R5-14): how far the actor can still walk this turn if every action left goes to Striding, in feet of path
        /// (difficult terrain already counted by whoever measures the path).
        /// </summary>
        public static float ReachFeet(Combatant actor) => actor.Creature.Turn.ActionsRemaining * (float)Math.Max(0, actor.Creature.MoveSpeed);

        public string Id => "action.stride";

        public string Name => "Stride";

        public ActionTargetKind TargetKind => ActionTargetKind.Ground;

        /// <summary>Strides needed to walk a path of this length at this Speed (0 if not moving).</summary>
        public static int StridesFor(float pathFeet, int speedFeet)
        {
            if (pathFeet <= CombatGeometry.ToleranceFeet)
            {
                return 0;
            }

            if (speedFeet <= 0 || float.IsInfinity(pathFeet))
            {
                return int.MaxValue;
            }

            return (int)Math.Ceiling((pathFeet - CombatGeometry.ToleranceFeet) / speedFeet);
        }

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target)
        {
            return target.Point.HasValue ? Math.Max(1, StridesFor(PathFeet(encounter, actor, target.Point.Value), actor.Creature.MoveSpeed)) : 1;
        }

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (!target.Point.HasValue)
            {
                return "Pick a spot to move to.";
            }

            if (actor.Creature.MaxMovementFeet <= 0)
            {
                return $"{actor.Name} can't move.";
            }

            if (actor.Creature.Conditions.Has(Rules.Conditions.ConditionCatalog.Prone))
            {
                return $"{actor.Name} is prone: Stand first.";
            }

            var path = PathFeet(encounter, actor, target.Point.Value);
            if (float.IsInfinity(path))
            {
                return "No path there.";
            }

            return StridesFor(path, actor.Creature.MoveSpeed) > actor.Creature.Turn.ActionsRemaining ? TooFar : null;
        }

        /// <summary>Why a Stride to a spot that needs more actions than are left is refused.</summary>
        public const string TooFar = "Too far for the actions left.";

        /// <summary>
        /// Z-2 (R5-14): the farthest spot along the walk toward <paramref name="to"/> that the actor can reach with the
        /// actions left, or null when it can't usefully move that way (no actions, no path, or under 5 feet). Difficult
        /// terrain on the way shortens it.
        /// </summary>
        public static GroundPoint? FarthestReachable(Encounter encounter, Combatant actor, GroundPoint to)
        {
            var reach = ReachFeet(actor);
            var actions = actor.Creature.Turn.ActionsRemaining;
            var budget = reach;

            // Difficult terrain makes a stretch cost more than its length, so the first guess can overshoot: pull it
            // back by the overshoot and try again. A handful of tries is plenty; without such terrain the first fits.
            for (var attempt = 0; attempt < 6 && budget > 0f; attempt++)
            {
                var spot = encounter.Terrain.PointAlongPath(actor.Position, to, budget);
                var feet = PathFeet(encounter, actor, spot);
                if (float.IsInfinity(feet) || float.IsNaN(feet))
                {
                    return null;
                }

                if (StridesFor(feet, actor.Creature.MoveSpeed) <= actions)
                {
                    return IsTooShort(feet) ? (GroundPoint?)null : spot;
                }

                budget -= Math.Max(1f, feet - reach);
            }

            return null;
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var from = actor.Position;
            var strides = Cost(encounter, actor, target);
            var to = FreeSpot(encounter, actor, from, target.Point.Value);
            var feet = PathFeet(encounter, actor, to);
            var quiet = actor.Feats.Contains(MobilityFeatId) && feet <= actor.Creature.MoveSpeed / 2f + CombatGeometry.ToleranceFeet;
            if (!quiet && encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.Move, actor)).ActorStopped)
            {
                var stopped = $"{actor.Name} is cut down before getting away.";
                encounter.Log.Add(stopped);
                return new ActionOutcome(stopped);
            }

            actor.Position = to;
            actor.TakingCover = false;
            var summary = $"{actor.Name} strides {Math.Round(feet)} ft ({strides} action{(strides == 1 ? string.Empty : "s")}).";
            encounter.Log.Add(summary);
            return new ActionOutcome(summary, from, to);
        }

        /// <summary>
        /// P-2 fix 7: nobody ends a move inside someone else's space (Player Core: you can move through an ally's space but
        /// not end there). A destination that overlaps a creature is pulled back along the last stretch to the first free spot.
        /// </summary>
        public static GroundPoint FreeSpot(Encounter encounter, Combatant actor, GroundPoint from, GroundPoint to)
        {
            bool Free(GroundPoint spot) => !encounter.Combatants.Any(c => c != actor && !c.IsRemoved && CombatGeometry.Overlaps(actor, spot, c, c.Position));
            if (Free(to))
            {
                return to;
            }

            var length = GroundPoint.Distance(from, to);
            for (var back = 1f; back < length; back += 1f)
            {
                var t = (length - back) / length;
                var spot = new GroundPoint(from.X + ((to.X - from.X) * t), from.Z + ((to.Z - from.Z) * t));
                if (Free(spot))
                {
                    return spot;
                }
            }

            return from;
        }

        /// <summary>The walk's length in feet, with difficult terrain counting double and greater difficult terrain triple.</summary>
        public static float PathFeet(Encounter encounter, Combatant actor, GroundPoint to)
        {
            return encounter.Terrain.PathLengthFeet(actor.Position, to) + DifficultTerrain.ExtraFeet(encounter, actor, actor.Position, to);
        }
    }

    /// <summary>Step: move 5 feet for 1 action without triggering reactions. Needs a Speed of at least 10 feet.</summary>
    public sealed class StepAction : ICombatAction
    {
        public const float StepFeet = 5f;
        public const int MinimumSpeed = 10;

        public string Id => "action.step";

        public string Name => "Step";

        public ActionTargetKind TargetKind => ActionTargetKind.Ground;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (!target.Point.HasValue)
            {
                return "Pick a spot within 5 feet.";
            }

            if (actor.Creature.MoveSpeed < MinimumSpeed || actor.Creature.MaxMovementFeet <= 0)
            {
                return $"{actor.Name} can't Step.";
            }

            if (actor.Creature.Conditions.Has(Rules.Conditions.ConditionCatalog.Prone))
            {
                return $"{actor.Name} is prone: Stand first.";
            }

            var path = encounter.Terrain.PathLengthFeet(actor.Position, target.Point.Value);
            if (path > StepFeet + CombatGeometry.ToleranceFeet)
            {
                return "A Step only goes 5 feet.";
            }

            return DifficultTerrain.WhyNoStep(encounter, actor, target.Point.Value);
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var from = actor.Position;
            actor.Position = target.Point.Value;
            actor.TakingCover = false;
            var summary = $"{actor.Name} steps 5 ft.";
            encounter.Log.Add(summary);
            return new ActionOutcome(summary, from, target.Point.Value);
        }
    }
}
