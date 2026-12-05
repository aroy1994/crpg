using System;
using System.Collections.Generic;
using System.Linq;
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

        public abstract int MaxHitPoints { get; }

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

        /// <summary>CoreAttribute used for class DC (a character's class key attribute).</summary>
        public CoreAttribute KeyAttribute { get; set; } = CoreAttribute.Strength;

        /// <summary>CoreAttribute used for spell attack and spell DC; null if the creature doesn't cast spells.</summary>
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

        /// <summary>Modifiers from the creature's own state (conditions, from 4-2e) that might apply to any statistic.</summary>
        protected virtual IEnumerable<Modifier> SituationalModifiers()
        {
            return Enumerable.Empty<Modifier>();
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
