using System.Collections.Generic;

namespace Crpg.Game.Story
{
    /// <summary>Everything <see cref="PlayerStanding"/> remembers, as saves store it.</summary>
    public sealed class StandingState
    {
        /// <summary>Values that changed from where they started, by ID.</summary>
        public Dictionary<string, int> Values { get; set; } = new Dictionary<string, int>();

        public List<string> Met { get; set; } = new List<string>();

        public List<string> Left { get; set; } = new List<string>();

        /// <summary>Companions whose warning has fired and not re-armed yet.</summary>
        public List<string> Warned { get; set; } = new List<string>();

        /// <summary>Companions whose confrontation has fired and not re-armed yet.</summary>
        public List<string> Confronted { get; set; } = new List<string>();

        public bool MarkHidden { get; set; }

        public List<StandingLogState> Log { get; set; } = new List<StandingLogState>();
    }

    public sealed class StandingLogState
    {
        public string Id { get; set; }

        public int Amount { get; set; }

        public string Reason { get; set; }

        public long GameSeconds { get; set; }
    }
}
