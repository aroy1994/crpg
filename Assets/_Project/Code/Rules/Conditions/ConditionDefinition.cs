using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Modifiers;

namespace Crpg.Rules.Conditions
{
    /// <summary>How a condition goes away on its own (anything else is removed by an effect or the GM).</summary>
    public enum ConditionEnding
    {
        /// <summary>Lasts until something removes it.</summary>
        Manual,

        /// <summary>Value drops by 1 at the end of the creature's turn (frightened).</summary>
        DecreasesAtEndOfTurn,

        /// <summary>Value is used up as actions are lost at the start of turns (stunned).</summary>
        ConsumedByLostActions,

        /// <summary>Value drops by 1 after a full night's rest (drained, doomed).</summary>
        DecreasesAfterRest,

        /// <summary>Changed by recovery checks at the start of each turn (dying).</summary>
        RecoveryCheck,

        /// <summary>A flat check at the end of each turn ends it (persistent damage).</summary>
        FlatCheckAtEndOfTurn,
    }

    /// <summary>What a condition does to the start of the creature's turn.</summary>
    public enum ConditionActionEffect
    {
        None,

        /// <summary>Lose actions equal to the value (slowed).</summary>
        LoseActionsEqualToValue,

        /// <summary>Lose actions equal to the value, reducing the value by the actions lost; overrides slowed (stunned).</summary>
        Stunned,

        /// <summary>Gain one extra action (quickened).</summary>
        GainOneAction,

        /// <summary>Can't act at all (unconscious).</summary>
        NoActions,
    }

    /// <summary>One modifier a condition gives: a fixed amount plus an amount per point of the condition's value.</summary>
    public sealed class ConditionModifier
    {
        public ConditionModifier(ModifierType type, int fixedAmount, int amountPerValue, params string[] targets)
        {
            Type = type;
            FixedAmount = fixedAmount;
            AmountPerValue = amountPerValue;
            Targets = targets ?? Array.Empty<string>();
        }

        public ModifierType Type { get; }

        public int FixedAmount { get; }

        public int AmountPerValue { get; }

        /// <summary>Statistic tags affected; empty means every check and DC.</summary>
        public IReadOnlyCollection<string> Targets { get; }

        public static ConditionModifier PerValue(ModifierType type, int amountPerValue, params string[] targets)
        {
            return new ConditionModifier(type, 0, amountPerValue, targets);
        }

        public static ConditionModifier Fixed(ModifierType type, int amount, params string[] targets)
        {
            return new ConditionModifier(type, amount, 0, targets);
        }

        public Modifier ToModifier(string source, int conditionValue)
        {
            return new Modifier(source, FixedAmount + (AmountPerValue * conditionValue), Type, Targets);
        }
    }

    /// <summary>
    /// A condition as data. The engine only knows the behaviours listed here; content defines which condition
    /// uses which, so new conditions can be added without new code as long as they fit these behaviours.
    /// </summary>
    public sealed class ConditionDefinition
    {
        public ConditionDefinition(
            string id,
            string name,
            bool hasValue,
            IEnumerable<ConditionModifier> modifiers = null,
            IEnumerable<string> implies = null,
            ConditionEnding ending = ConditionEnding.Manual,
            ConditionActionEffect actionEffect = ConditionActionEffect.None,
            bool immobilizes = false,
            int maxHitPointsLostPerLevelPerValue = 0,
            int speedPenalty = 0,
            int targetingFlatCheckDc = 0,
            int manipulateFlatCheckDc = 0,
            bool blocksAttackAndManipulate = false,
            int targetedFlatCheckDc = 0,
            bool mustFlee = false,
            bool onlyMentalActions = false)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Name = name ?? throw new ArgumentNullException(nameof(name));
            HasValue = hasValue;
            Modifiers = modifiers?.ToArray() ?? Array.Empty<ConditionModifier>();
            Implies = implies?.ToArray() ?? Array.Empty<string>();
            Ending = ending;
            ActionEffect = actionEffect;
            Immobilizes = immobilizes;
            MaxHitPointsLostPerLevelPerValue = maxHitPointsLostPerLevelPerValue;
            SpeedPenalty = speedPenalty;
            TargetingFlatCheckDc = targetingFlatCheckDc;
            ManipulateFlatCheckDc = manipulateFlatCheckDc;
            BlocksAttackAndManipulate = blocksAttackAndManipulate;
            TargetedFlatCheckDc = targetedFlatCheckDc;
            MustFlee = mustFlee;
            OnlyMentalActions = onlyMentalActions;
        }

        /// <summary>A-3, fleeing: every action goes to getting away (move actions, or breaking free); no Delay or Ready.</summary>
        public bool MustFlee { get; }

        /// <summary>A-3, paralyzed: no actions except Recall Knowledge and purely mental ones.</summary>
        public bool OnlyMentalActions { get; }

        /// <summary>
        /// DC of the flat check others need to target this creature, or 0: concealed (5), invisible (11, and it counts as
        /// hidden to everyone, so they're off-guard to it).
        /// </summary>
        public int TargetedFlatCheckDc { get; }

        /// <summary>Permanent content ID, e.g. "condition.frightened".</summary>
        public string Id { get; }

        public string Name { get; }

        public bool HasValue { get; }

        public IReadOnlyList<ConditionModifier> Modifiers { get; }

        /// <summary>Other conditions this one brings with it (e.g. prone brings off-guard).</summary>
        public IReadOnlyList<string> Implies { get; }

        public ConditionEnding Ending { get; }

        public ConditionActionEffect ActionEffect { get; }

        /// <summary>Can't move from its space (grabbed, restrained).</summary>
        public bool Immobilizes { get; }

        /// <summary>Max HP lost per level per point of value (drained).</summary>
        public int MaxHitPointsLostPerLevelPerValue { get; }

        /// <summary>Feet taken off all Speeds while it lasts (encumbered: 10).</summary>
        public int SpeedPenalty { get; }

        /// <summary>
        /// DC of the flat check to target another creature while this lasts, or 0. Dazzled makes everything concealed
        /// to you (DC 5); blinded makes everything hidden to you (DC 11).
        /// </summary>
        public int TargetingFlatCheckDc { get; }

        /// <summary>DC of the flat check to use a manipulate action while this lasts, or 0 (grabbed: DC 5).</summary>
        public int ManipulateFlatCheckDc { get; }

        /// <summary>No attack or manipulate actions except to break free (restrained).</summary>
        public bool BlocksAttackAndManipulate { get; }

        public string DisplayName(int value)
        {
            return HasValue ? $"{Name} {value}" : Name;
        }
    }
}
