using System;
using Crpg.Data;
using Crpg.Game.Inventory;

namespace Crpg.Game.Party
{
    /// <summary>
    /// The respec service (CG-6): rebuild a character from scratch for a fee, keeping their level and XP. The new
    /// build starts at level 1, and the character then levels back up (free) to where they were. PF2e has no rule for
    /// this; the fee is the owner's placeholder (10 gp per level).
    /// </summary>
    public static class Respec
    {
        public const int FeePerLevelCopper = 10 * Purse.CopperPerGold;

        public static int Fee(int level) => FeePerLevelCopper * Math.Max(1, level);

        /// <summary>Pays the fee and resets the character to <paramref name="levelOneBuild"/>. False if the party can't pay.</summary>
        public static bool TryApply(PartyMember member, BuildData levelOneBuild, Purse purse)
        {
            if (member == null || levelOneBuild == null || purse == null)
            {
                throw new ArgumentNullException(member == null ? nameof(member) : levelOneBuild == null ? nameof(levelOneBuild) : nameof(purse));
            }

            if (levelOneBuild.Level != 1)
            {
                throw new ArgumentException("A respec starts from a level-1 build.", nameof(levelOneBuild));
            }

            var oldLevel = member.Level;
            if (!purse.TrySpend(Fee(oldLevel)))
            {
                return false;
            }

            // The character keeps who they are: same ID and companion link.
            levelOneBuild.Id = member.Build.Id;
            levelOneBuild.CompanionId = member.Build.CompanionId;
            member.ResetTo(levelOneBuild, oldLevel - 1);
            return true;
        }
    }
}
