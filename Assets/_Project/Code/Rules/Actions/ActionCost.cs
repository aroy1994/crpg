using System;

namespace Crpg.Rules.Actions
{
    /// <summary>What using an action or activity costs: 1-3 actions, a reaction, or nothing (free action).</summary>
    public readonly struct ActionCost : IEquatable<ActionCost>
    {
        private ActionCost(int actions, bool isReaction)
        {
            Actions = actions;
            IsReaction = isReaction;
        }

        public static ActionCost Free => new ActionCost(0, false);

        public static ActionCost One => new ActionCost(1, false);

        public static ActionCost Two => new ActionCost(2, false);

        public static ActionCost Three => new ActionCost(3, false);

        public static ActionCost Reaction => new ActionCost(0, true);

        /// <summary>Number of actions spent (0 for free actions and reactions).</summary>
        public int Actions { get; }

        public bool IsReaction { get; }

        public bool IsFree => Actions == 0 && !IsReaction;

        public static ActionCost OfActions(int actions)
        {
            if (actions < 1 || actions > 3)
            {
                throw new ArgumentOutOfRangeException(nameof(actions), actions, "Activities cost 1 to 3 actions.");
            }

            return new ActionCost(actions, false);
        }

        public bool Equals(ActionCost other) => Actions == other.Actions && IsReaction == other.IsReaction;

        public override bool Equals(object obj) => obj is ActionCost other && Equals(other);

        public override int GetHashCode() => (Actions * 2) + (IsReaction ? 1 : 0);

        public override string ToString()
        {
            if (IsReaction)
            {
                return "reaction";
            }

            return IsFree ? "free action" : Actions == 1 ? "1 action" : $"{Actions} actions";
        }
    }
}
