using System.Collections;
using System.Linq;
using Crpg.Unity.Movement;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>Loads the M1 test scene and checks the party really walks the NavMesh, through the doorway.</summary>
    public class TestMovementSceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test_Movement.unity";

        private PartyController _party;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("The movement scene test runs in the editor only.");
            yield break;
#endif
            yield return null;
            _party = Object.FindAnyObjectByType<PartyController>();
            Assert.IsNotNull(_party, "The scene has a PartyController.");

            // Movement-only tests: keep the enemies from starting a fight when the party walks into their room.
            var combat = Object.FindAnyObjectByType<Crpg.Unity.Combat.CombatController>();
            if (combat != null)
            {
                combat.enabled = false;
            }

            Time.timeScale = 4f;
        }

        [UnityTearDown]
        public IEnumerator ResetTime()
        {
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Leader_WalksThroughTheDoorway_AndThePartyFollows()
        {
            Assert.IsTrue(_party.Selection.IsOnlyLeader);
            var target = new Vector3(-4f, 0f, 12f);

            _party.OrderMove(target);
            var straightFeet = _party.Feet.ToFeet(Vector3.Distance(_party.Leader.transform.position, target));
            var plannedFeet = _party.Feet.PathLengthFeet(_party.Leader.PlannedCorners);

            yield return WaitUntilStopped(_party.Leader, 40f);

            Assert.Less(Flat(_party.Leader.transform.position, target), 0.3f, "Leader reached the far side of the wall.");
            Assert.GreaterOrEqual(plannedFeet, straightFeet - 0.5f, "Path length in feet is at least the straight-line distance.");

            yield return new WaitForSeconds(2f);
            foreach (var follower in _party.Members.Skip(1))
            {
                Assert.Greater(follower.transform.position.z, 4f, $"{follower.DisplayName} followed through the doorway.");
                Assert.Less(Flat(follower.transform.position, _party.Leader.transform.position), 5f, $"{follower.DisplayName} stays close.");
            }
        }

        [UnityTest]
        public IEnumerator Group_MovesInFormation_WithoutPilingUp()
        {
            _party.Selection.SelectBox(new[] { 0, 1, 2, 3 }, additive: false);

            _party.OrderMove(new Vector3(-6f, 0f, -2f));
            foreach (var member in _party.Members)
            {
                yield return WaitUntilStopped(member, 30f);
            }

            var positions = _party.Members.Select(m => m.transform.position).ToList();
            for (var i = 0; i < positions.Count; i++)
            {
                for (var j = i + 1; j < positions.Count; j++)
                {
                    Assert.Greater(Flat(positions[i], positions[j]), 0.9f, $"members {i} and {j} don't overlap");
                }
            }
        }

        [UnityTest]
        public IEnumerator Leader_CanClimbTheRampOntoThePlatform()
        {
            _party.OrderMove(new Vector3(11f, 1.5f, 13f));

            yield return WaitUntilStopped(_party.Leader, 60f);

            Assert.Greater(_party.Leader.transform.position.y, 1.2f, "Leader is up on the platform.");
        }

        private static IEnumerator WaitUntilStopped(PartyMember member, float timeoutSeconds)
        {
            var start = Time.realtimeSinceStartup;
            yield return null;
            while (member.IsMoving && Time.realtimeSinceStartup - start < timeoutSeconds)
            {
                yield return null;
            }
        }

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }
}
