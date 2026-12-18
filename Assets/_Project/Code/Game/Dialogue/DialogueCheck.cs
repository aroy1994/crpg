using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Dialogue
{
    /// <summary>Who rolls a dialogue check.</summary>
    public enum CheckRoller
    {
        /// <summary>The main character (the default).</summary>
        MainCharacter,

        /// <summary>The player picks a party member.</summary>
        Choose,

        /// <summary>A named companion, if they're in the party.</summary>
        Companion,
    }

    /// <summary>
    /// A dialogue option's skill check, read from its Yarn tags:
    /// <c>#check:diplomacy:15</c>, optionally <c>#retry_on_improve</c> and <c>#check_by:choose</c> or
    /// <c>#check_by:companion.tobias-underhill</c>. The option's <c>#line:</c> ID identifies it for good.
    /// </summary>
    public sealed class DialogueCheck
    {
        public const string CheckTag = "check:";
        public const string RetryTag = "retry_on_improve";

        /// <summary>FF-4: "#repeat": an everyday check (a cast, a search) that can be tried again whenever it's offered.</summary>
        public const string RepeatTag = "repeat";
        public const string ByTag = "check_by:";

        /// <summary>4c: "#dc_less:flag.x" lowers the DC by that int flag's value (preparations that make it easier).</summary>
        public const string DcLessTag = "dc_less:";

        public string LineId { get; set; }

        /// <summary>Skill statistic ID ("skill.diplomacy").</summary>
        public string Skill { get; set; }

        public int Dc { get; set; }

        public bool RetryOnImprove { get; set; }

        /// <summary>FF-4: always open again (the activity itself limits how often it's offered).</summary>
        public bool Repeatable { get; set; }

        public CheckRoller Roller { get; set; }

        /// <summary>The companion who rolls when <see cref="Roller"/> is Companion.</summary>
        public string CompanionId { get; set; }

        /// <summary>An int flag whose value is taken off the DC (see <see cref="DcLessTag"/>); applied by DialogueApi.Prepare.</summary>
        public string DcLessFlag { get; set; }

        /// <summary>BB-1: written in place of the number ("#check:religion:level"): the DC comes from the level table.</summary>
        public const string LevelDc = "level";

        /// <summary>
        /// BB-1: the DC is GM Core's DC for the main character's level, so the same line works at level 1 and level 20.
        /// <see cref="Dc"/> is 0 until DialogueApi.Prepare fills it in.
        /// </summary>
        public bool DcByLevel { get; set; }

        /// <summary>"Diplomacy": the skill's name for the label.</summary>
        public string SkillName => Names(Skill);

        /// <summary>"[Diplomacy DC 15]" (D-1: skill and DC, no odds).</summary>
        public string Label => $"[{SkillName} DC {Dc}]";

        /// <summary>The check an option's tags describe, or null when it has none. Throws on a malformed tag.</summary>
        public static DialogueCheck FromTags(IEnumerable<string> tags, string lineId)
        {
            var list = (tags ?? Enumerable.Empty<string>()).Select(t => t.Trim().TrimStart('#')).ToList();
            var check = list.FirstOrDefault(t => t.StartsWith(CheckTag, StringComparison.Ordinal));
            if (check == null)
            {
                return null;
            }

            var parts = check.Substring(CheckTag.Length).Split(':');
            var byLevel = parts.Length == 2 && parts[1] == LevelDc;
            var dc = 0;
            if (parts.Length != 2 || (!byLevel && !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out dc)))
            {
                throw new FormatException($"Check tag \"#{check}\" should look like #check:diplomacy:15 (or #check:diplomacy:level).");
            }

            // FF-3: Perception is not a skill, but townsfolk ask for it (search a path, keep a night watch).
            var perception = parts[0] == Crpg.Rules.Statistics.StandardStatistics.Perception;
            var skill = perception || parts[0].StartsWith("skill.", StringComparison.Ordinal) ? parts[0] : "skill." + parts[0];
            if (!perception && !Known.IsSkill(skill))
            {
                throw new FormatException($"Check tag \"#{check}\": {parts[0]} isn't a skill.");
            }

            if (string.IsNullOrEmpty(lineId))
            {
                throw new FormatException($"The option with \"#{check}\" needs a #line: ID so its attempt can be remembered.");
            }

            var result = new DialogueCheck { LineId = lineId, Skill = skill, Dc = dc, DcByLevel = byLevel, RetryOnImprove = list.Contains(RetryTag), Repeatable = list.Contains(RepeatTag) };
            result.DcLessFlag = list.FirstOrDefault(t => t.StartsWith(DcLessTag, StringComparison.Ordinal))?.Substring(DcLessTag.Length);
            var by = list.FirstOrDefault(t => t.StartsWith(ByTag, StringComparison.Ordinal))?.Substring(ByTag.Length);
            if (by == "choose")
            {
                result.Roller = CheckRoller.Choose;
            }
            else if (by != null)
            {
                result.Roller = CheckRoller.Companion;
                result.CompanionId = by;
            }

            return result;
        }

        private static string Names(string skill)
        {
            var name = skill.StartsWith("skill.", StringComparison.Ordinal) ? skill.Substring(6) : skill;
            return string.Join(" ", name.Split('.', '-').Select(w => w.Length == 0 ? w : char.ToUpperInvariant(w[0]) + w.Substring(1)));
        }
    }
}
