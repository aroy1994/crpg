using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Game.World;
using Crpg.Unity.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using Scene = UnityEngine.SceneManagement.Scene;

namespace Crpg.Editor.Dressing
{
    /// <summary>
    /// EE-2: bakes each outdoor scene's ground cover and puts a "Ground Cover" object (<see cref="GroundCover"/>) in it.
    /// The painted ground ("Ground-&lt;Scene&gt;") says where grass grows: its vertex colours are the mix of mud, wet mud
    /// and gravel, so what's left is grass, and paths, yards and puddles come out bare or thin. Then, from what stands
    /// around each spot:
    /// - under a roof, a wall, a prop or a wear patch: nothing (a ray down must reach the ground, and no prop may stand there);
    /// - in water: nothing; within 2 m of water: reeds;
    /// - at the foot of a wall or a building: weeds, moss and tall grass;
    /// - under and around trees: ferns;
    /// - in Silverdell's fields beyond the north and south fences: wheat and kale in rows;
    /// - everywhere else: meadow grass in three kinds, with wildflowers in patches.
    /// QB-1: how much is kept is <see cref="GroundCoverDensity"/>: clumps and drifts instead of an even carpet, thick at
    /// the feet of walls and fences (a fence counts by its length), none on leaf litter, bare rock or indoor floors.
    /// Each clump gets a random rank, so a lower Quality level drops an even share everywhere. Rerunning replaces the
    /// object and the bakes (Art/Generated/GroundCover/Bakes). Report: Logs/ground-cover.txt.
    /// </summary>
    public static class GroundCoverPlacer
    {
        public const string RootName = "Ground Cover";
        public const string Folder = "Assets/_Project/Art/Generated/GroundCover";
        public const string BakeFolder = Folder + "/Bakes";
        public const string MaterialPath = Folder + "/M_GroundCover.mat";

        /// <summary>The outdoor scenes and their painted ground.</summary>
        public static readonly (string scene, string ground, bool fields)[] Scenes =
        {
            ("Silverdell", "Ground-Silverdell", true),
            ("Road_BurntMill", "Ground-BurntMill", false),
            ("Opening_Deepdelve", "Ground-Opening", false),
        };

        public static readonly string[] KindNames =
        {
            "gc_grass_tuft", "gc_grass_short", "gc_grass_dry", "gc_flowers_white", "gc_flowers_yellow", "gc_flowers_blue",
            "gc_fern", "gc_weeds", "gc_moss", "gc_reeds", "gc_wheat", "gc_kale",
        };

        /// <summary>Cover stops this far inside the painted ground's outer edge (the hills past the town turn to rock anyway).</summary>
        private const float EdgeGap = 8f;

        private const float Spacing = 0.48f;

        [MenuItem("Crpg/World/Place Ground Cover")]
        public static void PlaceAll()
        {
            var report = new StringBuilder();
            report.AppendLine($"EE-2 ground cover {DateTime.Now:yyyy-MM-dd HH:mm}");
            Directory.CreateDirectory(BakeFolder);
            var material = EnsureMaterial();
            var kinds = new List<GroundCover.Kind>();
            foreach (var name in KindNames)
            {
                var mesh = AssetDatabase.LoadAllAssetsAtPath($"{Folder}/{name}.fbx").OfType<Mesh>().FirstOrDefault();
                if (mesh == null)
                {
                    report.AppendLine($"!! no mesh for {name}");
                    continue;
                }

                kinds.Add(new GroundCover.Kind { Name = name, Mesh = mesh });
            }

            foreach (var (sceneName, groundName, fields) in Scenes)
            {
                var path = $"Assets/_Project/Scenes/{sceneName}.unity";
                if (!File.Exists(path))
                {
                    report.AppendLine($"!! no scene {sceneName}");
                    continue;
                }

                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (var old in scene.GetRootGameObjects().Where(g => g.name == RootName))
                {
                    Object.DestroyImmediate(old);
                }

                var ground = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshFilter>(true))
                    .FirstOrDefault(f => f.name == groundName);
                if (ground == null || ground.sharedMesh == null)
                {
                    report.AppendLine($"!! {sceneName}: no {groundName}");
                    continue;
                }

                Physics.SyncTransforms();
                var bake = Bake(sceneName, ground, fields, out var counts);
                var bakePath = $"{BakeFolder}/{sceneName}.bytes";
                File.WriteAllBytes(bakePath, bake.Write());
                AssetDatabase.ImportAsset(bakePath);
                var root = new GameObject(RootName);
                var cover = root.AddComponent<GroundCover>();
                cover.Set(AssetDatabase.LoadAssetAtPath<TextAsset>(bakePath), material, kinds);
                report.AppendLine($"{sceneName}: {bake.Count} clumps ({string.Join(", ", counts.OrderByDescending(p => p.Value).Select(p => $"{p.Key} {p.Value}"))})");
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Directory.CreateDirectory("Logs");
            File.WriteAllText(Path.Combine("Logs", "ground-cover.txt"), report.ToString());
            Debug.Log(report.ToString());
        }

        public static void PlaceFromCommandLine()
        {
            try
            {
                PlaceAll();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        private static Material EnsureMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Crpg/World/GroundCover")) { name = "M_GroundCover", enableInstancing = true };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }

            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---- The ground ----

        /// <summary>The painted ground as a grid: its height and how much of it is grass, read between the vertices.</summary>
        private sealed class GroundGrid
        {
            private readonly Vector3[] _v;
            private readonly float[] _grass;
            private readonly int _xCount;
            private readonly int _zCount;
            private readonly float _x0;
            private readonly float _z0;
            private readonly float _step;

            public GroundGrid(MeshFilter filter)
            {
                var mesh = filter.sharedMesh;
                _v = mesh.vertices.Select(filter.transform.TransformPoint).ToArray();
                var colors = mesh.colors;
                // QB-1: the six-layer ground also keeps leaf litter (1 - colour alpha) and bare rock (1 - UV1.w) off the grass.
                var layers = new List<Vector4>();
                mesh.GetUVs(1, layers);
                _x0 = _v[0].x;
                _z0 = _v[0].z;
                _step = _v[1].x - _v[0].x;
                _xCount = 1;
                while (_xCount < _v.Length && Mathf.Abs(_v[_xCount].z - _z0) < 0.001f)
                {
                    _xCount++;
                }

                _zCount = _v.Length / _xCount;
                // With the Blender 2 ground the colours are the mud/wet mud/gravel mix; without it, the painted colour.
                var mix = colors.Length == _v.Length && colors.All(c => c.r + c.g + c.b <= 1.05f);
                _grass = new float[_v.Length];
                for (var i = 0; i < _v.Length; i++)
                {
                    if (colors.Length != _v.Length)
                    {
                        _grass[i] = 1f;
                    }
                    else if (mix)
                    {
                        var leaf = 1f - colors[i].a;
                        var rock = layers.Count == _v.Length ? 1f - layers[i].w : 0f;
                        _grass[i] = Mathf.Clamp01(1f - colors[i].r - colors[i].g - colors[i].b - leaf - rock);
                    }
                    else
                    {
                        _grass[i] = Mathf.Clamp01((colors[i].g - ((colors[i].r + colors[i].b) * 0.5f)) * 8f);
                    }
                }

                Min = new Vector2(_x0, _z0);
                Max = new Vector2(_x0 + ((_xCount - 1) * _step), _z0 + ((_zCount - 1) * _step));
            }

            public Vector2 Min { get; }

            public Vector2 Max { get; }

            public (float height, float grass) At(float x, float z)
            {
                var fx = Mathf.Clamp((x - _x0) / _step, 0f, _xCount - 1.001f);
                var fz = Mathf.Clamp((z - _z0) / _step, 0f, _zCount - 1.001f);
                var ix = (int)fx;
                var iz = (int)fz;
                var tx = fx - ix;
                var tz = fz - iz;
                var a = (iz * _xCount) + ix;
                var b = a + 1;
                var c = a + _xCount;
                var d = c + 1;
                float Lerp2(float p, float q, float r, float s) => Mathf.Lerp(Mathf.Lerp(p, q, tx), Mathf.Lerp(r, s, tx), tz);
                return (Lerp2(_v[a].y, _v[b].y, _v[c].y, _v[d].y), Lerp2(_grass[a], _grass[b], _grass[c], _grass[d]));
            }
        }

        // ---- What stands on it ----

        private struct Footprint
        {
            public Rect Rect;
            public float Top;

            /// <summary>Lies flat on the ground (a wear patch, a floor, cobbles): nothing grows on it, but it is no wall.</summary>
            public bool Flat;
        }

        /// <summary>Things that lie flat on the ground and cover it: grass never grows through them.</summary>
        private static bool IsGroundCovering(string name) =>
            name.StartsWith("Wear ", StringComparison.Ordinal) || name.StartsWith("Indoor Floor", StringComparison.Ordinal)
            || name.StartsWith("Cobbles", StringComparison.Ordinal);

        private sealed class Surroundings
        {
            public readonly List<Footprint> Solid = new List<Footprint>();
            public readonly List<Rect> Water = new List<Rect>();
            public readonly List<Vector2> Trees = new List<Vector2>();
        }

        // Whole words only: a character's "Spine" bone is not a pine.
        private static readonly System.Text.RegularExpressions.Regex TreeName =
            new System.Text.RegularExpressions.Regex(@"(^|[^a-z])(tree|pine|oak|birch|fir|willow|spruce)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        private static bool IsTree(string name) => TreeName.IsMatch(name);

        private static Surroundings Look(Scene scene, MeshFilter ground, GroundGrid grid)
        {
            var around = new Surroundings();
            foreach (var renderer in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(false)))
            {
                // QB-1: the ground decals (merged 32 m squares) lie on the ground; they are no footprint.
                if (!renderer.enabled || renderer.gameObject == ground.gameObject || renderer.name.StartsWith("Ground", StringComparison.Ordinal)
                    || renderer.name.StartsWith("Decals ", StringComparison.Ordinal))
                {
                    continue;
                }

                var bounds = renderer.bounds;
                var material = renderer.sharedMaterial;
                if (material != null && material.name.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    // FF-0: a river is one long ribbon; its whole box would cover the valley, so it counts piece by piece.
                    var filter = renderer.GetComponent<MeshFilter>();
                    if (bounds.size.x * bounds.size.z > 300f && filter != null && filter.sharedMesh != null)
                    {
                        var mesh = filter.sharedMesh;
                        var vertices = mesh.vertices;
                        var triangles = mesh.triangles;
                        for (var i = 0; i < triangles.Length; i += 3)
                        {
                            var a = renderer.transform.TransformPoint(vertices[triangles[i]]);
                            var b = renderer.transform.TransformPoint(vertices[triangles[i + 1]]);
                            var c = renderer.transform.TransformPoint(vertices[triangles[i + 2]]);
                            var minX = Mathf.Min(a.x, b.x, c.x);
                            var minZ = Mathf.Min(a.z, b.z, c.z);
                            around.Water.Add(new Rect(minX, minZ, Mathf.Max(a.x, b.x, c.x) - minX, Mathf.Max(a.z, b.z, c.z) - minZ));
                        }

                        continue;
                    }

                    around.Water.Add(new Rect(bounds.min.x, bounds.min.z, bounds.size.x, bounds.size.z));
                    continue;
                }

                if (IsTree(renderer.name) || (renderer.transform.parent != null && IsTree(renderer.transform.parent.name)))
                {
                    around.Trees.Add(new Vector2(renderer.transform.position.x, renderer.transform.position.z));
                    continue;
                }

                // Too far up to touch the ground (a sign, a lamp's head, a roof's eave) or too big to be one thing.
                if (bounds.min.y > grid.At(bounds.center.x, bounds.center.z).height + 0.8f || bounds.size.x > 40f || bounds.size.z > 40f)
                {
                    continue;
                }

                var wear = IsGroundCovering(renderer.name);
                if (bounds.size.y < 0.12f && !wear)
                {
                    continue;
                }

                // Shrunk a little: grass grows to the edge of a crate, not a hand away from it.
                var shrink = wear ? 0.25f : 0.08f;
                var rect = new Rect(bounds.min.x + shrink, bounds.min.z + shrink, Mathf.Max(0.05f, bounds.size.x - (2f * shrink)), Mathf.Max(0.05f, bounds.size.z - (2f * shrink)));
                around.Solid.Add(new Footprint { Rect = rect, Top = bounds.max.y, Flat = wear });
            }

            return around;
        }

        // ---- Placing ----

        private static GroundCoverBake Bake(string sceneName, MeshFilter groundFilter, bool fields, out Dictionary<string, int> counts)
        {
            var grid = new GroundGrid(groundFilter);
            var around = Look(groundFilter.gameObject.scene, groundFilter, grid);
            var random = new System.Random(sceneName.Aggregate(17, (h, c) => (h * 31) + c));
            var bake = new GroundCoverBake();
            var tally = new Dictionary<string, int>();
            float Next() => (float)random.NextDouble();

            void Add(string kind, float x, float z, float height, float scale)
            {
                bake.Add(kind, new GroundCoverBake.Clump { X = x, Y = height - 0.02f, Z = z, Yaw = Next() * 360f, Scale = scale, Rank = (byte)(Next() * 255.99f) });
                tally[kind] = tally.TryGetValue(kind, out var n) ? n + 1 : 1;
            }

            var lo = grid.Min;
            var hi = grid.Max;
            var solidCells = Index(around.Solid.Select(f => f.Rect));
            // QB-1: only things that stand up (walls, fences, buildings, big props) thicken the grass at their feet.
            var wallCells = Index(around.Solid.Where(f => !f.Flat).Select(f => f.Rect));
            for (var z = lo.y + 0.5f; z < hi.y - 0.5f; z += Spacing)
            {
                for (var x = lo.x + 0.5f; x < hi.x - 0.5f; x += Spacing)
                {
                    var px = x + ((Next() - 0.5f) * Spacing * 0.9f);
                    var pz = z + ((Next() - 0.5f) * Spacing * 0.9f);
                    var (height, grass) = grid.At(px, pz);
                    // Up on the hills the ground turns to rock, and past the margin nobody sees it. FF-0: the Dell valley
                    // is walkable on its hills too, so there the cover climbs with the land, up to the valley's edge.
                    var valley = fields && GreyboxBuilder.ValleyBounds.Contains(ValleyPoint(px, pz));
                    // QB-1: measured from the shaped ground's own rise (Gate Street's climb is no hill).
                    var hill = height - GreyboxBuilder.ShapeLarge(sceneName, px, pz);
                    if ((valley ? height > 13f : hill > 2.5f) || Outside(px, pz, lo, hi) < EdgeGap
                        || (fields && Distance(GreyboxBuilder.ValleyBounds, ValleyPoint(px, pz)) > 6f))
                    {
                        continue;
                    }

                    var spot = new Vector2(px, pz);
                    if (around.Water.Any(w => w.Contains(spot)) || Blocked(solidCells, spot) || Roofed(px, pz, height))
                    {
                        continue;
                    }

                    // Reeds on the banks, not in a muddy yard that happens to be near the stream.
                    var nearWater = grass > 0.15f && around.Water.Any(w => Distance(w, spot) < 1.6f);
                    var nearTree = around.Trees.Select(t => (t - spot).sqrMagnitude).DefaultIfEmpty(999f).Min();
                    if (nearTree < 0.5f * 0.5f)
                    {
                        continue;
                    }

                    if (grass < 0.25f && !nearWater)
                    {
                        // Bare ground: a stray tuft at the very edge of a path, nothing on it.
                        if (grass > 0.12f && Next() < 0.08f)
                        {
                            Add("gc_grass_short", px, pz, height, 0.7f + (Next() * 0.3f));
                        }

                        continue;
                    }

                    // FF-0: the strips' stubble and ploughing are the fields' own (below); the baulks between are meadow.
                    var stripKind = fields ? GreyboxBuilder.StripAt(px, pz) : GreyboxBuilder.StripKind.None;
                    if (stripKind == GreyboxBuilder.StripKind.Stubble || stripKind == GreyboxBuilder.StripKind.Ploughed)
                    {
                        continue;
                    }

                    var wall = NearWall(wallCells, spot, height, GroundCoverDensity.WallReach);
                    var keep = GroundCoverDensity.Keep(px, pz, grass, hill > 1f, wall, nearWater);

                    if (Next() > keep)
                    {
                        continue;
                    }

                    var roll = Next();
                    // Round 2: clumps grow taller as well as thicker, and so does the growth at a wall's foot.
                    var scale = (0.9f + (Next() * 0.6f)) * (0.8f + (0.35f * GroundCoverDensity.Clump(px, pz))) * (wall ? 1.2f : 1f);
                    if (nearWater)
                    {
                        Add(roll < 0.6f ? "gc_reeds" : roll < 0.85f ? "gc_grass_tuft" : "gc_grass_dry", px, pz, height, scale);
                    }
                    else if (wall)
                    {
                        Add(roll < 0.4f ? "gc_weeds" : roll < 0.52f ? "gc_moss" : roll < 0.85f ? "gc_grass_tuft" : "gc_grass_dry", px, pz, height, scale);
                        // A second tuft beside it: the strip along a wall or fence is visibly thicker than the open grass.
                        var ox = px + ((Next() - 0.5f) * Spacing * 0.6f);
                        var oz = pz + ((Next() - 0.5f) * Spacing * 0.6f);
                        if (!Blocked(solidCells, new Vector2(ox, oz)))
                        {
                            Add(Next() < 0.5f ? "gc_grass_tuft" : "gc_weeds", ox, oz, grid.At(ox, oz).height, scale * (0.8f + (Next() * 0.3f)));
                        }
                    }
                    else if (nearTree < 4f * 4f && roll < 0.45f)
                    {
                        Add("gc_fern", px, pz, height, 0.6f + (Next() * 0.35f));
                    }
                    else
                    {
                        Add(Meadow(px, pz, grass, roll, Next()), px, pz, height, scale);
                    }
                }
            }

            if (fields)
            {
                Fields(grid, solidCells, around, Add, Next);
            }

            counts = tally;
            return bake;
        }

        private static Vector2 ValleyPoint(float x, float z) => new Vector2(x, z);

        /// <summary>Meadow: mostly grass, drier where feet wear it, and wildflowers in patches (one colour to a patch).</summary>
        private static string Meadow(float x, float z, float grass, float roll, float second)
        {
            var patch = Mathf.PerlinNoise((x * 0.09f) + 11f, (z * 0.09f) + 5f);
            if (patch > 0.62f && roll < 0.4f)
            {
                var hue = Mathf.PerlinNoise((x * 0.03f) + 70f, (z * 0.03f) + 20f);
                return hue < 0.4f ? "gc_flowers_white" : hue < 0.62f ? "gc_flowers_yellow" : "gc_flowers_blue";
            }

            if (roll < 0.03f)
            {
                return "gc_weeds";
            }

            if (roll < 0.04f)
            {
                return "gc_moss";
            }

            var dry = Mathf.Clamp01((Mathf.PerlinNoise((x * 0.05f) + 3f, (z * 0.05f) + 9f) - 0.45f) * 2f) + ((1f - grass) * 0.6f);
            if (second < dry * 0.3f)
            {
                return "gc_grass_dry";
            }

            return second < 0.7f ? "gc_grass_tuft" : "gc_grass_short";
        }

        /// <summary>
        /// FF-0: Old Dell's strips after the harvest (Leaffall): rows of short stubble on the stubble strips, a few weeds
        /// on the fresh ploughing; not under anything or in the water.
        /// </summary>
        private static void Fields(GroundGrid grid, Dictionary<Vector2Int, List<Rect>> solid, Surroundings around, Action<string, float, float, float, float> add, Func<float> next)
        {
            var strips = GreyboxBuilder.FieldStrips;
            for (var z = strips.yMin + 0.4f; z <= strips.yMax - 0.4f; z += 0.7f)
            {
                for (var x = strips.xMin + 0.3f; x <= strips.xMax - 0.3f; x += 0.4f)
                {
                    var px = x + ((next() - 0.5f) * 0.12f);
                    var pz = z + ((next() - 0.5f) * 0.12f);
                    var kind = GreyboxBuilder.StripAt(px, pz);
                    var (height, grass) = grid.At(px, pz);
                    var spot = new Vector2(px, pz);
                    if (Blocked(solid, spot) || around.Water.Any(w => w.Contains(spot)) || Roofed(px, pz, height))
                    {
                        continue;
                    }

                    if (kind == GreyboxBuilder.StripKind.Stubble && next() < 0.8f)
                    {
                        add("gc_grass_dry", px, pz, height, 0.45f + (next() * 0.2f));
                    }
                    else if (kind == GreyboxBuilder.StripKind.Ploughed && next() < 0.03f)
                    {
                        add("gc_weeds", px, pz, height, 0.6f + (next() * 0.3f));
                    }
                }
            }
        }

        // ---- Tests on a spot ----

        /// <summary>How far inside the ground's edge a spot is (0 at the edge of the painted ground).</summary>
        private static float Outside(float x, float z, Vector2 lo, Vector2 hi) => Mathf.Min(Mathf.Min(x - lo.x, hi.x - x), Mathf.Min(z - lo.y, hi.y - z));

        private static float Distance(Rect rect, Vector2 p)
        {
            var dx = Mathf.Max(rect.xMin - p.x, 0f, p.x - rect.xMax);
            var dz = Mathf.Max(rect.yMin - p.y, 0f, p.y - rect.yMax);
            return Mathf.Sqrt((dx * dx) + (dz * dz));
        }

        /// <summary>Something solid with a collider (a wall, a roof, a hidden blocker) stands over the spot.</summary>
        private static bool Roofed(float x, float z, float height)
        {
            var from = new Vector3(x, height + 25f, z);
            return Physics.Raycast(from, Vector3.down, out var hit, 40f, ~0, QueryTriggerInteraction.Ignore) && hit.point.y > height + 0.25f;
        }

        private static Dictionary<Vector2Int, List<Rect>> Index(IEnumerable<Rect> rects)
        {
            var cells = new Dictionary<Vector2Int, List<Rect>>();
            foreach (var rect in rects)
            {
                for (var cx = Mathf.FloorToInt((rect.xMin - 1f) / 4f); cx <= Mathf.FloorToInt((rect.xMax + 1f) / 4f); cx++)
                {
                    for (var cz = Mathf.FloorToInt((rect.yMin - 1f) / 4f); cz <= Mathf.FloorToInt((rect.yMax + 1f) / 4f); cz++)
                    {
                        var key = new Vector2Int(cx, cz);
                        if (!cells.TryGetValue(key, out var list))
                        {
                            list = new List<Rect>();
                            cells[key] = list;
                        }

                        list.Add(rect);
                    }
                }
            }

            return cells;
        }

        private static bool Blocked(Dictionary<Vector2Int, List<Rect>> cells, Vector2 spot)
        {
            return cells.TryGetValue(new Vector2Int(Mathf.FloorToInt(spot.x / 4f), Mathf.FloorToInt(spot.y / 4f)), out var list) && list.Any(r => r.Contains(spot));
        }

        /// <summary>The foot of a wall or a building: something solid and tall within reach (by collider or by footprint).</summary>
        private static bool NearWall(Dictionary<Vector2Int, List<Rect>> cells, Vector2 spot, float height, float reach)
        {
            if (Physics.CheckSphere(new Vector3(spot.x, height + 1.2f, spot.y), reach, ~0, QueryTriggerInteraction.Ignore))
            {
                return true;
            }

            // QB-1: a fence or a low wall is long and thin: it counts by its length as well as its area.
            return cells.TryGetValue(new Vector2Int(Mathf.FloorToInt(spot.x / 4f), Mathf.FloorToInt(spot.y / 4f)), out var list)
                && list.Any(r => (r.width * r.height > 6f || Mathf.Max(r.width, r.height) >= 2.5f) && Distance(r, spot) < reach);
        }
    }
}
