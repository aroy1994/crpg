using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Crpg.Unity.Session;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Crpg.Editor.Dressing
{
    /// <summary>
    /// QB-1: the marks on the ground that say people live and work here, laid on the shaped ground of the slice's
    /// scenes as painted decals (one atlas, Tools/Art/build-ground-decals.mjs; two materials, matte and wet):
    /// - a soft dark contact patch at the foot of every prop standing on the ground, so nothing looks pasted on;
    /// - wheel ruts along the unpaved roads and the camp track;
    /// - puddles in the hollows of the ground (found from the walkable collider: lower than the ground around);
    /// - ash at fires and the forge, oil under carts and wagons, spilled grain by sacks and the mill, straw by hay,
    ///   fallen leaves round tree trunks;
    /// - trodden mud and a few footprints outside every door and way out.
    /// The decals are grids bent over the ground, merged into one mesh per 32 m square and material (a handful of
    /// draw calls a scene). Runs after everything is placed (Batch12Rebuild). Report: Logs/ground-decals.txt.
    /// </summary>
    public static class GroundDecalPlacer
    {
        public const string RootName = "Ground Decals";
        public const string Folder = "Assets/_Project/Art/Generated/Decals";
        public const string AtlasPath = Folder + "/T_GroundDecals.png";

        /// <summary>The atlas cells, in the order build-ground-decals.mjs paints them (4 x 4 cells, from the bottom left).</summary>
        public enum Slot
        {
            Puddle = 0,
            Ruts = 1,
            Grain = 2,
            Ash = 3,
            Oil = 4,
            Footprints = 5,
            Foot = 6,
            Trampled = 7,
            Straw = 8,
            Leaves = 9,
        }

        public const int AtlasGrid = 4;

        /// <summary>Which scenes get decals.</summary>
        public static readonly string[] Scenes = { SceneNames.Silverdell, SceneNames.Opening, SceneNames.MineUpperWorkings };

        /// <summary>The most puddles one scene gets (they are the most eye-catching mark).</summary>
        public const int MaxPuddles = 24;

        /// <summary>A hollow this much lower than the ground 1.4 m around it holds a puddle.</summary>
        public const float PuddleDepth = 0.035f;

        private const float ChunkSize = 32f;
        private const float Lift = 0.018f;

        public struct Decal
        {
            public Vector2 At;
            public Vector2 Size;
            public float Yaw;
            public Slot Slot;
        }

        private static readonly Regex AshName = new Regex(@"fire|forge|hearth|brazier|smithy|charcoal", RegexOptions.IgnoreCase);
        // Round 3: a shop sign or notice that names a forge or smithy is not a fire (an ash patch at a signpost read as a
        // puddle with a pale halo).
        private static readonly Regex NotAshName = new Regex(@"sign|board|notice|post|lamp|lantern", RegexOptions.IgnoreCase);
        private static readonly Regex OilName = new Regex(@"cart|wagon|barrow", RegexOptions.IgnoreCase);
        private static readonly Regex GrainName = new Regex(@"sack|grain|flour|produce|basket|mill", RegexOptions.IgnoreCase);
        private static readonly Regex StrawName = new Regex(@"hay|straw|stable|manger|bale", RegexOptions.IgnoreCase);
        private static readonly Regex DoorName = new Regex(@"^exit |door", RegexOptions.IgnoreCase);

        /// <summary>Not props: the ground itself, markers, effects and the other ground dressing.</summary>
        private static readonly string[] NotProps =
        {
            "Ground", "Valley", "Backdrop", "Wear", "Cobbles", "Indoor Floor", "Mine Dark", "Dark Ground", "Label", "Place ", "Exit ", "Water", "Silverrun",
        };

        [MenuItem("Crpg/World/Place Ground Decals")]
        public static void PlaceAll()
        {
            var report = new StringBuilder();
            report.AppendLine($"QB-1 ground decals {DateTime.Now:yyyy-MM-dd HH:mm}");
            var atlas = EnsureAtlas();
            if (atlas == null)
            {
                report.AppendLine($"!! no atlas at {AtlasPath}: run node Tools/Art/build-ground-decals.mjs first");
                Write(report);
                return;
            }

            var matte = EnsureMaterial("M_GroundDecals", atlas, false);
            var wet = EnsureMaterial("M_GroundDecals_Wet", atlas, true);
            foreach (var sceneName in Scenes)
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

                Physics.SyncTransforms();
                var decals = Plan(sceneName, scene);
                // QB-2 (W): nothing painted on the ground over or at the edge of the water (the river bed sits below the
                // water, and a mark laid on it, or on the bank lip, would float on the surface or show through it).
                var water = WaterFootprint.Of(scene);
                var dry = decals.Count;
                decals = decals.Where(d => !OverWater(water, d)).ToList();
                var wetDropped = dry - decals.Count;
                var root = new GameObject(RootName);
                // QB-4 round 2: the planning above reads the walk collider (puddles in its hollows); the decals are bent
                // over the ground that is drawn, so the painted ground never shows through them (DrawnGround).
                var drawn = DrawnGround.AddTemporary(scene);
                int chunks;
                try
                {
                    chunks = Build(root, sceneName, decals, matte, wet);
                }
                finally
                {
                    DrawnGround.Remove(drawn);
                }
                report.AppendLine($"{sceneName}: {wetDropped} decals left off the water ({water.TriangleCount} water triangles)");
                report.AppendLine($"{sceneName}: {decals.Count} decals in {chunks} meshes ("
                    + string.Join(", ", decals.GroupBy(d => d.Slot).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}")) + ")");
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Write(report);
        }

        private static void Write(StringBuilder report)
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText(Path.Combine("Logs", "ground-decals.txt"), report.ToString());
            Debug.Log(report.ToString());
        }

        // ---- Atlas ----

        /// <summary>A cell's UV rectangle, pulled in by two texels so mipmaps never borrow from the next cell.</summary>
        public static Rect SlotRect(Slot slot, int atlasSize = 1024)
        {
            var cell = 1f / AtlasGrid;
            var inset = 2f / atlasSize;
            var i = (int)slot;
            return new Rect(((i % AtlasGrid) * cell) + inset, ((i / AtlasGrid) * cell) + inset, cell - (2f * inset), cell - (2f * inset));
        }

        /// <summary>Wet marks (water, oil) catch the light; the rest are matte.</summary>
        public static bool IsWet(Slot slot) => slot == Slot.Puddle || slot == Slot.Oil;

        private static Texture2D EnsureAtlas()
        {
            var importer = AssetImporter.GetAtPath(AtlasPath) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(AtlasPath);
                importer = AssetImporter.GetAtPath(AtlasPath) as TextureImporter;
            }

            if (importer == null)
            {
                return null;
            }

            if (!importer.alphaIsTransparency || importer.wrapMode != TextureWrapMode.Clamp || importer.maxTextureSize != 1024)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 1024;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
        }

        private static Material EnsureMaterial(string name, Texture2D atlas, bool wet)
        {
            var path = $"{Folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var made = material == null;
            if (made)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            }

            // The same transparent set-up as DressingPlacer's wear patches (plain alpha blending, no preserved specular).
            material.SetTexture("_BaseMap", atlas);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", wet ? 0.85f : 0.08f);
            // Round 3: the gloss follows the mark's alpha (Lit's "smoothness from albedo alpha"), so a puddle's thin damp
            // rim stays matte instead of catching the sky as a pale halo; only the water itself shines.
            material.SetFloat("_SmoothnessTextureChannel", wet ? 1f : 0f);
            if (wet)
            {
                material.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            }
            else
            {
                material.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            }

            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetFloat("_BlendModePreserveSpecular", 0f);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.SetFloat("_EnvironmentReflections", wet ? 1f : 0f);
            material.SetFloat("_SpecularHighlights", wet ? 1f : 0f);
            material.SetFloat("_ReceiveShadows", 1f);
            // Over the wear patches (Transparent - 50), under everything else see-through.
            material.renderQueue = (int)RenderQueue.Transparent - 48;
            if (made)
            {
                Directory.CreateDirectory(Folder);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                EditorUtility.SetDirty(material);
            }

            return material;
        }

        // ---- Where the ground is ----

        /// <summary>A collider that is ground (the shaped walk meshes, the valley, floors), not a thing standing on it.</summary>
        private static bool IsGround(Collider collider)
        {
            var name = collider.name;
            return name.StartsWith("Ground", StringComparison.Ordinal) || name.StartsWith("Valley Ground", StringComparison.Ordinal)
                || name.IndexOf("Floor", StringComparison.Ordinal) >= 0;
        }

        /// <summary>The ground under (x, z) at or below <paramref name="below"/>: its height and normal; false where there is none.</summary>
        public static bool GroundAt(float x, float z, float below, out float height, out Vector3 normal)
        {
            height = 0f;
            normal = Vector3.up;
            var found = false;
            // Round 2: the ray must reach well below the start, however high that is (round 1's fixed 80 m never got
            // down from 200 m, so no road mark, puddle or leaf was laid and no decal mesh was built).
            var top = below + 0.6f;
            foreach (var hit in Physics.RaycastAll(new Vector3(x, top, z), Vector3.down, top + 60f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!IsGround(hit.collider) || (found && hit.point.y <= height))
                {
                    continue;
                }

                height = hit.point.y;
                normal = hit.normal;
                found = true;
            }

            return found;
        }

        /// <summary>Something stands on the ground at (x, z) (a stall, a crate, a wall): no road mark or puddle there.</summary>
        private static bool Blocked(float x, float z, float ground)
        {
            return Physics.Raycast(new Vector3(x, ground + 4f, z), Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore)
                && !IsGround(hit.collider) && hit.point.y > ground + 0.1f;
        }

        // ---- Planning ----

        private sealed class Prop
        {
            public string Name;
            public Bounds Bounds;
        }

        private static List<Decal> Plan(string sceneName, UnityEngine.SceneManagement.Scene scene)
        {
            var random = new System.Random(sceneName.Aggregate(41, (h, c) => (h * 31) + c));
            float Next() => (float)random.NextDouble();
            var decals = new List<Decal>();
            var props = Props(scene);
            var trees = new List<Vector2>();

            foreach (var prop in props)
            {
                var b = prop.Bounds;
                var at = new Vector2(b.center.x, b.center.z);
                if (GroundShaper.IsTree(prop.Name))
                {
                    trees.Add(at);
                    continue;
                }

                var area = b.size.x * b.size.z;
                if (b.size.y < 0.12f || area < 0.05f || area > 12f || Mathf.Max(b.size.x, b.size.z) > 5f
                    || !GroundAt(at.x, at.y, b.min.y + 0.3f, out var ground, out _) || b.min.y > ground + 0.2f)
                {
                    continue;
                }

                // The contact patch: a little wider than the prop's foot, darkest under it.
                decals.Add(new Decal { At = at, Size = new Vector2((b.size.x * 1.45f) + 0.35f, (b.size.z * 1.45f) + 0.35f), Slot = Slot.Foot });

                if (AshName.IsMatch(prop.Name) && !NotAshName.IsMatch(prop.Name))
                {
                    decals.Add(new Decal { At = at, Size = Vector2.one * (2.2f + Next()), Yaw = Next() * 360f, Slot = Slot.Ash });
                }
                else if (OilName.IsMatch(prop.Name))
                {
                    decals.Add(new Decal { At = at + (Random2(Next) * 0.4f), Size = Vector2.one * (1.1f + (Next() * 0.5f)), Yaw = Next() * 360f, Slot = Slot.Oil });
                }
                else if (GrainName.IsMatch(prop.Name) && Next() < 0.6f)
                {
                    var away = Random2(Next).normalized;
                    decals.Add(new Decal { At = at + (away * ((Mathf.Max(b.size.x, b.size.z) * 0.5f) + 0.3f)), Size = Vector2.one * (0.9f + (Next() * 0.4f)), Yaw = Next() * 360f, Slot = Slot.Grain });
                }
                else if (StrawName.IsMatch(prop.Name))
                {
                    decals.Add(new Decal { At = at + (Random2(Next) * 0.8f), Size = Vector2.one * (1.4f + (Next() * 0.6f)), Yaw = Next() * 360f, Slot = Slot.Straw });
                }
            }

            foreach (var tree in trees)
            {
                for (var i = 0; i < 2; i++)
                {
                    var spot = tree + (Random2(Next).normalized * (1f + (Next() * 1.6f)));
                    if (GroundAt(spot.x, spot.y, 200f, out _, out _))
                    {
                        decals.Add(new Decal { At = spot, Size = Vector2.one * (1.4f + Next()), Yaw = Next() * 360f, Slot = Slot.Leaves });
                    }
                }
            }

            Doors(scene, decals, Next);
            foreach (var (from, to) in RutLines(sceneName))
            {
                Ruts(decals, from, to, Next);
            }

            Puddles(sceneName, decals, Next);
            return decals;
        }

        /// <summary>A decal any of whose corners or middle is on the water or within 0.3 m of it.</summary>
        private static bool OverWater(WaterFootprint water, Decal decal)
        {
            var yaw = decal.Yaw * Mathf.Deg2Rad;
            var right = new Vector2(Mathf.Cos(yaw), -Mathf.Sin(yaw)) * (decal.Size.x * 0.5f);
            var forward = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw)) * (decal.Size.y * 0.5f);
            foreach (var p in new[] { decal.At, decal.At + right + forward, decal.At + right - forward, decal.At - right + forward, decal.At - right - forward })
            {
                if (water.Near(p.x, p.y, 0.3f))
                {
                    return true;
                }
            }

            return false;
        }

        private static Vector2 Random2(Func<float> next) => new Vector2(next() - 0.5f, next() - 0.5f) * 2f;

        /// <summary>The props of a scene, one per prefab or object, with their whole bounds (characters left out).</summary>
        private static List<Prop> Props(UnityEngine.SceneManagement.Scene scene)
        {
            var owners = new Dictionary<Transform, Bounds>();
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == RootName || root.name == GroundCoverPlacer.RootName || root.name.StartsWith("Label", StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(false))
                {
                    if (!renderer.enabled || NotProps.Any(n => renderer.name.StartsWith(n, StringComparison.Ordinal))
                        || renderer.GetComponentInParent<Animator>() != null || renderer.GetComponentInParent<UnityEngine.AI.NavMeshAgent>() != null)
                    {
                        continue;
                    }

                    var material = renderer.sharedMaterial;
                    if (material != null && material.name.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        continue;
                    }

                    var prefab = PrefabUtility.GetOutermostPrefabInstanceRoot(renderer.gameObject);
                    var owner = prefab != null ? prefab.transform : renderer.transform;
                    owners[owner] = owners.TryGetValue(owner, out var b) ? Grow(b, renderer.bounds) : renderer.bounds;
                }
            }

            return owners.Select(o => new Prop { Name = o.Key.name, Bounds = o.Value }).ToList();
        }

        private static Bounds Grow(Bounds a, Bounds b)
        {
            a.Encapsulate(b);
            return a;
        }

        /// <summary>Outside each door and way out: trodden mud, then a short trail of footprints toward open ground.</summary>
        private static void Doors(UnityEngine.SceneManagement.Scene scene, List<Decal> decals, Func<float> next)
        {
            var doors = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(false))
                .Where(t => DoorName.IsMatch(t.name) && (t.GetComponent<Collider>() != null || t.GetComponent<Renderer>() != null))
                .Select(t => t.position).ToList();
            var used = new List<Vector2>();
            foreach (var door in doors)
            {
                var at = new Vector2(door.x, door.z);
                if (used.Any(u => (u - at).sqrMagnitude < 4f) || !GroundAt(at.x, at.y, door.y + 1f, out var ground, out _))
                {
                    continue;
                }

                used.Add(at);
                // The way out: the direction with the most open ground in front of it.
                var best = Vector2.zero;
                var bestFree = -1f;
                for (var i = 0; i < 8; i++)
                {
                    var dir = new Vector2(Mathf.Sin(i * Mathf.PI / 4f), Mathf.Cos(i * Mathf.PI / 4f));
                    var free = Physics.Raycast(new Vector3(at.x, ground + 0.6f, at.y) + (new Vector3(dir.x, 0f, dir.y) * 0.8f), new Vector3(dir.x, 0f, dir.y), out var hit, 4f, ~0, QueryTriggerInteraction.Ignore)
                        ? hit.distance : 4f;
                    if (free > bestFree)
                    {
                        bestFree = free;
                        best = dir;
                    }
                }

                if (bestFree < 1.5f)
                {
                    continue;
                }

                var yaw = Mathf.Atan2(best.x, best.y) * Mathf.Rad2Deg;
                // Round 2 (owner): trodden mud is a quiet darkening, small, and not at every door.
                if (next() < 0.6f)
                {
                    decals.Add(new Decal { At = at + (best * 1.2f), Size = new Vector2(1.5f, 1.3f), Yaw = yaw + ((next() - 0.5f) * 40f), Slot = Slot.Trampled });
                }

                decals.Add(new Decal { At = at + (best * 2.2f), Size = new Vector2(0.8f, 2f), Yaw = yaw + ((next() - 0.5f) * 20f), Slot = Slot.Footprints });
            }
        }

        /// <summary>The middles of the unpaved roads wheels use (Old Dell's street is cobbled; the mine track has rails).</summary>
        public static IEnumerable<(Vector2 from, Vector2 to)> RutLines(string sceneName)
        {
            if (sceneName == SceneNames.Silverdell)
            {
                yield return (new Vector2(-8f, 0.2f), new Vector2(39f, -0.2f));       // the main street, east of the cobbles
                yield return (new Vector2(0.3f, -38f), new Vector2(-0.2f, -3.5f));    // the Ravensmoor road
                yield return (new Vector2(5f, -30f), new Vector2(20f, -30f));         // the track to the camp
            }
            else if (sceneName == SceneNames.Opening)
            {
                yield return (new Vector2(-42f, -1.2f), new Vector2(-15f, -0.8f));    // the camp track
            }
        }

        private static void Ruts(List<Decal> decals, Vector2 from, Vector2 to, Func<float> next)
        {
            // Round 3 (owner: "read as rails"): the wheel line wanders gently from side to side (two slow waves, each
            // piece turned to follow it), and some pieces are left out, so the ruts come and go along the street.
            const float piece = 4f;
            var along = (to - from).normalized;
            var across = new Vector2(along.y, -along.x);
            var length = Vector2.Distance(from, to);
            var yaw = Mathf.Atan2(along.x, along.y) * Mathf.Rad2Deg;
            var phase = next() * 6.28f;
            var phase2 = next() * 6.28f;
            float Wander(float d) => (Mathf.Sin((d * 0.09f) + phase) * 0.35f) + (Mathf.Sin((d * 0.23f) + phase2) * 0.12f);
            var skipped = false;
            for (var d = piece * 0.5f; d < length; d += piece * 0.8f)
            {
                // A gap here and there, never two in a row (a run of gaps would read as the ruts ending).
                if (!skipped && d > piece && next() < 0.22f)
                {
                    skipped = true;
                    continue;
                }

                skipped = false;
                var at = from + (along * d) + (across * Wander(d));
                if (!GroundAt(at.x, at.y, 200f, out var ground, out _) || Blocked(at.x, at.y, ground))
                {
                    continue;
                }

                var turn = Mathf.Atan((Wander(d + 0.5f) - Wander(d - 0.5f)) / 1f) * Mathf.Rad2Deg;
                // 2.2 m wide: the two tracks (at a quarter and three quarters across) run about 1.0 m apart, a cart's gauge.
                var width = 2.2f * (0.92f + (next() * 0.16f));
                decals.Add(new Decal { At = at, Size = new Vector2(width, piece * (0.9f + (next() * 0.2f))), Yaw = yaw + turn + ((next() - 0.5f) * 2f), Slot = Slot.Ruts });
            }
        }

        /// <summary>Puddles in the hollows: a spot lower than the ground round it, on the walkable shaped ground.</summary>
        private static void Puddles(string sceneName, List<Decal> decals, Func<float> next)
        {
            var area = sceneName == SceneNames.Silverdell ? new Rect(-60f, -40f, 120f, 80f)
                : sceneName == SceneNames.Opening ? new Rect(-44f, -14f, 125f, 60f)
                : new Rect(-5f, -40f, 90f, 82f);
            var found = new List<(Vector2 at, float depth)>();
            for (var z = area.yMin + 1f; z < area.yMax - 1f; z += 1.25f)
            {
                for (var x = area.xMin + 1f; x < area.xMax - 1f; x += 1.25f)
                {
                    if (!GroundAt(x, z, 200f, out var h, out _))
                    {
                        continue;
                    }

                    var around = 0f;
                    var lowest = float.MaxValue;
                    var count = 0;
                    for (var i = 0; i < 6; i++)
                    {
                        var a = i * Mathf.PI / 3f;
                        if (GroundAt(x + (Mathf.Cos(a) * 1.4f), z + (Mathf.Sin(a) * 1.4f), h + 1f, out var r, out _))
                        {
                            around += r;
                            lowest = Mathf.Min(lowest, r);
                            count++;
                        }
                    }

                    // A bowl: lower than the ground on every side, not just the foot of a slope or the bottom of a swale.
                    var depth = count == 6 ? (around / 6f) - h : 0f;
                    if (depth >= PuddleDepth && lowest - h >= PuddleDepth * 0.35f && !Blocked(x, z, h))
                    {
                        found.Add((new Vector2(x, z), depth));
                    }
                }
            }

            // The deepest first, kept apart, so a few clear puddles rather than a rash of them.
            var kept = new List<Vector2>();
            foreach (var (at, depth) in found.OrderByDescending(f => f.depth))
            {
                if (kept.Count >= MaxPuddles || kept.Any(k => (k - at).sqrMagnitude < 6f * 6f))
                {
                    continue;
                }

                kept.Add(at);
                var size = Mathf.Lerp(1.1f, 2.6f, Mathf.Clamp01((depth - PuddleDepth) / 0.1f)) * (0.85f + (next() * 0.3f));
                decals.Add(new Decal { At = at, Size = new Vector2(size, size * (0.75f + (next() * 0.4f))), Yaw = next() * 360f, Slot = Slot.Puddle });
            }
        }

        // ---- Building the meshes ----

        private sealed class MeshParts
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Vector2> Uv = new List<Vector2>();
            public readonly List<int> Triangles = new List<int>();
        }

        private static int Build(GameObject root, string sceneName, List<Decal> decals, Material matte, Material wet)
        {
            const int cells = 4;
            var chunks = new Dictionary<(int, int, bool), MeshParts>();
            foreach (var decal in decals)
            {
                if (!GroundAt(decal.At.x, decal.At.y, 200f, out var centre, out _))
                {
                    continue;
                }

                var key = (Mathf.FloorToInt(decal.At.x / ChunkSize), Mathf.FloorToInt(decal.At.y / ChunkSize), IsWet(decal.Slot));
                if (!chunks.TryGetValue(key, out var parts))
                {
                    parts = new MeshParts();
                    chunks[key] = parts;
                }

                var yaw = decal.Yaw * Mathf.Deg2Rad;
                var right = new Vector3(Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));
                var forward = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
                var uv = SlotRect(decal.Slot);
                var first = parts.Vertices.Count;
                for (var iy = 0; iy <= cells; iy++)
                {
                    for (var ix = 0; ix <= cells; ix++)
                    {
                        var s = ((float)ix / cells) - 0.5f;
                        var t = ((float)iy / cells) - 0.5f;
                        var p = new Vector3(decal.At.x, 0f, decal.At.y) + (right * (s * decal.Size.x)) + (forward * (t * decal.Size.y));
                        var height = centre;
                        var normal = Vector3.up;
                        if (GroundAt(p.x, p.z, centre + 1f, out var h, out var n) && Mathf.Abs(h - centre) < 1f)
                        {
                            height = h;
                            normal = n;
                        }

                        parts.Vertices.Add(new Vector3(p.x, height + Lift, p.z));
                        parts.Normals.Add(normal);
                        parts.Uv.Add(new Vector2(uv.xMin + ((s + 0.5f) * uv.width), uv.yMin + ((t + 0.5f) * uv.height)));
                    }
                }

                for (var iy = 0; iy < cells; iy++)
                {
                    for (var ix = 0; ix < cells; ix++)
                    {
                        var a = first + (iy * (cells + 1)) + ix;
                        parts.Triangles.AddRange(new[] { a, a + cells + 1, a + 1, a + 1, a + cells + 1, a + cells + 2 });
                    }
                }
            }

            KitLibrary.EnsureFolder(Folder + "/Meshes");
            foreach (var old in AssetDatabase.FindAssets("t:Mesh", new[] { Folder + "/Meshes" }).Select(AssetDatabase.GUIDToAssetPath)
                         .Where(p => Path.GetFileName(p).StartsWith(sceneName + " ", StringComparison.Ordinal)))
            {
                AssetDatabase.DeleteAsset(old);
            }

            foreach (var ((cx, cz, isWet), parts) in chunks)
            {
                var name = $"{sceneName} {(isWet ? "wet" : "matte")} {cx}_{cz}";
                var mesh = new Mesh { name = name, indexFormat = parts.Vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(parts.Vertices);
                mesh.SetNormals(parts.Normals);
                mesh.SetUVs(0, parts.Uv);
                mesh.SetTriangles(parts.Triangles, 0);
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, $"{Folder}/Meshes/{name}.asset");
                var go = new GameObject("Decals " + name);
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = isWet ? wet : matte;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                go.isStatic = true;
            }

            return chunks.Count;
        }
    }
}
