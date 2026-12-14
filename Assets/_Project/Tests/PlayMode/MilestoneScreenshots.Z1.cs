#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Exploration;
using Crpg.Unity.Combat;
using Crpg.Unity.Exploration;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>Z-1: a hover name in town, and the mine in darkness with the enemies the party has seen ringed.</summary>
    public partial class MilestoneScreenshots
    {
        /// <summary>A freshly changed shader draws in the editor's cyan stand-in until its variants are compiled: wait for them.</summary>
        private static IEnumerator ShadersReady()
        {
            var start = Time.realtimeSinceStartup;
            yield return null;
            while (UnityEditor.ShaderUtil.anythingCompiling && Time.realtimeSinceStartup - start < 120f)
            {
                yield return null;
            }

            yield return new WaitForSecondsRealtime(1f);
        }

        [UnityTest]
        public IEnumerator Z1_HoverNames_AndTheDark()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            GameSession.Clear();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            StoryDirector.BanterOn = false;
            Crpg.Unity.Settings.OptionsService.Current.Gameplay.Hints = false;
            Crpg.Game.Settings.GameplayOptions.Hints = false;

            // Z-1-1: pointing at someone in town shows their name.
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            var person = Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude).First(i => i.DisplayName == "Captain Hale");
            OpeningSceneTests.Warp(person.transform.position + new Vector3(-2.5f, 0f, -2.5f));
            yield return new WaitForSeconds(1.5f);
            yield return VirtualInput.Point(VirtualInput.ScreenPointOf(person.transform.position + Vector3.up));
            yield return new WaitForSeconds(0.5f);
            Debug.Log("Z1 hover name: " + Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>().HoverName);
            yield return ShadersReady();
            yield return CaptureJpg("Z-1-1");

            // Z-1-2: a dark part of the mine; the enemies the party has seen wear a red ring.
            yield return MainQuestTownSceneTests.Go(SceneNames.MineUpperWorkings, "upper.from-town");
            // Parked well inside the screen: at an edge the pointer pans the camera away.
            yield return VirtualInput.Point(new Vector2(Screen.width * 0.25f, Screen.height * 0.75f));
            var exploration = ExplorationController.Instance;
            var found = false;
            foreach (var marker in Object.FindObjectsByType<EncounterMarker>(FindObjectsInactive.Exclude))
            {
                var enemies = marker.GetComponentsInChildren<CombatantView>(false).Where(v => v.Side == CombatSide.Enemies).ToList();
                if (enemies.Count == 0 || !UnityEngine.AI.NavMesh.SamplePosition(enemies[0].transform.position + new Vector3(-5f, 0f, 0f), out var near, 3f, UnityEngine.AI.NavMesh.AllAreas))
                {
                    continue;
                }

                // Hold them still: the picture is of the dark, not of the fight.
                Object.FindAnyObjectByType<CombatController>().enabled = false;
                OpeningSceneTests.Warp(near.position);
                yield return null;
                exploration.Tick();
                Debug.Log($"Z1 dark: {marker.EncounterId} place light {exploration.PlaceLight}");
                if (exploration.PlaceLight != LightLevel.Darkness)
                {
                    continue;
                }

                enemies.ForEach(SeenEnemies.MarkSeen);
                Object.FindAnyObjectByType<IsometricCameraRig>().LookAt((near.position + enemies[0].transform.position) * 0.5f);
                Debug.Log("Z1 dark: enemies " + string.Join(", ", enemies.Select(e => $"{e.name} at {e.transform.position} ring {(e.TurnRing != null)}")));
                found = true;
                break;
            }

            Assert.IsTrue(found, "an encounter in a dark part of the Upper Workings");
            yield return new WaitForSeconds(2.5f);
            var cam = Camera.main;
            var leader = Object.FindAnyObjectByType<PartyController>().Leader;
            Debug.Log($"Z1 dark: camera {cam.transform.position}, leader {leader.transform.position} on screen {cam.WorldToScreenPoint(leader.transform.position)}, fader {(cam.GetComponentInParent<WallFader>() != null || cam.GetComponentInChildren<WallFader>() != null)}; rings: "
                + string.Join(", ", Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Where(t => t.name == "Dark Ring").Select(t => $"{t.position} active {t.gameObject.activeInHierarchy} on screen {cam.WorldToScreenPoint(t.position)} mat {t.GetComponent<Renderer>()?.sharedMaterial?.name}")));
            yield return ShadersReady();
            yield return CaptureJpg("Z-1-2");
        }
    }
}

#endif
