namespace Crpg.Game.Saves
{
    /// <summary>
    /// Z-4 (R5-26): what counts as time played. The save screen's "Played 3 h 10 min" used to count every second the
    /// game was open, so a game left paused overnight showed hours nobody played. Time doesn't count while the game is
    /// paused (the Esc menu, the window in the background), or once the player has touched nothing for more than
    /// <see cref="IdleLimitSeconds"/>; the first input starts it counting again. Plain logic: SaveService feeds it.
    /// </summary>
    public sealed class PlayTime
    {
        /// <summary>Five minutes with no key, click or mouse movement: the player has walked away.</summary>
        public const double IdleLimitSeconds = 5 * 60;

        /// <summary>Seconds since the last input.</summary>
        public double IdleSeconds { get; private set; }

        /// <summary>
        /// One frame. Returns the seconds of it that count as played (all of <paramref name="seconds"/> or none).
        /// </summary>
        public double Tick(double seconds, bool paused, bool input)
        {
            IdleSeconds = input ? 0 : IdleSeconds + seconds;
            return paused || IdleSeconds > IdleLimitSeconds ? 0 : seconds;
        }

        /// <summary>
        /// Z-4 (R5-26): whether "Quit" should ask "Are you sure?": always during a fight (it can't be saved), and
        /// whenever there's been play since the last save or load. <paramref name="savedAtPlaySeconds"/> is the play
        /// time when the game was last saved or loaded, null if this game has never been saved.
        /// </summary>
        public static bool QuitNeedsConfirm(bool inCombat, double playSeconds, double? savedAtPlaySeconds) =>
            inCombat || savedAtPlaySeconds == null || playSeconds - savedAtPlaySeconds.Value > UnsavedGraceSeconds;

        /// <summary>Play this short after a save isn't "unsaved progress" (the time it takes to reach the menu).</summary>
        public const double UnsavedGraceSeconds = 5;

        public const string QuitQuestion = "Are you sure? Unsaved progress will be lost.";

        public const string QuitInFightQuestion = "Are you sure? A fight can't be saved: you'll be back at your last save.";
    }
}
