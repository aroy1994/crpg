using System;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Story
{
    /// <summary>
    /// B-8: where game code reports "this just happened for the first time, maybe" (a locked lock, a trap found, a
    /// dialogue check). The hint service listens and shows a hint if one hasn't been seen. Reporting is cheap and
    /// does nothing when no one listens (tests, the rules engine).
    /// </summary>
    public static class HintEvents
    {
        public static event Action<string> Raised;

        public static void Raise(string trigger) => Raised?.Invoke(trigger);

        /// <summary>
        /// Hints that follow the party's state rather than a moment, checked now and then: someone badly hurt, a quest
        /// taken, a level up ready, the Mark showing. Fires each trigger that applies (the hint service ignores repeats).
        /// </summary>
        public static void CheckState(Party.PartyState party, bool exploring = false)
        {
            if (party == null)
            {
                return;
            }

            // V-4: free to walk about (no conversation or fight on): the moving hint.
            if (exploring)
            {
                Raise(HintData.Exploring);
            }

            foreach (var member in party.Members)
            {
                var c = member.Character;
                if (!c.IsDead && c.HitPoints > 0 && c.HitPoints * LowHpFraction <= c.MaxHitPoints)
                {
                    Raise(HintData.LowHp);
                    break;
                }
            }

            if (party.Quests.WithStatus(QuestStatus.Active).Any())
            {
                Raise(HintData.QuestStarted);
            }

            if (party.Members.Any(m => m.CanLevelUp))
            {
                Raise(HintData.LevelUp);
            }

            if (party.MarkVisible)
            {
                Raise(HintData.MarkShows);
            }
        }

        /// <summary>"Low" HP: a quarter or less (4 × HP ≤ max).</summary>
        public const int LowHpFraction = 4;
    }
}
