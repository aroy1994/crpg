using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>4-10: the game runs with only the base pack, and with the base pack plus the test DLC.</summary>
    public class ContentPackSceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test_Movement.unity";

        [UnityTearDown]
        public IEnumerator BackToTheSetting()
        {
            ContentSource.ExcludedPacksOverride = null;
            ContentSource.Reload();
            yield return null;
        }

        [UnityTest]
        public IEnumerator RunsWithOnlyTheBasePack()
        {
            yield return LoadWith(new HashSet<string> { "pack.test-dlc", "pack.release2" });
            CollectionAssert.AreEqual(new[] { "pack.base" }, ContentSource.Registry.Packs.Select(p => p.Id));
            Assert.IsFalse(ContentSource.Registry.Contains("item.test-dlc-silver-knife"));
            yield return CheckTheSceneWorks();
        }

        [UnityTest]
        public IEnumerator RunsWithTheBasePackAndTheTestDlc()
        {
            yield return LoadWith(new HashSet<string> { "pack.release2" });
            CollectionAssert.AreEqual(new[] { "pack.base", "pack.test-dlc" }, ContentSource.Registry.Packs.Select(p => p.Id));
            Assert.IsTrue(ContentSource.Registry.Contains("item.test-dlc-silver-knife"));
            Assert.IsTrue(ContentSource.Registry.Contains("creature.test-dlc-tunnel-rat"));
            yield return CheckTheSceneWorks();
        }

        private static IEnumerator LoadWith(ISet<string> excluded)
        {
            ContentSource.ExcludedPacksOverride = excluded;
            ContentSource.Reload();
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Runs in the editor only.");
            yield break;
#endif
            yield return null;
            HeroPointQuiet.ForSceneParty();
        }

        private static IEnumerator CheckTheSceneWorks()
        {
            var combat = Object.FindAnyObjectByType<CombatController>();
            Assert.IsNotNull(combat);
            Assert.AreEqual(4, GameSession.PartyForScene().Members.Count);
            combat.StartCombat("pack test");
            yield return null;
            Assert.IsTrue(combat.InCombat, "a fight starts");
            Assert.Greater(combat.Encounter.Combatants.Count, 4);
        }
    }
}
