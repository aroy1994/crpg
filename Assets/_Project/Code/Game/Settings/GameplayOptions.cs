namespace Crpg.Game.Settings
{
    /// <summary>
    /// Player choices that change how the rules are offered (not the rules themselves). They belong to the player, not
    /// the save; the options menu loads and stores them.
    /// </summary>
    public static class GameplayOptions
    {
        /// <summary>Also offer a hero point reroll after a plain success (hoping for a critical). Off by default.</summary>
        public static bool HeroPointRerollOnSuccess { get; set; }
    }
}
