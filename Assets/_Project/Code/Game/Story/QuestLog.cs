using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Newtonsoft.Json.Linq;

namespace Crpg.Game.Story
{
    public enum QuestStatus
    {
        NotStarted,
        Active,
        Completed,
        Failed,
    }

    public enum QuestEventKind
    {
        Started,
        Updated,
        Completed,
        Failed,
    }

    /// <summary>One journal entry: the text and when (party clock seconds) it was written.</summary>
    public sealed class QuestEntry
    {
        public string Text { get; set; }

        public long GameSeconds { get; set; }
    }

    /// <summary>Where the party is with one quest. Saved as is.</summary>
    public sealed class QuestProgress
    {
        public string QuestId { get; set; }

        public QuestStatus Status { get; set; }

        public string Stage { get; set; }

        /// <summary>Objectives ticked off in the current stage.</summary>
        public List<string> Done { get; set; } = new List<string>();

        /// <summary>Journal entries, oldest first.</summary>
        public List<QuestEntry> Entries { get; set; } = new List<QuestEntry>();
    }

    /// <summary>A quest started, moved on or ended (the journal toast shows it).</summary>
    public sealed class QuestEvent
    {
        public QuestEvent(string questId, QuestEventKind kind, string text)
        {
            QuestId = questId;
            Kind = kind;
            Text = text;
        }

        public string QuestId { get; }

        public QuestEventKind Kind { get; }

        public string Text { get; }
    }

    /// <summary>
    /// Every quest's progress (M5): the Yarn quest commands drive it, flags can tick objectives off, and completing a
    /// quest pays its rewards. Also remembers which dreams have played. Saved in the save file's quest section.
    /// </summary>
    public sealed class QuestLog
    {
        public const string StateNotStarted = "not_started";
        public const string StateActive = "active";
        public const string StateCompleted = "completed";
        public const string StateFailed = "failed";

        private readonly PartyState _party;
        private readonly Dictionary<string, QuestProgress> _quests = new Dictionary<string, QuestProgress>();
        private readonly Dictionary<string, JToken> _kept = new Dictionary<string, JToken>();

        public QuestLog(PartyState party)
        {
            _party = party;
            party.Flags.Changed += change => OnFlagChanged(change.Id);
        }

        public event Action<QuestEvent> Changed;

        public IReadOnlyDictionary<string, QuestProgress> Quests => _quests;

        /// <summary>Dreams that have played (once-only dreams don't play again).</summary>
        public ISet<string> DreamsSeen { get; } = new HashSet<string>();

        /// <summary>T-7: banter already played (each plays once). Older saves have none.</summary>
        public ISet<string> BanterSeen { get; } = new HashSet<string>();

        /// <summary>
        /// BB-6: the quest the player chose to follow on the map and the compass (null: none chosen, so
        /// <see cref="QuestTracker"/> picks one). Saved with the quests; older saves have none.
        /// </summary>
        public string TrackedQuest { get; private set; }

        /// <summary>BB-6: the objective of <see cref="TrackedQuest"/> the player picked (null: its first open one).</summary>
        public string TrackedObjective { get; private set; }

        /// <summary>BB-6: follow this quest (and, if given, this objective of it). Null stops following by choice.</summary>
        public void Track(string questId, string objectiveId = null)
        {
            TrackedQuest = string.IsNullOrEmpty(questId) ? null : questId;
            TrackedObjective = TrackedQuest == null || string.IsNullOrEmpty(objectiveId) ? null : objectiveId;
        }

        private ContentRegistry Registry => _party.Registry;

        public QuestProgress Progress(string questId) => _quests.TryGetValue(questId, out var progress) ? progress : null;

        public QuestStatus StatusOf(string questId) => Progress(questId)?.Status ?? QuestStatus.NotStarted;

        /// <summary>For Yarn's quest_state(): not_started, active, completed or failed.</summary>
        public string StateOf(string questId)
        {
            switch (StatusOf(questId))
            {
                case QuestStatus.Active: return StateActive;
                case QuestStatus.Completed: return StateCompleted;
                case QuestStatus.Failed: return StateFailed;
                default: return StateNotStarted;
            }
        }

        /// <summary>For Yarn's quest_stage(): the current stage ID, or "" before the quest starts.</summary>
        public string StageOf(string questId) => Progress(questId)?.Stage ?? string.Empty;

        /// <summary>The current stage's objectives with whether each is done.</summary>
        public IReadOnlyList<(QuestObjectiveData objective, bool done)> Objectives(string questId)
        {
            var progress = Progress(questId);
            var stage = progress == null ? null : Quest(questId).Stage(progress.Stage);
            return stage == null
                ? new List<(QuestObjectiveData, bool)>()
                : stage.Objectives.Select(o => (o, progress.Done.Contains(o.Id))).ToList();
        }

        public IEnumerable<QuestProgress> WithStatus(QuestStatus status) => _quests.Values.Where(q => q.Status == status);

        public void Start(string questId)
        {
            var quest = Quest(questId);
            if (StatusOf(questId) != QuestStatus.NotStarted)
            {
                return;
            }

            var first = quest.Stages[0];
            var progress = new QuestProgress { QuestId = questId, Status = QuestStatus.Active, Stage = first.Id };
            _quests[questId] = progress;
            Write(progress, first.Journal);
            Changed?.Invoke(new QuestEvent(questId, QuestEventKind.Started, $"New quest: {quest.Name}"));
            CatchUpOnFlags(progress);
        }

        /// <summary>Moves the quest to a stage (starting it if needed); the stage's objectives start fresh.</summary>
        public void SetStage(string questId, string stageId)
        {
            var quest = Quest(questId);
            var stage = quest.Stage(stageId) ?? throw new ArgumentException($"{questId} has no stage \"{stageId}\".", nameof(stageId));
            if (StatusOf(questId) == QuestStatus.NotStarted)
            {
                Start(questId);
            }

            var progress = Progress(questId);
            if (progress.Status != QuestStatus.Active || progress.Stage == stageId)
            {
                return;
            }

            // A stage's milestone XP is paid once: a journal that already holds the stage's entry has been here before.
            var firstVisit = progress.Entries.All(e => e.Text != stage.Journal);
            progress.Stage = stageId;
            progress.Done.Clear();
            Write(progress, stage.Journal);
            Changed?.Invoke(new QuestEvent(questId, QuestEventKind.Updated, $"Quest updated: {quest.Name}"));
            if (firstVisit && stage.Experience > 0)
            {
                _party.AwardExperience(stage.Experience);
                Changed?.Invoke(new QuestEvent(questId, QuestEventKind.Updated, $"{stage.Experience} XP each."));
            }

            CatchUpOnFlags(progress);
        }

        /// <summary>Ticks off an objective of the current stage.</summary>
        public void CompleteObjective(string questId, string objectiveId)
        {
            var progress = Progress(questId);
            if (progress == null || progress.Status != QuestStatus.Active || progress.Done.Contains(objectiveId))
            {
                return;
            }

            var objective = Quest(questId).Stage(progress.Stage)?.Objectives.FirstOrDefault(o => o.Id == objectiveId)
                ?? throw new ArgumentException($"{questId}'s stage \"{progress.Stage}\" has no objective \"{objectiveId}\".", nameof(objectiveId));
            progress.Done.Add(objectiveId);
            Changed?.Invoke(new QuestEvent(questId, QuestEventKind.Updated, $"Done: {objective.Text}"));

            // A stage that moves on by itself once its required objectives are done.
            var stage = Quest(questId).Stage(progress.Stage);
            if (stage.NextStageWhenDone != null && stage.Objectives.Where(o => !o.Optional).All(o => progress.Done.Contains(o.Id)))
            {
                SetStage(questId, stage.NextStageWhenDone);
            }
        }

        /// <summary>Completes the quest and pays its rewards. Returns what the party got, for the log.</summary>
        public IReadOnlyList<string> Complete(string questId)
        {
            var quest = Quest(questId);
            if (StatusOf(questId) == QuestStatus.NotStarted)
            {
                Start(questId);
            }

            var progress = Progress(questId);
            if (progress.Status != QuestStatus.Active)
            {
                return new string[0];
            }

            progress.Status = QuestStatus.Completed;
            Write(progress, quest.CompletedText ?? "Done.");
            var rewards = PayRewards(quest.Rewards);
            Changed?.Invoke(new QuestEvent(questId, QuestEventKind.Completed, $"Quest complete: {quest.Name}"));
            return rewards;
        }

        public void Fail(string questId)
        {
            var quest = Quest(questId);
            var progress = Progress(questId);
            if (progress == null || progress.Status != QuestStatus.Active)
            {
                return;
            }

            progress.Status = QuestStatus.Failed;
            Write(progress, quest.FailedText ?? "Failed.");
            Changed?.Invoke(new QuestEvent(questId, QuestEventKind.Failed, $"Quest failed: {quest.Name}"));
        }

        // ---- Saving ----

        public JObject Export()
        {
            var quests = new JObject();
            foreach (var progress in _quests.Values.OrderBy(q => q.QuestId, StringComparer.Ordinal))
            {
                quests[progress.QuestId] = JObject.FromObject(progress, Saves.SaveFormat.Serializer);
            }

            foreach (var kept in _kept)
            {
                quests[kept.Key] = kept.Value.DeepClone();
            }

            var section = new JObject
            {
                ["quests"] = quests,
                ["dreamsSeen"] = new JArray(DreamsSeen.OrderBy(d => d, StringComparer.Ordinal)),
                ["banterSeen"] = new JArray(BanterSeen.OrderBy(d => d, StringComparer.Ordinal)),
            };

            // BB-6: written only when the player has chosen, so a save without a choice reads as it always did.
            if (TrackedQuest != null)
            {
                section["trackedQuest"] = TrackedQuest;
                if (TrackedObjective != null)
                {
                    section["trackedObjective"] = TrackedObjective;
                }
            }

            return section;
        }

        /// <summary>Reads the quest section. Quests whose content isn't loaded are kept to write back.</summary>
        public void Import(JObject section, ICollection<string> missing = null)
        {
            _quests.Clear();
            _kept.Clear();
            DreamsSeen.Clear();
            BanterSeen.Clear();
            Track(null);
            if (section == null)
            {
                return;
            }

            Track((string)section["trackedQuest"], (string)section["trackedObjective"]);

            if (section["quests"] is JObject quests)
            {
                foreach (var pair in quests)
                {
                    if (!Registry.TryGet<QuestData>(pair.Key, out _))
                    {
                        _kept[pair.Key] = pair.Value.DeepClone();
                        missing?.Add(pair.Key);
                        continue;
                    }

                    var progress = pair.Value.ToObject<QuestProgress>(Saves.SaveFormat.Serializer);
                    progress.QuestId = pair.Key;
                    _quests[pair.Key] = progress;
                }
            }

            if (section["dreamsSeen"] is JArray dreams)
            {
                DreamsSeen.UnionWith(dreams.Select(d => (string)d));
            }

            if (section["banterSeen"] is JArray banter)
            {
                BanterSeen.UnionWith(banter.Select(d => (string)d));
            }
        }

        // ---- Helpers ----

        private QuestData Quest(string questId)
        {
            return Registry.TryGet<QuestData>(questId, out var quest) ? quest : throw new ArgumentException($"Unknown quest \"{questId}\".", nameof(questId));
        }

        /// <summary>
        /// Z-4 (R5-24): adds a line to an active quest's journal without moving its stage (what someone told the party:
        /// "Brack says…"). Written once: the same line again changes nothing. Returns true if it was written.
        /// </summary>
        public bool Note(string questId, string text)
        {
            var quest = Quest(questId);
            var progress = Progress(questId);
            if (progress == null || progress.Status != QuestStatus.Active || string.IsNullOrWhiteSpace(text) || progress.Entries.Any(e => e.Text == text))
            {
                return false;
            }

            Write(progress, text);
            Changed?.Invoke(new QuestEvent(questId, QuestEventKind.Updated, $"Quest updated: {quest.Name}"));
            return true;
        }

        private void Write(QuestProgress progress, string text)
        {
            progress.Entries.Add(new QuestEntry { Text = text, GameSeconds = _party.Clock.Seconds });
        }

        private void OnFlagChanged(string flagId)
        {
            foreach (var progress in _quests.Values.Where(q => q.Status == QuestStatus.Active).ToList())
            {
                var stage = Quest(progress.QuestId).Stage(progress.Stage);
                foreach (var objective in stage?.Objectives.Where(o => o.CompleteOnFlag == flagId) ?? Enumerable.Empty<QuestObjectiveData>())
                {
                    if (_party.Flags.GetBool(flagId))
                    {
                        CompleteObjective(progress.QuestId, objective.Id);
                    }
                }
            }
        }

        /// <summary>A stage whose flag objectives were already met (the chest was opened first) ticks them off at once.</summary>
        private void CatchUpOnFlags(QuestProgress progress)
        {
            var stage = Quest(progress.QuestId).Stage(progress.Stage);
            foreach (var objective in stage.Objectives.Where(o => o.CompleteOnFlag != null && _party.Flags.GetBool(o.CompleteOnFlag)))
            {
                CompleteObjective(progress.QuestId, objective.Id);
            }
        }

        private IReadOnlyList<string> PayRewards(QuestRewardData rewards)
        {
            var lines = new List<string>();
            if (rewards.Experience > 0)
            {
                _party.AwardExperience(rewards.Experience);
                lines.Add($"{rewards.Experience} XP each.");
            }

            if (rewards.Copper > 0)
            {
                _party.Purse.Add(rewards.Copper);
                lines.Add($"{Purse.Format(rewards.Copper)}.");
            }

            foreach (var id in rewards.Items)
            {
                var item = new InventoryItem(Registry.Get<ItemData>(id));
                var main = _party.MainCharacter;
                if (main == null || !main.Inventory.Grid.TryAdd(item))
                {
                    _party.Stash.Add(item);
                }

                lines.Add(item.Item.Name + ".");
            }

            foreach (var pair in rewards.Standing)
            {
                _party.Standing.Change(pair.Key, pair.Value, "quest reward");
            }

            if (rewards.HeroPoints > 0)
            {
                foreach (var member in _party.Members)
                {
                    member.HeroPoints.Gain(rewards.HeroPoints);
                }

                lines.Add($"{rewards.HeroPoints} hero point{(rewards.HeroPoints == 1 ? string.Empty : "s")}.");
            }

            return lines;
        }
    }
}
