using System;
using System.Collections.Generic;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Rules.Creatures
{
    /// <summary>
    /// A creature defined by a stat block: its statistics are given as finished numbers rather than built from
    /// attributes and proficiency. Level has no cap (stat blocks run from −1 to 25 and beyond).
    /// </summary>
    public sealed class StatBlockCreature : Creature
    {
        private const string StatBlockSource = "stat block";

        private readonly Dictionary<string, int> _modifiers = new Dictionary<string, int>();

        public StatBlockCreature(string name, int level, int armorClass, int maxHitPoints)
            : base(name, level)
        {
            ArmorClassValue = armorClass;
            BaseMaxHitPoints = maxHitPoints;
        }

        public int ArmorClassValue { get; set; }

        /// <summary>The AC once construct armor breaks (null when it has none).</summary>
        public int? BrokenArmorClass { get; set; }

        public override int BaseMaxHitPoints { get; }

        /// <summary>Stat-block foes die at 0 HP unless content says otherwise.</summary>
        public override bool UsesDyingRules => KnockedOutAtZeroHitPoints;

        /// <summary>Set for creatures that should be knocked out, not killed, at 0 HP (they then follow the dying rules).</summary>
        public bool KnockedOutAtZeroHitPoints { get; set; }

        /// <summary>Sets a statistic's modifier (e.g. "perception" +12, or class/spell DC as its full DC value).</summary>
        public StatBlockCreature With(string statisticId, int value)
        {
            _modifiers[statisticId] = value;
            return this;
        }

        protected override IEnumerable<Modifier> BaseModifiers(StatisticDefinition definition)
        {
            if (!_modifiers.TryGetValue(definition.Id, out var value))
            {
                // Stat blocks list only notable skills; anything else uses the attribute modifier the
                // block gives, or 0 when it gives none.
                _modifiers.TryGetValue(AttributeKey(definition.Attribute), out value);
            }

            // DC statistics in a stat block are written as the full DC; store the part above 10.
            var number = definition.IsDc && _modifiers.ContainsKey(definition.Id) ? value - StatisticValue.DcBase : value;
            yield return new Modifier(StatBlockSource, number, ModifierType.Base);
        }

        protected override IEnumerable<Modifier> ArmorClassBaseModifiers()
        {
            var ac = ArmorBroken && BrokenArmorClass.HasValue ? BrokenArmorClass.Value : ArmorClassValue;
            yield return new Modifier(StatBlockSource, ac - StatisticValue.DcBase, ModifierType.Base);
        }

        protected override IEnumerable<Modifier> AttackBaseModifiers(WeaponProfile weapon, CoreAttribute attribute)
        {
            if (weapon.FixedAttackBonus == null)
            {
                throw new InvalidOperationException($"{Name}'s attack \"{weapon.Name}\" needs a fixed attack bonus.");
            }

            yield return new Modifier(StatBlockSource, weapon.FixedAttackBonus.Value, ModifierType.Base);
        }

        public override int AttributeModifier(CoreAttribute attribute)
        {
            return _modifiers.TryGetValue(AttributeKey(attribute), out var value) ? value : 0;
        }

        /// <summary>Key for an attribute modifier given in the stat block, e.g. AttributeKey(Strength) = "attribute.strength".</summary>
        public static string AttributeKey(CoreAttribute attribute)
        {
            return "attribute." + attribute.ToString().ToLowerInvariant();
        }
    }
}
