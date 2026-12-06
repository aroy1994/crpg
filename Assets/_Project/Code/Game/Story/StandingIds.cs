namespace Crpg.Game.Story
{
    /// <summary>The standing axes that aren't content items: the two morality axes and the Mark score.</summary>
    public static class StandingIds
    {
        /// <summary>Good (+) to Evil (−).</summary>
        public const string GoodEvil = "standing.good-evil";

        /// <summary>Lawful (+) to Chaotic (−).</summary>
        public const string LawChaos = "standing.law-chaos";

        /// <summary>How far the Mark has taken hold (0 to 100). Never shown to the player.</summary>
        public const string Mark = "standing.mark";

        /// <summary>The inquisitor's suspicion of the main character (0 to 100, hidden; M5).</summary>
        public const string Suspicion = "standing.suspicion";

        /// <summary>The settings file the standing numbers come from.</summary>
        public const string Settings = "settings.standing";
    }

    public enum StandingKind
    {
        Morality,
        Mark,
        Suspicion,
        Faction,
        Individual,
        Companion,
    }

    /// <summary>One change to a standing value, as raised by <see cref="PlayerStanding.Changed"/>.</summary>
    public sealed class StandingChange
    {
        public StandingChange(string id, StandingKind kind, int oldValue, int newValue, string reason, bool visible)
        {
            Id = id;
            Kind = kind;
            OldValue = oldValue;
            NewValue = newValue;
            Reason = reason;
            Visible = visible;
        }

        public string Id { get; }

        public StandingKind Kind { get; }

        public int OldValue { get; }

        public int NewValue { get; }

        public int Amount => NewValue - OldValue;

        public string Reason { get; }

        /// <summary>True when the player gets a note about it (approval and reputation; never morality or the Mark).</summary>
        public bool Visible { get; }
    }

    /// <summary>One line of the hidden standing log (for testing now, recaps later).</summary>
    public sealed class StandingLogEntry
    {
        public StandingLogEntry(string id, int amount, string reason, long gameSeconds)
        {
            Id = id;
            Amount = amount;
            Reason = reason;
            GameSeconds = gameSeconds;
        }

        public string Id { get; }

        public int Amount { get; }

        public string Reason { get; }

        /// <summary>Party clock time when it happened.</summary>
        public long GameSeconds { get; }
    }
}
