using System.IO;
using System.Linq;
using System.Text;
using Crpg.Data;
using Crpg.Unity.Content;
using Crpg.Unity.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Crpg.Editor.Dressing
{
    /// <summary>
    /// FF-7: builds each scene's town states (Data/TownStates) into a "Town States" group: one hidden group per state
    /// with its props and wear (as DD-7 places set dressing) and its people (figures from the character table, idling,
    /// no colliders). The game shows a group while its state is on. Rerunning replaces the group. Writes
    /// Logs/town-states-placed.txt.
    /// </summary>
    public static class TownStatePlacer
    {
        [MenuItem("Crpg/World/Place Town States")]
        public static void PlaceAll()
        {
            var registry = ContentLoader.LoadFolder(ContentSource.DataRoot).Registry;
            var report = new StringBuilder();
            foreach (var group in registry.OfType<TownStateData>().GroupBy(s => s.Scene))
            {
                var path = AssetDatabase.FindAssets("t:Scene " + group.Key).Select(AssetDatabase.GUIDToAssetPath)
                    .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == group.Key);
                if (path == null)
                {
                    report.AppendLine($"!! no scene {group.Key}");
                    continue;
                }

                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (var old in scene.GetRootGameObjects().Where(g => g.name == TownStateMark.RootName))
                {
                    Object.DestroyImmediate(old);
                }

                Physics.SyncTransforms();
                var root = new GameObject(TownStateMark.RootName);
                foreach (var state in group.OrderBy(s => s.Id, System.StringComparer.Ordinal))
                {
                    var holder = new GameObject("Town State " + state.Id);
                    holder.transform.SetParent(root.transform, false);
                    holder.AddComponent<TownStateMark>().StateId = state.Id;
                    var pieces = state.Vignettes.Sum(v => DressingPlacer.Vignette(holder.transform, v, report));
                    for (var i = 0; i < state.Wear.Count; i++)
                    {
                        DressingPlacer.Wear(holder.transform, state.Wear[i], i, report);
                    }

                    var people = state.People.Count(p => Person(holder.transform, p, report));
                    if (state is FoundStoryData found)
                    {
                        Clickable(holder.transform, found);
                    }

                    // Shown and hidden while the game runs: nothing in a state may be batched as static.
                    foreach (var t in holder.GetComponentsInChildren<Transform>(true))
                    {
                        t.gameObject.isStatic = false;
                    }

                    holder.SetActive(false);
                    var missing = state.Hide.Where(n => !scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Any(t => t.name == n)).ToList();
                    report.AppendLine($"{group.Key} {state.Id}: {pieces} pieces, {state.Wear.Count} wear, {people} people, hides {state.Hide.Count}"
                        + (missing.Count > 0 ? $" (!! not in the scene: {string.Join(", ", missing)})" : string.Empty));
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            File.WriteAllText(Path.Combine("Logs", "town-states-placed.txt"), report.ToString());
        }

        public static void PlaceFromCommandLine() => PlaceAll();

        /// <summary>FF-10: the one thing to click in a found story: a trigger box (it doesn't cut the NavMesh) that opens its node.</summary>
        private static void Clickable(Transform holder, FoundStoryData found)
        {
            var go = new GameObject(found.ObjectName);
            go.transform.SetParent(holder, false);
            var x = found.At[0];
            var z = found.At[1];
            var y = Physics.Raycast(new Vector3(x, 200f, z), Vector3.down, out var hit, 400f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : 0f;
            go.transform.position = new Vector3(x, y, z);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 0.6f, 0f);
            box.size = new Vector3(found.Size[0], 1.2f, found.Size[1]);
            TestMovementSceneBuilder.Interactable(go, InteractableKind.Talk, found.Touch, new string[0], found.Node);
        }

        private static bool Person(Transform holder, StatePersonData data, StringBuilder report)
        {
            var figure = MeshyCast.Spawn(data.Model, data.Tint);
            if (figure == null)
            {
                report.AppendLine($"  {data.Name}: no figure {data.Model}");
                return false;
            }

            var person = new GameObject(data.Name);
            person.transform.SetParent(holder, false);
            var at = new Vector3(data.At[0], 0f, data.At[1]);
            person.transform.position = new Vector3(at.x, DressingPlacer.Ground(at, holder.root), at.z);
            person.transform.rotation = Quaternion.Euler(0f, data.Yaw, 0f);
            figure.transform.SetParent(person.transform, false);
            figure.GetComponent<Animator>().cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            return true;
        }
    }
}
