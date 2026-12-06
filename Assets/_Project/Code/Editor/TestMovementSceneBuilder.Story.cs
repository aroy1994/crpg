using System;
using Crpg.Unity.Exploration;
using Crpg.Unity.Story;
using Crpg.Unity.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// M5: the story pieces of the test scene. Adds the story director (quests, confrontations, dreams, suspicion),
    /// a campfire where companions are swapped, and the flags the test quest watches on the cellar strongbox and
    /// the loose stone hiding its key.
    /// </summary>
    public static partial class TestMovementSceneBuilder
    {
        public const string StrongboxFlag = "flag.test-strongbox-opened";
        public const string CacheFlag = "flag.test-cellar-cache-found";

        /// <summary>Batch mode: -executeMethod Crpg.Editor.TestMovementSceneBuilder.AddStoryFromCommandLine</summary>
        [MenuItem("CRPG/Add Story Pieces To Test Movement Scene")]
        public static void AddStory()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (UnityEngine.Object.FindAnyObjectByType<StoryDirector>() == null)
            {
                new GameObject("Story Director").AddComponent<StoryDirector>();
            }

            if (GameObject.Find("Campfire") == null)
            {
                var root = GameObject.Find("Props") ?? new GameObject("Props");
                var fire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Place(fire, root, "Campfire", new Vector3(-6f, 0.15f, -15f), new Vector3(1.4f, 0.15f, 1.4f), Mat("Campfire", new Color(0.55f, 0.24f, 0.08f)));
                Interactable(fire, InteractableKind.Camp, "Campfire", new string[0]);
                var glow = new GameObject("Campfire Light").AddComponent<Light>();
                glow.transform.SetParent(fire.transform, false);
                glow.transform.position = fire.transform.position + new Vector3(0f, 1f, 0f);
                glow.type = LightType.Point;
                glow.color = new Color(1f, 0.6f, 0.3f);
                glow.range = 6f;
                glow.intensity = 2f;
            }

            foreach (var box in UnityEngine.Object.FindObjectsByType<LockedContainer>(FindObjectsInactive.Include))
            {
                if (box.DisplayName == "Strongbox")
                {
                    box.SetFlagWhenOpened = StrongboxFlag;
                    EditorUtility.SetDirty(box);
                }
            }

            foreach (var spot in UnityEngine.Object.FindObjectsByType<HiddenSpot>(FindObjectsInactive.Include))
            {
                if (spot.DisplayName == "Loose Stone")
                {
                    spot.SetFlagWhenFound = CacheFlag;
                    EditorUtility.SetDirty(spot);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"Added the story pieces to {ScenePath}");
        }

        public static void AddStoryFromCommandLine()
        {
            try
            {
                AddStory();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }
    }
}
