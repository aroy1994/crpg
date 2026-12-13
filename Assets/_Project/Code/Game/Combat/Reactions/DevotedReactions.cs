using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Conditions;
using Crpg.Rules.Damage;

namespace Crpg.Game.Combat.Reactions
{
    /// <summary>
    /// U-1: the companions' Devoted moves, unlocked at Devoted approval (the party adds the feat to the companion's
    /// combatant). Each is limited by its own frequency rather than only by the one-reaction-a-round rule.
    /// </summary>
    public static class DevotedMoves
    {
        public const string StandBehindMeFeatId = "feat.devoted-stand-behind-me";
        public const string GotYouFeatId = "feat.devoted-got-you";
        public const string ExactFigureFeatId = "feat.devoted-exact-figure";

        /// <summary>Moves a combatant up to <paramref name="maxFeet"/> toward an ally, stopping beside them. No reactions fire.</summary>
        public static void MoveBeside(Encounter encounter, Combatant mover, Combatant ally, float maxFeet)
        {
            var gap = CombatGeometry.Distance(mover, ally) - CombatGeometry.SpaceFeet;
            if (gap <= CombatGeometry.ToleranceFeet || maxFeet <= 0)
            {
                return;
            }

            mover.Position = encounter.Terrain.PointAlongPath(mover.Position, ally.Position, System.Math.Min(gap, maxFeet));
        }
    }

    /// <summary>
    /// Wren's Devoted move, Stand Behind Me (reaction, once per fight; modeled on the champion's Retributive Strike,
    /// Player Core 2): an enemy's Strike would damage an ally within 15 feet. The ally gains resistance to all of that
    /// damage equal to 2 + Wren's level (applied to each damage type); then Wren Strides up to half her Speed toward
    /// them without triggering reactions.
    /// </summary>
    public sealed class StandBehindMeReaction : IReaction
    {
        public const int RangeFeet = 15;

        private static readonly ReactionTriggerKind[] TriggerKinds = { ReactionTriggerKind.StrikeDamage };

        public string Id => "reaction.stand-behind-me";

        public string Name => "Stand Behind Me";

        public IReadOnlyCollection<ReactionTriggerKind> Kinds => TriggerKinds;

        public static int Resistance(int level) => 2 + level;

        public bool CanReact(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            var ally = trigger.Target;
            return ally != null && ally != reactor && !reactor.IsFoeOf(ally) && reactor.IsFoeOf(trigger.Actor)
                && !reactor.FightUses.Contains(DevotedMoves.StandBehindMeFeatId)
                && trigger.Damage != null && trigger.Damage.Amounts.Any(a => a.Amount > 0)
                && CombatGeometry.Distance(reactor, ally) <= RangeFeet + CombatGeometry.SpaceFeet + CombatGeometry.ToleranceFeet;
        }

        public void React(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            reactor.FightUses.Add(DevotedMoves.StandBehindMeFeatId);
            var ally = trigger.Target;
            var resistance = Resistance(reactor.Creature.Level);
            var before = trigger.Damage.Amounts.Sum(a => a.Amount);
            var amounts = trigger.Damage.Amounts.Select(a => new DamageAmount(a.Type, a.BeforeCritical, System.Math.Max(0, a.Amount - resistance))).ToList();
            trigger.Damage = new DamageRollResult(amounts, trigger.Damage.Rolls, trigger.Damage.Modifiers, trigger.Damage.Critical) { NonMagical = trigger.Damage.NonMagical };
            DevotedMoves.MoveBeside(encounter, reactor, ally, reactor.Creature.MoveSpeed / 2f);
            encounter.Log.Add($"{reactor.Name}: \"Behind me. Now.\" (Stand Behind Me)", $"{ally.Name} resists {resistance} of each damage type: {before - amounts.Sum(a => a.Amount)} damage stopped.");
            encounter.Log.Float(reactor, Name);
        }
    }

    /// <summary>
    /// Tobs's Devoted move, Got You (reaction, once per day): an ally he could reach with one Stride would gain the
    /// dying condition. He Strides to them without triggering reactions; the ally stays conscious at 1 HP instead, and
    /// their wounded value rises by 1.
    /// </summary>
    public sealed class GotYouReaction : IReaction
    {
        private static readonly ReactionTriggerKind[] TriggerKinds = { ReactionTriggerKind.AllyFalling };

        public string Id => "reaction.got-you";

        public string Name => "Got You";

        public IReadOnlyCollection<ReactionTriggerKind> Kinds => TriggerKinds;

        public bool CanReact(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            var ally = trigger.Actor;
            return ally != null && ally != reactor && !reactor.IsFoeOf(ally) && ally.Creature.UsesDyingRules && ally.Creature.HitPoints == 0
                && !reactor.DailyUses.Contains(DevotedMoves.GotYouFeatId) && reactor.Creature.MoveSpeed > 0
                && CombatGeometry.Distance(reactor, ally) <= reactor.Creature.MoveSpeed + CombatGeometry.SpaceFeet + CombatGeometry.ToleranceFeet;
        }

        public void React(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            reactor.DailyUses.Add(DevotedMoves.GotYouFeatId);
            var ally = trigger.Actor;
            DevotedMoves.MoveBeside(encounter, reactor, ally, reactor.Creature.MoveSpeed);
            ally.Creature.SetHitPoints(1);
            var wounded = ally.Creature.Conditions.ValueOf(ConditionCatalog.Wounded) + 1;
            ally.Creature.Conditions.SetValue(ConditionCatalog.Wounded, wounded);
            encounter.Log.Add($"{reactor.Name}: \"Got you. Don't make it weird.\" (Got You)", $"{ally.Name} stays up at 1 HP, wounded {wounded}.");
            encounter.Log.Float(reactor, Name);
        }
    }
}
