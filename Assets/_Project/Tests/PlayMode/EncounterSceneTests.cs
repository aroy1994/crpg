using System.Collections;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Rules.Encounters;
using Crpg.Unity.Combat;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>4-8: the test scene's bandits are an encounter asset, planned for the party and the difficulty setting.</summary>
    public class EncounterSceneTests
    {
        private static EncounterMarker Bandits() => Object.FindObjectsByType<EncounterMarker>(FindObjectsInactive.Exclude).Single(m => m.EncounterId == "encounter.test-bandits");

        private const string ScenePath = "Assets/_Project/Scenes/Test_Movement.unity";

        private CombatController _combat;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Runs in the editor only.");
            yield break;
#endif
            yield return null;
            HeroPointQuiet.ForSceneParty();
            _combat = Object.FindAnyObjectByType<CombatController>();
        }

        [UnityTearDown]
        public IEnumerator PutTheSettingBack()
        {
            GameSession.PartyForScene().Difficulty = Difficulty.Normal;
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheBandits_AreTheTestBanditsEncounter_AtLevelOne()
        {
            var marker = Bandits();
            Assert.IsNotNull(marker, "the Enemies object carries the encounter marker");
            Assert.AreEqual("encounter.test-bandits", marker.EncounterId);
            Assert.IsNotNull(marker.Plan);
            Assert.AreEqual(4, marker.Plan.Creatures.Count);
            Assert.AreEqual(4, EnemyFigures().Count());
            Assert.IsNull(_combat.EncounterWarning);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Options_Difficulty_MakesTheBanditsEliteOrWeak()
        {
            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            screens.GameMenu.Open();
            screens.GameMenu.OpenOptions();
            screens.GameMenu.SetDifficulty(Difficulty.Hard);
            yield return null;
            Assert.IsTrue(EnemyFigures().All(v => v.Combatant.AdjustmentTag == CreatureAdjuster.EliteTag), "Z-2: elite is a tag, not in the name");
            Assert.IsFalse(EnemyFigures().Any(v => v.Combatant.Name.Contains("Elite")));
            Assert.IsTrue(EnemyFigures().All(v => v.Combatant.ExperienceLevel == 1), "XP still counts them at level 1");

            screens.GameMenu.SetDifficulty(Difficulty.Story);
            yield return null;
            Assert.IsTrue(EnemyFigures().All(v => v.Combatant.AdjustmentTag == CreatureAdjuster.WeakTag));
            Assert.IsFalse(EnemyFigures().Any(v => v.Combatant.Name.Contains("Weak")));
            Assert.IsTrue(Bandits().Plan.Creatures.All(c => c.Final == Adjustment.Weak));
            screens.GameMenu.Close();
        }

        [UnityTest]
        public IEnumerator ALevelUp_BeforeTheFight_ScalesTheBanditsUp()
        {
            var party = GameSession.PartyForScene();
            var levels = party.Members.Select(m => m.Build.Level).ToList();
            try
            {
                // Only the planner's view of the level matters here; the characters themselves aren't rebuilt.
                foreach (var member in party.Members)
                {
                    member.Build.Level = 2;
                }

                _combat.OnDifficultyChanged();
                yield return null;
                var plan = Bandits().Plan;
                Assert.AreEqual(2, plan.PartyLevel);
                Assert.AreEqual(5, plan.Creatures.Count, "a fifth cutthroat joins");
                Assert.AreEqual(5, EnemyFigures().Count(), "and has a figure");
            }
            finally
            {
                for (var i = 0; i < levels.Count; i++)
                {
                    party.Members[i].Build.Level = levels[i];
                }
            }
        }

        private static System.Collections.Generic.IEnumerable<CombatantView> EnemyFigures()
        {
            return Object.FindObjectsByType<CombatantView>(FindObjectsInactive.Exclude).Where(v => v.Side == CombatSide.Enemies);
        }
    }
}
