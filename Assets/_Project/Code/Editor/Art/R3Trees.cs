using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Crpg.Editor
{
    /// <summary>
    /// QB-13: the Dellwood trees from the r3 art pass (CRPG-blender-out\r3\trees, see its NOTES.md): two broadleaves and
    /// a conifer that stand in for the old round-crowned tree_a, tree_b and tree_c, and (round 2) three oaks and three
    /// willows that stand in for world-biomes-expanded's tree-oak-01..03 and tree-willow-01..03. <see cref="Build"/> copies their FBX
    /// and maps into Art/Generated/Blender/r3-trees (git-ignored there, as every Blender model: only the .meta files,
    /// materials and prefabs are committed), gives them Crpg/World/Lit materials (foliage alpha-cut at 0.5, two-sided,
    /// all of it swaying on the vertex colours), and makes kit prefabs beside the old trees with a LOD group from the
    /// <c>_LOD0/1/2</c> siblings. KitLibrary.Build runs it, so every rebuild keeps them current.
    /// A computer without the files keeps the old trees: <see cref="ModelPresent"/> hides a prefab whose model is missing,
    /// and <see cref="Prefer(string)"/> then gives back the old name.
    /// Batch mode: -executeMethod Crpg.Editor.R3Trees.BuildFromCommandLine [-r3Trees &lt;folder&gt;]
    /// </summary>
    public static class R3Trees
    {
        public const string DellA = "tree_dell_a";
        public const string DellB = "tree_dell_b";
        public const string DellPine = "tree_dell_pine";
        public const string DellOak1 = "tree_dell_oak_1";
        public const string DellOak2 = "tree_dell_oak_2";
        public const string DellOak3 = "tree_dell_oak_3";
        public const string DellWillow1 = "tree_dell_willow_1";
        public const string DellWillow2 = "tree_dell_willow_2";
        public const string DellWillow3 = "tree_dell_willow_3";
        public const string DellBirch1 = "tree_dell_birch_1";
        public const string DellBirch2 = "tree_dell_birch_2";
        public const string DellBirch3 = "tree_dell_birch_3";

        public static readonly string[] Names = { DellA, DellB, DellPine, DellOak1, DellOak2, DellOak3, DellWillow1, DellWillow2, DellWillow3, DellBirch1, DellBirch2, DellBirch3 };

        /// <summary>Where the art pass writes them, from the project folder (so no user name is written down here).</summary>
        public static readonly string DefaultSource = Path.Combine("..", "CRPG-blender-out", "r3", "trees");

        public const string Root = Blender2Names.AssetRoot + "/r3-trees";
        public const string ModelFolder = Root + "/Models";
        public const string TextureFolder = Root + "/Textures";
        public const string MaterialFolder = KitLibrary.MaterialFolder + "/R3Trees";

        /// <summary>Beside the old trees, so <see cref="KitLibrary.FindOld"/> finds them by name like any kit piece.</summary>
        public const string Category = "Nature";

        /// <summary>The old tree each new one stands in for (same size within half a metre, same pivot).</summary>
        private static readonly Dictionary<string, string> Replaces = new Dictionary<string, string>
        {
            ["tree_a"] = DellA,
            ["tree_b"] = DellB,
            ["tree_c"] = DellPine,
            // Round 2: the bot kit's oaks and willows (heights within 0.2 m; tree-oak-02's crown was 0.7 m off its trunk,
            // the new one is centred on it).
            ["tree-oak-01"] = DellOak1,
            ["tree-oak-02"] = DellOak2,
            ["tree-oak-03"] = DellOak3,
            ["tree-willow-01"] = DellWillow1,
            ["tree-willow-02"] = DellWillow2,
            ["tree-willow-03"] = DellWillow3,
            ["tree-birch-01"] = DellBirch1,
            ["tree-birch-02"] = DellBirch2,
            ["tree-birch-03"] = DellBirch3,
        };

        public static bool IsDellTree(string name) => Array.IndexOf(Names, name) >= 0;

        public static string ModelPath(string name) => $"{ModelFolder}/{name}.fbx";

        public static string PrefabPath(string name) => KitLibrary.PrefabPath(Category, name);

        /// <summary>The old tree this one replaces (tree_dell_pine gives tree_c), or null.</summary>
        public static string OldFor(string dellTree) => Replaces.FirstOrDefault(p => p.Value == dellTree).Key;

        /// <summary>False only for a Dellwood tree whose model isn't on this computer (its committed prefab would be empty).</summary>
        public static bool ModelPresent(string name, Func<string, bool> exists) => !IsDellTree(name) || exists(ModelPath(name));

        /// <summary>The Dellwood tree that replaces <paramref name="oldName"/> when <paramref name="has"/> it, else the old name.</summary>
        public static string Prefer(string oldName, Func<string, bool> has) =>
            Replaces.TryGetValue(oldName, out var dell) && has(dell) ? dell : oldName;

        public static string Prefer(string oldName) => Prefer(oldName, KitLibrary.Has);

        public static string[] PreferAll(Func<string, bool> has, params string[] oldNames) => oldNames.Select(n => Prefer(n, has)).ToArray();

        /// <summary>The files to copy: the models and maps, not the art pass's preview recolours or notes.</summary>
        public static bool IsSourceFile(string fileName)
        {
            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            return (extension == ".fbx" || extension == ".png") && !fileName.StartsWith("_preview_", StringComparison.Ordinal);
        }

        /// <summary>
        /// The leaf material's name and its alpha-cut map: the pine's needles, the oaks' lobed leaves, the willows' hanging
        /// strands, and the Dellwood broadleaves' shared leaves. Every one ends in _needles or _foliage, so NatureAssets
        /// turns the foliage in autumn and leaves the needles green.
        /// </summary>
        public static (string Material, string Map) LeavesFor(string name)
        {
            if (name == DellPine)
            {
                return ($"{name}_needles", "T_tree_dell_pine_needles.png");
            }

            var map = name.StartsWith("tree_dell_oak_", StringComparison.Ordinal) ? "T_tree_dell_oak_leaves.png"
                : name.StartsWith("tree_dell_willow_", StringComparison.Ordinal) ? "T_tree_dell_willow_leaves.png"
                : name.StartsWith("tree_dell_birch_", StringComparison.Ordinal) ? "T_tree_dell_birch_leaves.png"
                : "T_tree_dell_leaves.png";
            return ($"{name}_foliage", map);
        }

        /// <summary>The alpha-cut maps: leaves and needles (everything else is tiling bark).</summary>
        public static bool IsLeafMap(string fileName) => fileName.Contains("_leaves") || fileName.Contains("_needles");

        /// <summary>The LOD a sibling is for, from its <c>_LODn</c> suffix, or -1.</summary>
        public static int LodIndex(string objectName)
        {
            var at = objectName.LastIndexOf("_LOD", StringComparison.Ordinal);
            return at >= 0 && int.TryParse(objectName.Substring(at + 4), out var index) && index >= 0 ? index : -1;
        }

        [MenuItem("CRPG/Art/Import Dellwood Trees")]
        public static void BuildFromMenu()
        {
            var built = Build();
            AssetDatabase.SaveAssets();
            Debug.Log($"Dellwood trees: {built} prefabs, see Logs/r3-trees.txt");
        }

        public static void BuildFromCommandLine()
        {
            try
            {
                BuildFromMenu();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Copies (when the art pass's files are newer), imports and makes the prefabs. Safe to run again.</summary>
        public static int Build()
        {
            var report = new StringBuilder();
            report.AppendLine($"QB-13 Dellwood trees {DateTime.Now:yyyy-MM-dd HH:mm}");
            var copied = Copy(SourceFolder(), report);
            if (copied > 0)
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            var built = 0;
            foreach (var name in Names)
            {
                if (!File.Exists(ModelPath(name)))
                {
                    report.AppendLine($"{name}: no model here, the old {OldFor(name)} stays");
                    continue;
                }

                var bark = MakeMaterial($"{name}_bark", $"T_{name}_bark.png", false);
                // Every leaf material is alpha-cut at 0.5 and two-sided (MakeMaterial): the willows' strands need both.
                var (leafMaterial, leafMap) = LeavesFor(name);
                var leaves = MakeMaterial(leafMaterial, leafMap, true);
                Remap(name, bark, leaves, report);

                var old = KitLibrary.FindOld(OldFor(name));
                KitLibrary.MakePrefab(ModelPath(name), Category, name, null, PrefabPath(name), old);
                var lods = EnsureLods(PrefabPath(name));
                report.AppendLine($"{name}: prefab with {lods} LODs, colliders and fading from {(old != null ? OldFor(name) : "its own trunk")}");
                built++;
            }

            Directory.CreateDirectory("Logs");
            File.WriteAllText(Path.Combine("Logs", "r3-trees.txt"), report.ToString());
            return built;
        }

        private static string SourceFolder()
        {
            var args = Environment.GetCommandLineArgs();
            var at = Array.IndexOf(args, "-r3Trees");
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : DefaultSource;
        }

        private static int Copy(string source, StringBuilder report)
        {
            if (!Directory.Exists(source))
            {
                report.AppendLine($"no art pass folder at {Path.GetFullPath(source)}: using what is already imported");
                return 0;
            }

            var copied = 0;
            foreach (var (from, to) in new[] { ("fbx", ModelFolder), ("textures", TextureFolder) })
            {
                var folder = Path.Combine(source, from);
                if (!Directory.Exists(folder))
                {
                    continue;
                }

                Directory.CreateDirectory(to);
                foreach (var file in Directory.GetFiles(folder).Where(f => IsSourceFile(Path.GetFileName(f))))
                {
                    var target = Path.Combine(to, Path.GetFileName(file));
                    if (File.Exists(target) && File.GetLastWriteTimeUtc(target) >= File.GetLastWriteTimeUtc(file)
                        && new FileInfo(target).Length == new FileInfo(file).Length)
                    {
                        continue;
                    }

                    File.Copy(file, target, true);
                    copied++;
                }
            }

            report.AppendLine($"copied {copied} files from {Path.GetFullPath(source)}");
            return copied;
        }

        private static Material MakeMaterial(string materialName, string mapName, bool leaves)
        {
            var mapPath = $"{TextureFolder}/{mapName}";
            if (AssetImporter.GetAtPath(mapPath) is TextureImporter importer)
            {
                var changed = !importer.sRGBTexture || importer.mipMapsPreserveCoverage != leaves
                    || importer.alphaSource != (leaves ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None);
                importer.sRGBTexture = true;
                importer.mipmapEnabled = true;
                // Alpha-cut leaves thin out in the distance unless the mips keep the cut's coverage.
                importer.alphaSource = leaves ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                importer.mipMapsPreserveCoverage = leaves;
                importer.alphaTestReferenceValue = 0.5f;
                importer.wrapMode = TextureWrapMode.Repeat;
                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }

            KitLibrary.EnsureFolder(MaterialFolder);
            var path = $"{MaterialFolder}/{materialName}.mat";
            var shader = Shader.Find(Blender2Shaders.LitPainted) ?? Shader.Find(Blender2Shaders.UrpLit);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = materialName };
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            Set(material, Blender2Shaders.BaseMap, AssetDatabase.LoadAssetAtPath<Texture2D>(mapPath));
            if (material.HasProperty(Blender2Shaders.BaseColor))
            {
                material.SetColor(Blender2Shaders.BaseColor, Color.white);
            }

            Set(material, Blender2Shaders.Metallic, 0f);
            Set(material, Blender2Shaders.Smoothness, leaves ? 0.25f : 0.1f);
            if (material.HasProperty("_VertexColorUse"))
            {
                // The whole tree sways (bark too): limbs and leaves move together, so no leaf leaves its twig.
                Art.ArtLookConverter.SetVertexColourUse(material, 3);
            }

            Set(material, Blender2Shaders.AlphaClip, leaves ? 1f : 0f);
            Set(material, Blender2Shaders.Cutoff, 0.5f);
            if (leaves)
            {
                material.EnableKeyword(Blender2Shaders.AlphaTestKeyword);
            }
            else
            {
                material.DisableKeyword(Blender2Shaders.AlphaTestKeyword);
            }

            // The cards face outward with bent normals: both sides drawn, so the crown shades as one loose mass.
            Set(material, Blender2Shaders.Cull, leaves ? (float)CullMode.Off : (float)CullMode.Back);
            material.doubleSidedGI = leaves;
            material.SetOverrideTag("RenderType", leaves ? "TransparentCutout" : "Opaque");
            material.renderQueue = leaves ? (int)RenderQueue.AlphaTest : (int)RenderQueue.Geometry;
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Set(Material material, string property, Texture texture)
        {
            if (material.HasProperty(property))
            {
                material.SetTexture(property, texture);
            }
        }

        private static void Set(Material material, string property, float value)
        {
            if (material.HasProperty(property))
            {
                material.SetFloat(property, value);
            }
        }

        /// <summary>Points the FBX's own two slots at our materials (bark, and foliage or needles).</summary>
        private static void Remap(string name, Material bark, Material leaves, StringBuilder report)
        {
            if (!(AssetImporter.GetAtPath(ModelPath(name)) is ModelImporter importer))
            {
                return;
            }

            var sources = AssetDatabase.LoadAllAssetsAtPath(ModelPath(name)).OfType<Material>().Select(m => m.name)
                .Concat(importer.GetExternalObjectMap().Keys.Where(k => k.type == typeof(Material)).Select(k => k.name))
                .Distinct().ToList();
            var changed = false;
            foreach (var source in sources)
            {
                var target = source.IndexOf("bark", StringComparison.OrdinalIgnoreCase) >= 0 ? bark : leaves;
                var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), source);
                if (importer.GetExternalObjectMap().TryGetValue(key, out var mapped) && mapped == target)
                {
                    continue;
                }

                importer.AddRemap(key, target);
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }

            report.AppendLine($"{name}: slots {string.Join(", ", sources)}");
        }

        /// <summary>
        /// The FBX importer makes the LOD group from the <c>_LODn</c> names itself; if it didn't, one is built here from
        /// the same siblings, with the Blender models' switch heights (BlenderModelsPostprocessor).
        /// </summary>
        private static int EnsureLods(string prefabPath)
        {
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var group = root.GetComponentInChildren<LODGroup>();
                if (group != null)
                {
                    return group.lodCount;
                }

                var byLod = root.GetComponentsInChildren<Renderer>(true).Select(r => (r, LodIndex(r.name))).Where(p => p.Item2 >= 0)
                    .GroupBy(p => p.Item2).OrderBy(g => g.Key).Select(g => g.Select(p => p.r).ToArray()).ToList();
                if (byLod.Count < 2)
                {
                    return byLod.Count;
                }

                var model = root.transform.Find("Model") ?? root.transform;
                group = model.gameObject.AddComponent<LODGroup>();
                var lods = new LOD[byLod.Count];
                for (var i = 0; i < lods.Length; i++)
                {
                    var height = i == lods.Length - 1 ? BlenderModelsPostprocessor.Lod1Until : BlenderModelsPostprocessor.Lod0Until * Mathf.Pow(0.4f, i);
                    lods[i] = new LOD(height, byLod[i]);
                }

                group.SetLODs(lods);
                group.RecalculateBounds();
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                return lods.Length;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
