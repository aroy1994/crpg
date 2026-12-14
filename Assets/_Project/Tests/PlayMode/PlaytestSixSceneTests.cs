using System.Collections;
using System.Linq;
using Crpg.Game.Exploration;
using Crpg.Unity.Exploration;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// Z-4 (playtest 5, R5-20 to R5-26 and D21): the small screen helpers, and what the rebuilt Silverdell scene must
    /// hold: the two-row market, one chapel door that never fades, tents nobody walks into, and the night's true light.
    /// </summary>
    public class PlaytestSixSceneTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            StoryDirector.BanterOn = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            StoryDirector.BanterOn = true;
            GameSession.Clear();
            yield return null;
        }

        [Test]
        public void PackItemNames_WrapByWord_NeverInsideOne()
        {
            Assert.AreEqual("Healer's toolkit", Crpg.UI.Party.InventoryView.WrapByWord("Healer's toolkit", 96f, 12));
            var cut = Crpg.UI.Party.InventoryView.WrapByWord("Extraordinarilylongword potion", 60f, 12);
            StringAssert.EndsWith("… potion", cut);
            Assert.Less(cut.Split(' ')[0].Length, "Extraordinarilylongword".Length);
            Assert.AreEqual(cut, Crpg.UI.Party.InventoryView.WrapByWord(cut, 60f, 12), "fitting twice changes nothing");
            Assert.IsNull(Crpg.UI.Party.InventoryView.WrapByWord(null, 60f, 12));
        }

        [Test]
        public void AHoveredThing_IsBrighter_EvenWhenItWasNearlyWhite()
        {
            var ladder = new Color(0.8f, 0.75f, 0.7f, 1f);
            var hovered = Interactable.HoverColor(ladder);
            Assert.Greater(hovered.r, 1f, "not capped at white: a pale ladder still lights up (HDR)");
            Assert.Greater(hovered.g, ladder.g);
            Assert.Greater(Interactable.HoverColor(Color.black).r, 0f, "black things show too");
            Assert.AreEqual(1f, hovered.a);
        }

        [Test]
        public void TheMark_HasAName_WithoutBrackets_AndAFacelessPortrait()
        {
            Assert.AreEqual("The Mark", Crpg.UI.Dialogue.DialoguePanel.MarkSpeaker);
            var portrait = Crpg.UI.Dialogue.MarkPortrait.Texture;
            Assert.AreEqual(Crpg.UI.Dialogue.MarkPortrait.Width, portrait.width);
            Assert.AreEqual(Crpg.UI.Dialogue.MarkPortrait.Height, portrait.height);

            // A violet ring, broken at one place, on the dark: bright on the ring, dark at its centre and in the gap.
            float RingAt(float degrees)
            {
                var radians = degrees * Mathf.Deg2Rad;
                var u = 0.5f + (Mathf.Cos(radians) * Crpg.UI.Dialogue.MarkPortrait.RingRadius);
                var v = 0.54f + (Mathf.Sin(radians) * Crpg.UI.Dialogue.MarkPortrait.RingRadius * portrait.width / portrait.height);
                return Crpg.UI.Dialogue.MarkPortrait.Ring(u, v);
            }

            Assert.Greater(RingAt(Crpg.UI.Dialogue.MarkPortrait.GapAngle + 180f), 0.9f, "the ring");
            Assert.Less(RingAt(Crpg.UI.Dialogue.MarkPortrait.GapAngle), 0.05f, "the break in it");
            Assert.Less(Crpg.UI.Dialogue.MarkPortrait.Ring(0.5f, 0.54f), 0.05f, "nothing in the middle: no face");
            var onRing = Crpg.UI.Dialogue.MarkPortrait.Sample(0.5f - Crpg.UI.Dialogue.MarkPortrait.RingRadius, 0.54f);
            Assert.Greater(onRing.b, onRing.g, "violet");
            Assert.Greater(onRing.r, onRing.g, "violet");
        }

        [Test]
        public void ALockedDoor_SaysSo_InOneLine()
        {
            Assert.AreEqual("Mill: the door is locked.", PlaceName.LockedDoor("Mill"));
        }

        [UnityTest]
        public IEnumerator Silverdell_TheMarket_TheChapelDoor_TheTents_AndTheNight()
        {
            TownLifeSceneTests.TownAt(23);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(0.5f);
            var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);

            // D21: eight stalls in two facing rows, the lane between them walkable from end to end.
            var stalls = all.Where(t => t.name.StartsWith("Market Stall ")).ToList();
            Assert.AreEqual(8, stalls.Count, "market stalls");
            Assert.AreEqual(4, stalls.Count(s => s.position.x < 0f), "the west row");
            Assert.AreEqual(4, stalls.Count(s => s.position.x > 0f), "the east row");
            var north = stalls.Max(s => s.position.z);
            var south = stalls.Min(s => s.position.z);
            var path = new NavMeshPath();
            Assert.IsTrue(NavMesh.SamplePosition(new Vector3(0f, 0f, north + 3f), out var from, 1.5f, NavMesh.AllAreas), "north of the market");
            Assert.IsTrue(NavMesh.SamplePosition(new Vector3(0f, 0f, south - 3f), out var to, 1.5f, NavMesh.AllAreas), "south of the market");
            Assert.IsTrue(NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path));
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status);
            var length = 0f;
            for (var i = 1; i < path.corners.Length; i++)
            {
                length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            }

            Assert.Less(length, Vector3.Distance(from.position, to.position) + 1.5f, "straight down the lane, not round the stalls");

            // R5-25: one chapel door, on the chapel's own door, and it never fades with a cut-away wall.
            var doors = all.Where(t => t.name == "Exit Chapel door").ToList();
            Assert.AreEqual(1, doors.Count, "chapel doors");
            Assert.IsNull(doors[0].GetComponent<Fadeable>(), "the way in never fades");
            Assert.AreEqual(-22f, doors[0].position.x, 0.2f, "on the chapel's own door, in the middle of the gable");
            Assert.IsFalse(all.Any(t => t.name.StartsWith("Exit ") && t.GetComponent<Fadeable>() != null), "no exit fades");

            // R5-25: every tent keeps the party out.
            var tents = all.Where(t => t.name.EndsWith("Tent") || t.name.StartsWith("Company Tent")).ToList();
            Assert.GreaterOrEqual(tents.Count, 6, "the prospector's tent, the store tent and the Company's four");
            foreach (var tent in tents)
            {
                Assert.IsNotNull(tent.GetComponent<NavMeshObstacle>(), tent.name);
                Assert.IsFalse(NavMesh.SamplePosition(tent.position, out _, 0.3f, NavMesh.AllAreas), tent.name + ": no walkable ground inside");
            }

            // R5-20 (D5): at night the area box says what the screen shows.
            OpeningSceneTests.Warp(new Vector3(0f, 0f, -24f));
            yield return new WaitForSeconds(0.5f);
            var exploration = ExplorationController.Instance;
            exploration.Tick();
            if (exploration.PlaceLight == LightLevel.Dim)
            {
                Assert.IsTrue(exploration.NightLight);
                StringAssert.StartsWith("Dim light (night)", exploration.LightReadout);
            }
            else
            {
                // Beside a lamp or a fire the place is bright, and the readout says only that.
                StringAssert.StartsWith("Bright light", exploration.LightReadout);
            }

            Assert.AreEqual(LightLevel.Dim, Lighting.Ambient(exploration.CurrentArea, GameSession.Party.Clock.Minutes), "open ground at night");
        }
    }
}
