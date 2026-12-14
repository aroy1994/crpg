#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.Linq;
using Crpg.Unity.Combat;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>A-2 small fixes: short numbered turn-order names with the More row centered, and the smooth dream vignette.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator A2_TurnOrderNamesAndDreamVignette()
        {
            var combat = (CombatController)null;
            yield return VanceTurnNearEnemies(c => combat = c);
            var hud = Object.FindAnyObjectByType<Crpg.UI.Combat.CombatHud>();
            var numbered = combat.Encounter.Combatants.Where(c => c.Side == Crpg.Game.Combat.CombatSide.Enemies && c.Name.Any(char.IsDigit)).ToList();
            Assert.IsNotEmpty(numbered, "several Hollow Banner cutthroats: numbered short names");
            hud.MoreOpen = true;
            yield return new WaitForSeconds(0.4f);
            yield return CaptureWithUi("A-2-1");
            hud.MoreOpen = false;

#if UNITY_EDITOR
            Crpg.Unity.Session.GameSession.Clear();
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            HeroPointQuiet.ForSceneParty();
#endif
            yield return new WaitForSeconds(0.3f);
            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            var exploration = Object.FindAnyObjectByType<Crpg.Unity.Exploration.ExplorationController>();
            exploration.Roller = new ExplorationSceneTests.FixedDice(10);
            var views = exploration.PartyViews.ToArray();
            for (var i = 0; i < views.Length; i++)
            {
                views[i].Agent.Warp(new Vector3(-8f + (i * 0.9f), 0f, -14f));
            }

            Object.FindAnyObjectByType<Crpg.Unity.Movement.IsometricCameraRig>().LookAt(new Vector3(-6f, 0f, -14f));
            exploration.Tick();
            exploration.Rest();
            var panel = screens.Dialogue;
            var start = Time.realtimeSinceStartup;
            while (!(panel.IsWaitingOnLine && panel.Speaker == Crpg.UI.Dialogue.DialoguePanel.MarkSpeaker) && Time.realtimeSinceStartup - start < 10f)
            {
                if (panel.IsWaitingOnLine)
                {
                    panel.Continue();
                }

                yield return new WaitForSeconds(0.3f);
            }

            Assert.IsTrue(panel.ShowingDream);
            yield return new WaitForSeconds(0.4f);
            yield return CaptureWithUi("A-2-2");
        }
    }
}

#endif
