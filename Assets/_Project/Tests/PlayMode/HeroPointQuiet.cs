using Crpg.Unity.Session;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// Tests that aren't about hero points switch off "Ask to use hero points" for the scene's party, so a failed roll
    /// doesn't stop the test at a Reroll / Keep prompt nobody answers.
    /// </summary>
    public static class HeroPointQuiet
    {
        public static void ForSceneParty()
        {
            foreach (var member in GameSession.PartyForScene().Members)
            {
                member.HeroPoints.Ask = false;
            }
        }
    }
}
