using System;
using System.Collections.Generic;

namespace Crpg.Rules.Statistics
{
    public enum CoreAttribute
    {
        Strength,
        Dexterity,
        Constitution,
        Intelligence,
        Wisdom,
        Charisma,
    }

    /// <summary>
    /// The six attribute modifiers. The Remaster works with modifiers directly (no separate scores),
    /// so these are the numbers added to rolls.
    /// </summary>
    public sealed class AttributeSet
    {
        private readonly Dictionary<CoreAttribute, int> _modifiers = new Dictionary<CoreAttribute, int>();

        public AttributeSet(int strength, int dexterity, int constitution, int intelligence, int wisdom, int charisma)
        {
            _modifiers[CoreAttribute.Strength] = strength;
            _modifiers[CoreAttribute.Dexterity] = dexterity;
            _modifiers[CoreAttribute.Constitution] = constitution;
            _modifiers[CoreAttribute.Intelligence] = intelligence;
            _modifiers[CoreAttribute.Wisdom] = wisdom;
            _modifiers[CoreAttribute.Charisma] = charisma;
        }

        public int this[CoreAttribute attribute]
        {
            get => _modifiers[attribute];
            set => _modifiers[attribute] = value;
        }

        public static string Name(CoreAttribute attribute)
        {
            return attribute.ToString();
        }

        /// <summary>The statistic tag for checks and DCs based on this attribute, e.g. "dex-based".</summary>
        public static string Tag(CoreAttribute attribute)
        {
            switch (attribute)
            {
                case CoreAttribute.Strength: return StatTags.StrengthBased;
                case CoreAttribute.Dexterity: return StatTags.DexterityBased;
                case CoreAttribute.Constitution: return StatTags.ConstitutionBased;
                case CoreAttribute.Intelligence: return StatTags.IntelligenceBased;
                case CoreAttribute.Wisdom: return StatTags.WisdomBased;
                case CoreAttribute.Charisma: return StatTags.CharismaBased;
                default: throw new ArgumentOutOfRangeException(nameof(attribute), attribute, null);
            }
        }
    }
}
