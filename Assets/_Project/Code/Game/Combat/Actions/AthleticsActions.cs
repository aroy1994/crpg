using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Combat.Reactions;
using Crpg.Game.Movement;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Creatures;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Combat.Actions
{
    /// <summary>
    /// The Athletics attacks (Player Core): 1 action with the attack trait, so the multiple attack penalty applies and
    /// they count toward it. Each needs a free hand, or a held weapon with the matching trait (which also lends its
    /// reach and agile penalty). The target can be at most one size larger than you.
    /// </summary>
    public abstract class AthleticsManeuver : ICombatAction, ITraitedAction
    {
        public const string AthleticsSkill = "skill.athletics";
        public const string AcrobaticsSkill = "skill.acrobatics";

        public abstract string Id { get; }

        public abstract string Name { get; }

        public ActionTargetKind TargetKind => ActionTargetKind.Enemy;

        public bool IsAttack => true;

        public bool IsManipulate => false;

        /// <summary>The save whose DC the check is against.</summary>
        protected abstract string Defense { get; }

        /// <summary>The weapon trait that lets a held weapon do this instead of a free hand ("trait.trip").</summary>
        protected abstract string WeaponTrait { get; }

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public virtual string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var foe = target.Creature;
            if (foe == null || !actor.IsFoeOf(foe) || foe.IsRemoved)
            {
                return "Pick an enemy.";
            }

            var weapon = TraitWeapon(actor);
            if (weapon == null && !actor.HasFreeHand && !NeedsNoHand(actor, foe))
            {
                return "Needs a free hand.";
            }

            var limit = SizeLimit(actor);
            if (!CreatureSizes.CanManeuver(actor.Creature.Size, foe.Creature.Size, limit))
            {
                return $"{foe.Name} is too big (more than {(limit == 1 ? "one size" : limit + " sizes")} larger).";
            }

            // Incorporeal (GM Core): Strength-based checks only work between two incorporeal creatures, or two corporeal ones.
            if (foe.IsIncorporeal != actor.IsIncorporeal)
            {
                return foe.IsIncorporeal ? $"{foe.Name} has no body to grab or push." : $"{actor.Name} has no body to grab or push with.";
            }

            var reach = Math.Max(CombatWeapon.DefaultReachFeet, weapon?.ReachFeet ?? 0);
            return CombatGeometry.InReach(actor, foe, reach) ? null : "Not in reach.";
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var foe = target.Creature;
            var weapon = TraitWeapon(actor);
            var extra = new List<Modifier>();
            var penalty = actor.Creature.Turn.NextAttackPenalty(weapon?.IsAgile ?? false);
            if (penalty != null)
            {
                extra.Add(penalty);
            }

            var dc = foe.Creature.GetStatistic(Defense);
            var check = CombatEffects.Roll(encounter, actor, actor.Creature.GetStatistic(AthleticsSkill, extra), dc.Dc, CombatEffects.SkillRoll);
            actor.Creature.Turn.RecordAttack();
            ClassMoves.OnBravado(encounter, actor, ClassMoves.Gymnast, check.Degree);
            var details = new List<string> { "Athletics: " + CombatLog.DescribeCheck(check, DefenseLabel) };
            var result = Resolve(encounter, actor, foe, check.Degree, details);
            var summary = $"{actor.Name} tries to {Name} {foe.Name}: {CombatLog.DescribeDegree(check.Degree)}{(result.Text == null ? "." : ", " + result.Text + ".")}";
            encounter.Log.Add(summary, details.ToArray());
            return new ActionOutcome(summary) { Pushed = result.Pushed, PushedFrom = result.PushedFrom, PushedTo = result.PushedTo };
        }

        private string DefenseLabel => (Defense == StandardStatistics.Reflex ? "Reflex" : "Fortitude") + " DC";

        /// <summary>Applies the result. Returns a few words for the summary (or null) and any forced movement.</summary>
        protected abstract ManeuverResult Resolve(Encounter encounter, Combatant actor, Combatant foe, DegreeOfSuccess degree, List<string> details);

        /// <summary>Grapple can keep hold of a creature it already has without a free hand.</summary>
        protected virtual bool NeedsNoHand(Combatant actor, Combatant foe) => false;

        /// <summary>How many sizes larger a target can be: 1, or with Titan Wrestler 2 (3 when legendary in Athletics).</summary>
        public static int SizeLimit(Combatant actor)
        {
            if (!actor.Feats.Contains(TitanWrestler.FeatId))
            {
                return 1;
            }

            var legendary = actor.Creature is Character character && character.Proficiencies[AthleticsSkill] == ProficiencyRank.Legendary;
            return legendary ? 3 : 2;
        }

        private CombatWeapon TraitWeapon(Combatant actor)
        {
            return actor.HeldWeapons.FirstOrDefault(w => !w.IsRanged && w.Profile.Traits.Contains(WeaponTrait));
        }

        /// <summary>A critical failure on Trip, Shove or Grapple: the attacker loses their footing.</summary>
        protected static string FallProne(Encounter encounter, Combatant who)
        {
            who.Creature.Conditions.Add(ConditionCatalog.Prone);
            encounter.Log.Float(who, "Prone");
            return $"{who.Name} falls prone";
        }

        protected readonly struct ManeuverResult
        {
            public ManeuverResult(string text, Combatant pushed = null, GroundPoint? from = null, GroundPoint? to = null)
            {
                Text = text;
                Pushed = pushed;
                PushedFrom = from;
                PushedTo = to;
            }

            public string Text { get; }

            public Combatant Pushed { get; }

            public GroundPoint? PushedFrom { get; }

            public GroundPoint? PushedTo { get; }
        }
    }

    /// <summary>
    /// Grapple: Athletics against Fortitude DC. Critical success restrained, success grabbed, both until the end of
    /// your next turn (Grapple again to keep it up; moving lets go). Failure lets go of a creature you held. Critical
    /// failure also lets go, and the target chooses: grab you back (as if its own Grapple succeeded) or knock you prone.
    /// The target picks the grab whenever it could Grapple you itself (a free hand, you no more than one size larger).
    /// </summary>
    public static class TitanWrestler
    {
        public const string FeatId = "feat.titan-wrestler";
    }

    public sealed class GrappleAction : AthleticsManeuver
    {
        public override string Id => "action.grapple";

        public override string Name => "Grapple";

        protected override string Defense => StandardStatistics.Fortitude;

        protected override string WeaponTrait => "trait.grapple";

        protected override bool NeedsNoHand(Combatant actor, Combatant foe) => Grapples.IsHeldBy(foe, actor);

        protected override ManeuverResult Resolve(Encounter encounter, Combatant actor, Combatant foe, DegreeOfSuccess degree, List<string> details)
        {
            switch (degree)
            {
                case DegreeOfSuccess.CriticalSuccess:
                    Grapples.Hold(encounter, actor, foe, ConditionCatalog.Restrained);
                    encounter.Log.Float(foe, "Restrained");
                    return new ManeuverResult($"{foe.Name} is restrained");
                case DegreeOfSuccess.Success:
                    Grapples.Hold(encounter, actor, foe, ConditionCatalog.Grabbed);
                    encounter.Log.Float(foe, "Grabbed");
                    return new ManeuverResult($"{foe.Name} is grabbed");
                case DegreeOfSuccess.Failure:
                    return new ManeuverResult(Grapples.Release(actor, foe) ? $"{foe.Name} slips free" : null);
                default:
                    Grapples.Release(actor, foe);
                    return new ManeuverResult(CounterGrab(encounter, actor, foe));
            }
        }

        /// <summary>The target's choice on a critical failure: grab the grappler back when it can, otherwise trip it.</summary>
        public static bool TargetGrabsBack(Combatant actor, Combatant foe)
        {
            return foe.CanFight && foe.HasFreeHand && CreatureSizes.CanManeuver(foe.Creature.Size, actor.Creature.Size);
        }

        private static string CounterGrab(Encounter encounter, Combatant actor, Combatant foe)
        {
            if (!TargetGrabsBack(actor, foe))
            {
                return FallProne(encounter, actor);
            }

            Grapples.Hold(encounter, foe, actor, ConditionCatalog.Grabbed);
            encounter.Log.Float(actor, "Grabbed");
            return $"{foe.Name} grabs {actor.Name} instead";
        }
    }

    /// <summary>
    /// Trip: Athletics against Reflex DC. Critical success: the target falls prone and takes 1d6 bludgeoning damage.
    /// Success: prone. Critical failure: you fall prone.
    /// </summary>
    public sealed class TripAction : AthleticsManeuver
    {
        public static readonly DiceExpression CriticalDamage = new DiceExpression(1, 6);

        public override string Id => "action.trip";

        public override string Name => "Trip";

        protected override string Defense => StandardStatistics.Reflex;

        protected override string WeaponTrait => "trait.trip";

        protected override ManeuverResult Resolve(Encounter encounter, Combatant actor, Combatant foe, DegreeOfSuccess degree, List<string> details)
        {
            switch (degree)
            {
                case DegreeOfSuccess.CriticalSuccess:
                    foe.Creature.Conditions.Add(ConditionCatalog.Prone);
                    var damage = new DamageRoll(CriticalDamage, DamageTypes.Bludgeoning).Roll(encounter.Roller);
                    var taken = foe.Creature.TakeDamage(damage);
                    details.Add(CombatLog.DescribeDamage(damage, 0, taken));
                    encounter.Log.Float(foe, $"Prone, {taken.Amount}", FloatingTextKind.CriticalHit);
                    return new ManeuverResult($"{foe.Name} crashes down, prone, taking {taken.Amount} damage");
                case DegreeOfSuccess.Success:
                    foe.Creature.Conditions.Add(ConditionCatalog.Prone);
                    encounter.Log.Float(foe, "Prone");
                    return new ManeuverResult($"{foe.Name} falls prone");
                case DegreeOfSuccess.Failure:
                    return new ManeuverResult(null);
                default:
                    return new ManeuverResult(FallProne(encounter, actor));
            }
        }
    }

    /// <summary>
    /// Shove: Athletics against Fortitude DC. Success pushes the target 5 feet straight away from you, critical success
    /// 10 feet; forced movement doesn't trigger reactions. A wall or another creature stops the push short. Critical
    /// failure: you fall prone. After a push you may Stride after the target, the same distance in the same direction,
    /// as a free follow-up (offered as the Follow action until you do anything else).
    /// </summary>
    public sealed class ShoveAction : AthleticsManeuver
    {
        public const float PushFeet = 5f;
        public const float CriticalPushFeet = 10f;

        public override string Id => "action.shove";

        public override string Name => "Shove";

        protected override string Defense => StandardStatistics.Fortitude;

        protected override string WeaponTrait => "trait.shove";

        protected override ManeuverResult Resolve(Encounter encounter, Combatant actor, Combatant foe, DegreeOfSuccess degree, List<string> details)
        {
            if (degree == DegreeOfSuccess.CriticalFailure)
            {
                return new ManeuverResult(FallProne(encounter, actor));
            }

            if (!degree.IsSuccess())
            {
                return new ManeuverResult(null);
            }

            var wanted = degree == DegreeOfSuccess.CriticalSuccess ? CriticalPushFeet : PushFeet;
            var from = foe.Position;
            var feet = Push(encounter, actor, foe, wanted);
            if (feet <= 0f)
            {
                return new ManeuverResult($"{foe.Name} is pinned against something and doesn't move");
            }

            Grapples.ReleaseAllHeldBy(encounter, foe);
            var follow = new GroundPoint(actor.Position.X + (foe.Position.X - from.X), actor.Position.Z + (foe.Position.Z - from.Z));
            actor.PendingStride = new FreeStride(Name, feet, follow);
            encounter.Log.Float(foe, $"Shoved {feet} ft");
            return new ManeuverResult($"{foe.Name} is pushed back {feet} ft", foe, from, foe.Position);
        }

        /// <summary>Moves the target straight away from the pusher as far as it can go, in 5-foot steps. Returns the feet moved.</summary>
        public static float Push(Encounter encounter, Combatant pusher, Combatant target, float feet) => Push(encounter, pusher.Position, target, feet);

        /// <summary>FF-16: the same push, away from a point (a barrel rolled from where it stood).</summary>
        public static float Push(Encounter encounter, GroundPoint from, Combatant target, float feet)
        {
            for (var distance = feet; distance >= PushFeet; distance -= PushFeet)
            {
                var spot = CombatGeometry.Away(target.Position, from, distance);
                if (IsClear(encounter, target, spot, distance))
                {
                    target.Position = spot;
                    return distance;
                }
            }

            return 0f;
        }

        private static bool IsClear(Encounter encounter, Combatant target, GroundPoint spot, float distance)
        {
            if (encounter.Terrain.ObstructsLine(target.Position, spot))
            {
                return false;
            }

            var path = encounter.Terrain.PathLengthFeet(target.Position, spot);
            if (float.IsInfinity(path) || path > distance + CombatGeometry.ToleranceFeet)
            {
                return false;
            }

            return !encounter.Combatants.Any(c => c != target && !c.IsRemoved && CombatGeometry.Overlaps(target, spot, c, c.Position));
        }
    }

    /// <summary>
    /// Escape (Player Core): 1 action, attack trait. Roll your best of unarmed attack, Athletics or Acrobatics against
    /// the DC of one thing holding you (a grappler's Athletics DC, a spell's DC). Pick the holder as the target, or leave
    /// it empty to go for the easiest hold. Success frees you from that one; a critical success also lets you Stride
    /// 5 feet for free (Slip Away). Critical failure: you can't try again until your next turn.
    /// </summary>
    public sealed class EscapeAction : ICombatAction, ITraitedAction
    {
        public string Id => "action.escape";

        public string Name => "Escape";

        public ActionTargetKind TargetKind => ActionTargetKind.None;

        public bool IsAttack => true;

        public bool IsManipulate => false;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (!Grapples.Holds(actor).Any())
            {
                return $"Nothing is holding {actor.Name}.";
            }

            return actor.EscapeFumbled ? $"{actor.Name} can't try to Escape again until next turn." : null;
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var hold = Chosen(actor, target);
            var dc = Grapples.EscapeDc(hold);
            var penalty = actor.Creature.Turn.NextAttackPenalty(agile: false);
            var extra = penalty != null ? new[] { penalty } : Array.Empty<Modifier>();
            var best = Options(actor, extra).OrderByDescending(o => o.Value.Modifier).First();
            var check = CombatEffects.Roll(encounter, actor, best.Value, dc, CombatEffects.SkillRoll);
            actor.Creature.Turn.RecordAttack();
            string result;
            if (check.Degree.IsSuccess())
            {
                CombatEffects.Remove(actor, hold);
                encounter.Log.Float(actor, "Escaped!");
                result = $"breaks free of {HoldName(hold)}";
                if (check.Degree == DegreeOfSuccess.CriticalSuccess && !actor.Creature.Conditions.IsImmobilized)
                {
                    actor.PendingStride = new FreeStride(Name, StepAction.StepFeet);
                    result += " and can slip 5 ft away";
                }
            }
            else
            {
                if (check.Degree == DegreeOfSuccess.CriticalFailure)
                {
                    actor.EscapeFumbled = true;
                }

                encounter.Log.Float(actor, "Still held");
                result = check.Degree == DegreeOfSuccess.CriticalFailure ? "is held fast and can't try again this turn" : "is still held";
            }

            var summary = $"{actor.Name} tries to Escape and {result}.";
            encounter.Log.Add(summary, $"{best.Key}: " + CombatLog.DescribeCheck(check, "DC"));
            return new ActionOutcome(summary);
        }

        /// <summary>The hold to break: the one the target creature imposes, otherwise the one with the lowest DC.</summary>
        public static CombatEffect Chosen(Combatant actor, ActionTarget target)
        {
            var holds = Grapples.Holds(actor).ToList();
            return holds.FirstOrDefault(h => target.Creature != null && h.Source == target.Creature)
                ?? holds.OrderBy(Grapples.EscapeDc).First();
        }

        private static string HoldName(CombatEffect hold) => hold.Source != null && hold.SpellId == null ? hold.Source.Name : hold.Name;

        /// <summary>The three ways to Escape: Athletics, Acrobatics, or an unarmed attack (a character's fist or a creature's natural attack).</summary>
        public static IEnumerable<KeyValuePair<string, StatisticValue>> Options(Combatant actor, IEnumerable<Modifier> extra)
        {
            yield return new KeyValuePair<string, StatisticValue>("Athletics", actor.Creature.GetStatistic(AthleticsManeuver.AthleticsSkill, extra));
            yield return new KeyValuePair<string, StatisticValue>("Acrobatics", actor.Creature.GetStatistic(AthleticsManeuver.AcrobaticsSkill, extra));
            var unarmed = actor.Weapons.FirstOrDefault(w => !w.IsRanged && w.Profile.ProficiencyKey == ProficiencyKeys.UnarmedAttacks)?.Profile
                ?? (actor.Creature is Character ? Fist : null);
            if (unarmed != null)
            {
                yield return new KeyValuePair<string, StatisticValue>("Unarmed attack", actor.Creature.AttackRoll(unarmed, extra));
            }
        }

        /// <summary>Everyone's basic unarmed attack (agile, finesse).</summary>
        public static readonly WeaponProfile Fist = new WeaponProfile("fist", ProficiencyKeys.UnarmedAttacks, isFinesse: true, isAgile: true);
    }

    /// <summary>
    /// Stand: 1 action with the move trait, so it can draw a Reactive Strike and can't be used while immobilized.
    /// Ends prone.
    /// </summary>
    public sealed class StandAction : ICombatAction
    {
        public string Id => "action.stand";

        public string Name => "Stand";

        public ActionTargetKind TargetKind => ActionTargetKind.None;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (!actor.Creature.Conditions.Has(ConditionCatalog.Prone))
            {
                return $"{actor.Name} is already standing.";
            }

            return actor.Creature.Conditions.IsImmobilized ? $"{actor.Name} is held down and can't stand." : null;
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.Move, actor)).ActorStopped)
            {
                var stopped = $"{actor.Name} is cut down while getting up.";
                encounter.Log.Add(stopped);
                return new ActionOutcome(stopped);
            }

            actor.Creature.Conditions.Remove(ConditionCatalog.Prone);
            var summary = $"{actor.Name} stands up.";
            encounter.Log.Add(summary);
            return new ActionOutcome(summary);
        }
    }

    /// <summary>
    /// Holds made by Grapple, kept as combat effects on the held creature so they end on time (the end of the
    /// grappler's next turn), when the grappler moves, or when the held creature Escapes.
    /// </summary>
    public static class Grapples
    {
        public const string EffectName = "Grapple";

        /// <summary>Effects holding this creature in place: Grapple, and spells that grab or restrain.</summary>
        public static IEnumerable<CombatEffect> Holds(Combatant held)
        {
            return held.Effects.Where(e => e.Kind == CombatEffectKind.Condition
                && (e.ConditionId == ConditionCatalog.Grabbed || e.ConditionId == ConditionCatalog.Restrained || (e.ConditionId == ConditionCatalog.Immobilized && e.EscapeDc.HasValue)));
        }

        public static bool IsHeldBy(Combatant held, Combatant holder) => held.Effects.Any(e => e.Name == EffectName && e.Source == holder);

        /// <summary>Grabs (or restrains) the target until the end of the holder's next turn, replacing any earlier hold by them.</summary>
        public static void Hold(Encounter encounter, Combatant holder, Combatant held, string conditionId)
        {
            Release(holder, held);
            var effect = new CombatEffect(EffectName, CombatEffectKind.Condition, holder) { ConditionId = conditionId };
            encounter.AddEffect(held, effect.UntilEndOfTurn(encounter, holder, next: true));
        }

        /// <summary>Lets go of one creature. True if there was a hold.</summary>
        public static bool Release(Combatant holder, Combatant held)
        {
            var mine = held.Effects.Where(e => e.Name == EffectName && e.Source == holder).ToList();
            foreach (var effect in mine)
            {
                CombatEffects.Remove(held, effect);
            }

            return mine.Count > 0;
        }

        /// <summary>A grappler who moves (or is moved) lets go of everyone.</summary>
        public static void ReleaseAllHeldBy(Encounter encounter, Combatant holder)
        {
            foreach (var other in encounter.Combatants)
            {
                Release(holder, other);
            }
        }

        /// <summary>The DC to Escape a hold: the spell's DC for a spell, otherwise the holder's Athletics DC.</summary>
        public static int EscapeDc(CombatEffect hold)
        {
            if (hold.EscapeDc.HasValue)
            {
                return hold.EscapeDc.Value;
            }

            var source = hold.Source?.Creature;
            if (source == null)
            {
                return StatisticValue.DcBase;
            }

            return hold.SpellId != null ? source.GetStatistic(StandardStatistics.SpellDc).Dc : source.GetStatistic(AthleticsManeuver.AthleticsSkill).Dc;
        }
    }
}
