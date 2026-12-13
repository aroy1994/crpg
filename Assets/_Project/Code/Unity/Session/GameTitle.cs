namespace Crpg.Unity.Session
{
    /// <summary>
    /// X-1 (owner, 2026-12-13): the game's name. The series is Chronicles of Tellune; this release is The Unwritten
    /// Door. Unity's productName and company stay "CRPG" and "Roy Games", because they name the data folder that holds
    /// saves, options and logs.
    /// </summary>
    public static class GameTitle
    {
        public const string Series = "Chronicles of Tellune";

        public const string Release = "The Unwritten Door";

        /// <summary>"Chronicles of Tellune: The Unwritten Door" (window title, credits, README).</summary>
        public const string Full = Series + ": " + Release;

        /// <summary>The release zip's name before the version: ChroniclesOfTellune-TheUnwrittenDoor-0.1.1-win64.zip.</summary>
        public const string FileStem = "ChroniclesOfTellune-TheUnwrittenDoor";
    }
}
