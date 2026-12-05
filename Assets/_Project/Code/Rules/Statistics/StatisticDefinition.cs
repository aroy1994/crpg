using System;
using System.Collections.Generic;
using System.Linq;

namespace Crpg.Rules.Statistics
{
    /// <summary>What a statistic is made of: its attribute, which proficiency it uses, and its tags.</summary>
    public sealed class StatisticDefinition
    {
        public StatisticDefinition(string id, string displayName, CoreAttribute attribute, IEnumerable<string> tags, string proficiencyKey = null)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            DisplayName = displayName ?? id;
            Attribute = attribute;
            ProficiencyKey = proficiencyKey ?? id;
            Tags = tags.Concat(new[] { id, AttributeSet.Tag(attribute) }).Distinct().ToArray();
        }

        public string Id { get; }

        public string DisplayName { get; }

        public CoreAttribute Attribute { get; }

        public string ProficiencyKey { get; }

        public IReadOnlyCollection<string> Tags { get; }

        public bool IsDc => Tags.Contains(StatTags.Dc);
    }

    /// <summary>
    /// The standard statistics every creature has. Skills are core rules (the same for every class), so they
    /// live here; Lore skills are made on demand. Class DC and spellcasting use whichever attribute the
    /// character's class data names, so those are built per character (see <see cref="ForAttribute"/>).
    /// </summary>
    public static class StandardStatistics
    {
        public const string Perception = "perception";
        public const string Fortitude = "fortitude";
        public const string Reflex = "reflex";
        public const string Will = "will";
        public const string ClassDc = "class-dc";
        public const string SpellAttack = "spell-attack";
        public const string SpellDc = "spell-dc";
        public const string ArmorClass = "ac";

        private static readonly Dictionary<string, StatisticDefinition> Standard = BuildStandard();

        public static IEnumerable<StatisticDefinition> All => Standard.Values;

        public static IEnumerable<StatisticDefinition> Skills => Standard.Values.Where(d => d.Tags.Contains(StatTags.Skill));

        public static StatisticDefinition Get(string id)
        {
            if (Standard.TryGetValue(id, out var definition))
            {
                return definition;
            }

            throw new ArgumentException($"Unknown statistic \"{id}\".", nameof(id));
        }

        public static string SkillId(string skill)
        {
            return "skill." + skill;
        }

        /// <summary>A Lore skill for a topic (always Intelligence-based), e.g. Lore("sailing").</summary>
        public static StatisticDefinition Lore(string topic)
        {
            var id = SkillId("lore." + topic);
            return new StatisticDefinition(id, topic + " Lore", CoreAttribute.Intelligence, new[] { StatTags.Check, StatTags.Skill, StatTags.Lore });
        }

        /// <summary>Class DC, spell attack or spell DC using the given key / spellcasting attribute.</summary>
        public static StatisticDefinition ForAttribute(string id, CoreAttribute attribute)
        {
            switch (id)
            {
                case ClassDc:
                    return new StatisticDefinition(ClassDc, "Class DC", attribute, new[] { StatTags.Dc, StatTags.ClassDc });
                case SpellAttack:
                    return new StatisticDefinition(SpellAttack, "Spell attack", attribute, new[] { StatTags.Check, StatTags.Attack, StatTags.SpellAttack }, ProficiencyKeys.Spellcasting);
                case SpellDc:
                    return new StatisticDefinition(SpellDc, "Spell DC", attribute, new[] { StatTags.Dc, StatTags.SpellDc }, ProficiencyKeys.Spellcasting);
                default:
                    throw new ArgumentException($"\"{id}\" doesn't take a chosen attribute.", nameof(id));
            }
        }

        private static Dictionary<string, StatisticDefinition> BuildStandard()
        {
            var list = new List<StatisticDefinition>
            {
                new StatisticDefinition(Perception, "Perception", CoreAttribute.Wisdom, new[] { StatTags.Check, StatTags.Perception }),
                new StatisticDefinition(Fortitude, "Fortitude", CoreAttribute.Constitution, new[] { StatTags.Check, StatTags.Save, StatTags.Fortitude }),
                new StatisticDefinition(Reflex, "Reflex", CoreAttribute.Dexterity, new[] { StatTags.Check, StatTags.Save, StatTags.Reflex }),
                new StatisticDefinition(Will, "Will", CoreAttribute.Wisdom, new[] { StatTags.Check, StatTags.Save, StatTags.Will }),
            };

            void Skill(string name, CoreAttribute attribute)
            {
                var display = char.ToUpperInvariant(name[0]) + name.Substring(1);
                list.Add(new StatisticDefinition(SkillId(name), display, attribute, new[] { StatTags.Check, StatTags.Skill }));
            }

            Skill("acrobatics", CoreAttribute.Dexterity);
            Skill("arcana", CoreAttribute.Intelligence);
            Skill("athletics", CoreAttribute.Strength);
            Skill("crafting", CoreAttribute.Intelligence);
            Skill("deception", CoreAttribute.Charisma);
            Skill("diplomacy", CoreAttribute.Charisma);
            Skill("intimidation", CoreAttribute.Charisma);
            Skill("medicine", CoreAttribute.Wisdom);
            Skill("nature", CoreAttribute.Wisdom);
            Skill("occultism", CoreAttribute.Intelligence);
            Skill("performance", CoreAttribute.Charisma);
            Skill("religion", CoreAttribute.Wisdom);
            Skill("society", CoreAttribute.Intelligence);
            Skill("stealth", CoreAttribute.Dexterity);
            Skill("survival", CoreAttribute.Wisdom);
            Skill("thievery", CoreAttribute.Dexterity);

            return list.ToDictionary(d => d.Id);
        }
    }
}
