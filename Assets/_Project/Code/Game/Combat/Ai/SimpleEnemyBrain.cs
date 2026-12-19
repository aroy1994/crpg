using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Movement;

namespace Crpg.Game.Combat.Ai
{
    /// <summary>One step of an AI turn: an action and its target, or "end the turn".</summary>
    public sealed class AiDecision
    {
        private AiDecision(ICombatAction action, ActionTarget target, string reason)
        {
            Action = action;
            Target = target;
            Reason = reason;
        }

        public ICombatAction Action { get; }

        public ActionTarget Target { get; }

        /// <summary>Why it chose this (for debugging and the log).</summary>
        public string Reason { get; }

        public bool EndsTurn => Action == null;

        public static AiDecision Use(ICombatAction action, ActionTarget target, string reason) => new AiDecision(action, target, reason);

        public static AiDecision EndTurn(string reason) => new AiDecision(null, ActionTarget.None, reason);
    }

    /// <summary>Picks an AI creature's next action. Swappable, so smarter brains can come later.</summary>
    public interface IEnemyBrain
    {
        AiDecision Decide(Encounter encounter, Combatant self);
    }

    /// <summary>
    /// A plain, readable tactician. It runs when hurt badly; otherwise it picks a standing target (preferring the
    /// off-guard and the wounded), moves in (to a flanking spot if an ally is already there), and Strikes while the
    /// odds are decent. It won't swing at long odds (a third attack at −10) when a Step into flanking or taking cover
    /// is available instead. Sneak attack happens on its own when the target is off-guard.
    /// Z-2 (R5-13): it never Strides less than 5 feet (<see cref="StrideAction.MinimumFeet"/>): a shorter move is a
    /// Step where a Step is allowed, and otherwise isn't made.
    /// </summary>
    public sealed class SimpleEnemyBrain : IEnemyBrain
    {
        /// <summary>Flee at or below this fraction of max HP.</summary>
        public float FleeAtHitPointFraction { get; set; } = 0.25f;

        /// <summary>Don't attack when the chance to hit is below this.</summary>
        public float MinimumHitChance { get; set; } = 0.15f;

        public AiDecision Decide(Encounter encounter, Combatant self)
        {
            if (!self.CanFight || self.Creature.Turn.ActionsRemaining <= 0)
            {
                return AiDecision.EndTurn("no actions left");
            }

            if (self.Creature.Conditions.OnlyMentalActions)
            {
                return AiDecision.EndTurn("paralyzed");
            }

            var getFree = GetFree(encounter, self);
            if (getFree != null)
            {
                return getFree;
            }

            // The fleeing condition (a fear spell) drives it off for a while; it isn't leaving the fight for good.
            if (self.Creature.Conditions.MustFlee)
            {
                return Flee(encounter, self, forGood: false);
            }

            if (self.IsFleeing || self.HitPointFraction <= FleeAtHitPointFraction)
            {
                return Flee(encounter, self, forGood: true);
            }

            var target = PickTarget(encounter, self);
            if (target == null)
            {
                // Foes it can't find: look for them.
                if (SeekAction.InRange(encounter, self).Any(f => f.CanFight))
                {
                    return AiDecision.Use(CombatActions.Seek, ActionTarget.None, "searches for someone it lost track of");
                }

                return AiDecision.EndTurn("nobody left standing to fight");
            }

            // FF-16: a lamp to cut down over the party's heads, a barrel to roll into them (catching none of its own).
            if (CombatPropRules.ForAi(encounter, self) is (UsePropAction Action, Combatant Target) prop)
            {
                return AiDecision.Use(prop.Action, prop.Target != null ? ActionTarget.For(prop.Target) : ActionTarget.None, $"uses the {prop.Action.Prop.Name}");
            }

            // The creature's own abilities and spells, when they beat a plain Strike.
            var special = CreatureTactics.Before(encounter, self, target);
            if (special != null)
            {
                return special;
            }

            var melee = self.MeleeWeapon;
            if (melee != null && CombatGeometry.InReach(self, target, melee))
            {
                return FightInReach(encounter, self, target, melee);
            }

            return CreatureTactics.Charge(encounter, self, target) ?? Approach(encounter, self, target);
        }

        /// <summary>Lower is better: distance, minus a lot for off-guard or flankable targets and for wounded ones.</summary>
        public static float TargetScore(Encounter encounter, Combatant self, Combatant target)
        {
            var score = CombatGeometry.Distance(self, target);
            if (IsOffGuardTo(encounter, self, target) || AllyThreatens(encounter, self, target))
            {
                score -= 15f;
            }

            score -= 20f * (1f - target.HitPointFraction);
            return score;
        }

        private static Combatant PickTarget(Encounter encounter, Combatant self)
        {
            return encounter.FoesOf(self)
                .Where(f => f.InTheFight && encounter.Detection.Of(self, f) != Awareness.Undetected)
                .Where(f => !float.IsInfinity(encounter.Terrain.PathLengthFeet(self.Position, f.Position)) || encounter.Terrain.HasLineOfSight(self.Position, f.Position))
                .OrderBy(f => TargetScore(encounter, self, f))
                .ThenBy(f => f.Order)
                .FirstOrDefault();
        }

        private AiDecision FightInReach(Encounter encounter, Combatant self, Combatant target, CombatWeapon melee)
        {
            var flanking = CombatGeometry.IsFlanked(target, self, encounter.Combatants);
            var turn = self.Creature.Turn;

            // First action, ally already on the target, not yet flanking: walk around to the flanking spot.
            if (!flanking && turn.AttacksThisTurn == 0 && turn.ActionsRemaining >= 2)
            {
                var spot = FlankingSpotFor(encounter, self, target, self.Creature.MoveSpeed);
                var around = spot.HasValue ? Move(encounter, self, spot.Value, $"moves to flank {target.Name}") : null;
                if (around != null)
                {
                    return around;
                }
            }

            var strike = new StrikeAction(melee);
            var chance = strike.Preview(encounter, self, target).HitChance;

            // A last action with poor odds is better spent behind a shield.
            if (chance < 0.35f && CreatureTactics.RaiseShield(encounter, self) is AiDecision raise)
            {
                return raise;
            }

            if (chance >= MinimumHitChance)
            {
                return AiDecision.Use(strike, ActionTarget.For(target), $"strikes {target.Name}");
            }

            if (CreatureTactics.RaiseShield(encounter, self) is AiDecision shield)
            {
                return shield;
            }

            if (!flanking)
            {
                var step = FlankingSpotFor(encounter, self, target, StepAction.StepFeet);
                if (step.HasValue)
                {
                    return AiDecision.Use(CombatActions.Step, ActionTarget.At(step.Value), $"steps to flank {target.Name}");
                }
            }

            if (self.TakesCover && CombatActions.TakeCover.WhyNot(encounter, self, ActionTarget.None) == null)
            {
                return AiDecision.Use(CombatActions.TakeCover, ActionTarget.None, "odds too long; takes cover");
            }

            return AiDecision.EndTurn("odds too long for another attack");
        }

        private AiDecision Approach(Encounter encounter, Combatant self, Combatant target)
        {
            var speed = self.Creature.MoveSpeed;
            var destination = FlankingSpotFor(encounter, self, target, float.PositiveInfinity) ?? ApproachSpot(self, target);
            var path = StrideAction.PathFeet(encounter, self, destination);

            // Can't get there this action: shoot instead if a bow is handy.
            var ranged = self.RangedWeapon;
            if (ranged != null && (self.MeleeWeapon == null || path > speed))
            {
                var shot = new StrikeAction(ranged);
                if (shot.WhyNot(encounter, self, ActionTarget.For(target)) == null
                    && shot.Cost(encounter, self, ActionTarget.For(target)) <= self.Creature.Turn.ActionsRemaining
                    && shot.Preview(encounter, self, target).HitChance >= MinimumHitChance)
                {
                    return AiDecision.Use(shot, ActionTarget.For(target), $"shoots {target.Name}");
                }
            }

            if (self.MeleeWeapon == null || float.IsInfinity(path))
            {
                return AiDecision.EndTurn($"can't reach {target.Name}");
            }

            var step = encounter.Terrain.PointAlongPath(self.Position, destination, speed);
            if (GroundPoint.Distance(step, self.Position) < 1f)
            {
                return AiDecision.EndTurn("blocked");
            }

            return Move(encounter, self, step, $"closes in on {target.Name}") ?? AiDecision.EndTurn("too close to bother moving");
        }

        /// <summary>
        /// Z-2 (R5-13): walks to a spot with a Stride, unless the walk is under 5 feet: then it's a Step if a Step is
        /// allowed there, and null (no move) if not.
        /// </summary>
        public static AiDecision Move(Encounter encounter, Combatant self, GroundPoint to, string reason)
        {
            var at = ActionTarget.At(to);
            if (!StrideAction.IsTooShort(StrideAction.PathFeet(encounter, self, to)))
            {
                return AiDecision.Use(CombatActions.Stride, at, reason);
            }

            return CombatActions.Step.WhyNot(encounter, self, at) == null ? AiDecision.Use(CombatActions.Step, at, reason) : null;
        }

        /// <summary>
        /// A prone creature stands up first. A held one tries to Escape unless an enemy is already in its reach (it can
        /// still swing at that one where it stands).
        /// </summary>
        private static AiDecision GetFree(Encounter encounter, Combatant self)
        {
            if (CombatActions.Stand.WhyNot(encounter, self, ActionTarget.None) == null)
            {
                return AiDecision.Use(CombatActions.Stand, ActionTarget.None, "gets back up");
            }

            if (CombatActions.Escape.WhyNot(encounter, self, ActionTarget.None) != null)
            {
                return null;
            }

            var melee = self.MeleeWeapon;
            var foeInReach = melee != null && encounter.FoesOf(self).Any(f => f.CanFight && CombatGeometry.InReach(self, f, melee));
            return foeInReach ? null : AiDecision.Use(CombatActions.Escape, ActionTarget.None, "struggles to break free");
        }

        private static AiDecision Flee(Encounter encounter, Combatant self, bool forGood)
        {
            self.IsFleeing |= forGood;
            var threat = encounter.FoesOf(self).Where(f => f.CanFight).OrderBy(f => CombatGeometry.Distance(self, f)).FirstOrDefault();
            if (threat == null)
            {
                return AiDecision.EndTurn("nothing to flee from");
            }

            var away = CombatGeometry.Away(self.Position, threat.Position, self.Creature.MoveSpeed);
            var spot = encounter.Terrain.PointAlongPath(self.Position, away, self.Creature.MoveSpeed);

            // Z-2 (R5-13): with under 5 feet of room to run there's nowhere to go.
            if (GroundPoint.Distance(spot, self.Position) < 1f || StrideAction.IsTooShort(StrideAction.PathFeet(encounter, self, spot)))
            {
                return AiDecision.EndTurn("cornered");
            }

            return AiDecision.Use(CombatActions.Stride, ActionTarget.At(spot), "flees");
        }

        /// <summary>The flanking spot opposite an ally who already threatens the target, if this creature can get there within maxFeet.</summary>
        private static GroundPoint? FlankingSpotFor(Encounter encounter, Combatant self, Combatant target, float maxFeet)
        {
            foreach (var ally in encounter.AlliesOf(self).Where(a => a.CanFight && CombatGeometry.InReach(a, target, a.MeleeWeapon)))
            {
                var spot = CombatGeometry.FlankingSpot(target, ally);
                if (IsOccupied(encounter, self, spot))
                {
                    continue;
                }

                var path = encounter.Terrain.PathLengthFeet(self.Position, spot);
                if (path <= maxFeet + CombatGeometry.ToleranceFeet && path <= self.Creature.MoveSpeed * self.Creature.Turn.ActionsRemaining)
                {
                    return spot;
                }
            }

            return null;
        }

        /// <summary>The spot just touching the target's space on this creature's side: adjacent, ready to Strike.</summary>
        private static GroundPoint ApproachSpot(Combatant self, Combatant target)
        {
            var dx = self.Position.X - target.Position.X;
            var dz = self.Position.Z - target.Position.Z;
            var length = (float)Math.Sqrt((dx * dx) + (dz * dz));
            var gap = CombatGeometry.Radius(self) + CombatGeometry.Radius(target);
            return length < 1e-4f ? self.Position : new GroundPoint(target.Position.X + (dx / length * gap), target.Position.Z + (dz / length * gap));
        }

        private static bool IsOccupied(Encounter encounter, Combatant self, GroundPoint spot)
        {
            return encounter.Combatants.Any(c => c != self && !c.IsRemoved && CombatGeometry.Overlaps(self, spot, c, c.Position));
        }

        private static bool IsOffGuardTo(Encounter encounter, Combatant self, Combatant target)
        {
            return target.Creature.Conditions.IsAffectedBy(Rules.Conditions.ConditionCatalog.OffGuard) || CombatGeometry.IsFlanked(target, self, encounter.Combatants);
        }

        private static bool AllyThreatens(Encounter encounter, Combatant self, Combatant target)
        {
            return encounter.AlliesOf(self).Any(a => a.CanFight && CombatGeometry.InReach(a, target, a.MeleeWeapon));
        }
    }
}
