using System.Collections;
using System.Linq;
using Crpg.Unity.Combat;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>T-1: walls and buildings between the camera and the party fade; the mine has difficult terrain.</summary>
    public class WallFadingTests
    {
        [UnitySetUp]
        public IEnumerator Fresh()
        {
            GameSession.Clear();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Forget()
        {
            GameSession.Clear();
            yield return null;
        }

        public static IEnumerator Open(string scene)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode($"Assets/_Project/Scenes/{scene}.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            HeroPointQuiet.ForSceneParty();
            yield return null;
#else
            Assert.Ignore("Runs in the editor only.");
            yield break;
#endif
        }

        /// <summary>
        /// Puts the party just beyond a building as the camera sees it (so the building hides them) and points the
        /// camera there. Returns the building's Fadeable.
        /// </summary>
        public static Fadeable HidePartyBehind(string buildingName, float beyond = 7f)
        {
            var building = Object.FindObjectsByType<Fadeable>(FindObjectsSortMode.None).First(f => f.name == buildingName);
            var rig = Object.FindAnyObjectByType<IsometricCameraRig>();
            var camera = rig.GetComponentInChildren<Camera>();
            var forward = camera.transform.forward;
            forward.y = 0f;
            forward.Normalize();
            var spot = building.Bounds.center + (forward * beyond);
            spot.y = 0f;
            var members = Object.FindAnyObjectByType<PartyController>().Members;
            for (var i = 0; i < members.Count; i++)
            {
                var at = spot + new Vector3((i % 2) * 1.2f, 0f, (i / 2) * 1.2f);
                var agent = members[i].GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (agent != null && agent.isOnNavMesh)
                {
                    agent.Warp(at);
                }
                else
                {
                    members[i].transform.position = at;
                }
            }

            rig.LookAt(spot);
            return building;
        }

        [UnityTest]
        public IEnumerator ABuildingHidingTheParty_Fades_AndComesBackWhenTheyLeave()
        {
            yield return Open("Silverdell");
            Assert.IsNotNull(Object.FindAnyObjectByType<WallFader>(), "the camera has a wall fader");
            var manor = HidePartyBehind("Thorne Manor");
            var farAway = Object.FindObjectsByType<Fadeable>(FindObjectsSortMode.None).First(f => f.name == "Compact Guildhall");
            yield return new WaitForSeconds(1f);
            Assert.Greater(manor.Fade, 0.5f, "the manor hides the party, so it fades");
            Assert.AreEqual(0f, farAway.Fade, "a building far from the party stays solid");

            HidePartyBehind("Compact Guildhall");
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(0f, manor.Fade, "back to solid once the party has gone");
            Assert.Greater(farAway.Fade, 0.5f);
        }

        [Test]
        public void Occludes_OnlyWhatStandsBetween()
        {
            var eye = new Vector3(0f, 20f, -20f);
            var target = new Vector3(0f, 1f, 0f);
            var between = new Bounds(new Vector3(0f, 2f, -3f), new Vector3(6f, 4f, 1f));
            var behind = new Bounds(new Vector3(0f, 2f, 3f), new Vector3(6f, 4f, 1f));
            var aside = new Bounds(new Vector3(15f, 2f, -3f), new Vector3(2f, 4f, 1f));
            Assert.IsTrue(WallFader.Occludes(between, eye, target, 18f));
            Assert.IsFalse(WallFader.Occludes(behind, eye, target, 18f, 1.6f), "a wall behind the party stays");
            Assert.IsFalse(WallFader.Occludes(aside, eye, target, 18f, 1.6f));
            Assert.IsFalse(WallFader.Occludes(between, eye, target, 1f), "too far from the target to matter");
            Assert.IsTrue(WallFader.Occludes(new Bounds(target, Vector3.one * 3f), eye, target, 18f), "the party inside it");
        }

        [UnityTest]
        public IEnumerator TheMineScenes_HaveDifficultTerrain([Values("Mine_UpperWorkings", "Mine_DeepWorks", "Mine_Breach")] string scene)
        {
            yield return Open(scene);
            var zones = Object.FindObjectsByType<DifficultTerrainZone>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(zones.Length, 2);
            Assert.IsTrue(zones.All(z => z.Tags.Count > 0), "every patch says what it is");
            Assert.Greater(Object.FindObjectsByType<Fadeable>(FindObjectsSortMode.None).Length, 50, "the rock walls fade");
        }
    }
}
