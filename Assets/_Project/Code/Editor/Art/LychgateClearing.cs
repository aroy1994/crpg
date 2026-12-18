using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Crpg.Editor
{
    /// <summary>
    /// GG-8: a tree from FF-1 overhung the lychgate's roof (seen in the FF-18 screenshots). Moves any tree whose
    /// crown reaches over the gate out along the line from the gate until it clears it, keeping it on the ground.
    /// Reports what moved to Logs/lychgate-clearing.txt.
    /// </summary>
    public static class LychgateClearing
    {
        /// <summary>A tree's trunk must stand at least this far from the gate's centre (metres).</summary>
        public const float Clear = 6f;

        /// <summary>Trees this close are looked at (one first moved straight out may stand in the path).</summary>
        public const float Reach = 6f;

        /// <summary>
        /// The nearest spot to the tree, 6 to 9 m from the gate, on open walkable ground (at least 2.5 m from any
        /// navmesh edge, so not in a lane), clear of colliders and 3 m from other trees.
        /// </summary>
        private static Vector3 OpenGround(Vector3 centre, Transform tree, System.Collections.Generic.List<Transform> trees)
        {
            var best = tree.position;
            var bestDistance = float.MaxValue;
            for (var r = Clear; r <= 9f; r += 1f)
            {
                for (var a = 0; a < 360; a += 10)
                {
                    var at = centre + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                    if (!UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 0.5f, UnityEngine.AI.NavMesh.AllAreas)
                        || !UnityEngine.AI.NavMesh.FindClosestEdge(hit.position, out var edge, UnityEngine.AI.NavMesh.AllAreas) || edge.distance < 2.5f
                        || Physics.CheckSphere(hit.position + Vector3.up * 1.5f, 1.2f)
                        || trees.Any(o => o != tree && Vector3.Distance(Flat(o.position), Flat(hit.position)) < 3f))
                    {
                        continue;
                    }

                    var d = Vector3.Distance(Flat(hit.position), Flat(tree.position));
                    if (d < bestDistance)
                    {
                        bestDistance = d;
                        best = hit.position;
                    }
                }
            }

            return best;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        [MenuItem("CRPG/Art/Clear Trees off the Lychgate")]
        public static void Run()
        {
            var report = new StringBuilder();
            report.AppendLine($"GG-8 lychgate clearing {DateTime.Now:yyyy-MM-dd HH:mm}");
            var scene = EditorSceneManager.OpenScene(R3Placer.Scene, OpenSceneMode.Single);
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
            var gate = all.FirstOrDefault(t => t != null && t.name == "lychgate");
            if (gate == null)
            {
                report.AppendLine("!! no lychgate");
            }
            else
            {
                var centre = gate.position;
                var trees = all.Where(t => t != null && (t.name.StartsWith("Tree", StringComparison.Ordinal) || t.name.IndexOf("beech", StringComparison.OrdinalIgnoreCase) >= 0) && t.GetComponentInChildren<Renderer>() != null)
                    .Where(t => t.parent == null || !t.parent.name.StartsWith("Tree", StringComparison.Ordinal))
                    .ToList();
                foreach (var tree in trees)
                {
                    var flat = new Vector3(tree.position.x - centre.x, 0f, tree.position.z - centre.z);
                    if (flat.magnitude >= Reach)
                    {
                        continue;
                    }

                    var to = OpenGround(centre, tree, trees);
                    to.y = Ground(to, tree.position.y);
                    report.AppendLine($"{tree.name}: {tree.position.x:0.0},{tree.position.z:0.0} ({flat.magnitude:0.0} m) -> {to.x:0.0},{to.z:0.0}");
                    Undo.RecordObject(tree, "Clear lychgate");
                    tree.position = to;
                }

                report.AppendLine($"lychgate at {centre.x:0.0},{centre.z:0.0}; {trees.Count} trees checked");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Directory.CreateDirectory("Logs");
            File.WriteAllText(Path.Combine("Logs", "lychgate-clearing.txt"), report.ToString());
            Debug.Log(report.ToString());
        }

        private static float Ground(Vector3 at, float fallback)
        {
            var terrain = Terrain.activeTerrain;
            if (terrain != null)
            {
                return terrain.SampleHeight(at) + terrain.transform.position.y;
            }

            return Physics.Raycast(at + Vector3.up * 50f, Vector3.down, out var hit, 100f) ? hit.point.y : fallback;
        }

        public static void RunFromCommandLine()
        {
            try
            {
                Run();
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
