using System;
using Crpg.Rules.Modifiers;

namespace Crpg.Rules.Actions
{
    /// <summary>
    /// One creature's action economy: 3 actions and 1 reaction each turn, refreshed when its turn starts,
    /// plus how many attacks it has made (for the multiple attack penalty).
    /// </summary>
    public sealed class TurnState
    {
        public const int ActionsPerTurn = 3;
        public const int ReactionsPerTurn = 1;

        public int ActionsRemaining { get; private set; }

        public int ReactionsRemaining { get; private set; } = ReactionsPerTurn;

        /// <summary>A round lasts about 6 seconds.</summary>
        public const int SecondsPerRound = 6;

        /// <summary>Attacks made this turn. Some activities count as more than one (see <see cref="RecordAttack"/>).</summary>
        public int AttacksThisTurn { get; private set; }

        /// <summary>Actions this turn's start removed (e.g. slowed, stunned), for the UI.</summary>
        public int ActionsLostThisTurn { get; private set; }

        /// <summary>Extra actions granted this turn (e.g. quickened), for the UI.</summary>
        public int ExtraActionsThisTurn { get; private set; }

        /// <summary>
        /// Refreshes actions and reactions and resets the attack count. Conditions decide how many actions are
        /// lost or gained; this just applies the result, never going below zero.
        /// </summary>
        public void StartTurn(int actionsLost = 0, int extraActions = 0)
        {
            if (actionsLost < 0 || extraActions < 0)
            {
                throw new ArgumentOutOfRangeException(actionsLost < 0 ? nameof(actionsLost) : nameof(extraActions), "Can't be negative.");
            }

            var available = ActionsPerTurn + extraActions;
            ActionsLostThisTurn = Math.Min(actionsLost, available);
            ExtraActionsThisTurn = extraActions;
            ActionsRemaining = available - ActionsLostThisTurn;
            ReactionsRemaining = ReactionsPerTurn;
            AttacksThisTurn = 0;
        }

        /// <summary>Takes actions away after the turn has started (Sloth's roll), never below zero.</summary>
        public void LoseActions(int count)
        {
            var lost = Math.Min(Math.Max(0, count), ActionsRemaining);
            ActionsRemaining -= lost;
            ActionsLostThisTurn += lost;
        }

        public bool CanUse(ActionCost cost)
        {
            if (cost.IsReaction)
            {
                return ReactionsRemaining > 0;
            }

            return cost.Actions <= ActionsRemaining;
        }

        public bool TryUse(ActionCost cost)
        {
            if (!CanUse(cost))
            {
                return false;
            }

            if (cost.IsReaction)
            {
                ReactionsRemaining--;
            }
            else
            {
                ActionsRemaining -= cost.Actions;
            }

            return true;
        }

        public void Use(ActionCost cost)
        {
            if (!TryUse(cost))
            {
                throw new InvalidOperationException($"Can't use {cost}: {ActionsRemaining} action(s) and {ReactionsRemaining} reaction(s) left.");
            }
        }

        /// <summary>The penalty the next attack would take with this weapon (null if none).</summary>
        public Modifier NextAttackPenalty(bool agile)
        {
            return MultipleAttackPenalty.AsModifier(AttacksThisTurn, agile);
        }

        /// <summary>
        /// Counts attacks toward the multiple attack penalty. Pass more than 1 for activities that count as
        /// several attacks. Separate from spending actions because the two don't always match.
        /// </summary>
        public void RecordAttack(int count = 1)
        {
            if (count < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "Record at least one attack.");
            }

            AttacksThisTurn += count;
        }

        /// <summary>
        /// Spends the actions for an attack and returns the penalty it takes. The penalty is worked out before
        /// this attack is counted, so the first attack of the turn takes none.
        /// </summary>
        public Modifier UseAttack(bool agile, ActionCost cost)
        {
            var penalty = NextAttackPenalty(agile);
            Use(cost);
            RecordAttack();
            return penalty;
        }

        public Modifier UseAttack(bool agile)
        {
            return UseAttack(agile, ActionCost.One);
        }

        /// <summary>Spends one action to Stride and returns the feet the creature may move. Pathing is Unity's job.</summary>
        public int Stride(int speedFeet)
        {
            if (speedFeet < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(speedFeet), speedFeet, "Speed can't be negative.");
            }

            Use(ActionCost.One);
            return speedFeet;
        }

        /// <summary>The farthest the creature could move if it spent every remaining action on Stride.</summary>
        public int MaxMovementFeet(int speedFeet)
        {
            return ActionsRemaining * Math.Max(0, speedFeet);
        }
    }
}
