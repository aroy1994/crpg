using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Actions;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;

namespace Crpg.Rules.Conditions
{
    /// <summary>One active condition on a creature.</summary>
    public sealed class ConditionInstance
    {
        internal ConditionInstance(ConditionDefinition definition, int value, DiceExpression persistentDamage = null, string damageType = null)
        {
            Definition = definition;
            Value = value;
            PersistentDamage = persistentDamage;
            DamageType = damageType;
        }

        public ConditionDefinition Definition { get; }

        public string Id => Definition.Id;

        /// <summary>The condition's value; 0 for conditions without one.</summary>
        public int Value { get; internal set; }

        /// <summary>Damage dealt each turn, for persistent damage only.</summary>
        public DiceExpression PersistentDamage { get; internal set; }

        /// <summary>Damage type, for persistent damage only.</summary>
        public string DamageType { get; }

        public string DisplayName => DamageType == null ? Definition.DisplayName(Value) : $"persistent {DamageType} damage {PersistentDamage}";
    }

    /// <summary>What a creature's conditions do to the actions it gets this turn.</summary>
    public readonly struct ActionAdjustment
    {
        public ActionAdjustment(int actionsLost, int extraActions)
        {
            ActionsLost = actionsLost;
            ExtraActions = extraActions;
        }

        public int ActionsLost { get; }

        public int ExtraActions { get; }
    }

    /// <summary>
    /// The conditions on one creature. Value conditions keep the higher value when gained again. Conditions a
    /// condition implies (prone brings off-guard) count once, however many sources imply them.
    /// </summary>
    public sealed class ConditionSet
    {
        private readonly Func<string, ConditionDefinition> _resolve;
        private readonly List<ConditionInstance> _instances = new List<ConditionInstance>();

        /// <param name="resolver">Looks up definitions by ID; defaults to <see cref="ConditionCatalog"/>.</param>
        public ConditionSet(Func<string, ConditionDefinition> resolver = null)
        {
            _resolve = resolver ?? ConditionCatalog.Get;
        }

        /// <summary>Conditions applied directly (not the ones they imply).</summary>
        public IReadOnlyList<ConditionInstance> Active => _instances;

        public IEnumerable<ConditionInstance> PersistentDamage => _instances.Where(i => i.PersistentDamage != null);

        /// <summary>Conditions the owner can't gain (a construct's immunity to sickened); set by the creature.</summary>
        public Func<string, bool> Blocks { get; set; }

        /// <summary>Lowers a condition's value as it's gained (Bravery: frightened 1 lower); set by the creature.</summary>
        public Func<string, int, int> AdjustGained { get; set; }

        public void Add(string id, int value = 1)
        {
            Add(_resolve(id), value);
        }

        public void Add(ConditionDefinition definition, int value = 1)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (Blocks != null && Blocks(definition.Id))
            {
                return;
            }

            if (definition.HasValue && AdjustGained != null)
            {
                value = AdjustGained(definition.Id, value);
            }

            if (definition.HasValue && value <= 0)
            {
                return;
            }

            var existing = Find(definition.Id);
            if (existing != null)
            {
                existing.Value = Math.Max(existing.Value, definition.HasValue ? value : 0);
                return;
            }

            _instances.Add(new ConditionInstance(definition, definition.HasValue ? value : 0));
        }

        /// <summary>Sets a value condition to exactly this value (0 or less removes it).</summary>
        public void SetValue(string id, int value)
        {
            if (value <= 0)
            {
                Remove(id);
                return;
            }

            var existing = Find(id);
            if (existing == null)
            {
                Add(id, value);
            }
            else
            {
                existing.Value = value;
            }
        }

        /// <summary>Removes the condition (every instance of it, for persistent damage).</summary>
        public bool Remove(string id)
        {
            return _instances.RemoveAll(i => i.Id == id) > 0;
        }

        /// <summary>True if the condition was applied directly.</summary>
        public bool Has(string id)
        {
            return Find(id) != null;
        }

        /// <summary>True if the condition applies, directly or because another condition implies it.</summary>
        public bool IsAffectedBy(string id)
        {
            return EffectiveIds().Contains(id);
        }

        public int ValueOf(string id)
        {
            return Find(id)?.Value ?? 0;
        }

        /// <summary>
        /// Adds persistent damage. A second source of the same damage type doesn't stack: the one with the
        /// higher average damage is kept.
        /// </summary>
        public void AddPersistentDamage(DiceExpression damage, string damageType)
        {
            if (damage == null)
            {
                throw new ArgumentNullException(nameof(damage));
            }

            if (string.IsNullOrWhiteSpace(damageType))
            {
                throw new ArgumentException("Persistent damage needs a damage type.", nameof(damageType));
            }

            var existing = _instances.FirstOrDefault(i => i.PersistentDamage != null && i.DamageType == damageType);
            if (existing != null)
            {
                if (Average(damage) > Average(existing.PersistentDamage))
                {
                    existing.PersistentDamage = damage;
                }

                return;
            }

            _instances.Add(new ConditionInstance(_resolve(ConditionCatalog.PersistentDamage), 0, damage, damageType));
        }

        public bool RemovePersistentDamage(string damageType)
        {
            return _instances.RemoveAll(i => i.PersistentDamage != null && i.DamageType == damageType) > 0;
        }

        /// <summary>Every modifier the active conditions give, each with its condition as the source.</summary>
        public IEnumerable<Modifier> Modifiers()
        {
            foreach (var instance in _instances)
            {
                foreach (var spec in instance.Definition.Modifiers)
                {
                    yield return spec.ToModifier(instance.DisplayName, instance.Value);
                }
            }

            foreach (var implied in ImpliedOnly())
            {
                foreach (var spec in implied.Modifiers)
                {
                    yield return spec.ToModifier(implied.Name, 0);
                }
            }
        }

        public bool IsImmobilized => EffectiveDefinitions().Any(d => d.Immobilizes);

        /// <summary>
        /// The flat check needed to target another creature (0 if none). Blinded overrides dazzled, so the highest
        /// DC counts.
        /// </summary>
        public int TargetingFlatCheckDc => EffectiveDefinitions().Select(d => d.TargetingFlatCheckDc).DefaultIfEmpty(0).Max();

        /// <summary>The flat check a manipulate action needs (grabbed: DC 5), or 0.</summary>
        /// <summary>The flat check others need to target this creature (concealed, invisible), or 0.</summary>
        public int TargetedFlatCheckDc => EffectiveDefinitions().Select(d => d.TargetedFlatCheckDc).DefaultIfEmpty(0).Max();

        public int ManipulateFlatCheckDc => EffectiveDefinitions().Select(d => d.ManipulateFlatCheckDc).DefaultIfEmpty(0).Max();

        /// <summary>Restrained: the only attack or manipulate action allowed is the one to get free.</summary>
        public bool BlocksAttackAndManipulate => EffectiveDefinitions().Any(d => d.BlocksAttackAndManipulate);

        /// <summary>Fleeing: actions only to get away.</summary>
        public bool MustFlee => EffectiveDefinitions().Any(d => d.MustFlee);

        /// <summary>Paralyzed: only Recall Knowledge and purely mental actions.</summary>
        public bool OnlyMentalActions => EffectiveDefinitions().Any(d => d.OnlyMentalActions);

        /// <summary>Max HP lost to conditions such as drained (level counts as at least 1).</summary>
        public int MaxHitPointReduction(int level)
        {
            return _instances.Sum(i => i.Definition.MaxHitPointsLostPerLevelPerValue * i.Value) * Math.Max(1, level);
        }

        /// <summary>
        /// Works out actions lost and gained as the creature's turn starts, and uses up stunned. Stunned is
        /// applied first and the actions it takes count toward slowed, so the two don't add together.
        /// </summary>
        public ActionAdjustment AdjustActionsAtTurnStart()
        {
            var effective = EffectiveDefinitions().ToList();
            var extra = effective.Any(d => d.ActionEffect == ConditionActionEffect.GainOneAction) ? 1 : 0;
            var available = TurnState.ActionsPerTurn + extra;

            if (effective.Any(d => d.ActionEffect == ConditionActionEffect.NoActions))
            {
                return new ActionAdjustment(available, extra);
            }

            var stunnedLoss = 0;
            foreach (var stunned in _instances.Where(i => i.Definition.ActionEffect == ConditionActionEffect.Stunned).ToList())
            {
                var loss = Math.Min(stunned.Value, available - stunnedLoss);
                stunnedLoss += loss;
                SetValue(stunned.Id, stunned.Value - loss);
            }

            var slowed = _instances
                .Where(i => i.Definition.ActionEffect == ConditionActionEffect.LoseActionsEqualToValue)
                .Select(i => i.Value)
                .DefaultIfEmpty(0)
                .Max();
            var slowedLoss = Math.Max(0, slowed - stunnedLoss);

            return new ActionAdjustment(Math.Min(available, stunnedLoss + slowedLoss), extra);
        }

        /// <summary>Lowers conditions that fade at the end of the turn (frightened). Returns those that changed.</summary>
        public IReadOnlyList<string> DecreaseAtEndOfTurn()
        {
            var changed = new List<string>();
            foreach (var instance in _instances.Where(i => i.Definition.Ending == ConditionEnding.DecreasesAtEndOfTurn).ToList())
            {
                SetValue(instance.Id, instance.Value - 1);
                changed.Add(instance.Id);
            }

            return changed;
        }

        /// <summary>After a full night's rest: conditions such as drained and doomed drop by 1.</summary>
        public void DecreaseAfterRest()
        {
            foreach (var instance in _instances.Where(i => i.Definition.Ending == ConditionEnding.DecreasesAfterRest).ToList())
            {
                SetValue(instance.Id, instance.Value - 1);
            }
        }

        /// <summary>The largest Speed penalty among active conditions (same-kind penalties don't stack).</summary>
        public int SpeedPenalty => EffectiveDefinitions().Select(d => d.SpeedPenalty).DefaultIfEmpty(0).Max();

        private ConditionInstance Find(string id)
        {
            return _instances.FirstOrDefault(i => i.Id == id && i.PersistentDamage == null);
        }

        private IEnumerable<ConditionDefinition> EffectiveDefinitions()
        {
            return _instances.Select(i => i.Definition).Concat(ImpliedOnly());
        }

        private HashSet<string> EffectiveIds()
        {
            return new HashSet<string>(EffectiveDefinitions().Select(d => d.Id));
        }

        /// <summary>Conditions implied (transitively) by active ones that aren't themselves active.</summary>
        private IEnumerable<ConditionDefinition> ImpliedOnly()
        {
            var direct = new HashSet<string>(_instances.Select(i => i.Id));
            var seen = new HashSet<string>(direct);
            var queue = new Queue<string>(_instances.SelectMany(i => i.Definition.Implies));
            while (queue.Count > 0)
            {
                var id = queue.Dequeue();
                if (!seen.Add(id))
                {
                    continue;
                }

                var definition = _resolve(id);
                yield return definition;
                foreach (var next in definition.Implies)
                {
                    queue.Enqueue(next);
                }
            }
        }

        private static double Average(DiceExpression dice)
        {
            return (dice.Minimum + dice.Maximum) / 2.0;
        }
    }
}
