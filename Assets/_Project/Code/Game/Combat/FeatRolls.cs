using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Checks;
using Crpg.Rules.Creatures;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Combat
{
    /// <summary>
    /// Feats that change how a check is rolled. Assurance (Player Core): instead of rolling a chosen skill, take
    /// 10 + proficiency bonus with no other modifiers. Halfling Luck (Player Core): once a day, reroll a failed skill
    /// check or save and keep the new result (a fortune effect, so a hero point can't also reroll that check).
    /// </summary>
    public static class FeatRolls
    {
        public const string AssuranceFeatId = "feat.assurance";
        public const string HalflingLuckFeatId = "feat.halfling-luck";
        public const int AssuranceBase = 10;

        /// <summary>The Assurance result for this skill, or null if the owner doesn't have Assurance in it.</summary>
        public static int? AssuranceTotal(Combatant owner, StatisticValue statistic)
        {
            if (statistic == null || !owner.FeatChoices.TryGetValue(AssuranceFeatId, out var skills) || !skills.Contains(statistic.Id) || !(owner.Creature is Character character))
            {
                return null;
            }

            return AssuranceBase + Proficiency.Bonus(character.Proficiencies[statistic.Id], character.Level);
        }

        /// <summary>A check result for taking Assurance: a "natural 10" whose only modifier is the proficiency bonus.</summary>
        public static CheckResult AssuranceResult(int total, int dc)
        {
            return Check.Resolve(AssuranceBase, new[] { new Modifier("Assurance", total - AssuranceBase, ModifierType.Base) }, dc);
        }

        /// <summary>Whether Halfling Luck can reroll this result now: a failed skill check or save, not yet used today.</summary>
        public static bool CanUseLuck(Combatant who, StatisticValue statistic, CheckResult result)
        {
            return who != null && statistic != null && !result.Degree.IsSuccess() && who.Feats.Contains(HalflingLuckFeatId)
                && !who.DailyUses.Contains(HalflingLuckFeatId) && IsSkillOrSave(statistic.Id);
        }

        private static bool IsSkillOrSave(string id)
        {
            return id.StartsWith("skill.", System.StringComparison.Ordinal) || id == StandardStatistics.Fortitude || id == StandardStatistics.Reflex || id == StandardStatistics.Will;
        }
    }
}
