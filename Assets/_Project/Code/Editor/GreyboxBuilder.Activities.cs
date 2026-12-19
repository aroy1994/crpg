using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Data;
using Crpg.Unity.Content;
using Crpg.Unity.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Editor
{
    /// <summary>
    /// FF-4: puts every activity spot (Data/Activities) into its scene: its marker (a bush, ferns, reeds, a stone
    /// heap, or nothing where a landmark is already there, such as the well or the wayside shrine), a click box, and
    /// the Yarn node that clicking starts. The memorial gets its three looks (cairn, painted board, cut stone), shown
    /// by the story through <see cref="MemorialStages"/>. Rerunning replaces the scene's "Activity Spots" group, so the
    /// data stays the one source. Writes Logs/activity-spots.txt.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        public const string ActivityRootName = "Activity Spots";

        [MenuItem("Crpg/World/Place Activity Spots")]
        public static void PlaceActivitySpots()
        {
            var registry = ContentLoader.LoadFolder(ContentSource.DataRoot).Registry;
            var report = new StringBuilder();
            foreach (var group in registry.OfType<ActivitySetData>().GroupBy(s => s.Scene))
            {
                var path = AssetDatabase.FindAssets("t:Scene " + group.Key).Select(AssetDatabase.GUIDToAssetPath)
                    .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == group.Key);
                if (path == null)
                {
                    report.AppendLine($"!! no scene {group.Key}");
                    continue;
                }

                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (var old in scene.GetRootGameObjects().Where(g => g.name == ActivityRootName))
                {
                    Object.DestroyImmediate(old);
                }

                var root = new GameObject(ActivityRootName);
                foreach (var spot in group.SelectMany(s => s.Spots))
                {
                    report.AppendLine(PlaceActivity(root, spot));
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Directory.CreateDirectory("Logs");
            File.WriteAllText(Path.Combine("Logs", "activity-spots.txt"), report.ToString());
        }

        public static void PlaceActivitySpotsFromCommandLine()
        {
            PlaceActivitySpots();
            EditorApplication.Exit(0);
        }

        private static string PlaceActivity(GameObject root, ActivitySpotData spot)
        {
            var at = ActivityGround(new Vector3(spot.X, 0f, spot.Z), out var how);
            var holder = new GameObject(spot.Name);
            holder.transform.SetParent(root.transform, false);
            holder.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, spot.Yaw, 0f));
            if (!string.IsNullOrEmpty(spot.Model))
            {
                var model = PutAt(holder, spot.Model, spot.Name + " (look)", at, spot.Yaw, Vector3.one, false);
                RemoveColliders(model);
            }

            if (spot.Kind == ActivityKinds.Memorial)
            {
                MemorialLooks(holder, at, spot.Yaw);
            }
            else if (spot.Kind == ActivityKinds.Board && KitLibrary.Has("job_board"))
            {
                // FF-18: the r3 job board (MQ-5).
                RemoveColliders(PutAt(holder, "job_board", "Job Board", at, spot.Yaw, Vector3.one, false));
            }
            else if (spot.Kind == ActivityKinds.Board)
            {
                var board = Box(holder, "Job Board", at + new Vector3(0f, 1.3f, 0f), new Vector3(1.4f, 1f, 0.08f), Mat("Job Board Wood", new Color(0.36f, 0.27f, 0.18f)), spot.Yaw);
                RemoveColliders(board);
                var paper = Box(holder, "Job Notices", at + new Vector3(0f, 1.3f, 0f) + (Quaternion.Euler(0f, spot.Yaw, 0f) * new Vector3(0f, 0f, -0.05f)), new Vector3(1.1f, 0.7f, 0.02f), Mat("Notice Paper", new Color(0.82f, 0.76f, 0.6f)), spot.Yaw);
                RemoveColliders(paper);
                RemoveColliders(PutAt(holder, "fence_post", "Job Board Post", at, spot.Yaw, Vector3.one, false));
            }

            // A click box over the marker (or a person-sized one where a landmark stands), as a trigger so the NavMesh ignores it.
            var bounds = new Bounds(at + new Vector3(0f, 0.8f, 0f), new Vector3(1.2f, 1.6f, 1.2f));
            foreach (var renderer in holder.GetComponentsInChildren<Renderer>())
            {
                bounds.Encapsulate(renderer.bounds);
            }

            var box = holder.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = holder.transform.InverseTransformPoint(bounds.center);
            box.size = Quaternion.Inverse(holder.transform.rotation) * bounds.size;
            box.size = new Vector3(Mathf.Abs(box.size.x), Mathf.Abs(box.size.y), Mathf.Abs(box.size.z));
            if (string.IsNullOrEmpty(spot.Model) && spot.Kind != ActivityKinds.Memorial && spot.Kind != ActivityKinds.Board)
            {
                LandmarkClickBoxes(holder, at);
            }

            TestMovementSceneBuilder.Interactable(holder, InteractableKind.Talk, spot.Name, new string[0], spot.Node);
            holder.AddComponent<ActivitySpot>().Set(spot.Id, spot.Kind);
            var moved = Vector3.Distance(new Vector3(spot.X, 0f, spot.Z), new Vector3(at.x, 0f, at.z));
            return $"{spot.Id} {spot.Kind} at {at.x:0.0},{at.y:0.00},{at.z:0.0} ({how}, moved {moved:0.0} m){(string.IsNullOrEmpty(spot.Model) ? string.Empty : " " + spot.Model)}";
        }

        /// <summary>The cairn, then the painted board pegged to it, then the cut stone set in it.</summary>
        private static void MemorialLooks(GameObject holder, Vector3 at, float yaw)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            var stages = holder.AddComponent<MemorialStages>();
            var cairn = new GameObject("Stage 0 (cairn)");
            cairn.transform.SetParent(holder.transform, false);
            RemoveColliders(PutAt(cairn, "stone-rubble-pile", "Memorial Cairn", at, yaw, Vector3.one * 0.9f, false));
            RemoveColliders(PutAt(cairn, "road-cairn-stacked", "Memorial Cairn Top", at + (turn * new Vector3(0f, 0f, 0.3f)), yaw, Vector3.one * 0.8f, false));

            var board = new GameObject("Stage 1 (board)");
            board.transform.SetParent(holder.transform, false);
            if (KitLibrary.Has("memorial_board"))
            {
                // FF-18: the r3 painted board (MQ-6), its stakes among the cairn's stones.
                RemoveColliders(PutAt(board, "memorial_board", "Memorial Board", at + (turn * new Vector3(0f, -0.15f, -0.9f)), yaw, Vector3.one, false));
            }
            else
            {
                RemoveColliders(PutAt(board, "fence_post", "Memorial Board Post", at + (turn * new Vector3(0f, 0f, -0.9f)), yaw, Vector3.one, false));
                RemoveColliders(Box(board, "Memorial Board", at + (turn * new Vector3(0f, 1.05f, -1f)), new Vector3(0.9f, 0.5f, 0.05f), Mat("Memorial Board Paint", new Color(0.2f, 0.18f, 0.16f)), yaw));
            }

            var stone = new GameObject("Stage 2 (stone)");
            stone.transform.SetParent(holder.transform, false);
            RemoveColliders(PutAt(stone, "skarn_wayside_stone_a", "Memorial Stone", at + (turn * new Vector3(0f, 0f, -0.7f)), yaw, Vector3.one * 1.1f, false));
            RemoveColliders(PutAt(stone, "candle_dish_clay", "Memorial Lamp", at + (turn * new Vector3(0.45f, 0f, -1.1f)), yaw, Vector3.one, false));
            stages.Set(new[] { cairn, board, stone });
        }

        /// <summary>A landmark bigger than this (a wall, a floor, a house) is scenery, not the thing the spot is for.</summary>
        private const float LandmarkMaxSize = 3f;

        /// <summary>How far from the spot's standing point the landmark may be (an altar is a step ahead of it).</summary>
        private const float LandmarkReach = 1f;

        /// <summary>
        /// H-15: a spot with no marker of its own stands in front of a landmark (St. Wendel's altar, a well), and the
        /// player points at the landmark, not at the empty floor in front of it. Each solid landmark piece within reach
        /// gets a click box of the spot's over it, unless that box would cover something else to click (a pickup on the
        /// altar step stays clickable).
        /// </summary>
        private static void LandmarkClickBoxes(GameObject holder, Vector3 at)
        {
            Physics.SyncTransforms();
            var near = Physics.OverlapBox(at + new Vector3(0f, 0.8f, 0f), new Vector3(LandmarkReach, 0.8f, LandmarkReach), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            var others = Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .SelectMany(i => i.GetComponentsInChildren<Collider>(true)).Select(c => c.bounds).ToList();
            foreach (var landmark in near)
            {
                var size = landmark.bounds.size;
                if (landmark.transform.IsChildOf(holder.transform) || Mathf.Max(size.x, size.y, size.z) > LandmarkMaxSize
                    || landmark.GetComponentInParent<Interactable>() != null || landmark.GetComponentInParent<Crpg.Unity.Combat.CombatantView>() != null)
                {
                    continue;
                }

                var bounds = landmark.bounds;
                bounds.Expand(0.1f);
                if (others.Any(o => o.Intersects(bounds)))
                {
                    continue;
                }

                var child = new GameObject($"Click box ({landmark.name})");
                child.transform.SetParent(holder.transform, false);
                child.transform.position = bounds.center;
                child.transform.rotation = Quaternion.identity;
                var box = child.AddComponent<BoxCollider>();
                box.isTrigger = true; // over the landmark's own solid box, so the NavMesh is unchanged
                box.size = bounds.size;
            }
        }

        private static void RemoveColliders(GameObject go)
        {
            if (go == null)
            {
                return;
            }

            foreach (var collider in go.GetComponentsInChildren<Collider>())
            {
                Object.DestroyImmediate(collider);
            }
        }

        /// <summary>The walkable ground nearest the spot (or the ground under it when there's no NavMesh near).</summary>
        private static Vector3 ActivityGround(Vector3 want, out string how)
        {
            var groundY = 0f;
            var hits = Physics.RaycastAll(new Vector3(want.x, 80f, want.z), Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore)
                .OrderByDescending(h => h.point.y).ToList();
            if (hits.Count > 0)
            {
                // Under a roof (the chapel, the taproom) the floor is the lowest surface, not the roof.
                groundY = hits.Last().point.y;
            }

            if (NavMesh.SamplePosition(new Vector3(want.x, groundY, want.z), out var hit, 3f, NavMesh.AllAreas))
            {
                how = "navmesh";
                return hit.position;
            }

            how = "ground";
            return new Vector3(want.x, groundY, want.z);
        }
    }
}
