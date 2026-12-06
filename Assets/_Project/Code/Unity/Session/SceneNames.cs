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

        // B-1: where a new game starts (the Ravensmoor road into Silverdell).
        public const string NewGameScene = Silverdell;
        public const string NewGameSpawn = "silverdell.road";
    }
}
