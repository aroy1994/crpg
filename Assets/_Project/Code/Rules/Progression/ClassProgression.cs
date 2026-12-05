using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Creatures;
using Crpg.Rules.Statistics;

namespace Crpg.Rules.Progression
{
    public static class ExperienceRules
    {
        public const int PerLevel = 1000;
    }

    /// <summary>What a class gives at one level. Content data (4-3) fills these in; the engine just applies them.</summary>
    public sealed class LevelGains
    {
        public LevelGains(
            int level,
            IReadOnlyDictionary<string, ProficiencyRank> proficiencies = null,
            IEnumerable<string> features = null,
            IEnumerable<string> featSlots = null,
            int attributeBoosts = 0,
            int skillIncreases = 0)
        {
            if (level < Character.MinLevel || level > Character.MaxLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, $"Class levels run {Character.MinLevel} to {Character.MaxLevel}.");
            }

            Level = level;
            Proficiencies = proficiencies ?? new Dictionary<string, ProficiencyRank>();
            Features = features?.ToArray() ?? Array.Empty<string>();
            FeatSlots = featSlots?.ToArray() ?? Array.Empty<string>();
            AttributeBoosts = attributeBoosts >= 0 ? attributeBoosts : throw new ArgumentOutOfRangeException(nameof(attributeBoosts));
            SkillIncreases = skillIncreases >= 0 ? skillIncreases : throw new ArgumentOutOfRangeException(nameof(skillIncreases));
        }

        public int Level { get; }

        /// <summary>Proficiency key → the rank it rises to at this level.</summary>
        public IReadOnlyDictionary<string, ProficiencyRank> Proficiencies { get; }

        /// <summary>Class feature IDs gained (their effects come from content).</summary>
        public IReadOnlyList<string> Features { get; }

        /// <summary>Feat slots gained, by slot type (e.g. "class", "skill", "general", "ancestry").</summary>
        public IReadOnlyList<string> FeatSlots { get; }

        /// <summary>Attribute boosts to assign (4 at levels 5, 10, 15 and 20), each to a different attribute.</summary>
        public int AttributeBoosts { get; }

        /// <summary>Skill increases to spend: each raises one skill by one rank.</summary>
        public int SkillIncreases { get; }
    }

    /// <summary>A class's level 1–20 progression, as data.</summary>
    public sealed class ClassProgression
    {
        private readonly Dictionary<int, LevelGains> _levels;

        public ClassProgression(string classId, IEnumerable<LevelGains> levels)
        {
            ClassId = string.IsNullOrWhiteSpace(classId) ? throw new ArgumentException("A progression needs its class ID.", nameof(classId)) : classId;
            _levels = new Dictionary<int, LevelGains>();
            foreach (var gains in levels ?? Enumerable.Empty<LevelGains>())
            {
                if (_levels.ContainsKey(gains.Level))
                {
                    throw new ArgumentException($"{classId} lists level {gains.Level} twice.", nameof(levels));
                }

                _levels[gains.Level] = gains;
            }
        }

        public string ClassId { get; }

        /// <summary>Gains at a level; empty if the class gains nothing there.</summary>
        public LevelGains At(int level)
        {
            return _levels.TryGetValue(level, out var gains) ? gains : new LevelGains(level);
        }
    }

    /// <summary>One level gained.</summary>
    public sealed class LevelUp
    {
        public LevelUp(int newLevel, int maxHitPointsGained, LevelGains gains)
        {
            NewLevel = newLevel;
            MaxHitPointsGained = maxHitPointsGained;
            Gains = gains;
        }

        public int NewLevel { get; }

        public int MaxHitPointsGained { get; }

        public LevelGains Gains { get; }
    }
}
