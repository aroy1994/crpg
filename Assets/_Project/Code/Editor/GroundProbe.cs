using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Editor
{
    /// <summary>
    /// FF-10: a placing aid. Reads Logs/probe.txt (first line a scene name, then "x,z" lines), opens the scene and writes
    /// Logs/probe-out.txt: the ground height, what was hit, and whether the NavMesh is near, for each point.
    /// </summary>
    public static class GroundProbe
    {
        public static void RunFromCommandLine()
        {
            var lines = File.ReadAllLines(Path.Combine("Logs", "probe.txt")).Where(l => l.Trim().Length > 0).ToList();
            var path = AssetDatabase.FindAssets("t:Scene " + lines[0]).Select(AssetDatabase.GUIDToAssetPath)
                .First(p => Path.GetFileNameWithoutExtension(p) == lines[0]);
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            Physics.SyncTransforms();
            var output = lines.Skip(1).Select(l =>
            {
                var xz = l.Split(',').Select(s => float.Parse(s.Trim(), CultureInfo.InvariantCulture)).ToArray();
                var hits = Physics.RaycastAll(new Vector3(xz[0], 200f, xz[1]), Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore)
                    .OrderBy(h => h.distance).Take(3).Select(h => $"{h.collider.name}@{h.point.y:0.0}");
                var walk = NavMesh.SamplePosition(new Vector3(xz[0], 0f, xz[1]), out var near, 30f, NavMesh.AllAreas)
                    ? $"nav {Vector3.Distance(new Vector3(near.position.x, 0, near.position.z), new Vector3(xz[0], 0, xz[1])):0.0}m" : "no nav";
                return $"{l.Trim()}: {string.Join(" | ", hits)} ; {walk}";
            });
            File.WriteAllLines(Path.Combine("Logs", "probe-out.txt"), output);
        }
    }
}
