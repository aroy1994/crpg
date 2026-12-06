using System;
using Crpg.Rules.Creatures;

namespace Crpg.Rules.Checks
{
    /// <summary>
    /// Like <see cref="ICheckReviewer"/>, for flat checks: they have no statistic, so the reviewer is told whose check it
    /// was. Hero points can reroll them, because the Remaster lets you reroll "a check" and a flat check is one.
    /// </summary>
    public interface IFlatCheckReviewer
    {
        /// <param name="owner">The creature attempting the flat check.</param>
        /// <param name="what">A few words for prompts and the log ("the recovery check").</param>
        CheckResult ReviewFlat(Creature owner, string what, CheckResult result, Func<CheckResult> reroll);
    }
}
