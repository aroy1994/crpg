using System;
using Crpg.Rules.Checks;

namespace Crpg.Rules.Spells
{
    /// <summary>
    /// A basic saving throw (Player Core): no damage on a critical success, half (rounded down) on a success, full
    /// on a failure, double on a critical failure.
    /// </summary>
    public static class BasicSave
    {
        public static int Damage(int fullDamage, DegreeOfSuccess saveDegree)
        {
            if (fullDamage < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(fullDamage), fullDamage, "Damage can't be negative.");
            }

            switch (saveDegree)
            {
                case DegreeOfSuccess.CriticalSuccess:
                    return 0;
                case DegreeOfSuccess.Success:
                    return fullDamage / 2;
                case DegreeOfSuccess.Failure:
                    return fullDamage;
                default:
                    return fullDamage * 2;
            }
        }

        /// <summary>What a basic save did to the damage, in words for the log ("halved", "doubled"...).</summary>
        public static string Describe(DegreeOfSuccess saveDegree)
        {
            switch (saveDegree)
            {
                case DegreeOfSuccess.CriticalSuccess:
                    return "no damage";
                case DegreeOfSuccess.Success:
                    return "halved";
                case DegreeOfSuccess.Failure:
                    return "full";
                default:
                    return "doubled";
            }
        }
    }
}
