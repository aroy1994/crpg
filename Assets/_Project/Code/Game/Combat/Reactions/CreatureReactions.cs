using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Movement;

namespace Crpg.Game.Combat.Reactions
{
    /// <summary>Reactions only stat-block creatures have, switched on by an ability's "reaction" key.</summary>
    public static class CreatureReactions
    {
        public const string WingThrashKey = "wing-thrash";
        public const string ResponsiveRecoveryKey = "responsive-recovery";

        public static readonly WingThrashReaction WingThrash = new WingThrashReaction();
        public static readonly ResponsiveRecoveryReaction ResponsiveRecovery = new ResponsiveRecoveryReaction();

        public static IEnumerable<IReaction> For(Combatant combatant)
        {
            var abilities = combatant.Abilities;
            if (abilities == null)
            {
                yield break;
            }

            if (abilities.WithReaction(WingThrashKey) != null)
            {
                yield return WingThrash;
            }

            if (abilities.WithReaction(ResponsiveRecoveryKey) != null)
            {
                yield return ResponsiveRecovery;
            }
        }
    }

    /// <summary>A Strike made as a reaction: outside the turn, so the multiple attack penalty doesn't touch it.</summary>
    public sealed class ReactionStrikeAttack : StrikeAction
    {
        private readonly string _name;

        public ReactionStrikeAttack(CombatWeapon weapon, string name)
            : base(weapon)
        {
            _name = name;
        }

        public override string Id => "action.reaction-strike:" + Weapon.Id;

        public override string Name => _name;

        protected override bool UsesMultipleAttackPenalty => false;
    }

    /// <summary>
    /// Wing Thrash (giant bat, Monster Core): when an adjacent enemy damages it, one or two wing Strikes, one at that
    /// enemy and one at another adjacent creature.
    /// </summary>
    public sealed class WingThrashReaction : IReaction
    {
        private static readonly ReactionTriggerKind[] TriggerKinds = { ReactionTriggerKind.DamagedBy };

        public string Id => "reaction.wing-thrash";

        public string Name => "Wing Thrash";

        public IReadOnlyCollection<ReactionTriggerKind> Kinds => TriggerKinds;

        private static CombatWeapon Wing(Combatant reactor) => reactor.Weapons.FirstOrDefault(w => w.Name == "wing") ?? reactor.MeleeWeapon;

        public bool CanReact(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            var wing = Wing(reactor);
            return trigger.Target == reactor && wing != null && reactor.CanFight && reactor.IsFoeOf(trigger.Actor) && !trigger.Actor.IsRemoved
                && CombatGeometry.InReach(reactor, trigger.Actor, wing);
        }

        public void React(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            var wing = Wing(reactor);
            encounter.Log.Float(reactor, Name);
            new ReactionStrikeAttack(wing, Name).Execute(encounter, reactor, ActionTarget.For(trigger.Actor));
            var second = encounter.FoesOf(reactor).FirstOrDefault(f => f != trigger.Actor && f.CanFight && CombatGeometry.InReach(reactor, f, wing));
            if (second != null && reactor.CanFight)
            {
                new ReactionStrikeAttack(wing, Name).Execute(encounter, reactor, ActionTarget.For(second));
            }
        }
    }

    /// <summary>
    /// Responsive Recovery (lawbringer warpriest, Monster Core): when an ally is reduced to 0 HP, Stride toward them and
    /// cast the 2-action heal on them before they fall; they stay standing.
    /// </summary>
    public sealed class ResponsiveRecoveryReaction : IReaction
    {
        private static readonly ReactionTriggerKind[] TriggerKinds = { ReactionTriggerKind.AllyFalling };

        public const int HealActions = 2;

        public string Id => "reaction.responsive-recovery";

        public string Name => "Responsive Recovery";

        public IReadOnlyCollection<ReactionTriggerKind> Kinds => TriggerKinds;

        public bool CanReact(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            var ally = trigger.Actor;
            if (ally == reactor || reactor.IsFoeOf(ally) || !reactor.CanFight || ally.Creature.HarmedByVitality)
            {
                return false;
            }

            var heal = HealOption(reactor);
            if (heal == null)
            {
                return false;
            }

            var range = SpellResolver.RangeFeet(heal.Spell, SpellNumbers.For(heal, HealActions));
            return CombatGeometry.Distance(reactor, ally) <= range + reactor.Creature.MoveSpeed + CombatGeometry.ToleranceFeet;
        }

        public void React(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            var ally = trigger.Actor;
            var heal = HealOption(reactor);
            var range = SpellResolver.RangeFeet(heal.Spell, SpellNumbers.For(heal, HealActions));
            encounter.Log.Float(reactor, Name);
            if (CombatGeometry.Distance(reactor, ally) > range)
            {
                var toward = encounter.Terrain.PointAlongPath(reactor.Position, ally.Position, CombatGeometry.Distance(reactor, ally) - range + CombatGeometry.ToleranceFeet);
                var walk = GroundPoint.Distance(reactor.Position, toward);
                reactor.Position = encounter.Terrain.PointAlongPath(reactor.Position, ally.Position, System.Math.Min(walk, reactor.Creature.MoveSpeed));
            }

            // The heal lands before the ally falls: its HP is still at 0 when the spell restores it.
            SpellResolver.Cast(encounter, reactor, heal, HealActions, ActionTarget.For(ally));
        }

        private static Crpg.Game.Spells.SpellCastOption HealOption(Combatant reactor)
        {
            var spells = reactor.Abilities?.WithReaction(CreatureReactions.ResponsiveRecoveryKey)?.Use?.Spells;
            return spells == null ? null : reactor.Abilities.CastOptions().Where(o => spells.Contains(o.Spell.Id)).OrderBy(o => o.Rank).LastOrDefault();
        }
    }
}
