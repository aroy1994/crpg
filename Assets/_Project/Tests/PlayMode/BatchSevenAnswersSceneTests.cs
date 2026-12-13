using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.UI.Exploration;
using Crpg.UI.Party;
using Crpg.Unity.Combat;
using Crpg.Unity.Session;
using Crpg.Unity.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Crpg.Tests.PlayMode
{
    /// <summary>X-5: the exploration HUD in UI Toolkit, the UI Scale option, and hints holding the enemies' turns.</summary>
    public class BatchSevenAnswersSceneTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            UiScaling.Apply(1f);
            GameSession.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator V3_TheExplorationHud_IsUiToolkit_InThePaintedSkin()
        {
            Assert.IsNull(typeof(ExplorationHud).GetMethod("OnGUI", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public),
                "no IMGUI left in the exploration HUD");
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(0.5f);

            var hud = Object.FindAnyObjectByType<ExplorationHud>();
            Assert.IsNotNull(hud, "Silverdell has the exploration HUD");
            Assert.IsNotNull(hud.Root, "its panels are built");
            Assert.IsNotNull(hud.Root.panel, "inside the party screens' panel");
            var labels = hud.Root.Query<Label>().ToList().Select(l => l.text).ToList();
            CollectionAssert.Contains(labels, "Exploration (click to change)");
            Assert.IsTrue(hud.Root.Query<Button>().ToList().Any(b => b.text == "Rest 8 hours"));
        }

        [UnityTest]
        public IEnumerator V3_UiScale_DrawsTheInterfaceBigger_AndPutsTheAssetBack()
        {
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            var settings = Object.FindAnyObjectByType<PartyScreens>().GetComponent<UIDocument>().panelSettings;
            var original = settings.referenceResolution;

            UiScaling.Apply(1.5f);
            Assert.AreEqual(new Vector2Int(Mathf.RoundToInt(original.x / 1.5f), Mathf.RoundToInt(original.y / 1.5f)), settings.referenceResolution, "150%: drawn from a smaller reference");
            UiScaling.Apply(0.8f);
            Assert.AreEqual(Mathf.RoundToInt(original.x / 0.8f), settings.referenceResolution.x, "80%");

            UiScaling.Restore();
            Assert.AreEqual(original, settings.referenceResolution, "the editor's asset is left as it was");
        }

        [UnityTest]
        public IEnumerator V4_AHintOnScreen_HoldsTheEnemiesTurns()
        {
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            var screens = Object.FindAnyObjectByType<PartyScreens>();
            Assert.IsNotNull(CombatController.HoldEnemyTurns);
            Assert.IsFalse(CombatController.HoldEnemyTurns());

            screens.Hints.Show(new HintData { Name = "Test", Text = "A test hint." });
            Assert.IsTrue(CombatController.HoldEnemyTurns(), "held while the hint is up");
            screens.Hints.Dismiss();
            Assert.IsFalse(CombatController.HoldEnemyTurns(), "free once it closes");
        }
    }
}
