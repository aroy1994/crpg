using System;

namespace Crpg.Rules.Spells
{
    /// <summary>
    /// Sorcerous Potency (Player Core 2): a sorcerer's slot spells that deal damage or restore Hit Points get a status
    /// bonus equal to the spell's rank, on the initial damage or healing only, once per creature.
    /// </summary>
    public static class SorcerousPotency
    {
        public const string Source = "sorcerous potency";

        public static int Bonus(int castRank, bool fromSlot)
        {
            if (castRank < 0 || castRank > SpellRanks.Max)
            {
                throw new ArgumentOutOfRangeException(nameof(castRank));
            }

            return fromSlot && castRank > 0 ? castRank : 0;
        }
    }
}
