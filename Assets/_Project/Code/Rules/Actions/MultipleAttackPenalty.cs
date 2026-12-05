using Crpg.Rules.Modifiers;

namespace Crpg.Rules.Actions
{
    /// <summary>
    /// Each attack after the first in a turn takes a growing penalty. Agile weapons are lighter and quicker
    /// to recover with, so their penalty is smaller. The penalty uses the weapon of the attack being made.
    /// </summary>
    public static class MultipleAttackPenalty
    {
        public const string Source = "multiple attack penalty";

        public static int For(int attacksAlreadyMade, bool agile)
        {
            if (attacksAlreadyMade <= 0)
            {
                return 0;
            }

            if (attacksAlreadyMade == 1)
            {
                return agile ? -4 : -5;
            }

            return agile ? -8 : -10;
        }

        /// <summary>The penalty as an untyped modifier for a check, or null when there's no penalty.</summary>
        public static Modifier AsModifier(int attacksAlreadyMade, bool agile)
        {
            var value = For(attacksAlreadyMade, agile);
            return value == 0 ? null : new Modifier(Source, value);
        }
    }
}
