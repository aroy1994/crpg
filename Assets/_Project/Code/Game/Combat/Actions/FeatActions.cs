using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Combat.Reactions;
using Crpg.Game.Movement;
using Crpg.Rules.Checks;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Combat.Actions
{
    /// <summary>
    /// Feint (Player Core): 1 action, within melee reach of the target. Deception against its Perception DC. Critical
    /// success: it's off-guard to your melee attacks until the end of your next turn; success: to your next melee
    /// attack this turn; critical failure: you're off-guard to its melee attacks until the end of your next turn.
    /// Distracting Feint adds −2 to its Perception and Reflex while it's off-guard this way. With Overextending Feint
    /// you can Feint to make its attacks on you worse instead (a separate button, so there's no prompt).
    /// </summary>
    public sealed class FeintAction : ICombatAction
    {
        public const string DeceptionSkill = "skill.deception";
        public const string DistractingFeintFeatId = "feat.distracting-feint";
        public const string OverextendingFeintFeatId = "feat.overextending-feint";

        public FeintAction(bool overextending = false)
        {
            Overextending = overextending;
        }

        public bool Overextending { get; }

        public string Id => Overextending ? "action.feint-overextending" : "action.feint";

        public string Name => Overextending ? "Overextending Feint" : "Feint";

        public ActionTargetKind TargetKind => ActionTargetKind.Enemy;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var foe = target.Creature;
            if (foe == null || !actor.IsFoeOf(foe) || foe.IsRemoved)
            {
                return "Pick an enemy.";
            }

            var reach = actor.MeleeWeapon?.ReachFeet ?? CombatWeapon.DefaultReachFeet;
            return CombatGeometry.InReach(actor, foe, reach) ? null : "Must be within melee reach.";
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var foe = target.Creature;
            var dc = foe.Creature.GetStatistic(StandardStatistics.Perception, CombatEffects.StatisticModifiers(foe, StandardStatistics.Perception)).Dc;
            var check = CombatEffects.Roll(encounter, actor, actor.Creature.GetStatistic(DeceptionSkill), dc, CombatEffects.SkillRoll);
            string effect;
            switch (check.Degree)
            {
                case DegreeOfSuccess.CriticalSuccess:
                    effect = Overextending ? Goad(encounter, actor, foe, allAttacks: true) : Trick(encounter, actor, foe, nextOnly: false);
                    break;
                case DegreeOfSuccess.Success:
                    effect = Overextending ? Goad(encounter, actor, foe, allAttacks: false) : Trick(encounter, actor, foe, nextOnly: true);
                    break;
                case DegreeOfSuccess.CriticalFailure:
                    encounter.AddEffect(actor, new CombatEffect("botched Feint", CombatEffectKind.OffGuardToSource, foe) { MeleeOnly = true }.UntilEndOfTurn(encounter, actor, next: true));
                    effect = $"{actor.Name} is off-guard to {foe.Name}'s melee attacks until the end of their next turn";
                    break;
                default:
                    effect = "no effect";
                    break;
            }

            encounter.Log.Float(foe, check.Degree.IsSuccess() ? "Feinted" : "Not fooled");
            var summary = $"{actor.Name} uses {Name} on {foe.Name}: {CombatLog.DescribeDegree(check.Degree)}, {effect}.";
            encounter.Log.Add(summary, "Deception: " + CombatLog.DescribeCheck(check, "Perception DC"));
            return new ActionOutcome(summary);
        }

        private static string Trick(Encounter encounter, Combatant actor, Combatant foe, bool nextOnly)
        {
            var offGuard = new CombatEffect("Feint", CombatEffectKind.OffGuardToSource, actor) { MeleeOnly = true, NextAttackOnly = nextOnly }
                .UntilEndOfTurn(encounter, actor, next: !nextOnly);
            encounter.AddEffect(foe, offGuard);
            if (actor.Feats.Contains(DistractingFeintFeatId))
            {
                // Lasts exactly as long as the off-guard it rides on.
                encounter.AddEffect(foe, new CombatEffect("Distracting Feint", CombatEffectKind.PerceptionAndReflex, actor, -2) { StillApplies = owner => owner.Effects.Contains(offGuard) }
                    .UntilEndOfTurn(encounter, actor, next: true));
            }

            return nextOnly ? $"{foe.Name} is off-guard to {actor.Name}'s next melee attack this turn" : $"{foe.Name} is off-guard to {actor.Name}'s melee attacks until the end of their next turn";
        }

        private static string Goad(Encounter encounter, Combatant actor, Combatant foe, bool allAttacks)
        {
            encounter.AddEffect(foe, new CombatEffect("Overextending Feint", CombatEffectKind.AttackPenaltyAgainstSource, actor, -2) { NextAttackOnly = !allAttacks }
                .UntilEndOfTurn(encounter, foe, next: true));
            return allAttacks ? $"{foe.Name} takes −2 on attacks against {actor.Name} until the end of its next turn" : $"{foe.Name} takes −2 on its next attack against {actor.Name}";
        }
    }

    /// <summary>A Strike made as part of a feat action, with its own name and tweaks.</summary>
    public class FeatStrike : StrikeAction
    {
        private readonly string _name;
        private readonly bool _countsTowardPenalty;
        private readonly Modifier _attackModifier;
        private readonly bool _offGuard;

        public FeatStrike(CombatWeapon weapon, string name, bool countsTowardPenalty = true, Modifier attackModifier = null, bool offGuard = false)
            : base(weapon)
        {
            _name = name;
            _countsTowardPenalty = countsTowardPenalty;
            _attackModifier = attackModifier;
            _offGuard = offGuard;
        }

        public override string Name => _name;

        /// <summary>Double Slice: both Strikes use the penalty from before either, then count as two attacks together.</summary>
        protected override bool CountsTowardPenalty(DegreeOfSuccess degree) => _countsTowardPenalty;

        protected override IEnumerable<Modifier> ExtraAttackModifiers(Combatant actor, Combatant target)
        {
            if (_attackModifier != null)
            {
                yield return _attackModifier;
            }
        }

        protected override IEnumerable<Modifier> ExtraArmorClassModifiers(Combatant actor, Combatant target)
        {
            if (_offGuard)
            {
                yield return new Modifier($"off-guard ({_name})", CombatEffects.OffGuardPenalty, ModifierType.Circumstance);
            }
        }
    }

    /// <summary>
    /// Double Slice (fighter 1) and Twin Feint (rogue 1): 2 actions, two held one-handed melee weapons, one Strike with
    /// each against the same target. Double Slice: both at the current multiple attack penalty, the second −2 unless
    /// agile, counting as two attacks. Twin Feint: the penalty applies normally and the target is off-guard to the
    /// second. Damage from the two hits is applied one hit at a time (so resistances apply to each).
    /// </summary>
    public sealed class DualStrikeAction : ICombatAction
    {
        public const string DoubleSliceFeatId = "feat.double-slice";
        public const string TwinFeintFeatId = "feat.twin-feint";

        private readonly bool _twinFeint;

        public DualStrikeAction(bool twinFeint)
        {
            _twinFeint = twinFeint;
        }

        public string Id => _twinFeint ? "action.twin-feint" : "action.double-slice";

        public string Name => _twinFeint ? "Twin Feint" : "Double Slice";

        public ActionTargetKind TargetKind => ActionTargetKind.Enemy;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 2;

        public static IReadOnlyList<CombatWeapon> Pair(Combatant actor)
        {
            var held = actor.HeldWeapons.Where(w => !w.IsRanged && w.Hands == 1).Take(2).ToList();
            return held.Count == 2 ? held : null;
        }

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var pair = Pair(actor);
            if (pair == null)
            {
                return "Needs a one-handed melee weapon in each hand.";
            }

            return new StrikeAction(pair[0]).WhyNot(encounter, actor, target) ?? new StrikeAction(pair[1]).WhyNot(encounter, actor, target);
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var pair = Pair(actor);
            var foe = target.Creature;
            ActionOutcome last;
            if (_twinFeint)
            {
                new FeatStrike(pair[0], Name).Execute(encounter, actor, target);
                last = foe.IsRemoved ? null : new FeatStrike(pair[1], Name, offGuard: true).Execute(encounter, actor, target);
            }
            else
            {
                var penalty = pair[1].IsAgile ? null : new Modifier("Double Slice (second weapon not agile)", -2, ModifierType.Untyped);
                new FeatStrike(pair[0], Name, countsTowardPenalty: false).Execute(encounter, actor, target);
                last = foe.IsRemoved ? null : new FeatStrike(pair[1], Name, countsTowardPenalty: false, attackModifier: penalty).Execute(encounter, actor, target);
                actor.Creature.Turn.RecordAttack(2);
            }

            return last ?? new ActionOutcome($"{actor.Name} uses {Name}.");
        }
    }

    /// <summary>Exacting Strike (fighter 1, press): a Strike whose failure (not critical failure) doesn't add to the multiple attack penalty.</summary>
    public sealed class ExactingStrikeAction : StrikeAction
    {
        public const string FeatId = "feat.exacting-strike";

        public ExactingStrikeAction(CombatWeapon weapon)
            : base(weapon)
        {
        }

        public override string Id => "action.exacting-strike:" + Weapon.Id;

        public override string Name => "Exacting Strike";

        protected override bool CountsTowardPenalty(DegreeOfSuccess degree) => degree != DegreeOfSuccess.Failure;

        public override string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            return actor.Creature.Turn.AttacksThisTurn == 0 ? "Press: only after an attack this turn." : base.WhyNot(encounter, actor, target);
        }
    }

    /// <summary>
    /// Snagging Strike (fighter 1): with a free hand and the target within its reach (5 feet), a Strike; on a hit the
    /// target is off-guard until the start of your next turn or until it leaves that reach.
    /// </summary>
    public sealed class SnaggingStrikeAction : StrikeAction
    {
        public const string FeatId = "feat.snagging-strike";
        public const float HandReachFeet = 5f;

        public SnaggingStrikeAction(CombatWeapon weapon)
            : base(weapon)
        {
        }

        public override string Id => "action.snagging-strike:" + Weapon.Id;

        public override string Name => "Snagging Strike";

        public override string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (!actor.HasFreeHand)
            {
                return "Needs a free hand.";
            }

            if (target.Creature != null && !CombatGeometry.InReach(actor, target.Creature, HandReachFeet))
            {
                return "The target must be within reach of your free hand.";
            }

            return base.WhyNot(encounter, actor, target);
        }

        protected override void AfterStrike(Encounter encounter, Combatant actor, Combatant foe, StrikeResult result)
        {
            if (result.Degree.IsSuccess() && !foe.IsRemoved)
            {
                encounter.AddEffect(foe, new CombatEffect("Snagging Strike", CombatEffectKind.OffGuard, actor) { StillApplies = owner => CombatGeometry.InReach(actor, owner, HandReachFeet) }
                    .UntilStartOfNextTurn(actor));
            }
        }
    }

    /// <summary>Intimidating Strike (fighter 2): 2 actions, a melee Strike; a hit that deals damage leaves the target frightened 1 (2 on a critical).</summary>
    public sealed class IntimidatingStrikeAction : StrikeAction
    {
        public const string FeatId = "feat.intimidating-strike";

        public IntimidatingStrikeAction(CombatWeapon weapon)
            : base(weapon)
        {
        }

        public override string Id => "action.intimidating-strike:" + Weapon.Id;

        public override string Name => "Intimidating Strike";

        protected override int AttackActions => 2;

        public override string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            return Weapon.IsRanged ? "Needs a melee weapon." : base.WhyNot(encounter, actor, target);
        }

        protected override void AfterStrike(Encounter encounter, Combatant actor, Combatant foe, StrikeResult result)
        {
            if (result.Degree.IsSuccess() && result.Taken != null && result.Taken.Amount > 0 && !foe.IsRemoved)
            {
                DemoralizeAction.Frighten(foe, result.Degree == DegreeOfSuccess.CriticalSuccess ? 2 : 1);
                encounter.Log.Float(foe, "Frightened");
            }
        }
    }

    /// <summary>Lunge (fighter 2): a melee Strike with 5 more feet of reach. (Its disarm/shove/trip option waits for those actions.)</summary>
    public sealed class LungeAction : StrikeAction
    {
        public const string FeatId = "feat.lunge";

        public LungeAction(CombatWeapon weapon)
            : base(weapon)
        {
        }

        public override string Id => "action.lunge:" + Weapon.Id;

        public override string Name => "Lunge";

        protected override float ReachBonusFeet => 5f;

        public override string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            return Weapon.IsRanged ? "Needs a melee weapon." : base.WhyNot(encounter, actor, target);
        }
    }

    /// <summary>
    /// Sudden Charge (fighter 1, flourish): 2 actions. Stride up to twice your Speed toward an enemy, then, if it's in
    /// melee reach, Strike it. Here you pick the enemy and the move ends at the nearest point within reach.
    /// </summary>
    public sealed class SuddenChargeAction : ICombatAction
    {
        public const string FeatId = "feat.sudden-charge";

        public string Id => "action.sudden-charge";

        public string Name => "Sudden Charge";

        public ActionTargetKind TargetKind => ActionTargetKind.Enemy;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 2;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var foe = target.Creature;
            var weapon = actor.MeleeWeapon;
            if (weapon == null)
            {
                return "Needs a melee weapon.";
            }

            if (actor.UsedFlourish)
            {
                return "Only one flourish per turn.";
            }

            if (foe == null || !actor.IsFoeOf(foe) || foe.IsRemoved)
            {
                return "Pick an enemy to charge.";
            }

            if (actor.Creature.MaxMovementFeet <= 0)
            {
                return $"{actor.Name} can't move.";
            }

            var path = encounter.Terrain.PathLengthFeet(actor.Position, Destination(actor, foe, weapon));
            return path <= actor.Creature.MoveSpeed * 2 + CombatGeometry.ToleranceFeet ? null : "Too far to reach with two Strides.";
        }

        /// <summary>The nearest point on the line to the foe that has it in reach (where the actor stands, if already in reach).</summary>
        public static GroundPoint Destination(Combatant actor, Combatant foe, CombatWeapon weapon)
        {
            var distance = CombatGeometry.Distance(actor, foe);
            var stopAt = weapon.ReachFeet;
            if (distance <= stopAt + CombatGeometry.HalfSpace)
            {
                return actor.Position;
            }

            var t = (distance - stopAt) / distance;
            return new GroundPoint(actor.Position.X + (foe.Position.X - actor.Position.X) * t, actor.Position.Z + (foe.Position.Z - actor.Position.Z) * t);
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var foe = target.Creature;
            var weapon = actor.MeleeWeapon;
            actor.UsedFlourish = true;
            var from = actor.Position;
            var to = Destination(actor, foe, weapon);
            if (GroundPoint.Distance(from, to) > CombatGeometry.ToleranceFeet)
            {
                if (encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.Move, actor)).ActorStopped)
                {
                    var stopped = $"{actor.Name} is cut down mid-charge.";
                    encounter.Log.Add(stopped);
                    return new ActionOutcome(stopped);
                }

                actor.Position = to;
                actor.TakingCover = false;
                encounter.Log.Add($"{actor.Name} charges {Math.Round(GroundPoint.Distance(from, to))} ft at {foe.Name}.");
            }

            if (!CombatGeometry.InReach(actor, foe, weapon) || foe.IsRemoved)
            {
                return new ActionOutcome($"{actor.Name} charges but can't reach {foe.Name}.", from, to);
            }

            var strike = new FeatStrike(weapon, Name).Execute(encounter, actor, target);
            return new ActionOutcome(strike.Summary, from, to, strike.Strike);
        }
    }

    /// <summary>Dueling Parry (fighter 2): with a single one-handed melee weapon and nothing else in hand, +2 circumstance AC until your next turn.</summary>
    public sealed class DuelingParryAction : ICombatAction
    {
        public const string FeatId = "feat.dueling-parry-fighter";

        public string Id => "action.dueling-parry";

        public string Name => "Dueling Parry";

        public ActionTargetKind TargetKind => ActionTargetKind.None;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public static bool MeetsRequirements(Combatant actor)
        {
            var held = actor.HeldWeapons.ToList();
            return actor.HeldWeaponIds != null && held.Count == 1 && held[0].Hands == 1 && !held[0].IsRanged && actor.Shield == null;
        }

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (!MeetsRequirements(actor))
            {
                return "Needs one one-handed melee weapon and nothing else in hand.";
            }

            return actor.Effects.Any(e => e.Name == Name) ? "Already parrying." : null;
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            encounter.AddEffect(actor, new CombatEffect(Name, CombatEffectKind.ArmorClass, actor, 2) { StillApplies = MeetsRequirements }.UntilStartOfNextTurn(actor));
            var summary = $"{actor.Name} takes a dueling stance (+2 AC until their next turn).";
            encounter.Log.Add(summary);
            encounter.Log.Float(actor, Name);
            return new ActionOutcome(summary);
        }
    }

    /// <summary>
    /// Point Blank Stance (fighter 1, stance): wielding a ranged weapon. Volley weapons lose their close-range penalty,
    /// and other ranged weapons deal +2 circumstance damage in their first range increment (see <see cref="StrikeAction"/>).
    /// </summary>
    public sealed class PointBlankStanceAction : ICombatAction
    {
        public string Id => "action.point-blank-stance";

        public string Name => "Point Blank Stance";

        public ActionTargetKind TargetKind => ActionTargetKind.None;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (actor.RangedWeapon == null)
            {
                return "Needs a ranged weapon.";
            }

            return actor.Stance == StrikeAction.PointBlankStanceFeatId ? "Already in this stance." : null;
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            actor.Stance = StrikeAction.PointBlankStanceFeatId;
            var summary = $"{actor.Name} takes Point Blank Stance.";
            encounter.Log.Add(summary);
            encounter.Log.Float(actor, Name);
            return new ActionOutcome(summary);
        }
    }
}
