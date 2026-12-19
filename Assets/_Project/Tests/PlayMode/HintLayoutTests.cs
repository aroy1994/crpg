using System.Collections;
using Crpg.Data;
using Crpg.UI.Exploration;
using Crpg.UI.Party;
using Crpg.UI.Story;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Crpg.Tests.PlayMode
{
    /// <summary>H-5: a tutorial hint never covers the area panel at the top right, at any common screen size.</summary>
    public class HintLayoutTests
    {
        /// <summary>The area panel as the stylesheet places it (right 10, top 56, 290 wide), tall with its buttons.</summary>
        private static Rect AreaPanel(Vector2 space, float height) => new Rect(space.x - 10f - 290f, 56f, 290f, height);

        private static bool Overlaps(Rect a, Rect b) => a.xMin < b.xMax && b.xMin < a.xMax && a.yMin < b.yMax && b.yMin < a.yMax;

        [TestCase(1920f, 1080f)]
        [TestCase(2560f, 1440f)]
        [TestCase(3840f, 2160f)]
        [TestCase(1600f, 900f)]
        [TestCase(1366f, 768f)]
        [TestCase(1280f, 720f)]
        [TestCase(1280f, 800f)]
        [TestCase(1024f, 768f)]
        public void TheHint_StaysClearOfTheAreaPanel_AndOnScreen(float width, float height)
        {
            var space = new Vector2(width, height);
            foreach (var areaHeight in new[] { 150f, 190f, 240f })
            {
                foreach (var hint in new[] { new Vector2(340f, 120f), new Vector2(340f, 190f), new Vector2(340f, 260f) })
                {
                    var area = AreaPanel(space, areaHeight);
                    var (top, right) = HintPanel.Placement(space, area, hint);
                    var placed = HintPanel.At(space, hint, top, right);
                    Assert.IsFalse(Overlaps(placed, area), $"{width}x{height}, area {areaHeight} high, hint {hint}: {placed} covers {area}");
                    Assert.That(placed.xMin, Is.GreaterThanOrEqualTo(0f), "on screen");
                    Assert.That(placed.yMax, Is.LessThanOrEqualTo(height), "on screen");
                }
            }
        }

        [Test]
        public void WithNothingInTheWay_TheHintKeepsItsPlace()
        {
            Assert.AreEqual((HintPanel.DefaultTop, HintPanel.DefaultRight), HintPanel.Placement(new Vector2(1920f, 1080f), null, new Vector2(340f, 180f)));
            var farAway = new Rect(10f, 900f, 100f, 100f);
            Assert.AreEqual((HintPanel.DefaultTop, HintPanel.DefaultRight), HintPanel.Placement(new Vector2(1920f, 1080f), farAway, new Vector2(340f, 180f)));
        }

        [UnityTearDown]
        public IEnumerator Clean()
        {
            GameSession.Clear();
            yield return null;
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator InTown_AHint_ShowsBelowTheAreaPanel()
        {
            GameSession.Clear();
            TownLifeSceneTests.TownAt(10);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(1f);
            var screens = Object.FindAnyObjectByType<PartyScreens>();
            var hud = Object.FindAnyObjectByType<ExplorationHud>();
            Assert.IsNotNull(hud?.AreaPanel, "the area panel");
            screens.Hints.Show(new HintData { Name = "A long hint", Text = "You have a quest. Press J to open the Journal, where you'll find each quest's goals and what you've learned so far." });
            for (var i = 0; i < 5; i++)
            {
                yield return null;
            }

            var hint = screens.Hints.Element.worldBound;
            var area = hud.AreaPanel.worldBound;
            Assert.That(hud.AreaPanel.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex), "the area panel shows");
            Assert.IsFalse(Overlaps(hint, area), $"hint {hint} covers the area panel {area}");
            screens.Hints.Dismiss();
        }
    }
}
