using System;
using Crpg.Rules.Progression;

namespace Crpg.Rules.Encounters
{
    /// <summary>How hard a fight is meant to be (GM Core encounter threat).</summary>
    public enum Threat
    {
        Trivial,
        Low,
        Moderate,
        Severe,
        Extreme,
    }

    /// <summary>
    /// The GM Core XP budget (Table 10-1): what a fight of each threat may "spend" on creatures, for a party of four,
    /// moved up or down by the character adjustment for each character more or fewer than four.
    /// </summary>
    public static class EncounterBudget
    {
        public const int StandardPartySize = 4;

        public static int ForFourCharacters(Threat threat)
        {
            switch (threat)
            {
                case Threat.Trivial: return 40;
                case Threat.Low: return 60;
                case Threat.Moderate: return 80;
                case Threat.Severe: return 120;
                case Threat.Extreme: return 160;
                default: throw new ArgumentOutOfRangeException(nameof(threat));
            }
        }

        public static int CharacterAdjustment(Threat threat)
        {
            switch (threat)
            {
                case Threat.Trivial: return 10;
                case Threat.Low: return 20;
                case Threat.Moderate: return 20;
                case Threat.Severe: return 30;
                case Threat.Extreme: return 40;
                default: throw new ArgumentOutOfRangeException(nameof(threat));
            }
        }

        /// <summary>The budget for this many characters; never below one character adjustment.</summary>
        public static int For(Threat threat, int partySize)
        {
            var budget = ForFourCharacters(threat) + ((partySize - StandardPartySize) * CharacterAdjustment(threat));
            return Math.Max(CharacterAdjustment(threat), budget);
        }

        /// <summary>What one creature costs from the budget: its XP against the party level.</summary>
        public static int CreatureCost(int creatureLevel, int partyLevel) => ExperienceRules.CreatureXp(creatureLevel, partyLevel);

        /// <summary>The highest threat whose budget the XP total reaches (Trivial below the Low budget).</summary>
        public static Threat ThreatOf(int xp, int partySize)
        {
            var threat = Threat.Trivial;
            foreach (Threat t in Enum.GetValues(typeof(Threat)))
            {
                if (xp >= For(t, partySize))
                {
                    threat = t;
                }
            }

            return threat;
        }
    }
}
