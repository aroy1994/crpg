using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Data;
using Crpg.Game.Maps;
using Crpg.Unity.Movement;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// BB-6: bakes the maps (CRPG > Bake Maps). For every map file in Data/Maps it opens the map's scene, measures the
    /// rectangle to show, lists the scene's named places, people, encounters, story triggers, arrival points and ways
    /// out, and writes them into the map file; then it makes the picture (a top-down render drawn as ink on
    /// parchment, or a floor plan from the NavMesh) and saves it as a PNG in a Resources/Maps folder, where the map
    /// screen loads it. Nothing in a scene is changed or saved. Run it again whenever a scene is rebuilt.
    /// Batch mode: -executeMethod Crpg.Editor.MapBaker.BakeAllFromCommandLine (with a graphics device: not -nographics,
    /// or every rendered map falls back to a floor plan).
    /// </summary>
    public static partial class MapBaker
    {
        public const string DataFolder = "Assets/_Project/Data/Maps";

        /// <summary>The pictures live in a Resources folder so they are in the build, as the portraits are.</summary>
        public const string ImageFolder = "Assets/_Project/Art/Maps/Resources/Maps";

        /// <summary>Pixels on a picture's long side.</summary>
        public const int LongSide = 1024;

        /// <summary>All the pictures together must stay under this (they go through Git LFS).</summary>
        public const long BudgetBytes = 4L * 1024L * 1024L;

        /// <summary>World units of ground shown around what was measured, so nothing sits on the frame.</summary>
        public const float Margin = 3f;

        /// <summary>The one place the look of every baked map is set; see <see cref="MapInkStyle"/> for each number.</summary>
        public static MapInkStyle Style => new MapInkStyle();

        [MenuItem("CRPG/Bake Maps")]
        public static void BakeAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var before = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                Debug.Log(Bake());
            }
            finally
            {
                if (before != null && before.Length > 0)
                {
                    EditorSceneManager.RestoreSceneManagerSetup(before);
                }
            }
        }

        public static void BakeAllFromCommandLine()
        {
            try
            {
                Debug.Log(Bake());
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Bakes every map and returns the report (also written to Logs/map-bake.txt).</summary>
        public static string Bake()
        {
            var report = new StringBuilder("Map bake\n");
            Directory.CreateDirectory(ImageFolder);
            long total = 0;
            foreach (var file in Directory.GetFiles(DataFolder, "map.*.json").OrderBy(f => f, StringComparer.Ordinal))
            {
                total += BakeOne(file.Replace('\\', '/'), report);
            }

            // The last scene was relit and had things hidden for its picture: drop it unsaved, so nothing can keep it.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            report.AppendLine($"All pictures together: {total / 1024} KB of a {BudgetBytes / 1024} KB budget{(total > BudgetBytes ? " — OVER BUDGET" : string.Empty)}.");
            AssetDatabase.Refresh();
            var text = report.ToString();
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/map-bake.txt", text);
            return text;
        }

        /// <summary>Bakes one map file. Returns its picture's size in bytes (0 for none).</summary>
        private static long BakeOne(string file, StringBuilder report)
        {
            var json = JObject.Parse(File.ReadAllText(file));
            var map = json.ToObject<MapData>(JsonSerializer.Create(ContentLoader.Settings));
            report.AppendLine($"{map.Id} ({map.Scene}, {map.Style})");
            var scenePath = ScenePathOf(map.Scene);
            if (scenePath == null)
            {
                report.AppendLine("  SKIPPED: no scene of that name in the build settings.");
                return 0;
            }

            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var navMesh = NavMeshTriangles();
            try
            {
                ScanScene(map);
                if (!map.FixedBounds)
                {
                    map.Bounds = Measure(map, navMesh.vertices) ?? map.Bounds;
                }

                long bytes = 0;
                if (map.HasPicture && map.Bounds.IsSet)
                {
                    bytes = SavePicture(map, navMesh, report);
                }
                else if (map.HasPicture)
                {
                    report.AppendLine("  NO PICTURE: the scene has no NavMesh and no camera bounds to measure.");
                }

                WriteBack(file, json, map);
                report.AppendLine($"  {map.Places.Count} places, {map.Points.Count} points, {map.Exits.Count} exits; " +
                    $"x {map.Bounds.XMin:0.#} to {map.Bounds.XMax:0.#}, z {map.Bounds.ZMin:0.#} to {map.Bounds.ZMax:0.#}.");
                foreach (var link in map.Objectives.Where(o => map.Spot(o.Target) == null))
                {
                    report.AppendLine($"  UNRESOLVED: {link.Quest} / {link.Objective} points at \"{link.Target}\", which isn't in the scene.");
                }

                return bytes;
            }
            finally
            {
                ReleaseNavMesh();
            }
        }

        private static string ScenePathOf(string scene)
        {
            var listed = EditorBuildSettings.scenes.Select(s => s.path).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == scene);
            if (listed != null && File.Exists(listed))
            {
                return listed;
            }

            var path = GreyboxBuilder.ScenePath(scene);
            return File.Exists(path) ? path : null;
        }

        /// <summary>
        /// The rectangle a map shows. A rendered map uses the camera's pan bounds (what the scene's builder said the
        /// place is); a floor plan, or a scene without pan bounds, uses the walkable ground. Null if neither exists.
        /// </summary>
        private static MapBoundsData Measure(MapData map, Vector3[] navMeshVertices)
        {
            var rig = UnityEngine.Object.FindAnyObjectByType<IsometricCameraRig>();
            var pan = rig != null ? new SerializedObject(rig).FindProperty("panBounds").rectValue : default;
            var walkable = AreaOf(navMeshVertices);
            var panArea = pan.width > 0f && pan.height > 0f ? pan : (Rect?)null;
            var area = map.Style == MapData.Render ? (panArea ?? walkable) : (walkable ?? panArea);
            if (area == null)
            {
                return null;
            }

            return new MapBoundsData
            {
                XMin = Round(area.Value.xMin - Margin),
                ZMin = Round(area.Value.yMin - Margin),
                XMax = Round(area.Value.xMax + Margin),
                ZMax = Round(area.Value.yMax + Margin),
            };
        }

        private static Rect? AreaOf(Vector3[] vertices)
        {
            if (vertices == null || vertices.Length == 0)
            {
                return null;
            }

            return Rect.MinMaxRect(vertices.Min(v => v.x), vertices.Min(v => v.z), vertices.Max(v => v.x), vertices.Max(v => v.z));
        }

        /// <summary>Positions are kept to a tenth of a unit: steady between bakes, and short in the file.</summary>
        private static float Round(float value) => Mathf.Round(value * 10f) / 10f;

        /// <summary>
        /// Writes the baked parts back into the map file and leaves every hand-written field as it was (the file is
        /// edited as JSON, not written out from the class, so nothing a person wrote is reordered or dropped).
        /// </summary>
        private static void WriteBack(string file, JObject json, MapData map)
        {
            var serializer = JsonSerializer.Create(ContentLoader.Settings);
            json["bounds"] = JObject.FromObject(map.Bounds, serializer);
            json["places"] = JArray.FromObject(map.Places, serializer);
            json["points"] = JArray.FromObject(map.Points, serializer);
            json["exits"] = JArray.FromObject(map.Exits, serializer);
            File.WriteAllText(file, json.ToString(Formatting.Indented).Replace("\r\n", "\n") + "\n");
        }
    }
}
