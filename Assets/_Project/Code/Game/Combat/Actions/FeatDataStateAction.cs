using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Combat.Actions
{
    /// <summary>
    /// HH-1 (G1): an action whose rules are all in a feat's or class feature's <see cref="FeatActionData"/>: it puts
    /// bonuses, conditions, temporary HP or extra Strike damage on its user (or an ally or foe) for a while. Each effect
    /// carries the feat's ID as its <see cref="CombatEffect.StateId"/>, so "while raging" and "ends your stance" work.
    /// </summary>
    public sealed class FeatDataStateAction : ICombatAction
    {
        private readonly string _sourceId;
        private readonly string _name;
        private readonly string _actions;
        private readonly FeatActionData _rules;

        public FeatDataStateAction(string sourceId, string name, string actions, FeatActionData rules)
        {
            _sourceId = sourceId ?? throw new ArgumentNullException(nameof(sourceId));
            _name = name;
            _actions = actions;
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        public static FeatDataStateAction From(FeatData feat) => new FeatDataStateAction(feat.Id, feat.Name, feat.Actions, feat.ActionRules);

        public static FeatDataStateAction From(ClassFeatureData feature) => new FeatDataStateAction(feature.Id, feature.Name, feature.Actions, feature.ActionRules);

        public string Id => "action." + _sourceId.Substring(_sourceId.IndexOf('.') + 1);

        public string Name => _name;

        public string SourceId => _sourceId;

        public FeatActionData Rules => _rules;

        public ActionTargetKind TargetKind => _rules.Target == FeatActionData.Foe ? ActionTargetKind.Enemy : _rules.Target == FeatActionData.Ally ? ActionTargetKind.Ally : ActionTargetKind.None;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => int.TryParse(_actions, out var n) ? n : 0;

        /// <summary>True while the state this action makes is on <paramref name="who"/>.</summary>
        public static bool HasState(Combatant who, string stateId) => who.Effects.Any(e => e.StateId == stateId);

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (_rules.OncePerTurn && actor.TurnUses.Contains(_sourceId))
            {
                return "Once a turn.";
            }

            if (_rules.OncePerFight && actor.FightUses.Contains(_sourceId))
            {
                return "Once a fight.";
            }

            if (_rules.Costs != null && Reactions.ResourcePools.Left(actor, _rules.Costs) <= 0)
            {
                return "None left.";
            }

            if (_rules.RequiresState.Count > 0 && !_rules.RequiresState.Any(s => HasState(actor, s)))
            {
                return "Needs " + string.Join(" or ", _rules.RequiresState.Select(StateName)) + ".";
            }

            var blocked = _rules.BlockedByConditions.FirstOrDefault(c => actor.Creature.Conditions.IsAffectedBy(c));
            if (blocked != null)
            {
                return "Not while " + blocked.Substring(blocked.IndexOf('.') + 1) + ".";
            }

            if (_rules.CooldownRounds > 0 && actor.StateEndedRound.TryGetValue(_sourceId, out var ended) && encounter.Round - ended < _rules.CooldownRounds)
            {
                return "Not again yet.";
            }

            if (_rules.Target == FeatActionData.Self)
            {
                return _rules.Stance && actor.Effects.Any(e => e.StateId == _sourceId) ? "Already in this stance." : null;
            }

            var other = target.Creature;
            if (other == null)
            {
                return _rules.Target == FeatActionData.Foe ? "Choose a foe." : "Choose an ally.";
            }

            if (_rules.Target == FeatActionData.Foe ? !actor.IsFoeOf(other) : actor.IsFoeOf(other))
            {
                return _rules.Target == FeatActionData.Foe ? "Choose a foe." : "Choose an ally.";
            }

            if (_rules.RangeFeet > 0 && CombatGeometry.Distance(actor, other) > _rules.RangeFeet + CombatGeometry.Radius(other))
            {
                return $"Out of range ({_rules.RangeFeet} ft).";
            }

            return null;
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var who = _rules.Target == FeatActionData.Self ? actor : target.Creature;
            if (_rules.OncePerTurn)
            {
                actor.TurnUses.Add(_sourceId);
            }

            if (_rules.OncePerFight)
            {
                actor.FightUses.Add(_sourceId);
            }

            if (_rules.Costs != null)
            {
                Reactions.ResourcePools.Spend(actor, _rules.Costs);
            }

            if (_rules.Stance)
            {
                foreach (var old in actor.Effects.Where(e => e.IsStance).ToList())
                {
                    CombatEffects.Remove(actor, old);
                }
            }

            // Taking the state again refreshes it rather than stacking it.
            foreach (var old in who.Effects.Where(e => e.StateId == _sourceId).ToList())
            {
                CombatEffects.Remove(who, old);
            }

            var parts = new List<string>();
            foreach (var effect in Effects(actor, who))
            {
                effect.StateId = _sourceId;
                effect.IsStance = _rules.Stance;
                var source = _sourceId;
                var owner = actor;
                effect.OnEnd = _ => owner.StateEndedRound[source] = encounter.Round;
                Time(encounter, actor, effect);
                encounter.AddEffect(who, effect);
            }

            parts.AddRange(Describe());
            if (_rules.TempHp != null)
            {
                var hp = TempHp(actor);
                if (hp > 0)
                {
                    who.Creature.GainTemporaryHitPoints(hp);
                    parts.Add($"{hp} temporary HP");
                }
            }

            var summary = _rules.Log != null
                ? string.Format(_rules.Log, actor.Name, who.Name)
                : who == actor ? $"{actor.Name} uses {Name}." : $"{actor.Name} uses {Name} on {who.Name}.";
            if (parts.Count > 0)
            {
                summary += " (" + string.Join("; ", parts) + ")";
            }

            encounter.Log.Add(summary);
            encounter.Log.Float(who, Name);
            return new ActionOutcome(summary);
        }

        /// <summary>The temporary HP the action gives: fixed + level × per level + an attribute modifier.</summary>
        public int TempHp(Combatant actor)
        {
            var rule = _rules.TempHp;
            var attribute = rule.Attribute != null && Enum.TryParse<CoreAttribute>(rule.Attribute, true, out var a) ? actor.Creature.AttributeModifier(a) : 0;
            return Math.Max(0, rule.Fixed + (rule.PerLevel * actor.Creature.Level) + attribute);
        }

        private IEnumerable<CombatEffect> Effects(Combatant actor, Combatant who)
        {
            foreach (var bonus in _rules.Bonuses)
            {
                if (bonus.Speed != 0)
                {
                    yield return new CombatEffect(Name, CombatEffectKind.SpeedBonus, actor, bonus.Speed);
                }

                if (bonus.Value != 0)
                {
                    var type = TypeOf(bonus.Type);
                    yield return new CombatEffect(Name, CombatEffectKind.Modifier, actor) { Bonus = new Modifier(Name, bonus.Value, type, bonus.Targets), RollKinds = bonus.Targets.ToArray() };
                }
            }

            foreach (var condition in _rules.Conditions)
            {
                yield return new CombatEffect(Name, CombatEffectKind.Condition, actor, condition.Value) { ConditionId = condition.Id };
            }

            var damage = _rules.StrikeDamage;
            if (damage != null)
            {
                yield return new CombatEffect(Name, CombatEffectKind.StrikeDamage, actor, damage.Value)
                {
                    Dice = string.IsNullOrWhiteSpace(damage.Dice) ? null : DiceExpression.Parse(damage.Dice),
                    DamageType = damage.DamageType,
                    MeleeOnly = damage.MeleeOnly,
                    ModifierType = TypeOf(damage.Type),
                };
            }

            if (_rules.Stance && _rules.Bonuses.Count == 0 && _rules.Conditions.Count == 0 && damage == null)
            {
                // A stance whose benefits are read elsewhere still needs something to hold it.
                yield return new CombatEffect(Name, CombatEffectKind.Modifier, actor) { Bonus = new Modifier(Name, 0, ModifierType.Untyped, new[] { "none" }) };
            }
        }

        private void Time(Encounter encounter, Combatant actor, CombatEffect effect)
        {
            switch (_rules.Duration)
            {
                case FeatActionData.UntilStartOfNextTurn:
                    effect.UntilStartOfNextTurn(actor);
                    break;
                case FeatActionData.ForRounds:
                    effect.ForRounds(actor, _rules.Rounds);
                    break;
                case FeatActionData.ForMinute:
                    effect.ForRounds(actor, CombatEffect.RoundsPerMinute);
                    break;
                case FeatActionData.ForFight:
                    effect.ForRounds(actor, int.MaxValue / 2);
                    break;
                default:
                    effect.UntilEndOfTurn(encounter, actor, next: false);
                    break;
            }
        }

        private IEnumerable<string> Describe()
        {
            foreach (var bonus in _rules.Bonuses)
            {
                if (bonus.Value != 0)
                {
                    yield return $"{bonus.Value:+0;-0} {bonus.Type} to {string.Join(", ", bonus.Targets)}";
                }

                if (bonus.Speed != 0)
                {
                    yield return $"+{bonus.Speed} ft Speed";
                }
            }

            foreach (var condition in _rules.Conditions)
            {
                var name = condition.Id.Substring(condition.Id.IndexOf('.') + 1);
                yield return condition.Value > 1 ? $"{name} {condition.Value}" : name;
            }

            var damage = _rules.StrikeDamage;
            if (damage != null)
            {
                var amount = string.IsNullOrWhiteSpace(damage.Dice) ? $"+{damage.Value}" : "+" + damage.Dice;
                yield return $"{amount}{(damage.DamageType != null ? " " + damage.DamageType : string.Empty)} damage on {(damage.MeleeOnly ? "melee " : string.Empty)}Strikes";
            }
        }

        private static ModifierType TypeOf(string type)
        {
            switch (type)
            {
                case "item":
                    return ModifierType.Item;
                case "circumstance":
                    return ModifierType.Circumstance;
                case "untyped":
                    return ModifierType.Untyped;
                default:
                    return ModifierType.Status;
            }
        }

        private static string StateName(string id) => id.Substring(id.IndexOf('.') + 1).Replace('-', ' ');
    }
}
