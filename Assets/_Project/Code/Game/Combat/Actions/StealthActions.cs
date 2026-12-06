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
    /// The shared rules for staying unseen (Player Core): you need cover (standard or greater) or concealment from a
    /// creature to Hide from it or stay hidden; Stealth and Perception checks here are secret, so no hero point prompt.
    /// </summary>
    public static class Stealth
    {
        public static readonly string StealthId = StandardStatistics.SkillId("stealth");

        /// <summary>Seek covers creatures this close (the rules: an area almost always 30 feet or less).</summary>
        public const float SeekRadiusFeet = 30f;

        /// <summary>Cover from <paramref name="observer"/> good enough to hide behind: standard or greater (lesser doesn't count).</summary>
        public static CoverLevel CoverFrom(Encounter encounter, Combatant observer, Combatant hider)
        {
            var cover = CombatGeometry.CoverAgainst(observer, hider, encounter.Combatants, encounter.Terrain);
            return cover >= CoverLevel.Standard ? cover : CoverLevel.None;
        }

        /// <summary>Concealed from the observer by the light (dim light or darkness for its vision).</summary>
        public static bool ConcealedFrom(Encounter encounter, Combatant observer, Combatant hider)
        {
            return encounter.SightFlatCheckDc != null && encounter.SightFlatCheckDc(observer, hider) > 0;
        }

        public static bool CanHideFrom(Encounter encounter, Combatant observer, Combatant hider)
        {
            return CoverFrom(encounter, observer, hider) != CoverLevel.None || ConcealedFrom(encounter, observer, hider);
        }

        /// <summary>+2 for standard cover, +4 for greater (circumstance), to a Stealth check against that observer.</summary>
        public static int CoverBonus(CoverLevel cover) => cover == CoverLevel.Greater ? 4 : cover == CoverLevel.Standard ? 2 : 0;

        /// <summary>A secret check: one d20 against several DCs, each with its own extra modifiers (cover differs per observer).</summary>
        public static DegreeOfSuccess Resolve(int naturalRoll, StatisticValue statistic, int dc, int coverBonus)
        {
            var modifiers = statistic.Breakdown.Applied.ToList();
            if (coverBonus > 0)
            {
                modifiers.Add(new Modifier("cover", coverBonus, ModifierType.Circumstance));
            }

            return Check.Resolve(naturalRoll, modifiers, dc).Degree;
        }

        /// <summary>
        /// Anyone hidden or undetected who has lost both cover and concealment from an observer becomes observed by it
        /// again. Run after every action.
        /// </summary>
        public static void Recheck(Encounter encounter)
        {
            foreach (var target in encounter.Combatants)
            {
                foreach (var observer in encounter.Detection.ObserversUnaware(target))
                {
                    if (target.IsRemoved || observer.IsRemoved || !CanHideFrom(encounter, observer, target))
                    {
                        encounter.Detection.Set(observer, target, Awareness.Observed);
                    }
                }
            }
        }

        /// <summary>Hide, Sneak and Step don't give you away; anything else does (a Strike only once it's made).</summary>
        public static bool KeepsHidden(ICombatAction action) => action is HideAction || action is SneakAction || action is StepAction;

        /// <summary>Strikes get to use the target's off-guard first, then reveal; everything else reveals before it happens.</summary>
        public static bool RevealsAfter(ICombatAction action) => action is StrikeAction || action is BombStrikeAction;
    }

    /// <summary>
    /// Hide (1 action, secret Stealth check): against each foe that can see you but you have cover or concealment from,
    /// beat its Perception DC (+2 standard cover, +4 greater) to become hidden from it.
    /// </summary>
    public sealed class HideAction : ICombatAction
    {
        public string Id => "action.hide";

        public string Name => "Hide";

        public ActionTargetKind TargetKind => ActionTargetKind.None;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            return encounter.FoesOf(actor).Any(f => f.CanFight && Stealth.CanHideFrom(encounter, f, actor)) ? null : "No cover or concealment from any enemy.";
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var stealth = actor.Creature.GetStatistic(Stealth.StealthId);
            var natural = encounter.Roller.Roll(20);
            var hiddenFrom = new List<string>();
            var seenBy = new List<string>();
            foreach (var foe in encounter.FoesOf(actor).Where(f => f.CanFight))
            {
                if (encounter.Detection.Of(foe, actor) != Awareness.Observed)
                {
                    continue;
                }

                var cover = Stealth.CoverFrom(encounter, foe, actor);
                if (!Stealth.CanHideFrom(encounter, foe, actor)
                    || !Stealth.Resolve(natural, stealth, foe.Creature.GetStatistic(StandardStatistics.Perception).Dc, Stealth.CoverBonus(cover)).IsSuccess())
                {
                    seenBy.Add(foe.Name);
                    continue;
                }

                encounter.Detection.Set(foe, actor, Awareness.Hidden);
                hiddenFrom.Add(foe.Name);
            }

            var summary = hiddenFrom.Count == 0
                ? $"{actor.Name} tries to Hide, but is still seen."
                : $"{actor.Name} hides from {string.Join(", ", hiddenFrom)}{(seenBy.Count > 0 ? $" (still seen by {string.Join(", ", seenBy)})" : string.Empty)}.";
            encounter.Log.Add(summary);
            if (hiddenFrom.Count > 0)
            {
                encounter.Log.Float(actor, "Hidden");
            }

            return new ActionOutcome(summary);
        }
    }

    /// <summary>
    /// Sneak (1 action): Stride up to half your Speed, then a secret Stealth check against each foe you were hidden from
    /// or undetected by. Success: undetected. Failure: hidden. Critical failure: observed. Ending without cover or
    /// concealment from a foe means it sees you.
    /// </summary>
    public sealed class SneakAction : ICombatAction
    {
        public string Id => "action.sneak";

        public string Name => "Sneak";

        public ActionTargetKind TargetKind => ActionTargetKind.Ground;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public static float MaxFeet(Combatant actor) => actor.Creature.MoveSpeed / 2f;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (!target.Point.HasValue)
            {
                return "Pick a spot within half your Speed.";
            }

            if (actor.Creature.MaxMovementFeet <= 0 || actor.Creature.Conditions.Has(Rules.Conditions.ConditionCatalog.Prone))
            {
                return $"{actor.Name} can't sneak right now.";
            }

            var path = encounter.Terrain.PathLengthFeet(actor.Position, target.Point.Value);
            return path <= MaxFeet(actor) + CombatGeometry.ToleranceFeet ? null : $"Sneaking only goes {MaxFeet(actor)} ft.";
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var unaware = encounter.Detection.ObserversUnaware(actor).ToList();

            // Only foes that can perceive you get a reaction to your moving.
            var seenByAFoe = encounter.FoesOf(actor).Any(f => f.CanFight && !unaware.Contains(f));
            if (seenByAFoe && encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.Move, actor)).ActorStopped)
            {
                var stopped = $"{actor.Name} is cut down while sneaking.";
                encounter.Log.Add(stopped);
                return new ActionOutcome(stopped);
            }

            var from = actor.Position;
            actor.Position = target.Point.Value;
            actor.TakingCover = false;
            var stealth = actor.Creature.GetStatistic(Stealth.StealthId);
            var natural = encounter.Roller.Roll(20);
            var undetected = new List<string>();
            foreach (var foe in unaware)
            {
                if (!Stealth.CanHideFrom(encounter, foe, actor))
                {
                    encounter.Detection.Set(foe, actor, Awareness.Observed);
                    continue;
                }

                var degree = Stealth.Resolve(natural, stealth, foe.Creature.GetStatistic(StandardStatistics.Perception).Dc, Stealth.CoverBonus(Stealth.CoverFrom(encounter, foe, actor)));
                var awareness = degree.IsSuccess() ? Awareness.Undetected : degree == DegreeOfSuccess.Failure ? Awareness.Hidden : Awareness.Observed;
                encounter.Detection.Set(foe, actor, awareness);
                if (awareness == Awareness.Undetected)
                {
                    undetected.Add(foe.Name);
                }
            }

            var summary = $"{actor.Name} sneaks {Math.Round(GroundPoint.Distance(from, actor.Position))} ft" + (undetected.Count > 0 ? $", unnoticed by {string.Join(", ", undetected)}." : ".");
            encounter.Log.Add(summary);
            return new ActionOutcome(summary, from, actor.Position);
        }
    }

    /// <summary>
    /// Seek (1 action, secret Perception check) against the Stealth DC of each hidden or undetected foe within 30 feet.
    /// Critical success: observed. Success: undetected becomes hidden, hidden becomes observed.
    /// </summary>
    public sealed class SeekAction : ICombatAction
    {
        public string Id => "action.seek";

        public string Name => "Seek";

        public ActionTargetKind TargetKind => ActionTargetKind.None;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public static IEnumerable<Combatant> InRange(Encounter encounter, Combatant actor)
        {
            return encounter.Detection.UnseenBy(actor).Where(t => !t.IsRemoved && GroundPoint.Distance(actor.Position, t.Position) <= Stealth.SeekRadiusFeet + CombatGeometry.ToleranceFeet);
        }

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target) => null;

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var perception = actor.Creature.GetStatistic(StandardStatistics.Perception);
            var natural = encounter.Roller.Roll(20);
            var found = new List<string>();
            foreach (var hider in InRange(encounter, actor).ToList())
            {
                var dc = hider.Creature.GetStatistic(Stealth.StealthId).Dc;
                var degree = Stealth.Resolve(natural, perception, dc, 0);
                if (degree == DegreeOfSuccess.CriticalSuccess || (degree == DegreeOfSuccess.Success && encounter.Detection.Of(actor, hider) == Awareness.Hidden))
                {
                    encounter.Detection.Set(actor, hider, Awareness.Observed);
                    found.Add(hider.Name);
                }
                else if (degree == DegreeOfSuccess.Success)
                {
                    encounter.Detection.Set(actor, hider, Awareness.Hidden);
                    found.Add(hider.Name + " (roughly)");
                }
            }

            var summary = found.Count > 0 ? $"{actor.Name} searches and finds {string.Join(", ", found)}." : $"{actor.Name} searches but finds nothing.";
            encounter.Log.Add(summary);
            return new ActionOutcome(summary);
        }
    }
}
