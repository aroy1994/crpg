using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Data;
using Crpg.Unity.Content;
using Crpg.Unity.Exploration;
using Crpg.Unity.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Editor.WorldObjects
{
    /// <summary>
    /// DD-4: puts every world object (Data/WorldObjects) into its scene: the clutter-set model on the walkable ground
    /// nearest its listed spot, a click box, and the ids the game reads its contents and state by. Rerunning replaces
    /// the scene's "World Objects" group, so the data stays the one source. Writes Logs/world-objects-placed.txt.
    /// </summary>
    public static class WorldObjectPlacer
    {
        public const string RootName = "World Objects";
        private const string ModelFolder = "Assets/_Project/Art/Generated/Blender/clutter/Models";

        [MenuItem("Crpg/World/Place World Objects")]
        public static void PlaceAll()
        {
            var registry = ContentLoader.LoadFolder(ContentSource.DataRoot).Registry;
            var report = new StringBuilder();
            foreach (var group in registry.OfType<WorldObjectSetData>().GroupBy(s => s.Scene))
            {
                var path = AssetDatabase.FindAssets("t:Scene " + group.Key).Select(AssetDatabase.GUIDToAssetPath)
                    .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == group.Key);
                if (path == null)
                {
                    report.AppendLine($"!! no scene {group.Key}");
                    continue;
                }

                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (var old in scene.GetRootGameObjects().Where(g => g.name == RootName))
                {
                    Object.DestroyImmediate(old);
                }

                var root = new GameObject(RootName);
                foreach (var set in group)
                {
                    foreach (var data in set.Objects)
                    {
                        report.AppendLine(Place(root, set.Id, data));
                    }
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            File.WriteAllText(Path.Combine("Logs", "world-objects-placed.txt"), report.ToString());
        }

        public static void PlaceFromCommandLine() => PlaceAll();

        private static string Place(GameObject root, string setId, WorldObjectData data)
        {
            var want = new Vector3(data.Offset?[0] ?? 0f, 0f, data.Offset?[1] ?? 0f);
            var at = Ground(want, out var how);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelFolder}/{data.Model}.fbx");
            GameObject go;
            if (model != null)
            {
                go = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, data.Yaw, 0f) * model.transform.localRotation);
                go.transform.localScale = model.transform.localScale;
            }
            else
            {
                // A fresh clone without the laptop-only models: a small stand-in box.
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.SetParent(root.transform, false);
                go.transform.SetPositionAndRotation(at + (Vector3.up * 0.2f), Quaternion.Euler(0f, data.Yaw, 0f));
                go.transform.localScale = Vector3.one * 0.4f;
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }

            go.name = "WO " + data.Name;
            var bounds = Bounds(go, at);
            // Small things get a click box bigger than they are, so a coin can still be clicked.
            var holder = go;
            var box = holder.AddComponent<BoxCollider>();
            var local = holder.transform.InverseTransformVector(bounds.size);
            var size = new Vector3(Mathf.Abs(local.x), Mathf.Abs(local.y), Mathf.Abs(local.z));
            var scale = holder.transform.lossyScale;
            float Min(float s) => 0.45f / Mathf.Max(0.0001f, Mathf.Abs(s));
            box.size = new Vector3(Mathf.Max(size.x, Min(scale.x)), Mathf.Max(size.y, Min(scale.y)), Mathf.Max(size.z, Min(scale.z)));
            box.center = holder.transform.InverseTransformPoint(bounds.center);
            var interactable = holder.AddComponent<Interactable>();
            interactable.MakeSearch(data.Name);
            holder.AddComponent<WorldObject>().Set(setId, data.Id);
            var moved = Vector3.Distance(new Vector3(want.x, 0f, want.z), new Vector3(at.x, 0f, at.z));
            return $"{data.Id} {data.Model} at {at.x:0.0},{at.y:0.00},{at.z:0.0} ({how}, moved {moved:0.0} m){(model == null ? " [no model]" : string.Empty)}";
        }

        /// <summary>The walkable ground nearest the spot (or the ground under it when there's no NavMesh near).</summary>
        private static Vector3 Ground(Vector3 want, out string how)
        {
            var groundY = 0f;
            // QB-1: the shaped town rises up to a couple of metres; the ray starts that much higher too.
            var top = 3f + Mathf.Max(0f, GreyboxBuilder.ShapeLarge(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, want.x, want.z));
            if (Physics.Raycast(new Vector3(want.x, top, want.z), Vector3.down, out var down, 7f + top, ~0, QueryTriggerInteraction.Ignore))
            {
                groundY = down.point.y;
            }

            if (NavMesh.SamplePosition(new Vector3(want.x, groundY, want.z), out var hit, 2.5f, NavMesh.AllAreas))
            {
                // The NavMesh floats a few centimetres over the real surface: keep its x and z, take the height from the ground.
                how = "navmesh";
                var y = Physics.Raycast(new Vector3(hit.position.x, groundY + 1.5f, hit.position.z), Vector3.down, out var under, 3f, ~0, QueryTriggerInteraction.Ignore) ? under.point.y : groundY;
                return new Vector3(hit.position.x, y, hit.position.z);
            }

            how = "ground";
            return new Vector3(want.x, groundY, want.z);
        }

        private static Bounds Bounds(GameObject go, Vector3 at)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return new Bounds(at + (Vector3.up * 0.2f), Vector3.one * 0.4f);
            }

            var bounds = renderers[0].bounds;
            foreach (var r in renderers.Skip(1))
            {
                bounds.Encapsulate(r.bounds);
            }

            return bounds;
        }
    }
}
