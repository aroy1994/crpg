namespace Crpg.Rules.Checks
{
    /// <summary>Outcome of a check. Ordered worst to best so a step up or down is +1 / -1.</summary>
    public enum DegreeOfSuccess
    {
        CriticalFailure = 0,
        Failure = 1,
        Success = 2,
        CriticalSuccess = 3,
    }

    public static class DegreeOfSuccessRules
    {
        /// <summary>How far past the DC (either way) counts as a critical.</summary>
        public const int CriticalMargin = 10;

        /// <summary>Degree from the total alone, before any natural 20 / natural 1 adjustment.</summary>
        public static DegreeOfSuccess FromTotal(int total, int dc)
        {
            if (total >= dc + CriticalMargin)
            {
                return DegreeOfSuccess.CriticalSuccess;
            }

            if (total >= dc)
            {
                return DegreeOfSuccess.Success;
            }

            return total <= dc - CriticalMargin ? DegreeOfSuccess.CriticalFailure : DegreeOfSuccess.Failure;
        }

        /// <summary>
        /// Full degree for a d20 check. The die face shifts the result one step after the total is compared,
        /// which is why a natural 20 can turn a critical failure into a plain failure rather than a success.
        /// </summary>
        public static DegreeOfSuccess Determine(int total, int dc, int naturalRoll)
        {
            var degree = FromTotal(total, dc);
            if (naturalRoll == 20)
            {
                return Improve(degree);
            }

            return naturalRoll == 1 ? Worsen(degree) : degree;
        }

        public static DegreeOfSuccess Improve(DegreeOfSuccess degree)
        {
            return degree == DegreeOfSuccess.CriticalSuccess ? degree : degree + 1;
        }

        public static DegreeOfSuccess Worsen(DegreeOfSuccess degree)
        {
            return degree == DegreeOfSuccess.CriticalFailure ? degree : degree - 1;
        }

        public static bool IsSuccess(this DegreeOfSuccess degree)
        {
            return degree >= DegreeOfSuccess.Success;
        }
    }
}
