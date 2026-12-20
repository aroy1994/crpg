using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Unity.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Crpg.Editor
{
    /// <summary>
    /// T-2: turns the Blender kit (Tools/Blender/build_kit.py, exported to Art/Generated/&lt;Category&gt;/*.fbx) into
    /// prefabs the scene builders place: the kit materials (painted world shader with vertex colors, plus warm glow and
    /// violet rune glow), a collider that fits the piece, a Fadeable on anything above head height, and a flickering
    /// light in lanterns. Rebuilt in place, so scenes keep their prefab links.
    /// Batch mode: -executeMethod Crpg.Editor.KitLibrary.BuildFromCommandLine
    /// </summary>
    public static class KitLibrary
    {
        public const string GeneratedFolder = "Assets/_Project/Art/Generated";
        public const string PrefabFolder = GeneratedFolder + "/Prefabs";
        public const string MaterialFolder = GeneratedFolder + "/Materials";

        /// <summary>Pieces you walk over or through: no collider (grass, puddles, small things on tables).</summary>
        private static readonly HashSet<string> NoCollider = new HashSet<string>
        {
            "elder_floor_rings", "elder_floor_rings_cracked",
            "grass_patch", "flower_patch", "mud_puddle", "rail_straight", "rail_end", "fuse_coil", "pickaxe", "lantern_hanging",
            "sealed_order", "ledger", "letters", "banner_badge", "candle_cluster", "mine_beam", "laundry_line",
            "mine_support_frame", "ladder",
            "hanging_sign_board", "washing_posts", "washing_shirt", "washing_sheet", "washing_trousers", "washing_cloth_red",
        };

        public const string SmokePoint = "Smoke Point";

        /// <summary>
        /// Where each building's chimney comes out (local, Unity axes: the FBX arrives turned half a circle, so Blender's
        /// x and y both change sign). The scene builders put smoke there.
        /// </summary>
        private static readonly Dictionary<string, Vector3[]> Chimneys = new Dictionary<string, Vector3[]>
        {
            ["house_small_a"] = new[] { new Vector3(-2f, 6.8f, -0.75f) },
            ["house_small_b"] = new[] { new Vector3(1.5f, 6.8f, -0.75f) },
            ["house_long"] = new[] { new Vector3(-3.5f, 9.8f, -0.9f) },
            ["thorne_manor"] = new[] { new Vector3(4.5f, 9.8f, -1.35f) },
            ["counting_house"] = new[] { new Vector3(3f, 9.8f, -1.05f) },
            ["guildhall"] = new[] { new Vector3(-4f, 9.8f, -1.2f) },
            ["lucky_strike"] = new[] { new Vector3(-3f, 9.8f, -2f) },
            ["chimney"] = new[] { new Vector3(0f, 4.8f, 0f) },
        };

        /// <summary>Trees and posts block only at the trunk, not under the whole crown.</summary>
        private static readonly HashSet<string> TrunkOnly = new HashSet<string>
        {
            "tree_a", "tree_b", "tree_c", R3Trees.DellA, R3Trees.DellB, R3Trees.DellPine,
            R3Trees.DellOak1, R3Trees.DellOak2, R3Trees.DellOak3, R3Trees.DellWillow1, R3Trees.DellWillow2, R3Trees.DellWillow3, R3Trees.DellBirch1, R3Trees.DellBirch2, R3Trees.DellBirch3,
            "banner_pole", "lantern_post",
        };

        /// <summary>Whether this piece blocks only at its trunk (a 0.6 m post), so the party walks under its crown.</summary>
        public static bool BlocksAtTrunkOnly(string name) => TrunkOnly.Contains(name);

        /// <summary>Pieces with a light of their own (warm, flickering).</summary>
        private static readonly Dictionary<string, (Vector3 at, float range, float intensity)> Lights = new Dictionary<string, (Vector3, float, float)>
        {
            ["lantern_post"] = (new Vector3(0.42f, 1.4f, 0f), 7f, 1.6f),
            ["lantern_hanging"] = (new Vector3(0f, 0.15f, 0f), 6f, 1.4f),
            ["candle_cluster"] = (new Vector3(0f, 0.45f, 0f), 3.5f, 0.8f),
            // CC-0b: dropped torches still burning (The Night Before).
            ["torch_dropped_lit"] = (new Vector3(0.2f, 0.25f, 0f), 4f, 1f),
            ["torches_scattered"] = (new Vector3(0f, 0.25f, 0f), 4.5f, 1f),
        };

        /// <summary>T-6: Elder pieces lit by cold ward-light (blue-white; the cracked stone flickers, the intact ones don't).</summary>
        private static readonly Dictionary<string, (Vector3 at, float range, float intensity, bool flicker)> WardLights =
            new Dictionary<string, (Vector3, float, float, bool)>
            {
                ["ward_stone_whole"] = (new Vector3(0f, 1.2f, 0f), 6f, 1.4f, false),
                ["ward_stone_cracked"] = (new Vector3(0f, 1.2f, 0f), 5f, 0.9f, true),
                ["ward_stone_hero"] = (new Vector3(0f, 1.8f, 0f), 10f, 2f, false),
                ["elder_arch"] = (new Vector3(0f, 2.4f, 0f), 5f, 0.7f, false),
                // CC-0b: the mended stones of the Blender 2 props (the whole stones' light, a little weaker: "mended and still open").
                ["ward_stone_mended"] = (new Vector3(0f, 1.2f, 0f), 6f, 1.2f, false),
                ["ward_stone_hero_mended"] = (new Vector3(0f, 1.8f, 0f), 10f, 1.8f, false),
            };

        [MenuItem("CRPG/Art/Build Kit Prefabs")]
        public static void Build()
        {
            EnsureFolder(PrefabFolder);
            EnsureFolder(MaterialFolder);
            var paint = KitMaterial("Kit Paint", Color.black);
            var glow = KitMaterial("Kit Glow", new Color(1.5f, 0.95f, 0.45f));
            var rune = KitMaterial("Kit Rune", new Color(0.9f, 0.45f, 2.4f));
            var ward = KitMaterial("Kit Ward", new Color(1.1f, 1.5f, 2.4f));
            var byName = new Dictionary<string, Material> { ["Paint"] = paint, ["Glow"] = glow, ["Rune"] = rune, ["Ward"] = ward };

            Cache.Clear();
            var count = 0;
            foreach (var path in AssetDatabase.FindAssets("t:Model", new[] { GeneratedFolder }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p))
            {
                var category = Path.GetFileName(Path.GetDirectoryName(path));
                var name = Path.GetFileNameWithoutExtension(path);
                if (MeshyCharacterImporter.IsCharacterPath(path.Replace('\\', '/')))
                {
                    continue; // CC-0b: characters have prefabs of their own (MeshyCharacterBuilder), not kit prefabs
                }

                if (category == "Figures")
                {
                    continue; // U-4: creature figures are put on combatants by the greybox builder, not placed as props
                }

                // X-4: the bot's kits keep their own baked materials and are placed from their models (BotKitImporter);
                // kit prefabs with our paint material would look wrong. (A W-1 run made these by mistake, in
                // Prefabs/Models; that folder is git-ignored and left on disk.)
                // AA-2: the same goes for Y-1's Blender sets (placed from their models, with their baked materials).
                // Some of their pieces share a name with an older kit piece (barrel, crate_small, pickaxe).
                if (path.Replace('\\', '/').Contains("/Generated/Bot/") || path.Replace('\\', '/').Contains("/Generated/Blender/"))
                {
                    continue;
                }

                MakePrefab(path, category, name, byName);
                count++;
            }

            // CC-0b: the Blender 2 rebuilds get prefabs of their own beside these (when their files are on this
            // computer); Find() then prefers them. The old prefabs above are still built: they are the fallback, and
            // the new ones copy their colliders.
            var rebuilt = Blender2Prefabs.Build();

            // QB-13: the Dellwood trees (r3 art pass), after the old trees whose colliders they copy.
            var trees = R3Trees.Build();
            AssetDatabase.SaveAssets();
            Debug.Log($"Built {count} kit prefabs, {rebuilt} Blender 2 prefabs and {trees} Dellwood trees");
        }

        public static void BuildFromCommandLine()
        {
            try
            {
                AssetDatabase.Refresh();
                Build();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static string PrefabPath(string category, string name) => $"{PrefabFolder}/{category}/{name}.prefab";

        /// <summary>
        /// CC-0b: false keeps every scene on the old flat-colour pieces even when the Blender 2 rebuilds are here
        /// (rollback, or a before-and-after pair). Batch mode: add <c>-oldKit</c> to the command line.
        /// </summary>
        public static bool UseBlender2 { get; set; } = !Environment.GetCommandLineArgs().Contains("-oldKit");

        /// <summary>
        /// The kit prefab with this name, from any category. CC-0b: the Blender 2 rebuild of the same name when its
        /// prefab and model are on this computer (same size, pivot and colliders), otherwise the old tracked piece.
        /// </summary>
        public static GameObject Find(string name)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null)
            {
                return cached;
            }

            var found = FindBlender2(name) ?? FindOld(name);
            return found == null ? throw new InvalidOperationException($"No kit prefab '{name}': run CRPG > Art > Build Kit Prefabs.")
                : Cache[name] = found;
        }

        /// <summary>Whether <see cref="Find"/> would find it. The Blender 2 props with no old piece exist only where their files are.</summary>
        public static bool Has(string name)
        {
            return Cache.TryGetValue(name, out var cached) && cached != null || FindBlender2(name) != null || FindOld(name) != null;
        }

        private static GameObject FindBlender2(string name)
        {
            var path = UseBlender2 ? Blender2Names.FindPrefab(name, File.Exists) : null;
            return path == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>The old kit's prefab with this name (the flat-colour piece tracked in the repository), or null.</summary>
        public static GameObject FindOld(string name)
        {
            // QB-13: a Dellwood tree's prefab is committed but its model is not: without the model it isn't there.
            if (!R3Trees.ModelPresent(name, File.Exists))
            {
                return null;
            }

            var guid = AssetDatabase.FindAssets($"{name} t:Prefab", new[] { PrefabFolder })
                .Where(g => !AssetDatabase.GUIDToAssetPath(g).Replace('\\', '/').Contains(StrayFolder)) // leftovers made by mistake, same names
                .Where(g => !AssetDatabase.GUIDToAssetPath(g).Replace('\\', '/').StartsWith(Blender2Names.PrefabFolder + "/", StringComparison.Ordinal))
                .FirstOrDefault(g => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == name);
            return guid == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
        }

        /// <summary>Prefabs once made here for models that are placed straight from their files (git-ignored, left on disk).</summary>
        private const string StrayFolder = "/Prefabs/Models/";

        private static readonly Dictionary<string, GameObject> Cache = new Dictionary<string, GameObject>();

        /// <summary>
        /// Makes one kit prefab. CC-0b: with <paramref name="materials"/> null the model keeps its own materials (the
        /// Blender 2 pieces); <paramref name="prefabPath"/> saves it somewhere other than the old kit's place; and with
        /// <paramref name="oldPrefab"/> the colliders and the fading come from the old piece, so nothing changes where
        /// anyone can walk, what blocks the NavMesh bake or which walls fade.
        /// </summary>
        internal static void MakePrefab(string modelPath, string category, string name, Dictionary<string, Material> materials, string prefabPath = null, GameObject oldPrefab = null)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var root = new GameObject(name);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance.name = "Model";
            if (materials != null)
            {
                foreach (var renderer in root.GetComponentsInChildren<Renderer>())
                {
                    renderer.sharedMaterials = renderer.sharedMaterials
                        .Select(m => m != null && materials.TryGetValue(m.name.Replace(" (Instance)", string.Empty), out var kit) ? kit : materials["Paint"])
                        .ToArray();
                }
            }

            var bounds = BoundsOf(root);
            if (oldPrefab != null)
            {
                foreach (var old in oldPrefab.GetComponents<BoxCollider>())
                {
                    Box(root, old.center, old.size);
                }

                if (oldPrefab.GetComponent<Fadeable>() != null)
                {
                    root.AddComponent<Fadeable>();
                }
            }
            else
            {
                AddCollider(root, name, category, bounds);
                if (bounds.max.y >= 1.8f && !NoCollider.Contains(name))
                {
                    root.AddComponent<Fadeable>();
                }
            }

            if (Lights.TryGetValue(name, out var spec))
            {
                var light = new GameObject("Light").AddComponent<Light>();
                light.transform.SetParent(root.transform, false);
                light.transform.localPosition = spec.at;
                light.type = LightType.Point;
                light.color = new Color(1f, 0.68f, 0.38f);
                light.range = spec.range;
                light.intensity = spec.intensity;
                light.shadows = LightShadows.None;
                light.gameObject.AddComponent<LightFlicker>();
            }

            if (WardLights.TryGetValue(name, out var cold))
            {
                var light = new GameObject("Ward Light").AddComponent<Light>();
                light.transform.SetParent(root.transform, false);
                light.transform.localPosition = cold.at;
                light.type = LightType.Point;
                light.color = new Color(0.75f, 0.85f, 1f);
                light.range = cold.range;
                light.intensity = cold.intensity;
                light.shadows = LightShadows.None;
                if (cold.flicker)
                {
                    light.gameObject.AddComponent<LightFlicker>();
                }
            }

            if (Chimneys.TryGetValue(name, out var chimneys))
            {
                foreach (var at in chimneys)
                {
                    var point = new GameObject(SmokePoint).transform;
                    point.SetParent(root.transform, false);
                    point.localPosition = at;
                }
            }

            if (name == "mill_wheel")
            {
                root.AddComponent<SlowSpin>();
            }

            prefabPath ??= PrefabPath(category, name);
            EnsureFolder(Path.GetDirectoryName(prefabPath).Replace('\\', '/'));
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
        }

        private static void AddCollider(GameObject root, string name, string category, Bounds bounds)
        {
            if (NoCollider.Contains(name))
            {
                return;
            }

            if (name == "lucky_strike")
            {
                // The taproom opens to the street: the back, the sides and the bar block, the front doesn't. The FBX
                // comes in turned half a circle, so a building's front faces +Z and its back wall is at -Z.
                Box(root, new Vector3(0f, 1.5f, -4f), new Vector3(10f, 3f, 0.4f));
                Box(root, new Vector3(-5f, 1.5f, 0f), new Vector3(0.4f, 3f, 8f));
                Box(root, new Vector3(5f, 1.5f, 0f), new Vector3(0.4f, 3f, 8f));
                Box(root, new Vector3(0f, 0.5f, -3.4f), new Vector3(6f, 1f, 0.6f));
                return;
            }

            if (name == "elder_arch")
            {
                // T-6: a ring arch: only its two sides block; the way through stays open.
                Box(root, new Vector3(-2.1f, 2.2f, 0f), new Vector3(0.8f, 4.4f, 1f));
                Box(root, new Vector3(2.1f, 2.2f, 0f), new Vector3(0.8f, 4.4f, 1f));
                return;
            }

            if (TrunkOnly.Contains(name))
            {
                Box(root, new Vector3(0f, 1f, 0f), new Vector3(0.6f, 2f, 0.6f));
                return;
            }

            // Buildings block up to the eaves inside their walls, not under the roof's overhang.
            var shrink = category == "Town" || category == "Story" && bounds.size.x > 6f ? 0.6f : 0f;
            var size = new Vector3(Mathf.Max(0.2f, bounds.size.x - shrink), Mathf.Min(bounds.size.y, 4f), Mathf.Max(0.2f, bounds.size.z - shrink));
            Box(root, new Vector3(bounds.center.x, size.y / 2f, bounds.center.z), size);
        }

        private static void Box(GameObject root, Vector3 center, Vector3 size)
        {
            var box = root.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        internal static Bounds BoundsOf(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1))
            {
                bounds.Encapsulate(renderer.bounds);
            }

            return bounds;
        }

        private static Material KitMaterial(string name, Color glow)
        {
            var path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find(GreyboxBuilder.WorldShader);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_VertexColors", 1f);
            material.EnableKeyword("_VERTEX_COLORS");
            material.SetColor("_EmissionColor", glow);
            EditorUtility.SetDirty(material);
            // CC-1: while the lit look is live, the material is turned into its lit form here (ArtLookConverter).
            Art.ArtLookConverter.Finish(material);
            return material;
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }

    /// <summary>T-2: import settings for the Blender kit: meters, no animation, cameras or lights, materials by name.</summary>
    public sealed class KitModelImporter : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(KitLibrary.GeneratedFolder, StringComparison.Ordinal))
            {
                return;
            }

            // CC-0b: the Meshy characters live under the same root but are rigged humanoids with their own import
            // settings. A project-wide reimport (any new postprocessor causes one) used to strip their rigs here.
            // MQ-7 / MQ-13: so are the Meshy animals (MeshyAnimalModelImporter sets theirs).
            if (MeshyCharacterImporter.IsCharacterPath(assetPath) || MeshyAnimalImport.IsAnimalPath(assetPath))
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.isReadable = false;
            importer.addCollider = false;
        }
    }
}
