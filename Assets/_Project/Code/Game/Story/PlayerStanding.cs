using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Story
{
    /// <summary>
    /// Every story number in one place (architecture rule 6): the two morality axes, the hidden Mark score, faction
    /// reputation, individual standing and companion approval. Quests, dialogue and code all read and change them
    /// here, and every change raises <see cref="Changed"/> for the notes, the companions and the log. The numbers it
    /// works with (words, thresholds, amounts) come from settings.standing.
    /// </summary>
    public sealed class PlayerStanding
    {
        public const int Min = -100;
        public const int Max = 100;

        private readonly ContentRegistry _registry;
        private readonly Func<long> _clock;
        private readonly Dictionary<string, int> _values = new Dictionary<string, int>();
        private readonly HashSet<string> _met = new HashSet<string>();
        private readonly HashSet<string> _left = new HashSet<string>();
        private readonly HashSet<string> _warned = new HashSet<string>();
        private readonly HashSet<string> _confronted = new HashSet<string>();
        private readonly List<StandingLogEntry> _log = new List<StandingLogEntry>();
        private readonly Dictionary<string, int> _keptValues = new Dictionary<string, int>();
        private readonly HashSet<string> _keptIds = new HashSet<string>();

        /// <param name="clock">Game time in seconds for the log (the party clock); 0 when absent.</param>
        public PlayerStanding(ContentRegistry registry, Func<long> clock = null)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _clock = clock ?? (() => 0);
            Settings = registry.Get<SettingsData>(StandingIds.Settings).Standing;
        }

        public StandingSettingsData Settings { get; }

        /// <summary>Raised after every change, including rival and drift changes it causes.</summary>
        public event Action<StandingChange> Changed;

        /// <summary>Approval first dropped to the warning threshold (re-arms once it climbs back above).</summary>
        public event Action<string> CompanionWarning;

        /// <summary>Approval first dropped to the confrontation threshold; the scene decides whether they leave.</summary>
        public event Action<string> CompanionConfrontation;

        /// <summary>A companion left after a confrontation.</summary>
        public event Action<string> CompanionLeft;

        /// <summary>Companion IDs currently in the party (they're the ones who react to morality drift).</summary>
        public Func<IEnumerable<string>> PartyCompanions { get; set; } = Enumerable.Empty<string>;

        /// <summary>FF-11: companions out in the valley who are near enough to see what the party does (set by the scene).</summary>
        public Func<IEnumerable<string>> WatchingCompanions { get; set; } = Enumerable.Empty<string>;

        /// <summary>Set by later content (gloves, collars, Deception) when the player hides the mark.</summary>
        public bool IsMarkHidden { get; set; }

        /// <summary>Factions, individuals and companions the player has met (the Standing tab hides the rest).</summary>
        public IReadOnlyCollection<string> Met => _met;

        /// <summary>Companions who have left the party for good.</summary>
        public IReadOnlyCollection<string> Left => _left;

        public IReadOnlyList<StandingLogEntry> Log => _log;

        /// <summary>Values that differ from where they started, by ID.</summary>
        public IReadOnlyDictionary<string, int> Values => _values;

        /// <summary>The whole state for a save, including entries kept from content that isn't loaded.</summary>
        public StandingState Export()
        {
            var state = new StandingState
            {
                Values = new Dictionary<string, int>(_values),
                Met = _met.ToList(),
                Left = _left.ToList(),
                Warned = _warned.ToList(),
                Confronted = _confronted.ToList(),
                MarkHidden = IsMarkHidden,
                Log = _log.Select(e => new StandingLogState { Id = e.Id, Amount = e.Amount, Reason = e.Reason, GameSeconds = e.GameSeconds }).ToList(),
            };
            foreach (var pair in _keptValues)
            {
                state.Values[pair.Key] = pair.Value;
            }

            state.Met.AddRange(_keptIds.Where(id => !state.Met.Contains(id)));
            return state;
        }

        /// <summary>
        /// Replaces everything with a saved state, raising no events. Values and met entries for IDs no loaded pack
        /// declares are kept aside and written back on the next save; <paramref name="missing"/> collects them.
        /// </summary>
        public void Import(StandingState state, ICollection<string> missing = null)
        {
            _values.Clear();
            _met.Clear();
            _left.Clear();
            _warned.Clear();
            _confronted.Clear();
            _log.Clear();
            _keptValues.Clear();
            _keptIds.Clear();
            if (state == null)
            {
                return;
            }

            foreach (var pair in state.Values ?? new Dictionary<string, int>())
            {
                if (IsKnown(pair.Key))
                {
                    _values[pair.Key] = pair.Value;
                }
                else
                {
                    _keptValues[pair.Key] = pair.Value;
                    missing?.Add(pair.Key);
                }
            }

            foreach (var id in state.Met ?? new List<string>())
            {
                if (IsKnown(id))
                {
                    _met.Add(id);
                }
                else
                {
                    _keptIds.Add(id);
                }
            }

            _left.UnionWith((state.Left ?? new List<string>()).Where(IsKnown));
            _warned.UnionWith((state.Warned ?? new List<string>()).Where(IsKnown));
            _confronted.UnionWith((state.Confronted ?? new List<string>()).Where(IsKnown));
            IsMarkHidden = state.MarkHidden;
            _log.AddRange((state.Log ?? new List<StandingLogState>()).Select(e => new StandingLogEntry(e.Id, e.Amount, e.Reason, e.GameSeconds)));
        }

        private bool IsKnown(string id)
        {
            try
            {
                KindOf(id);
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        public int Get(string id)
        {
            var kind = KindOf(id);
            return _values.TryGetValue(id, out var value) ? value : StartOf(id, kind);
        }

        public void Change(string id, int amount, string reason)
        {
            Set(id, Get(id) + amount, reason);
        }

        public void Set(string id, int value, string reason)
        {
            var kind = KindOf(id);
            var change = Apply(id, kind, value, reason);
            if (kind == StandingKind.Faction && change != 0)
            {
                ChangeRivals(id, change, reason);
            }
        }

        /// <summary>Changes the Mark by a named amount (favor, gift, rite, or mark.favor...).</summary>
        public void ChangeMark(string amountName, string reason)
        {
            Change(StandingIds.Mark, MarkAmount(amountName), reason);
        }

        public int MarkAmount(string name)
        {
            var key = name != null && name.StartsWith("mark.") ? name.Substring(5) : name;
            if (key == null || !Settings.MarkAmounts.TryGetValue(key, out var amount))
            {
                throw new ArgumentException($"Unknown Mark amount \"{name}\".", nameof(name));
            }

            return amount;
        }

        /// <summary>0 for the first stage (Faint), 1 for the next...</summary>
        public int GetMarkStage()
        {
            var mark = Get(StandingIds.Mark);
            var stage = 0;
            for (var i = 0; i < Settings.MarkStages.Count; i++)
            {
                if (mark >= Settings.MarkStages[i].Min)
                {
                    stage = i;
                }
            }

            return stage;
        }

        public string MarkStageId => Settings.MarkStages[GetMarkStage()].Id;

        /// <summary>The Mark shows once it's Spreading (stage 1) or worse, unless hidden.</summary>
        public const int MarkVisibleFromStage = 1;

        /// <summary>
        /// M5: suspicion stage, 0 Unaware, 1 Curious, 2 Suspicious, 3 Hunting (the thresholds are data).
        /// </summary>
        public int GetSuspicionStage()
        {
            var value = Get(StandingIds.Suspicion);
            var stages = Settings.SuspicionStages;
            var stage = 0;
            for (var i = 0; i < stages.Count; i++)
            {
                if (value >= stages[i].Min)
                {
                    stage = i;
                }
            }

            return stage;
        }

        public string SuspicionStageId => Settings.SuspicionStages.Count == 0 ? null : Settings.SuspicionStages[GetSuspicionStage()].Id;

        /// <summary>Days passed in town with the Mark showing: suspicion rises by the daily amount for each.</summary>
        public void SuspicionDays(int days, bool markVisible, bool inTown)
        {
            if (days > 0 && markVisible && inTown)
            {
                Change(StandingIds.Suspicion, days * Settings.SuspicionPerDay, "the Mark was seen in town");
            }
        }

        /// <summary>The display word: reputation words for factions and individuals, approval words for companions.</summary>
        public string GetWord(string id)
        {
            var kind = KindOf(id);
            if (kind != StandingKind.Faction && kind != StandingKind.Individual && kind != StandingKind.Companion)
            {
                throw new ArgumentException($"\"{id}\" has no display word (morality and the Mark use labels and stages).", nameof(id));
            }

            var band = BandOf(Get(id));
            return kind == StandingKind.Companion ? band.Approval : band.Reputation;
        }

        /// <summary>"Lawful Good", "Chaotic Neutral", "True Neutral"...</summary>
        public string GetMoralityLabel()
        {
            var lawChaos = AxisWord(StandingIds.LawChaos, Get(StandingIds.LawChaos));
            var goodEvil = AxisWord(StandingIds.GoodEvil, Get(StandingIds.GoodEvil));
            return lawChaos == "Neutral" && goodEvil == "Neutral" ? "True Neutral" : $"{lawChaos} {goodEvil}";
        }

        /// <summary>−1, 0 or +1: where a score sits on its morality axis (Evil/Chaotic, Neutral, Good/Lawful).</summary>
        public int AxisPosition(int score)
        {
            return score >= Settings.MoralityThreshold ? 1 : score <= -Settings.MoralityThreshold ? -1 : 0;
        }

        public bool IsLoyal(string companionId) => Get(companionId) >= Settings.Companion.LoyalAt;

        public bool IsDevoted(string companionId) => Get(companionId) >= Settings.Companion.DevotedAt;

        public void Meet(string id)
        {
            var kind = KindOf(id);
            if (kind == StandingKind.Morality || kind == StandingKind.Mark)
            {
                throw new ArgumentException($"\"{id}\" isn't someone to meet.", nameof(id));
            }

            _met.Add(id);
        }

        public bool HasMet(string id) => _met.Contains(id);

        /// <summary>The only way a companion leaves: the outcome of a confrontation scene.</summary>
        public void CompanionLeaves(string companionId)
        {
            if (KindOf(companionId) != StandingKind.Companion)
            {
                throw new ArgumentException($"\"{companionId}\" isn't a companion.", nameof(companionId));
            }

            if (_left.Add(companionId))
            {
                _log.Add(new StandingLogEntry(companionId, 0, "left the party", _clock()));
                CompanionLeft?.Invoke(companionId);
            }
        }

        public bool HasLeft(string companionId) => _left.Contains(companionId);

        /// <summary>The name used in notes ("Wren", "Lady Thorne", "The Grey Company").</summary>
        public string NoteName(string id)
        {
            switch (_registry.TryGet<ContentItem>(id, out var item) ? item : null)
            {
                case CompanionData c: return c.ShortName ?? c.Name;
                case IndividualData i: return i.ShortName ?? i.Name;
                case FactionData f: return f.ShortName ?? f.Name;
                default: return id;
            }
        }

        public StandingKind KindOf(string id)
        {
            switch (id)
            {
                case StandingIds.GoodEvil:
                case StandingIds.LawChaos:
                    return StandingKind.Morality;
                case StandingIds.Mark:
                    return StandingKind.Mark;
                case StandingIds.Suspicion:
                    return StandingKind.Suspicion;
            }

            _registry.TryGet<ContentItem>(id, out var item);
            switch (item)
            {
                case FactionData _: return StandingKind.Faction;
                case IndividualData _: return StandingKind.Individual;
                case CompanionData _: return StandingKind.Companion;
                default: throw new ArgumentException($"\"{id}\" isn't a standing ID (a morality axis, the Mark, or a faction, individual or companion).", nameof(id));
            }
        }

        private int StartOf(string id, StandingKind kind)
        {
            switch (kind)
            {
                case StandingKind.Faction: return _registry.Get<FactionData>(id).StartingReputation;
                case StandingKind.Individual: return _registry.Get<IndividualData>(id).StartingStanding;
                case StandingKind.Companion: return _registry.Get<CompanionData>(id).ApprovalStart;
                default: return 0;
            }
        }

        private int Apply(string id, StandingKind kind, int value, string reason)
        {
            var old = Get(id);
            var clamped = Math.Max(kind == StandingKind.Mark || kind == StandingKind.Suspicion ? 0 : Min, Math.Min(Max, value));
            _values[id] = clamped;
            if (clamped == old)
            {
                return 0;
            }

            _log.Add(new StandingLogEntry(id, clamped - old, reason, _clock()));
            var visible = kind == StandingKind.Faction || kind == StandingKind.Individual || kind == StandingKind.Companion;
            Changed?.Invoke(new StandingChange(id, kind, old, clamped, reason, visible));
            if (kind == StandingKind.Companion)
            {
                CheckCompanionThresholds(id, clamped);
            }
            else if (kind == StandingKind.Morality)
            {
                Drift(id, old, clamped);
            }

            return clamped - old;
        }

        /// <summary>
        /// S-3: each rival moves the other way by the ratio of the actual change, rounded toward zero. Rivals are
        /// changed directly, so a rival's rival is never touched.
        /// </summary>
        private void ChangeRivals(string factionId, int change, string reason)
        {
            var rivalChange = -(int)Math.Truncate(change * Settings.RivalRatio);
            if (rivalChange == 0)
            {
                return;
            }

            foreach (var rival in _registry.Get<FactionData>(factionId).Rivals)
            {
                Apply(rival, StandingKind.Faction, Get(rival) + rivalChange, $"rival of {NoteName(factionId)}: {reason}");
            }
        }

        private StandingWordData BandOf(int score)
        {
            return Settings.Words.FirstOrDefault(w => score >= w.Min) ?? Settings.Words.Last();
        }

        private string AxisWord(string axis, int score)
        {
            var position = AxisPosition(score);
            if (position == 0)
            {
                return "Neutral";
            }

            return axis == StandingIds.GoodEvil ? (position > 0 ? "Good" : "Evil") : (position > 0 ? "Lawful" : "Chaotic");
        }

        private void CheckCompanionThresholds(string id, int value)
        {
            var data = _registry.Get<CompanionData>(id);
            var warningAt = data.WarningAt ?? Settings.Companion.WarningAt;
            var confrontAt = data.ConfrontAt ?? Settings.Companion.ConfrontAt;
            if (value > warningAt)
            {
                _warned.Remove(id);
            }
            else if (_warned.Add(id))
            {
                _log.Add(new StandingLogEntry(id, 0, "warning: approval fell to the warning threshold", _clock()));
                CompanionWarning?.Invoke(id);
            }

            if (value > confrontAt)
            {
                _confronted.Remove(id);
            }
            else if (_confronted.Add(id))
            {
                _log.Add(new StandingLogEntry(id, 0, "confrontation: approval fell to the confrontation threshold", _clock()));
                CompanionConfrontation?.Invoke(id);
            }
        }

        /// <summary>S-8: when an axis label changes, companions with a view on that axis react.</summary>
        private void Drift(string axis, int oldValue, int newValue)
        {
            var before = AxisPosition(oldValue);
            var after = AxisPosition(newValue);
            if (before == after)
            {
                return;
            }

            var direction = Math.Sign(after - before);
            foreach (var companionId in PartyCompanions().Distinct().ToList())
            {
                var data = _registry.Get<CompanionData>(companionId);
                var stance = axis == StandingIds.GoodEvil ? Stance(data.GoodEvil, "good", "evil") : Stance(data.LawChaos, "lawful", "chaotic");
                if (stance == 0)
                {
                    continue;
                }

                var amount = direction == stance ? Settings.DriftAmount : -Settings.DriftAmount;
                Apply(companionId, StandingKind.Companion, Get(companionId) + amount, amount > 0 ? "approves of your change of outlook" : "dislikes your change of outlook");
            }
        }

        private static int Stance(string value, string positive, string negative)
        {
            return value == positive ? 1 : value == negative ? -1 : 0;
        }
    }
}
