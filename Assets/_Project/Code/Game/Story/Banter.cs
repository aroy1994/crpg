using System;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;

namespace Crpg.Game.Story
{
    /// <summary>T-7: which banter, if any, plays now: the highest-priority eligible one for the trigger.</summary>
    public static class Banter
    {
        public static bool IsEligible(BanterData banter, PartyState party, string trigger, string areaId = null)
        {
            return banter.Trigger == trigger
                && !party.Quests.BanterSeen.Contains(banter.Id)
                && (trigger != BanterData.AreaTrigger || banter.AreaId == areaId)
                && banter.Companions.All(c => party.Members.Any(m => m.Build.CompanionId == c))
                && (banter.MinApproval == null || banter.Companions.All(c => party.Standing.Get(c) >= banter.MinApproval.Value))
                && (banter.MaxApproval == null || banter.Companions.All(c => party.Standing.Get(c) <= banter.MaxApproval.Value))
                && banter.TodayFlags.All(f => party.Flags.IsSet(f) && party.Flags.GetInt(f) == (int)party.Clock.Day)
                && banter.RequiresFlags.All(f => party.Flags.GetBool(f))
                && !banter.RequiresNotFlags.Any(f => party.Flags.GetBool(f));
        }

        /// <summary>The banter to play now, or null. Ties go to the lowest ID, so the choice never depends on load order.</summary>
        public static BanterData Pick(PartyState party, string trigger, string areaId = null)
        {
            return party.Registry.OfType<BanterData>()
                .Where(b => IsEligible(b, party, trigger, areaId))
                .OrderByDescending(b => b.Priority)
                .ThenBy(b => b.Id, StringComparer.Ordinal)
                .FirstOrDefault();
        }

        public static void Played(BanterData banter, PartyState party) => party.Quests.BanterSeen.Add(banter.Id);
    }
}
