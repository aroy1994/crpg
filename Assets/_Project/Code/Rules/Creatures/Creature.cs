using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Actions;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Rules.Creatures
{
    /// <summary>
    /// Anything that takes part in the rules: player characters and companions (<see cref="Character"/>) and
    /// stat-block creatures (<see cref="StatBlockCreature"/>). Holds the shared logic that turns base numbers plus
    /// situational modifiers into statistics.
    /// </summary>
    public abstract class Creature
    {
        protected Creature(string name, int level)
        {
            Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("A creature needs a name.", nameof(name)) : name;
            Level = level;
        }

        public string Name { get; }

        public int Level { get; protected set; }

        /// <summary>Land Speed in feet.</summary>
        public int Speed { get; set; } = 25;

        /// <summary>Max HP before conditions (from ancestry/class/level, or the stat block).</summary>
        public abstract int BaseMaxHitPoints { get; }

        /// <summary>Max HP after conditions that lower it (drained).</summary>
        public int MaxHitPoints => Math.Max(0, BaseMaxHitPoints - Conditions.MaxHitPointReduction(Level));

        public ConditionSet Conditions { get; } = new ConditionSet();

        public TurnState Turn { get; } = new TurnState();

        public bool IsDead { get; private set; }

        /// <summary>Unconscious, stunned and dead creatures can't act, including reactions.</summary>
        public bool CanAct => !IsDead && !Conditions.IsAffectedBy(ConditionCatalog.Unconscious) && Conditions.ValueOf(ConditionCatalog.Stunned) == 0;

        public bool IsDying => Conditions.ValueOf(ConditionCatalog.Dying) > 0;

        /// <summary>The dying value at which the creature dies: 4, lowered by doomed.</summary>
        public int DeathThreshold => Math.Max(1, DyingRules.BaseDeathThreshold - Conditions.ValueOf(ConditionCatalog.Doomed));

        /// <summary>
        /// Starts this creature's turn: a recovery check if dying, then actions refreshed with conditions
        /// applied (stunned, slowed, quickened, unconscious).
        /// </summary>
        public TurnStartReport StartTurn(IDiceRoller roller)
        {
            CheckResult recovery = null;
            if (!IsDead && IsDying)
            {
                recovery = RecoveryCheck(roller);
            }

            var adjustment = IsDead
                ? new ActionAdjustment(TurnState.ActionsPerTurn, 0)
                : Conditions.AdjustActionsAtTurnStart();
            Turn.StartTurn(adjustment.ActionsLost, adjustment.ExtraActions);
            return new TurnStartReport(recovery, adjustment.ActionsLost, adjustment.ExtraActions);
        }

        /// <summary>Ends this creature's turn: persistent damage and its flat checks, then fading conditions.</summary>
        public TurnEndReport EndTurn(IDiceRoller roller)
        {
            var ticks = new List<PersistentDamageTick>();
            foreach (var persistent in Conditions.PersistentDamage.ToList())
            {
                var damage = persistent.PersistentDamage.Roll(roller);
                var damageTaken = TakePersistentDamage(damage.Total, persistent.DamageType);
                var flatCheck = Check.Flat(roller, DyingRules.PersistentDamageFlatCheckDc);
                var ended = flatCheck.Degree.IsSuccess();
                if (ended)
                {
                    Conditions.RemovePersistentDamage(persistent.DamageType);
                }

                ticks.Add(new PersistentDamageTick(persistent.DamageType, damage, damageTaken, flatCheck, ended));
            }

            Conditions.DecreaseAtEndOfTurn();
            return new TurnEndReport(ticks);
        }

        /// <summary>Spends actions or a reaction if the creature can act and has them left.</summary>
        public bool TryUse(ActionCost cost)
        {
            return CanAct && Turn.TryUse(cost);
        }

        /// <summary>Feet the creature could still move this turn; 0 if immobilized.</summary>
        public int MaxMovementFeet => Conditions.IsImmobilized || !CanAct ? 0 : Turn.MaxMovementFeet(Speed);

        /// <summary>
        /// Starts or worsens dying. A creature not yet dying gains the amount plus its wounded value; one
        /// already dying adds just the amount.
        /// </summary>
        public void GainDying(int amount)
        {
            if (amount < 1 || IsDead)
            {
                return;
            }

            var current = Conditions.ValueOf(ConditionCatalog.Dying);
            var value = current > 0 ? current + amount : amount + Conditions.ValueOf(ConditionCatalog.Wounded);
            Conditions.Add(ConditionCatalog.Unconscious);
            SetDying(value);
        }

        /// <summary>Stops dying: dying is removed and wounded goes up by 1. The creature stays unconscious.</summary>
        public void LoseDying()
        {
            if (!Conditions.Remove(ConditionCatalog.Dying))
            {
                return;
            }

            Conditions.SetValue(ConditionCatalog.Wounded, Conditions.ValueOf(ConditionCatalog.Wounded) + 1);
        }

        /// <summary>Flat check against 10 + dying: crit success -2, success -1, failure +1, crit failure +2.</summary>
        public CheckResult RecoveryCheck(IDiceRoller roller)
        {
            var dying = Conditions.ValueOf(ConditionCatalog.Dying);
            var result = Check.Flat(roller, DyingRules.RecoveryCheckBaseDc + dying);
            SetDying(dying + DyingRules.RecoveryChange(result.Degree));
            return result;
        }

        /// <summary>Marks the creature dead (dying reached its threshold, or massive damage).</summary>
        public void Die()
        {
            IsDead = true;
        }

        /// <summary>Applies persistent damage taken at end of turn. Damage handling arrives in 4-2f; returns damage taken.</summary>
        protected virtual int TakePersistentDamage(int amount, string damageType)
        {
            return 0;
        }

        private void SetDying(int value)
        {
            if (value <= 0)
            {
                LoseDying();
                return;
            }

            Conditions.SetValue(ConditionCatalog.Dying, value);
            if (value >= DeathThreshold)
            {
                Die();
            }
        }

        public StatisticValue GetStatistic(string id, IEnumerable<Modifier> extraModifiers = null)
        {
            return Build(DefinitionFor(id), extraModifiers);
        }

        public StatisticValue GetStatistic(StatisticDefinition definition, IEnumerable<Modifier> extraModifiers = null)
        {
            return Build(definition, extraModifiers);
        }

        public StatisticValue ArmorClass(IEnumerable<Modifier> extraModifiers = null)
        {
            var tags = new[] { StandardStatistics.ArmorClass, StatTags.ArmorClass, StatTags.Dc, StatTags.DexterityBased };
            return Combine(StandardStatistics.ArmorClass, tags, ArmorClassBaseModifiers(), extraModifiers);
        }

        public StatisticValue AttackRoll(WeaponProfile weapon, IEnumerable<Modifier> extraModifiers = null)
        {
            if (weapon == null)
            {
                throw new ArgumentNullException(nameof(weapon));
            }

            var attribute = AttackAttribute(weapon);
            var tags = new[]
            {
                StatTags.Check,
                StatTags.Attack,
                weapon.IsRanged ? StatTags.RangedAttack : StatTags.MeleeAttack,
                AttributeSet.Tag(attribute),
            };

            return Combine("attack." + weapon.Name, tags, AttackBaseModifiers(weapon, attribute), extraModifiers);
        }

        /// <summary>Attribute used for class DC (a character's class key attribute).</summary>
        public CoreAttribute KeyAttribute { get; set; } = CoreAttribute.Strength;

        /// <summary>Attribute used for spell attack and spell DC; null if the creature doesn't cast spells.</summary>
        public CoreAttribute? SpellcastingAttribute { get; set; }

        /// <summary>The definition a statistic ID resolves to.</summary>
        protected StatisticDefinition DefinitionFor(string id)
        {
            switch (id)
            {
                case StandardStatistics.ClassDc:
                    return StandardStatistics.ForAttribute(id, KeyAttribute);
                case StandardStatistics.SpellAttack:
                case StandardStatistics.SpellDc:
                    if (SpellcastingAttribute == null)
                    {
                        throw new InvalidOperationException($"{Name} has no spellcasting attribute.");
                    }

                    return StandardStatistics.ForAttribute(id, SpellcastingAttribute.Value);
            }

            return id.StartsWith("skill.lore.", StringComparison.Ordinal)
                ? StandardStatistics.Lore(id.Substring("skill.lore.".Length))
                : StandardStatistics.Get(id);
        }

        /// <summary>The non-situational parts of a statistic: attribute and proficiency, or a stat block's number.</summary>
        protected abstract IEnumerable<Modifier> BaseModifiers(StatisticDefinition definition);

        protected abstract IEnumerable<Modifier> ArmorClassBaseModifiers();

        protected abstract IEnumerable<Modifier> AttackBaseModifiers(WeaponProfile weapon, CoreAttribute attribute);

        protected virtual CoreAttribute AttackAttribute(WeaponProfile weapon)
        {
            return weapon.IsRanged ? CoreAttribute.Dexterity : CoreAttribute.Strength;
        }

        /// <summary>Modifiers from the creature's own state (its conditions) that might apply to any statistic.</summary>
        protected virtual IEnumerable<Modifier> SituationalModifiers()
        {
            return Conditions.Modifiers();
        }

        private StatisticValue Build(StatisticDefinition definition, IEnumerable<Modifier> extraModifiers)
        {
            return Combine(definition.Id, definition.Tags, BaseModifiers(definition), extraModifiers);
        }

        private StatisticValue Combine(string id, IReadOnlyCollection<string> tags, IEnumerable<Modifier> baseModifiers, IEnumerable<Modifier> extraModifiers)
        {
            var all = baseModifiers
                .Concat(SituationalModifiers())
                .Concat(extraModifiers ?? Enumerable.Empty<Modifier>())
                .Where(m => m.AppliesTo(tags));

            return new StatisticValue(id, tags, ModifierBreakdown.Resolve(all));
        }
    }
}
