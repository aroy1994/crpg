using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Scene = UnityEngine.SceneManagement.Scene;

namespace Crpg.Editor
{
    /// <summary>
    /// QB-1: lays a <see cref="GroundShape"/> over a scene that was built flat, at the end of its build (before the NavMesh
    /// bake). In order:
    /// 1. finds every placed thing (a "unit": a prefab, anything with a renderer or collider, a marker; folders at the
    ///    origin are walked through) and its footprint;
    /// 2. cuts a level pad under each building, long wall or tent, and keeps the detail (ditches, hollows) off every
    ///    footprint on the ground;
    /// 3. moves each unit up or down by the ground under its middle (small props sunk a few centimetres);
    /// 4. reshapes the painted ground mesh, and re-lays flat strips (cobbles, rubble patches) over the new shape;
    /// 5. puts a walkable collider with the same heights in place of the flat floor's (the NavMesh is baked from it).
    /// </summary>
    public static class GroundShaper
    {
        public sealed class Options
        {
            /// <summary>Where the shape applies; outside it nothing moves.</summary>
            public Rect Region;

            /// <summary>Names of painted ground meshes to reshape (vertex y += shape).</summary>
            public string[] PaintedGrounds = new string[0];

            /// <summary>Where the walkable collider goes (the NavMesh surface's object).</summary>
            public GameObject WalkParent;

            public string WalkName = "Ground Walk (QB-1)";

            /// <summary>The rectangles the walkable mesh covers (a grid quad is kept when its middle is inside one).</summary>
            public List<Rect> WalkRects = new List<Rect>();

            /// <summary>How far each walk rectangle reaches past its edge (tucks a mine floor under its rock walls).</summary>
            public float WalkTuck;

            public float WalkStep = 1f;

            /// <summary>When set, the walk mesh is also drawn with this (mine floors); otherwise it only collides.</summary>
            public Material WalkMaterial;

            /// <summary>The flat floors the walk mesh replaces: their colliders go (and their renderers when it is drawn).</summary>
            public List<GameObject> OldFloors = new List<GameObject>();

            /// <summary>Roots left alone (the template's camera, party, UI and lights).</summary>
            public HashSet<GameObject> SkipRoots = new HashSet<GameObject>();

            /// <summary>Flat strips re-laid over the shape (name prefixes), with how far above the ground they sit.</summary>
            public (string prefix, float lift)[] Conform = new (string, float)[0];

            /// <summary>
            /// Whether big things get level pads. Off in the mine: its rock walls are big, and pads under them would
            /// flatten the floor's rise toward the walls.
            /// </summary>
            public bool Pads = true;

            /// <summary>Called with each painted ground's mesh after it is reshaped (scene-specific paint: wear, wet hollows).</summary>
            public Action<Mesh, List<Unit>> Paint;
        }

        /// <summary>One placed thing: its transform, footprint on the ground and what kind of thing it is.</summary>
        public sealed class Unit
        {
            public Transform Transform;
            public bool HasBounds;
            public Bounds Bounds;
            public Rect Footprint;
            public bool OnGround;
            public bool Pad;
            public bool Sink;
            public bool Flat;
            public bool Tilt;

            public string Name => Transform.name;

            public Vector2 Centre => HasBounds ? new Vector2(Bounds.center.x, Bounds.center.z) : new Vector2(Transform.position.x, Transform.position.z);
        }

        /// <summary>Footprints bigger than this across are scenery (rivers, the ground itself, district zones), never units.</summary>
        public const float MaxUnitSize = 40f;

        /// <summary>A unit at least this big on the ground, and this tall, stands on a level pad.</summary>
        public const float PadArea = 6f;

        /// <summary>A unit this long on the ground stands on a level pad, however narrow (fences, walls).</summary>
        public const float PadLength = 3f;

        /// <summary>A unit thinner than this is flat (a strip on the ground): laid over the shape, never sunk or padded.</summary>
        public const float FlatHeight = 0.15f;

        /// <summary>Components that mark a collider as a click zone, not a thing on the ground.</summary>
        private static readonly string[] ZoneComponents = { "PlaceName", "AreaZone", "LightZone", "DifficultTerrainZone", "StoryTrigger", "WeatherZone" };

        private static readonly string[] NeverUnits = { "Ground-", "Backdrop", "Valley Ground", "Ground Walk", "Ground Decals", "Mine Dark", "Dark Ground" };

        public static string Apply(Scene scene, GroundShape shape, Options options)
        {
            Physics.SyncTransforms();
            var report = new StringBuilder();
            var conformed = new List<GameObject>();
            var units = new List<Unit>();
            foreach (var root in scene.GetRootGameObjects())
            {
                if (options.SkipRoots.Contains(root))
                {
                    continue;
                }

                foreach (var t in UnitsUnder(root.transform))
                {
                    if (options.OldFloors.Contains(t.gameObject) || NeverUnits.Any(n => t.name.StartsWith(n, StringComparison.Ordinal)))
                    {
                        continue;
                    }

                    if (options.Conform.Any(c => t.name.StartsWith(c.prefix, StringComparison.Ordinal)))
                    {
                        conformed.Add(t.gameObject);
                        continue;
                    }

                    var unit = Describe(t);
                    if (unit != null)
                    {
                        units.Add(unit);
                    }
                }
            }

            // Round 2: the ground under a re-laid strip (the chapel's cobbles) keeps only its smooth large shape: the
            // verges and hollows of the paths under it poked up through the cobbles in round 1.
            foreach (var strip in conformed)
            {
                var r = strip.GetComponentInChildren<Renderer>();
                if (r != null)
                {
                    shape.AddKeepClear(Grow(new Rect(r.bounds.min.x, r.bounds.min.z, r.bounds.size.x, r.bounds.size.z), 0.5f));
                }
            }

            // Pads and keep-clear footprints first, so every unit settles on the finished shape.
            foreach (var unit in units.Where(u => u.HasBounds && u.OnGround))
            {
                var c = unit.Centre;
                if (!options.Region.Contains(c))
                {
                    continue;
                }

                if (unit.Pad && options.Pads)
                {
                    shape.AddPad(unit.Footprint, shape.Large(c.x, c.y));
                }

                shape.AddKeepClear(Grow(unit.Footprint, 0.25f));
            }

            var moved = 0;
            foreach (var unit in units)
            {
                var c = unit.Centre;
                if (!options.Region.Contains(c))
                {
                    continue;
                }

                if (unit.Flat && unit.OnGround && Mathf.Max(unit.Footprint.width, unit.Footprint.height) >= 1.5f && IsPlainStrip(unit.Transform))
                {
                    conformed.Add(unit.Transform.gameObject);
                    continue;
                }

                var dy = unit.Sink && !unit.Tilt && unit.HasBounds ? SettleOffset(shape, unit.Footprint) : shape.Settle(c.x, c.y, unit.Sink);
                if (Mathf.Abs(dy) < 0.0005f)
                {
                    continue;
                }

                unit.Transform.position += new Vector3(0f, dy, 0f);
                moved++;
                if (unit.Tilt)
                {
                    TiltOnto(unit, shape);
                }
            }

            report.AppendLine($"{units.Count} things found, {shape.PadCount} level pads, {shape.ClearCount} kept clear of ditches, {moved} moved onto the new ground");

            foreach (var name in options.PaintedGrounds)
            {
                var filter = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshFilter>(true)).FirstOrDefault(f => f.name == name);
                if (filter == null || filter.sharedMesh == null)
                {
                    report.AppendLine($"!! no painted ground {name}");
                    continue;
                }

                Reshape(filter, shape, options.Region);
                options.Paint?.Invoke(filter.sharedMesh, units);
                EditorUtility.SetDirty(filter.sharedMesh);
                report.AppendLine($"{name}: reshaped");
            }

            for (var i = 0; i < conformed.Count; i++)
            {
                var strip = conformed[i];
                var lift = options.Conform.FirstOrDefault(c => strip.name.StartsWith(c.prefix, StringComparison.Ordinal)).lift;
                if (ConformStrip(strip, shape, lift, i))
                {
                    report.AppendLine($"{strip.name}: laid over the new ground");
                }
            }

            if (options.WalkParent != null && options.WalkRects.Count > 0)
            {
                var walk = WalkMesh(scene.name + "-" + options.WalkName, shape, options);
                var go = new GameObject(options.WalkName);
                go.transform.SetParent(options.WalkParent.transform, false);
                go.AddComponent<MeshCollider>().sharedMesh = walk;
                if (options.WalkMaterial != null)
                {
                    go.AddComponent<MeshFilter>().sharedMesh = walk;
                    var renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = options.WalkMaterial;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }

                foreach (var floor in options.OldFloors.Where(f => f != null))
                {
                    foreach (var collider in floor.GetComponents<Collider>())
                    {
                        Object.DestroyImmediate(collider);
                    }

                    if (options.WalkMaterial != null)
                    {
                        var renderer = floor.GetComponent<MeshRenderer>();
                        if (renderer != null)
                        {
                            Object.DestroyImmediate(renderer);
                        }
                    }
                }

                report.AppendLine($"{options.WalkName}: {walk.vertexCount} vertices in place of {options.OldFloors.Count} flat floor(s)");
            }

            return report.ToString();
        }

        // ---- Units ----

        /// <summary>
        /// How far a small prop with this footprint moves: down to the lowest ground under its middle and its corners,
        /// then sunk by <see cref="GroundShape.Bury"/>. On a slope the high side buries a few centimetres; no side is
        /// ever left floating.
        /// </summary>
        public static float SettleOffset(GroundShape shape, Rect footprint)
        {
            var inner = footprint;
            var lowest = shape.Height(footprint.center.x, footprint.center.y);
            lowest = Mathf.Min(lowest, shape.Height(inner.xMin, inner.yMin));
            lowest = Mathf.Min(lowest, shape.Height(inner.xMax, inner.yMin));
            lowest = Mathf.Min(lowest, shape.Height(inner.xMin, inner.yMax));
            lowest = Mathf.Min(lowest, shape.Height(inner.xMax, inner.yMax));
            return lowest - GroundShape.Bury;
        }

        /// <summary>A flat strip built from Unity's own cube, quad or plane (a road strip, a scree patch), safe to re-mesh.</summary>
        private static bool IsPlainStrip(Transform t)
        {
            var filter = t.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.sharedMesh != null);
            return filter != null && (filter.sharedMesh.name == "Cube" || filter.sharedMesh.name == "Quad" || filter.sharedMesh.name == "Plane"
                || filter.sharedMesh.name.StartsWith("Cobbles", StringComparison.Ordinal));
        }

        /// <summary>
        /// A long low thing (a bench, a rail, a log) pitched along its length to lie on the slope, so neither end floats
        /// or buries. Turned about its middle at ground level.
        /// </summary>
        private static void TiltOnto(Unit unit, GroundShape shape)
        {
            var along = unit.Bounds.size.x >= unit.Bounds.size.z ? Vector3.right : Vector3.forward;
            var half = Mathf.Max(unit.Bounds.size.x, unit.Bounds.size.z) * 0.4f;
            var c = unit.Centre;
            var a = shape.Height(c.x - (along.x * half), c.y - (along.z * half));
            var b = shape.Height(c.x + (along.x * half), c.y + (along.z * half));
            var angle = Mathf.Atan2(b - a, 2f * half) * Mathf.Rad2Deg;
            if (Mathf.Abs(angle) < 0.2f)
            {
                return;
            }

            var pivot = new Vector3(c.x, unit.Bounds.min.y + shape.Height(c.x, c.y), c.y);
            unit.Transform.RotateAround(pivot, Vector3.Cross(along, Vector3.up), angle);
        }

        /// <summary>A folder is an empty transform at its parent's origin with children: walked through, never moved.</summary>
        public static bool IsFolder(Transform t)
        {
            return t.childCount > 0
                && t.GetComponent<Renderer>() == null
                && t.GetComponent<Collider>() == null
                && t.localPosition.sqrMagnitude < 0.000001f
                && Quaternion.Angle(t.localRotation, Quaternion.identity) < 0.01f
                && !PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject);
        }

        private static IEnumerable<Transform> UnitsUnder(Transform t)
        {
            if (!IsFolder(t))
            {
                yield return t;
                yield break;
            }

            foreach (Transform child in t)
            {
                foreach (var unit in UnitsUnder(child))
                {
                    yield return unit;
                }
            }
        }

        private static Unit Describe(Transform t)
        {
            var unit = new Unit { Transform = t };
            var any = false;
            var bounds = default(Bounds);
            var solid = false;
            foreach (var renderer in t.GetComponentsInChildren<Renderer>(true))
            {
                // An inactive renderer's bounds sit at the origin: they would stretch the footprint across the map.
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer is ParticleSystemRenderer || renderer is TrailRenderer || renderer is LineRenderer)
                {
                    continue;
                }

                var b = renderer.bounds;
                bounds = any ? Encapsulate(bounds, b) : b;
                any = true;
            }

            foreach (var collider in t.GetComponentsInChildren<Collider>(true))
            {
                if (collider.isTrigger || !collider.enabled || !collider.gameObject.activeInHierarchy || ZoneComponents.Any(z => collider.GetComponent(z) != null))
                {
                    continue;
                }

                var b = collider.bounds;
                bounds = any ? Encapsulate(bounds, b) : b;
                any = true;
                solid = true;
            }

            if (any && IsTree(t.name))
            {
                // A tree stands on its trunk: its crown's shadow on the map is no footprint.
                var at = t.position;
                bounds = new Bounds(new Vector3(at.x, at.y + 1f, at.z), new Vector3(0.8f, 2f, 0.8f));
                solid = false;
            }

            if (any)
            {
                if (bounds.size.x > MaxUnitSize || bounds.size.z > MaxUnitSize)
                {
                    return null;
                }

                unit.HasBounds = true;
                unit.Bounds = bounds;
                unit.Footprint = new Rect(bounds.min.x, bounds.min.z, bounds.size.x, bounds.size.z);
                unit.OnGround = bounds.min.y < 0.5f;
                var area = bounds.size.x * bounds.size.z;
                unit.Flat = bounds.size.y < FlatHeight;
                // Buildings, and anything long (a fence, a low wall, a row of rails) whose ends would float or bury on
                // a slope, stand on a level pad. Flat things (a strip of cobbles, a rug of scree) are laid over the
                // ground instead.
                unit.Pad = unit.OnGround && !unit.Flat && (area >= PadArea || Mathf.Max(bounds.size.x, bounds.size.z) >= PadLength);
                // Small props sink a little; people, creatures and anything animated stand exactly on the ground.
                unit.Sink = unit.OnGround && !unit.Pad && !unit.Flat && bounds.min.y > -0.2f
                    && t.GetComponentInChildren<Animator>(true) == null && t.GetComponentInChildren<SkinnedMeshRenderer>(true) == null
                    && t.GetComponentInChildren<UnityEngine.AI.NavMeshAgent>(true) == null;
                unit.Tilt = unit.Sink && Mathf.Max(bounds.size.x, bounds.size.z) >= 1.5f && bounds.size.y < 1.5f;
            }

            return unit;
        }

        // Whole words only, as in GroundCoverPlacer: a character's "Spine" bone is not a pine.
        private static readonly System.Text.RegularExpressions.Regex TreeName =
            new System.Text.RegularExpressions.Regex(@"(^|[^a-z])(tree|pine|oak|birch|fir|willow|spruce)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        public static bool IsTree(string name) => TreeName.IsMatch(name);

        private static Bounds Encapsulate(Bounds a, Bounds b)
        {
            a.Encapsulate(b);
            return a;
        }

        public static Rect Grow(Rect r, float by) => new Rect(r.xMin - by, r.yMin - by, r.width + (2f * by), r.height + (2f * by));

        // ---- Meshes ----

        private static void Reshape(MeshFilter filter, GroundShape shape, Rect region)
        {
            var mesh = filter.sharedMesh;
            var vertices = mesh.vertices;
            var t = filter.transform;
            for (var i = 0; i < vertices.Length; i++)
            {
                var world = t.TransformPoint(vertices[i]);
                if (!region.Contains(new Vector2(world.x, world.z)))
                {
                    continue;
                }

                world.y += shape.Height(world.x, world.z);
                vertices[i] = t.InverseTransformPoint(world);
            }

            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        /// <summary>
        /// Re-lays a flat strip (a cobbled street, a rubble patch) over the shaped ground: a grid in world metres under
        /// the strip's own transform, UV0 = metres into the strip and UV1 = its size (what the ground shader's ragged
        /// edge wants), its material kept.
        /// </summary>
        private static bool ConformStrip(GameObject holder, GroundShape shape, float lift, int index)
        {
            // The strip is the holder itself (a cobbled street) or its flat child (a difficult-terrain zone's surface).
            var renderer = holder.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.bounds.size.y < 0.2f);
            var filter = renderer != null ? renderer.GetComponent<MeshFilter>() : null;
            if (renderer == null || filter == null)
            {
                return false;
            }

            var strip = renderer.gameObject;

            var b = renderer.bounds;
            var rect = new Rect(b.min.x, b.min.z, b.size.x, b.size.z);
            var top = b.max.y;
            var mesh = GridMesh(strip.name + " (QB-1)", rect, 0.5f, (x, z) => top + shape.Height(x, z) + lift, keep: null, uvFromRect: true);
            KitLibrary.EnsureFolder(GreyboxGeneratedMeshes);
            // One mesh per scene and strip: two strips may share a name.
            var path = $"{GreyboxGeneratedMeshes}/{SafeName(strip.scene.name + " " + strip.name)} (QB-1 {index} at {rect.center.x:0}_{rect.center.y:0}).asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            strip.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            strip.transform.localScale = Vector3.one;
            filter.sharedMesh = mesh;
            // Round 3: a strip lying on the ground has nothing to shade. The shader's shadow pass doesn't cut the ragged
            // edge, so its shadow outlined the original rectangle as a dark frame (the mine's scree under the lamps).
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var collider in strip.GetComponents<Collider>())
            {
                Object.DestroyImmediate(collider);
            }

            return true;
        }

        private const string GreyboxGeneratedMeshes = KitLibrary.GeneratedFolder + "/Meshes";

        private static string SafeName(string name) => new string(name.Select(c => char.IsLetterOrDigit(c) || c == '-' || c == ' ' ? c : '_').ToArray());

        private static Mesh WalkMesh(string name, GroundShape shape, Options options)
        {
            var rects = options.WalkRects.Select(r => Grow(r, options.WalkTuck)).ToList();
            var bounds = rects[0];
            foreach (var r in rects)
            {
                bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, r.xMin), Mathf.Min(bounds.yMin, r.yMin), Mathf.Max(bounds.xMax, r.xMax), Mathf.Max(bounds.yMax, r.yMax));
            }

            var mesh = GridMesh(name, bounds, options.WalkStep, shape.Height, keep: p => rects.Any(r => r.Contains(p)), uvFromRect: false);
            KitLibrary.EnsureFolder(GreyboxGeneratedMeshes);
            var path = $"{GreyboxGeneratedMeshes}/{SafeName(name)}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>
        /// A grid over <paramref name="rect"/> in world metres with heights from <paramref name="height"/>; a quad is kept
        /// when <paramref name="keep"/> says its middle should be (null keeps all).
        /// </summary>
        public static Mesh GridMesh(string name, Rect rect, float step, Func<float, float, float> height, Func<Vector2, bool> keep, bool uvFromRect)
        {
            var xCount = Mathf.Max(2, Mathf.CeilToInt(rect.width / step) + 1);
            var zCount = Mathf.Max(2, Mathf.CeilToInt(rect.height / step) + 1);
            var dx = rect.width / (xCount - 1);
            var dz = rect.height / (zCount - 1);
            var vertices = new Vector3[xCount * zCount];
            var uv = new Vector2[vertices.Length];
            var uv1 = new Vector2[vertices.Length];
            for (var iz = 0; iz < zCount; iz++)
            {
                for (var ix = 0; ix < xCount; ix++)
                {
                    var x = rect.xMin + (ix * dx);
                    var z = rect.yMin + (iz * dz);
                    var i = (iz * xCount) + ix;
                    vertices[i] = new Vector3(x, height(x, z), z);
                    uv[i] = uvFromRect ? new Vector2(x - rect.xMin, z - rect.yMin) : new Vector2(x, z) * 0.25f;
                    uv1[i] = new Vector2(rect.width, rect.height);
                }
            }

            var triangles = new List<int>((xCount - 1) * (zCount - 1) * 6);
            for (var iz = 0; iz < zCount - 1; iz++)
            {
                for (var ix = 0; ix < xCount - 1; ix++)
                {
                    var middle = new Vector2(rect.xMin + ((ix + 0.5f) * dx), rect.yMin + ((iz + 0.5f) * dz));
                    if (keep != null && !keep(middle))
                    {
                        continue;
                    }

                    var a = (iz * xCount) + ix;
                    triangles.Add(a);
                    triangles.Add(a + xCount);
                    triangles.Add(a + 1);
                    triangles.Add(a + 1);
                    triangles.Add(a + xCount);
                    triangles.Add(a + xCount + 1);
                }
            }

            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.uv2 = uv1;
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
