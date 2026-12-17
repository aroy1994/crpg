namespace Crpg.Game.Settings
{
    /// <summary>
    /// Player choices that change how the rules are offered (not the rules themselves). They belong to the player, not
    /// the save; the options menu loads and stores them (<see cref="PlayerOptions"/>) and copies them here.
    /// </summary>
    public static class GameplayOptions
    {
        /// <summary>Also offer a hero point reroll after a plain success (hoping for a critical). Off by default.</summary>
        public static bool HeroPointRerollOnSuccess { get; set; }

        /// <summary>Whether new party members start with "Ask to use hero points" on (each member can still change theirs).</summary>
        public static bool HeroPointPromptsByDefault { get; set; } = true;

        /// <summary>How long enemy turns pause between steps, as a multiple of the normal pace (0 = no pause).</summary>
        public static float EnemyTurnPace { get; set; } = 1f;

        /// <summary>The newest roll in the combat log opens by itself to show its numbers.</summary>
        public static bool ShowRollBreakdowns { get; set; } = true;

        /// <summary>Autosaves (arriving in an area, before big choices). Manual saves and quicksaves always work.</summary>
        public static bool Autosave { get; set; } = true;

        /// <summary>Tutorial hints pop up the first time something happens.</summary>
        public static bool Hints { get; set; } = true;

        /// <summary>U-5: the camera shakes a little on a critical hit.</summary>
        public static bool CameraShake { get; set; } = true;

        /// <summary>Z-2 (D8): "Confirm moves with a second click": a Stride in combat needs a second click. Off = one click moves.</summary>
        public static bool ConfirmMoves { get; set; } = true;

        /// <summary>BB-6: "Objective markers": the followed objective shows on the compass and at the screen edge.</summary>
        public static bool ObjectiveMarkers { get; set; } = true;

        /// <summary>DD-8: show weather outdoors.</summary>
        public static bool Weather { get; set; } = true;

        /// <summary>Copies the gameplay part of the options into effect.</summary>
        public static void Apply(GameplayOptionsData data)
        {
            HeroPointRerollOnSuccess = data.HeroPointRerollOnSuccess;
            HeroPointPromptsByDefault = data.HeroPointPrompts;
            EnemyTurnPace = data.EnemyTurnPace;
            ShowRollBreakdowns = data.ShowRollBreakdowns;
            Autosave = data.Autosave;
            Hints = data.Hints;
            CameraShake = data.CameraShake;
            ConfirmMoves = data.ConfirmMoves;
            ObjectiveMarkers = data.ObjectiveMarkers;
            Weather = data.Weather;
        }
    }
}
