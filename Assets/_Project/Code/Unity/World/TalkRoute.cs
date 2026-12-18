using Crpg.Game.World;
using Crpg.Unity.Content;
using Crpg.Unity.Session;

namespace Crpg.Unity.World
{
    /// <summary>
    /// FF-3: where a click on a townsperson starts. Someone with no story of their own (the shared townsfolk node)
    /// goes straight to their Ask-about node; someone with a story node plays it, and their Ask-about follows.
    /// </summary>
    public static class TalkRoute
    {
        /// <summary>The shared node for townsfolk with nothing of their own to say.</summary>
        public const string PlaceholderNode = "Silverdell_Townsfolk";

        public static (string Node, string FollowUp) For(string yarnNode, string figureName)
        {
            var person = PeopleBook.Find(figureName);
            var set = person == null ? null : Talk.SetFor(ContentSource.Registry, person.Id);
            if (set == null || !Talk.Talks(set, GameSession.PartyForScene()))
            {
                return (yarnNode, null);
            }

            return string.IsNullOrEmpty(yarnNode) || yarnNode == PlaceholderNode ? (set.Node, null) : (yarnNode, set.Node + "_More");
        }
    }
}
