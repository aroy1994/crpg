using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Story
{
    /// <summary>The quest and objective the map, the compass and the edge marker follow right now.</summary>
    public sealed class TrackedGoal
    {
        public TrackedGoal(QuestData quest, string stageId, QuestObjectiveData objective, bool chosen)
        {
            Quest = quest;
            StageId = stageId;
            Objective = objective;
            Chosen = chosen;
        }

        public QuestData Quest { get; }

        public string StageId { get; }

        /// <summary>The open objective followed; null when the quest's stage has none left open.</summary>
        public QuestObjectiveData Objective { get; }

        /// <summary>True when the player picked this quest; false when it was picked for them.</summary>
        public bool Chosen { get; }
    }

    /// <summary>
    /// BB-6: works out what is being followed. The player's own choice (<see cref="QuestLog.Track"/>) wins while that
    /// quest is active. With no choice, or once the chosen quest has ended, the main quest is followed, and failing
    /// that the quest with the newest journal entry, so a new player has a marker without having to find the map first.
    /// </summary>
    public static class QuestTracker
    {
        public static TrackedGoal Current(QuestLog log, ContentRegistry registry)
        {
            if (log == null || registry == null)
            {
                return null;
            }

            var chosen = log.TrackedQuest != null && log.StatusOf(log.TrackedQuest) == QuestStatus.Active;
            var questId = chosen ? log.TrackedQuest : DefaultQuest(log, registry);
            if (questId == null || !registry.TryGet<QuestData>(questId, out var quest))
            {
                return null;
            }

            var open = log.Objectives(questId).Where(o => !o.done).Select(o => o.objective).ToList();
            var objective = (chosen ? open.FirstOrDefault(o => o.Id == log.TrackedObjective) : null)
                ?? open.FirstOrDefault(o => !o.Optional)
                ?? open.FirstOrDefault();
            return new TrackedGoal(quest, log.StageOf(questId), objective, chosen);
        }

        /// <summary>True if this objective of this quest is the one followed right now.</summary>
        public static bool IsTracked(TrackedGoal goal, string questId, string objectiveId) =>
            goal != null && goal.Quest.Id == questId && goal.Objective != null && goal.Objective.Id == objectiveId;

        private static string DefaultQuest(QuestLog log, ContentRegistry registry)
        {
            return log.WithStatus(QuestStatus.Active)
                .Where(q => registry.TryGet<QuestData>(q.QuestId, out _))
                .OrderByDescending(q => registry.Get<QuestData>(q.QuestId).Category == QuestData.Main)
                .ThenByDescending(q => q.Entries.Count == 0 ? 0 : q.Entries.Max(e => e.GameSeconds))
                .ThenBy(q => q.QuestId, StringComparer.Ordinal)
                .Select(q => q.QuestId)
                .FirstOrDefault();
        }
    }
}
