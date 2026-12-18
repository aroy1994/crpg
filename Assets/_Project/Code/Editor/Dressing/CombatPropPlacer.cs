using System.IO;
using System.Linq;
using System.Text;
using Crpg.Data;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Crpg.Editor.Dressing
{
    /// <summary>
    /// FF-16: puts the things that can be used in a fight (Data/CombatProps) into their scenes: a barrel, a cart, a lamp
    /// post, a stall, a brazier from the existing piece sets, or an object already in the scene; "PH_" models are
    /// placeholders at the right size until a model comes (docs/world-objects.md, Model queue). Each gets a collider to
    /// click and a <see cref="CombatPropView"/>. Safe to run again. Report: Logs/combat-props-placed.txt.
    /// </summary>
    public static class CombatPropPlacer
    {
        public const string RootName = "Combat Props (FF-16)";

        [MenuItem("Crpg/World/Place Combat Props")]
        public static void PlaceAll()
        {
            var loaded = Crpg.Data.ContentLoader.LoadFolder(ContentSource.DataRoot);
            var registry = loaded.Registry;
            var report = new StringBuilder();
            foreach (var problem in loaded.Problems.Where(p => p.ToString().Contains("combatprops") || p.ToString().Contains("combat-world")))
            {
                report.AppendLine("!! " + problem);
            }
            foreach (var set in registry.OfType<CombatPropSetData>())
            {
                var path = AssetDatabase.FindAssets("t:Scene " + set.Scene).Select(AssetDatabase.GUIDToAssetPath)
                    .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == set.Scene);
                if (path == null)
                {
                    report.AppendLine($"!! no scene {set.Scene}");
                    continue;
                }

                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (var old in scene.GetRootGameObjects().Where(g => g.name == RootName))
                {
                    Object.DestroyImmediate(old);
                }

                foreach (var bound in Object.FindObjectsByType<CombatPropView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    Object.DestroyImmediate(bound);
                }

                Physics.SyncTransforms();
                var root = new GameObject(RootName);
                foreach (var prop in set.Props)
                {
                    report.AppendLine($"{set.Scene} {prop.Id}: " + Place(root.transform, prop, scene));
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            File.WriteAllText(Path.Combine("Logs", "combat-props-placed.txt"), report.ToString());
        }

        public static void PlaceFromCommandLine()
        {
            try
            {
                PlaceAll();
                EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        private static string Place(Transform root, CombatPropData prop, UnityEngine.SceneManagement.Scene scene)
        {
            GameObject go;
            string said;
            if (!string.IsNullOrEmpty(prop.SceneObject))
            {
                go = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == prop.SceneObject)?.gameObject;
                if (go == null)
                {
                    return $"!! no scene object {prop.SceneObject}";
                }

                said = "bound to " + prop.SceneObject;
            }
            else
            {
                var at = new Vector3(prop.At[0], 0f, prop.At[1]);
                go = new GameObject(string.IsNullOrEmpty(prop.Name) ? prop.Id : prop.Name);
                go.transform.SetParent(root, false);
                var ground = DressingPlacer.Ground(at, null);
                go.transform.SetPositionAndRotation(new Vector3(at.x, ground + prop.Lift, at.z), Quaternion.Euler(0f, prop.Yaw, 0f));
                if (prop.Model.StartsWith("PH_"))
                {
                    // A placeholder at the right size (a sluice gate: 1.6 m wide, 1.8 m tall, a timber's depth).
                    var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    block.name = prop.Model;
                    block.transform.SetParent(go.transform, false);
                    block.transform.localScale = new Vector3(1.6f, 1.8f, 0.35f);
                    block.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                    Object.DestroyImmediate(block.GetComponent<Collider>());
                    said = "placeholder " + prop.Model;
                }
                else
                {
                    var parts = prop.Model.Split('/');
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Art/Generated/Blender/{parts[0]}/Models/{parts[1]}.fbx");
                    if (model == null)
                    {
                        Object.DestroyImmediate(go);
                        return $"!! no model {prop.Model}";
                    }

                    var piece = (GameObject)PrefabUtility.InstantiatePrefab(model, go.transform);
                    piece.transform.localPosition = Vector3.zero;
                    piece.transform.localRotation = model.transform.localRotation;
                    foreach (var c in piece.GetComponentsInChildren<Collider>())
                    {
                        Object.DestroyImmediate(c);
                    }

                    said = prop.Model;
                }
            }

            if (go.GetComponent<Collider>() == null)
            {
                var bounds = new Bounds(go.transform.position + Vector3.up * 0.6f, new Vector3(0.8f, 1.2f, 0.8f));
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    bounds.Encapsulate(r.bounds);
                }

                var box = go.AddComponent<BoxCollider>();
                box.center = go.transform.InverseTransformPoint(bounds.center);
                box.size = new Vector3(bounds.size.x / Mathf.Max(0.01f, go.transform.lossyScale.x), bounds.size.y / Mathf.Max(0.01f, go.transform.lossyScale.y), bounds.size.z / Mathf.Max(0.01f, go.transform.lossyScale.z));
            }

            // Moved about in a fight: never batched.
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.isStatic = false;
            }

            var view = go.AddComponent<CombatPropView>();
            view.PropId = prop.Id;
            view.KindId = prop.Kind;
            view.DisplayName = string.IsNullOrEmpty(prop.Name) ? prop.Kind : prop.Name;
            view.FireMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Generated/Materials/Kit Fire.mat");
            return said;
        }
    }
}
