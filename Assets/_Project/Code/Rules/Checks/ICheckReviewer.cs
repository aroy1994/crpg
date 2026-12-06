using System;
using Crpg.Rules.Statistics;

namespace Crpg.Rules.Checks
{
    /// <summary>
    /// A dice roller that looks at each check it has just rolled and may replace it, for fortune effects that come after
    /// the roll (a hero point's reroll). The engine knows nothing about what decides; it only lets the roller look.
    /// </summary>
    public interface ICheckReviewer
    {
        /// <param name="statistic">What was rolled (its <see cref="StatisticValue.Owner"/> says who rolled it).</param>
        /// <param name="result">The roll as it came out.</param>
        /// <param name="reroll">Rolls the same check again; the second result must be used (fortune).</param>
        CheckResult Review(StatisticValue statistic, CheckResult result, Func<CheckResult> reroll);
    }
}
