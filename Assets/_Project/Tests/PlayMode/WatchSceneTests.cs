using System.Collections;
using System.Linq;
using Crpg.Game.Sneaking;
using Crpg.Unity.Combat;
using Crpg.Unity.Exploration;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// GG-0 in the test scene: one cutthroat, the others put away. The party behind it standing still goes unnoticed;
    /// walking, it is heard, the cutthroat turns, sees them and the fight starts. Sneaking with a good Stealth roll in
    /// front of it, nobody is noticed. The marks over its head and the developer overlay follow.
    /// </summary>
    public class WatchSceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test_Movement.unity";

        private CombatController _combat;
        private ExplorationController _exploration;
        private CombatantView _watcher;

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
            _exploration = Object.FindAnyObjectByType<ExplorationController>();
            var enemies = _combat.Views.Where(v => v.Side == Crpg.Game.Combat.CombatSide.Enemies).ToList();
            _watcher = enemies[0];
            foreach (var other in enemies.Skip(1))
            {
                other.gameObject.SetActive(false);
            }

            yield return null;
            Assert.IsNotNull(WatchDirector.Instance, "the exploration controller sets up the watchers");
        }

        [UnityTearDown]
        public IEnumerator Clean()
        {
            WatchDirector.GaitOverride = null;
            SensesDebugOverlay.Show = false;
            DeveloperMode.Override = null;
            yield return null;
        }

        /// <summary>Puts the party <paramref name="feet"/> in front of (or, negative, behind) the watcher, side by side.</summary>
        private void PutParty(float feet)
        {
            var perUnit = _exploration.FeetPerUnit;
            var views = _exploration.PartyViews.ToArray();
            var basePoint = _watcher.transform.position + (_watcher.transform.forward * feet / perUnit);
            for (var i = 0; i < views.Length; i++)
            {
                views[i].Agent.Warp(basePoint + (_watcher.transform.right * (i - 1.5f) * 0.8f));
            }
        }

        private IEnumerator Wait(float seconds, System.Func<bool> until = null)
        {
            var end = Time.time + seconds;
            while (Time.time < end && (until == null || !until()))
            {
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator StandingStillBehind_IsUnnoticed_WalkingIsHeard_ThenSeen()
        {
            WatchDirector.GaitOverride = Gait.Still;
            PutParty(-17f);
            yield return Wait(2f);
            Assert.AreEqual(AlertState.Unaware, WatchDirector.Instance.StateOf(_watcher), "out of view and silent");
            Assert.IsFalse(_combat.InCombat);

            WatchDirector.GaitOverride = Gait.Walk;
            yield return Wait(3f, () => WatchDirector.Instance.StateOf(_watcher) != AlertState.Unaware);
            Assert.AreEqual(AlertState.Suspicious, WatchDirector.Instance.StateOf(_watcher), "it heard steps on the ground behind it");
            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            yield return null;
            CollectionAssert.Contains(screens.Awareness.Showing, "?", "a mark shows over its head");

            yield return Wait(6f, () => _combat.InCombat);
            Assert.IsTrue(_combat.InCombat, "it turned toward the steps, saw the party and the fight began");
        }

        [UnityTest]
        public IEnumerator SneakingInFront_WithAGoodStealthRoll_GoesUnnoticed()
        {
            _exploration.Roller = new ExplorationSceneTests.FixedDice(20);
            WatchDirector.GaitOverride = Gait.Sneak;
            PutParty(30f);
            yield return Wait(2f);
            Assert.AreEqual(AlertState.Unaware, WatchDirector.Instance.StateOf(_watcher));
            Assert.IsFalse(_combat.InCombat);

            WatchDirector.GaitOverride = Gait.Walk;
            yield return Wait(3f, () => _combat.InCombat);
            Assert.IsTrue(_combat.InCombat, "walking openly in front of it, they're seen");
        }

        [UnityTest]
        public IEnumerator SneakingInFront_WithABadRoll_IsHalfSeen_AndItSearches()
        {
            // Only the leader comes forward, with a roll that misses its Perception DC by 2 (a failure, not a critical one).
            var leader = _exploration.PartyViews.First();
            var dc = _watcher.Combatant.Creature.GetStatistic(Crpg.Rules.Statistics.StandardStatistics.Perception).Dc;
            var stealth = leader.Combatant.Creature.GetStatistic(Crpg.Game.Combat.Actions.Stealth.StealthId).Modifier;
            _exploration.Roller = new ExplorationSceneTests.FixedDice(Mathf.Clamp(dc - stealth - 2, 2, 19));
            WatchDirector.GaitOverride = Gait.Sneak;
            PutParty(30f);
            foreach (var other in _exploration.PartyViews.Skip(1))
            {
                other.Agent.Warp(_watcher.transform.position - (_watcher.transform.forward * 60f / _exploration.FeetPerUnit));
            }

            yield return Wait(2f, () => WatchDirector.Instance.StateOf(_watcher) != AlertState.Unaware);
            Assert.AreEqual(AlertState.Searching, WatchDirector.Instance.StateOf(_watcher), "a failed Stealth check leaves them hidden: it comes looking");
            Assert.IsFalse(_combat.InCombat, "hidden isn't seen: no fight yet");
        }

        [UnityTest]
        public IEnumerator DeveloperOverlay_DrawsViewsAndHearing_OnlyWithTheSwitch()
        {
            var overlay = Object.FindAnyObjectByType<SensesDebugOverlay>();
            Assert.IsNotNull(overlay);
            WatchDirector.GaitOverride = Gait.Walk;
            PutParty(-40f);
            DeveloperMode.Override = true;
            SensesDebugOverlay.Show = true;
            yield return Wait(0.5f);
            Assert.GreaterOrEqual(overlay.Drawn, 2, "a view for the watcher and a hearing ring per walking figure");

            DeveloperMode.Override = false;
            yield return null;
            yield return null;
            Assert.AreEqual(0, overlay.Drawn, "release builds draw nothing");
        }
    }
}
