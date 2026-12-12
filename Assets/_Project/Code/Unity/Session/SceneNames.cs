namespace Crpg.Unity.Session
{
    /// <summary>Scene names, as listed in the Build Settings.</summary>
    public static class SceneNames
    {
        public const string MainMenu = "MainMenu";
        public const string CharacterCreation = "CharacterCreation";
        public const string TestMovement = "Test_Movement";

        // M8a: the first slice's greybox.
        public const string Silverdell = "Silverdell";
        public const string MineUpperWorkings = "Mine_UpperWorkings";
        public const string MineDeepWorks = "Mine_DeepWorks";
        public const string MineBreach = "Mine_Breach";

        // T-3: the opening (M1): the mine approach, the blast and the escape; then the chapel where the player wakes.
        public const string Opening = "Opening_Deepdelve";
        public const string Chapel = "Chapel_StWendel";

        // T-8: the Burnt Mill on the Ravensmoor road (side quest S4).
        public const string BurntMill = "Road_BurntMill";

        // T-3: a new game starts at the opening, on the track up to the mine (B-1 started on the Ravensmoor road).
        public const string NewGameScene = Opening;
        public const string NewGameSpawn = "opening.track";

        // The Ravensmoor road into Silverdell: where a run that skips the opening starts (the smoke test).
        public const string SilverdellRoadSpawn = "silverdell.road";
    }
}
