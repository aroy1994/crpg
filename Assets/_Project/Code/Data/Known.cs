using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;

namespace Crpg.Data
{
    /// <summary>
    /// Checks that values in content match what the rules engine understands, so a typo in a statistic ID or
    /// damage type is caught by the validator instead of silently doing nothing in play.
    /// </summary>
    public static class Known
    {
        /// <summary>Lowercase, dot-separated, hyphenated: "class.fighter", "feature.fighter.reactive-strike".</summary>
        public static readonly Regex IdPattern = new Regex(@"^[a-z]+(-[a-z]+)*(\.[a-z0-9]+(-[a-z0-9]+)*)+$", RegexOptions.CultureInvariant);

        public static readonly IReadOnlyCollection<string> FeatSlotTypes = new[] { "ancestry", "class", "general", "skill" };

        public static readonly IReadOnlyCollection<string> Traditions = new[] { "arcane", "divine", "occult", "primal" };

        public static readonly IReadOnlyCollection<string> Sizes = new[] { "tiny", "small", "medium", "large", "huge", "gargantuan" };

        public static readonly IReadOnlyCollection<string> Visions = new[] { "normal", "low-light", "darkvision" };

        public static readonly IReadOnlyCollection<string> ActionCosts = new[] { "1", "2", "3", "free", "reaction", "1-2", "1-3", "2-3" };

        public static readonly IReadOnlyCollection<string> GoodEvil = new[] { "good", "neutral", "evil" };

        public static readonly IReadOnlyCollection<string> LawChaos = new[] { "lawful", "neutral", "chaotic" };

        private static readonly HashSet<string> StatTagValues = ConstantsOf(typeof(StatTags));
        private static readonly HashSet<string> DamageTypeValues = ConstantsOf(typeof(DamageTypes));
        private static readonly HashSet<string> ProficiencyKeyValues = ConstantsOf(typeof(ProficiencyKeys));

        public static bool IsId(string id) => !string.IsNullOrEmpty(id) && IdPattern.IsMatch(id);

        public static bool IsStatistic(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return false;
            }

            return id.StartsWith("skill.lore.", StringComparison.Ordinal)
                || StandardStatistics.All.Any(s => s.Id == id)
                || id == StandardStatistics.ClassDc
                || id == StandardStatistics.SpellAttack
                || id == StandardStatistics.SpellDc;
        }

        public static bool IsSkill(string id)
        {
            return id != null && id.StartsWith("skill.", StringComparison.Ordinal) && IsStatistic(id);
        }

        /// <summary>Anything a proficiency rank can be attached to: statistics, armor/weapon categories, spellcasting.</summary>
        public static bool IsProficiencyKey(string key)
        {
            return IsStatistic(key) || ProficiencyKeyValues.Contains(key);
        }

        /// <summary>Tags a modifier may target: the standard tags plus any statistic ID.</summary>
        public static bool IsStatTag(string tag)
        {
            return StatTagValues.Contains(tag) || IsStatistic(tag);
        }

        public static bool IsDamageType(string type)
        {
            return DamageTypeValues.Contains(type) && type != DamageTypes.CriticalHits;
        }

        /// <summary>Valid keys for immunities, weaknesses and resistances (types, groups, "critical-hits").</summary>
        public static bool IsDefenseKey(string key)
        {
            return DamageTypeValues.Contains(key);
        }

        /// <summary>
        /// What a creature can be immune to beyond damage types: kinds of effect (by trait) and conditions (by the
        /// condition ID without its "condition." prefix), as Monster Core stat blocks list them.
        /// </summary>
        public static readonly IReadOnlyCollection<string> ImmunityKeys = new HashSet<string>
        {
            "auditory", "death-effects", "disease", "emotion", "fear", "healing", "magic", "nonlethal-attacks", "olfactory",
            "polymorph", "precision", "sleep", "visual",
            "blinded", "clumsy", "confused", "controlled", "dazzled", "deafened", "doomed", "drained", "enfeebled", "fascinated",
            "fatigued", "frightened", "grabbed", "immobilized", "paralyzed", "petrified", "prone", "restrained", "sickened",
            "slowed", "stunned", "stupefied", "unconscious",
        };

        public static bool IsImmunityKey(string key) => IsDefenseKey(key) || ImmunityKeys.Contains(key);

        public static bool IsDice(string text)
        {
            return DiceExpression.TryParse(text, out _);
        }

        public static bool IsAttribute(string name)
        {
            return TryParseAttribute(name, out _);
        }

        public static bool TryParseAttribute(string name, out CoreAttribute attribute)
        {
            attribute = default;
            return !string.IsNullOrEmpty(name)
                && name == name.ToLowerInvariant()
                && Enum.TryParse(name, true, out attribute)
                && Enum.IsDefined(typeof(CoreAttribute), attribute);
        }

        /// <summary>Bulk is "-" (negligible), "L" (light) or a whole number.</summary>
        public static bool IsBulk(string bulk)
        {
            return bulk == "-" || bulk == "L" || (int.TryParse(bulk, out var value) && value > 0);
        }

        private static HashSet<string> ConstantsOf(Type type)
        {
            return new HashSet<string>(type
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.IsLiteral && f.FieldType == typeof(string))
                .Select(f => (string)f.GetRawConstantValue()));
        }
    }

    /// <summary>Small helpers for writing <see cref="ContentItem.CheckFields"/>.</summary>
    internal static class Checks
    {
        public static IEnumerable<string> Each<T>(IEnumerable<T> values, Func<T, bool> isValid, Func<T, string> message)
        {
            foreach (var value in values ?? Enumerable.Empty<T>())
            {
                if (!isValid(value))
                {
                    yield return message(value);
                }
            }
        }

        public static IEnumerable<string> Duplicates(IEnumerable<string> values, string what)
        {
            return (values ?? Enumerable.Empty<string>())
                .GroupBy(v => v)
                .Where(g => g.Count() > 1)
                .Select(g => $"{what} \"{g.Key}\" is listed more than once");
        }

        public static bool IsBlank(string text) => string.IsNullOrWhiteSpace(text);
    }
}
