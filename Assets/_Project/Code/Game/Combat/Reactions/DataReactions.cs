using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat.Actions;
using Crpg.Rules.Damage;
using Crpg.Rules.Modifiers;

namespace Crpg.Game.Combat.Reactions
{
    /// <summary>
    /// HH-1 (G5): a reaction set in a feat's or class feature's data. It answers its triggers when they concern the
    /// right creature, and then resists the triggering damage, adds AC against the triggering attack and/or Strikes
    /// the triggering foe.
    /// </summary>
    public sealed class DataReaction : IReaction
    {
        private readonly FeatReactionData _rules;
        private readonly string _sourceId;
        private readonly ReactionTriggerKind[] _kinds;

        public DataReaction(string sourceId, string name, FeatReactionData rules)
        {
            _sourceId = sourceId;
            _rules = rules;
            Name = name;
            _kinds = rules.Triggers.Select(t => Enum.TryParse<ReactionTriggerKind>(t, true, out var k) ? (ReactionTriggerKind?)k : null)
                .Where(k => k.HasValue).Select(k => k.Value).ToArray();
        }

        public string Id => "reaction." + _sourceId.Substring(_sourceId.IndexOf('.') + 1);

        public string Name { get; }

        public IReadOnlyCollection<ReactionTriggerKind> Kinds => _kinds;

        /// <summary>The trigger names the data may use (they must name a ReactionTriggerKind).</summary>
        public static bool IsTrigger(string name) => Enum.TryParse<ReactionTriggerKind>(name, true, out _);

        public int Resistance(int level) => _rules.ResistanceFlat + (_rules.ResistancePerLevel * level);

        public bool CanReact(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            var foe = trigger.Actor;
            if (foe == null || foe.IsRemoved || !reactor.IsFoeOf(foe))
            {
                return false;
            }

            if (_rules.OncePerFight && reactor.FightUses.Contains(_sourceId))
            {
                return false;
            }

            if (_rules.Costs != null && ResourcePools.Left(reactor, _rules.Costs) <= 0)
            {
                return false;
            }

            if (!TargetFits(reactor, trigger.Target))
            {
                return false;
            }

            var inReach = reactor.MeleeWeapon != null && CombatGeometry.InReach(reactor, foe, reactor.MeleeWeapon);
            if (_rules.ActorInReach && !inReach)
            {
                return false;
            }

            var resists = Resistance(reactor.Creature.Level) > 0 && trigger.Damage != null && trigger.Damage.Amounts.Any(a => a.Amount > 0);
            var guards = _rules.ArmorClassBonus > 0 && trigger.Attack == null;
            var strikes = _rules.Strike && inReach;
            return resists || guards || strikes;
        }

        public void React(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            if (_rules.OncePerFight)
            {
                reactor.FightUses.Add(_sourceId);
            }

            if (_rules.Costs != null)
            {
                ResourcePools.Spend(reactor, _rules.Costs);
            }

            encounter.Log.Float(reactor, Name);
            var details = new List<string>();
            var resistance = Resistance(reactor.Creature.Level);
            if (resistance > 0 && trigger.Damage != null)
            {
                var before = trigger.Damage.Amounts.Sum(a => a.Amount);
                var amounts = trigger.Damage.Amounts.Select(a => new DamageAmount(a.Type, a.BeforeCritical, Math.Max(0, a.Amount - resistance))).ToList();
                trigger.Damage = new DamageRollResult(amounts, trigger.Damage.Rolls, trigger.Damage.Modifiers, trigger.Damage.Critical) { NonMagical = trigger.Damage.NonMagical };
                details.Add($"{(trigger.Target ?? reactor).Name} resists {resistance} of each damage type: {before - amounts.Sum(a => a.Amount)} damage stopped.");
            }

            if (_rules.ArmorClassBonus > 0)
            {
                trigger.ArmorClassModifiers.Add(new Modifier(Name, _rules.ArmorClassBonus, ModifierType.Circumstance));
                details.Add($"+{_rules.ArmorClassBonus} AC against this attack.");
            }

            encounter.Log.Add($"{reactor.Name} uses {Name}.", details.ToArray());
            if (_rules.Strike && reactor.MeleeWeapon != null && !trigger.Actor.IsRemoved && CombatGeometry.InReach(reactor, trigger.Actor, reactor.MeleeWeapon))
            {
                new ReactiveStrikeAttack(reactor.MeleeWeapon).Execute(encounter, reactor, ActionTarget.For(trigger.Actor));
            }
        }

        private bool TargetFits(Combatant reactor, Combatant target)
        {
            switch (_rules.Target)
            {
                case FeatReactionData.Self:
                    return target == reactor;
                case FeatReactionData.Ally:
                    return target != null && target != reactor && !reactor.IsFoeOf(target) && InRange(reactor, target);
                case FeatReactionData.SelfOrAlly:
                    return target == reactor || (target != null && !reactor.IsFoeOf(target) && InRange(reactor, target));
                default:
                    return true;
            }
        }

        private bool InRange(Combatant reactor, Combatant target)
        {
            return _rules.RangeFeet <= 0 || CombatGeometry.Distance(reactor, target) <= _rules.RangeFeet + CombatGeometry.SpaceFeet + CombatGeometry.ToleranceFeet;
        }
    }

    /// <summary>
    /// HH-1 (G2): counted resources (versatile vials, pools of uses). A use is recorded as "resource.x#n" in the
    /// combatant's daily or per-fight uses, so it rides the existing rest and save handling.
    /// </summary>
    public static class ResourcePools
    {
        public static int Max(Combatant who, string id) => who.ResourceMax.TryGetValue(id, out var max) ? max : 0;

        public static int Spent(Combatant who, string id) => Uses(who, id).Count(u => u.StartsWith(id + "#", StringComparison.Ordinal));

        public static int Left(Combatant who, string id) => Math.Max(0, Max(who, id) - Spent(who, id));

        public static void Spend(Combatant who, string id)
        {
            Uses(who, id).Add(id + "#" + (Spent(who, id) + 1));
        }

        /// <summary>The count a pool gives at this level, plus an attribute modifier if it names one.</summary>
        public static int CountAt(ResourcePoolData pool, int level, Func<string, int> attribute)
        {
            var row = pool.Counts.Where(c => c.Level <= level).OrderByDescending(c => c.Level).FirstOrDefault();
            var count = row?.Count ?? 0;
            if (!string.IsNullOrEmpty(pool.AddAttribute))
            {
                count += attribute(pool.AddAttribute);
            }

            return Math.Max(0, count);
        }

        private static ISet<string> Uses(Combatant who, string id)
        {
            return who.ResourceRefill.TryGetValue(id, out var refill) && refill == ResourcePoolData.Fight ? who.FightUses : who.DailyUses;
        }
    }
}
