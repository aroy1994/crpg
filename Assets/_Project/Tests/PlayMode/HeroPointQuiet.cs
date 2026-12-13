using Crpg.Unity.Session;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// Tests that aren't about hero points switch off "Ask to use hero points" for the scene's party, so a failed roll
    /// doesn't stop the test at a Reroll / Keep prompt nobody answers. 4c-2: the Mark's Second Chance and Cold Surge
    /// prompts are quieted the same way, by using up their three offers.
    /// </summary>
    public static class HeroPointQuiet
    {
        public static void ForSceneParty()
        {
            var party = GameSession.PartyForScene();
            foreach (var member in party.Members)
            {
                member.HeroPoints.Ask = false;
            }

            party.Flags.Set(Crpg.Game.Dialogue.DialogueApi.MarkBoonOffersFlag, Crpg.Game.Dialogue.DialogueApi.MarkBoonLimit);
        }
    }
}
