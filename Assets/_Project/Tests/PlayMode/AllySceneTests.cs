using System.Collections;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Unity.Combat;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.DialogueDriver;

namespace Crpg.Tests.PlayMode
{
    /// <summary>B-1: a Grey Company veteran fights beside the party in the Test_Allies scene.</summary>
    public class AllySceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test_Allies.unity";

        [UnitySetUp]
        public IEnumerator Open()
        {
#if UNITY_EDITOR
            GameSession.Clear();
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            HeroPointQuiet.ForSceneParty();
            yield return null;
#else
            Assert.Ignore("Runs in the editor only.");
            yield break;
#endif
        }

        [UnityTearDown]
        public IEnumerator Forget()
        {
            GameSession.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheVeteran_FightsOnItsOwnTurns_BesideTheParty()
        {
            var combat = Object.FindAnyObjectByType<CombatController>();
            var marker = Object.FindAnyObjectByType<EncounterMarker>();
            var veteranView = marker.GetComponentsInChildren<CombatantView>().Single(v => v.ContentId == "creature.grey-company-veteran");
            Assert.AreEqual(CombatSide.Allies, veteranView.Side);

            combat.StartCombat("Test: the bandits attack.", marker);
            yield return WaitFor(() => combat.InCombat, "the fight to start");
            var veteran = veteranView.Combatant;
            var encounter = combat.Encounter;
            CollectionAssert.Contains(encounter.Allies.ToList(), veteran);
            CollectionAssert.DoesNotContain(encounter.Party.ToList(), veteran, "an ally isn't a party member");
            Assert.AreEqual(2, encounter.Enemies.Count());

            // Party members pass their turns; the veteran must act on its own when its turn comes.
            var veteranActed = false;
            var sawTurn = false;
            var start = Time.time;
            while (combat.InCombat && !veteranActed && Time.time - start < 40f)
            {
                if (combat.IsPlayerTurn)
                {
                    combat.EndPlayerTurn();
                }

                if (encounter.Active == veteran)
                {
                    Assert.IsFalse(combat.IsPlayerTurn, "the veteran's turn is never handed to the player");
                    sawTurn = true;
                }
                else if (sawTurn)
                {
                    // Its turn is over: it spent actions on its own (a Strike, a Stride...).
                    veteranActed = veteran.Creature.Turn.ActionsRemaining < 3;
                    break;
                }

                yield return null;
            }

            Assert.IsTrue(veteranActed, "the veteran took an AI turn");
        }
    }
}
