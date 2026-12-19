using System;
using System.IO;
using Crpg.Editor;
using NUnit.Framework;
using UnityEngine;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// QA 0.1.10 hands-on findings (docs/qa-0.1.10.md, section 6), the parts that are text and numbers: H-7, the blast
    /// throws Coombs down in the script; H-12, the climb out says how Dace came up; H-13, the chapel's pallet lies
    /// under the hero's body. The scene checks are in the PlayMode QaHandsSceneTests.
    /// </summary>
    public class QaHandsTests
    {
        private static string Read(string path) => File.ReadAllText(Path.Combine("Assets/_Project", path)).Replace("\r\n", "\n");

        private static string Node(string yarn, string title)
        {
            var start = yarn.IndexOf("title: " + title + "\n", StringComparison.Ordinal);
            Assert.GreaterOrEqual(start, 0, title + " exists");
            return yarn.Substring(start, yarn.IndexOf("===", start, StringComparison.Ordinal) - start);
        }

        [Test]
        public void H7_TheBlast_ThrowsCoombsDownWithTheRunner()
        {
            var face = Node(Read("Dialogue/Opening/Opening.yarn"), "Opening_Face");
            var thrown = face.IndexOf("<<party_thrown", StringComparison.Ordinal);
            var coombs = face.IndexOf("<<npc_thrown coombs-face blast>>", StringComparison.Ordinal);
            var marked = face.IndexOf("<<mark marking>>", StringComparison.Ordinal);
            Assert.IsTrue(thrown >= 0 && coombs > thrown && coombs < marked, "Coombs is thrown down by the same blast, before the Mark");
            StringAssert.Contains("in the adit, near the face", Read("Dialogue/Opening/Chapel.yarn"), "and Father Tobin says he was found there");
            StringAssert.Contains("\"npc_thrown\"", Read("Dialogue/crpg.ysls.json"), "the command is declared for the Yarn tools");
        }

        [Test]
        public void H12_ClimbingOut_SaysHowDaceCameUp()
        {
            var yarn = Read("Dialogue/Opening/Opening.yarn");
            var miner = Node(yarn, "Opening_InjuredMiner");
            var heal = miner.Substring(miner.IndexOf("(Cast heal)", StringComparison.Ordinal));
            heal = heal.Substring(0, heal.IndexOf("-> I'll carry you", StringComparison.Ordinal));
            StringAssert.Contains("<<set_flag flag.m1-miner-climbed true>>", heal, "healed, he climbs behind you");
            var carry = miner.Substring(miner.IndexOf("-> I'll carry you", StringComparison.Ordinal));
            carry = carry.Substring(0, carry.IndexOf("-> I'll send help", StringComparison.Ordinal));
            StringAssert.DoesNotContain("flag.m1-miner-climbed", carry, "carried, he's on your back");

            var daylight = Node(yarn, "Opening_Daylight");
            var climbed = daylight.IndexOf("flag(\"flag.m1-miner-climbed\")", StringComparison.Ordinal);
            var behind = daylight.IndexOf("climbing close behind you", StringComparison.Ordinal);
            var back = daylight.IndexOf("on your back", StringComparison.Ordinal);
            Assert.IsTrue(climbed >= 0 && climbed < behind && behind < back, "the climbed line is chosen first, the carried one only otherwise");
            Assert.IsTrue(File.Exists("Assets/_Project/Data/Flags/flag.m1-miner-climbed.json"), "the flag is declared");
        }

        [Test]
        public void H13_ThePallet_LiesUnderTheWakingHerosBody()
        {
            var leader = GreyboxBuilder.ChapelWakeLeaderAt();
            var centre = GreyboxBuilder.ChapelWakePalletCentre();
            var size = GreyboxBuilder.ChapelWakePalletSize;
            var turn = Quaternion.Euler(0f, GreyboxBuilder.ChapelWakeYaw, 0f);

            // Falling backwards, the body runs from the feet (where the leader stood) back along the facing: a tall
            // human is about 1.8 m, a dwarf 1.3 m. Every point of it is on the pallet, with a hand to spare.
            for (var along = 0f; along <= 1.8f; along += 0.1f)
            {
                var point = leader + (turn * Vector3.back * along);
                var local = Quaternion.Inverse(turn) * (point - centre);
                Assert.LessOrEqual(Mathf.Abs(local.x), (size.x / 2f) - 0.2f, $"{along:0.0} m along the body: on the pallet's width");
                Assert.LessOrEqual(Mathf.Abs(local.z), (size.z / 2f) + 0.05f, $"{along:0.0} m along the body: on the pallet's length");
            }

            Assert.Less(size.y, 0.05f, "thin: the body lies on it and gets up off it without sinking in");
        }
    }
}
