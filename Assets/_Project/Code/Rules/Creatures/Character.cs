using System;
using System.Collections.Generic;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Rules.Creatures
{
    /// <summary>
    /// A player character or companion: statistics come from attribute modifiers, proficiency ranks and level.
    /// Which ancestry and class it has only matters through the numbers passed in (HP, key attribute, ranks),
    /// so the engine never needs to know their names.
    /// </summary>
    public sealed class Character : Creature
    {
        public const int MinLevel = 1;
        public const int MaxLevel = 20;

        public Character(string name, int level, AttributeSet attributes, int ancestryHitPoints, int classHitPoints, CoreAttribute keyAttribute)
            : base(name, ValidateLevel(level))
        {
            Attributes = attributes ?? throw new ArgumentNullException(nameof(attributes));
            AncestryHitPoints = ancestryHitPoints;
            ClassHitPoints = classHitPoints;
            KeyAttribute = keyAttribute;
        }

        public AttributeSet Attributes { get; }

        public ProficiencyTable Proficiencies { get; } = new ProficiencyTable();

        public int AncestryHitPoints { get; }

        /// <summary>Hit Points the class grants per level (before Constitution).</summary>
        public int ClassHitPoints { get; }

        public ArmorProfile Armor { get; set; } = ArmorProfile.None;

        /// <summary>Ancestry HP + (class HP + Constitution) × level.</summary>
        public override int BaseMaxHitPoints => AncestryHitPoints + ((ClassHitPoints + Attributes[CoreAttribute.Constitution]) * Level);

        public void SetLevel(int level)
        {
            Level = ValidateLevel(level);
        }

        protected override IEnumerable<Modifier> BaseModifiers(StatisticDefinition definition)
        {
            yield return AttributeModifier(definition.Attribute, Attributes[definition.Attribute]);
            yield return ProficiencyModifier(definition.ProficiencyKey);
        }

        protected override IEnumerable<Modifier> ArmorClassBaseModifiers()
        {
            var dexterity = Attributes[CoreAttribute.Dexterity];
            if (Armor.DexterityCap.HasValue && dexterity > Armor.DexterityCap.Value)
            {
                yield return new Modifier($"Dexterity (capped at {Armor.DexterityCap.Value} by {Armor.Name})", Armor.DexterityCap.Value, ModifierType.Base);
            }
            else
            {
                yield return AttributeModifier(CoreAttribute.Dexterity, dexterity);
            }

            yield return ProficiencyModifier(Armor.ProficiencyKey);
            if (Armor.ItemBonus != 0)
            {
                yield return new Modifier(Armor.Name, Armor.ItemBonus, ModifierType.Item);
            }
        }

        protected override IEnumerable<Modifier> AttackBaseModifiers(WeaponProfile weapon, CoreAttribute attribute)
        {
            yield return AttributeModifier(attribute, Attributes[attribute]);
            yield return ProficiencyModifier(weapon.ProficiencyKey);
            if (weapon.ItemBonus != 0)
            {
                yield return new Modifier(weapon.Name, weapon.ItemBonus, ModifierType.Item);
            }
        }

        /// <summary>Melee damage adds Strength (even with finesse, which only changes the attack roll).</summary>
        protected override IEnumerable<Modifier> WeaponDamageBaseModifiers(WeaponProfile weapon)
        {
            if (!weapon.IsRanged)
            {
                yield return AttributeModifier(CoreAttribute.Strength, Attributes[CoreAttribute.Strength]);
            }
        }

        /// <summary>Finesse lets a melee weapon use Dexterity when it's higher than Strength.</summary>
        protected override CoreAttribute AttackAttribute(WeaponProfile weapon)
        {
            if (weapon.IsFinesse && !weapon.IsRanged && Attributes[CoreAttribute.Dexterity] > Attributes[CoreAttribute.Strength])
            {
                return CoreAttribute.Dexterity;
            }

            return base.AttackAttribute(weapon);
        }

        private static Modifier AttributeModifier(CoreAttribute attribute, int value)
        {
            return new Modifier(AttributeSet.Name(attribute), value, ModifierType.Base);
        }

        private Modifier ProficiencyModifier(string key)
        {
            var rank = Proficiencies[key];
            return new Modifier(Proficiency.Name(rank), Proficiency.Bonus(rank, Level), ModifierType.Base);
        }

        private static int ValidateLevel(int level)
        {
            if (level < MinLevel || level > MaxLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, $"Character level must be {MinLevel} to {MaxLevel}.");
            }

            return level;
        }
    }
}
