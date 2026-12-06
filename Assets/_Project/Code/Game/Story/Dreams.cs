using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;

namespace Crpg.Game.Story
{
    /// <summary>Which dream, if any, plays after a completed rest (M5): the highest-priority eligible one.</summary>
    public static class Dreams
    {
        public static bool IsEligible(DreamData dream, PartyState party)
        {
            var stage = party.Standing.GetMarkStage();
            return !(dream.OnceOnly && party.Quests.DreamsSeen.Contains(dream.Id))
                && stage >= dream.MinMarkStage && stage <= dream.MaxMarkStage
                && dream.RequiresFlags.All(f => party.Flags.GetBool(f))
                && !dream.RequiresNotFlags.Any(f => party.Flags.GetBool(f))
                && dream.RequiresQuests.All(q => party.Quests.StatusOf(q) == QuestStatus.Completed);
        }

        /// <summary>The dream to play now, or null. Ties go to the lowest ID, so the choice never depends on load order.</summary>
        public static DreamData Pick(PartyState party)
        {
            return party.Registry.OfType<DreamData>()
                .Where(d => IsEligible(d, party))
                .OrderByDescending(d => d.Priority)
                .ThenBy(d => d.Id, System.StringComparer.Ordinal)
                .FirstOrDefault();
        }

        /// <summary>Marks the dream as dreamt (once-only dreams won't come again).</summary>
        public static void Dreamt(DreamData dream, PartyState party) => party.Quests.DreamsSeen.Add(dream.Id);
    }
}
