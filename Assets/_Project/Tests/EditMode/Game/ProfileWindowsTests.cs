using System.Linq;
using Crpg.Game.Diagnostics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>QB-13 round 3: the tour's sample windows, logged by the player and read back by the profile dump.</summary>
    public class ProfileWindowsTests
    {
        [Test]
        public void ALoggedWindow_ReadsBack()
        {
            var line = ProfileWindows.Line("Opening_Deepdelve", "medium", 1200, 2330);
            var log = new[] { "Autosave (arrived): Saved (autosave).", "PERFTEST | The Deepdelve Gate | ...", line, "PERFTEST WINDOW Chapel_StWendel high frames 3000-4100" };
            var windows = ProfileWindows.FromLog(log);
            Assert.AreEqual(2, windows.Count);
            Assert.AreEqual((1200, 2330), windows[0]);
            Assert.AreEqual((3000, 4100), windows[1]);
        }

        [Test]
        public void Ranges_ParseOrRefuse()
        {
            Assert.IsTrue(ProfileWindows.TryParseRange(" 5-9 ", out var range));
            Assert.AreEqual((5, 9), range);
            Assert.IsFalse(ProfileWindows.TryParseRange("9-5", out _), "backwards");
            Assert.IsFalse(ProfileWindows.TryParseRange("5", out _));
            Assert.IsFalse(ProfileWindows.TryParseRange("a-b", out _));
            Assert.IsFalse(ProfileWindows.TryParseRange(null, out _));
        }

        [Test]
        public void Inside_CountsEveryFrameWhenThereAreNoWindows()
        {
            var windows = new[] { (10, 20), (40, 50) };
            Assert.IsTrue(ProfileWindows.Inside(windows, 10));
            Assert.IsTrue(ProfileWindows.Inside(windows, 50));
            Assert.IsFalse(ProfileWindows.Inside(windows, 30));
            Assert.IsTrue(ProfileWindows.Inside(new (int, int)[0], 30));
            Assert.IsTrue(ProfileWindows.Inside(null, 30));
        }
    }
}
