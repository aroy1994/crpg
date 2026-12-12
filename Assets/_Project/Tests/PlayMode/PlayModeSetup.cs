using Crpg.Unity.Story;
using NUnit.Framework;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// T-7: the scripted playthroughs wait for particular scenes, so companion banter (which can start whenever the party
    /// is idle) is switched off for every PlayMode test; <see cref="BanterSceneTests"/> switches it on for itself.
    /// </summary>
    [SetUpFixture]
    public class PlayModeSetup
    {
        [OneTimeSetUp]
        public void BanterOff() => StoryDirector.BanterOn = false;
    }
}
