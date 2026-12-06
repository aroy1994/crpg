using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Dice;

namespace Crpg.Rules.Afflictions
{
    /// <summary>Poison, disease or curse (Player Core, Afflictions). Multiple exposures work differently for poisons.</summary>
    public enum AfflictionKind
    {
        Poison,
        Disease,
        Curse,
    }

    /// <summary>A condition a stage gives, with its value (0 for conditions without one).</summary>
    public readonly struct StageCondition
    {
        public StageCondition(string conditionId, int value)
        {
            ConditionId = conditionId;
            Value = value;
        }

        public string ConditionId { get; }

        public int Value { get; }
    }

    /// <summary>One stage: its damage and conditions, and how long it lasts before the next save.</summary>
    public sealed class AfflictionStage
    {
        public AfflictionStage(GameTime interval, DiceExpression damage = null, string damageType = null, IEnumerable<StageCondition> conditions = null, bool dead = false)
        {
            Interval = interval;
            Damage = damage;
            DamageType = damageType;
            Conditions = (conditions ?? Enumerable.Empty<StageCondition>()).ToList();
            Dead = dead;
        }

        public GameTime Interval { get; }

        /// <summary>Damage dealt on reaching the stage (null for none).</summary>
        public DiceExpression Damage { get; }

        public string DamageType { get; }

        public IReadOnlyList<StageCondition> Conditions { get; }

        /// <summary>Reaching this stage kills (the last stage of some diseases).</summary>
        public bool Dead { get; }
    }

    /// <summary>An affliction's rules: the save against it, its onset and maximum duration, and its stages.</summary>
    public sealed class AfflictionDefinition
    {
        public AfflictionDefinition(string id, string name, AfflictionKind kind, int level, string saveId, int dc, IEnumerable<AfflictionStage> stages,
            GameTime? onset = null, GameTime? maximumDuration = null, bool virulent = false)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Name = name;
            Kind = kind;
            Level = level;
            SaveId = saveId;
            Dc = dc;
            Stages = stages.ToList();
            if (Stages.Count == 0)
            {
                throw new ArgumentException("An affliction needs at least one stage.", nameof(stages));
            }

            Onset = onset;
            MaximumDuration = maximumDuration;
            Virulent = virulent;
        }

        public string Id { get; }

        public string Name { get; }

        public AfflictionKind Kind { get; }

        public int Level { get; }

        /// <summary>The statistic for the saves ("fortitude").</summary>
        public string SaveId { get; }

        public int Dc { get; }

        /// <summary>Stage 1 first.</summary>
        public IReadOnlyList<AfflictionStage> Stages { get; }

        public int HighestStage => Stages.Count;

        /// <summary>Time after a failed initial save before the first stage takes hold (null: right away).</summary>
        public GameTime? Onset { get; }

        /// <summary>The affliction ends once this much time has passed since exposure (null: only saves end it).</summary>
        public GameTime? MaximumDuration { get; }

        /// <summary>Virulent: two successes in a row to drop a stage, and a critical success drops only one.</summary>
        public bool Virulent { get; }

        public AfflictionStage Stage(int stage) => Stages[stage - 1];
    }

    /// <summary>A length of game time like "1 round", "10 minutes" or "1d4 hours" (rolled each time it's used).</summary>
    public readonly struct GameTime
    {
        public const int SecondsPerRound = 6;

        private static readonly Dictionary<string, long> UnitSeconds = new Dictionary<string, long>
        {
            ["round"] = SecondsPerRound,
            ["minute"] = 60,
            ["hour"] = 3600,
            ["day"] = 86400,
            ["week"] = 604800,
        };

        public GameTime(DiceExpression amount, long unitSeconds, string text)
        {
            Amount = amount;
            _unitSeconds = unitSeconds;
            Text = text;
        }

        public DiceExpression Amount { get; }

        private readonly long _unitSeconds;

        public string Text { get; }

        /// <summary>Seconds, rolling the dice if the amount has any.</summary>
        public long Roll(IDiceRoller roller) => Amount.Roll(roller).Total * _unitSeconds;

        /// <summary>The most it can be (for fixed lengths, the length).</summary>
        public long MaxSeconds => Amount.Maximum * _unitSeconds;

        public static bool TryParse(string text, out GameTime time)
        {
            time = default;
            var parts = (text ?? string.Empty).Trim().ToLowerInvariant().Split(' ');
            if (parts.Length != 2)
            {
                return false;
            }

            var unit = parts[1].TrimEnd('s');
            if (!UnitSeconds.TryGetValue(unit, out var seconds))
            {
                return false;
            }

            DiceExpression amount;
            if (int.TryParse(parts[0], out var fixedAmount) && fixedAmount > 0)
            {
                amount = new DiceExpression(0, 0, fixedAmount);
            }
            else if (!DiceExpression.TryParse(parts[0], out amount))
            {
                return false;
            }

            time = new GameTime(amount, seconds, text.Trim());
            return true;
        }

        public static GameTime Parse(string text)
        {
            return TryParse(text, out var time) ? time : throw new FormatException($"\"{text}\" is not a length of time like \"1 round\" or \"1d4 hours\".");
        }

        public override string ToString() => Text;
    }
}
