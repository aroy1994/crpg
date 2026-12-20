using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Game.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Crpg.Editor.Art
{
    /// <summary>
    /// FF-1 ("Nature that lives"): the editor half of the valley in Leaffall.
    /// <list type="bullet">
    /// <item>The wildlife materials and the small textures they need (Resources/Wildlife: the creatures' vertex-colour
    /// material, falling leaves, moths, mist).</item>
    /// <item>Turning leaves: each broadleaf tree in the outdoor scenes takes a green, gold or rust copy of its foliage
    /// material (the texture recoloured once, saved under Art/Generated/Autumn), so batching holds and nothing runs.</item>
    /// <item>Leaf litter under the trees.</item>
    /// </list>
    /// </summary>
    public static class NatureAssets
    {
        public const string WildlifeFolder = "Assets/_Project/Art/Generated/Wildlife/Resources/Wildlife";
        public const string AutumnFolder = "Assets/_Project/Art/Generated/Autumn";
        private const string ReportPath = "Logs/nature.txt";

        private static readonly string[] Scenes = { "Assets/_Project/Scenes/Silverdell.unity", "Assets/_Project/Scenes/Road_BurntMill.unity" };

        /// <summary>The materials the creatures, leaves, moths and mist use (made again each rebuild).</summary>
        public static void EnsureMaterials()
        {
            Directory.CreateDirectory(WildlifeFolder);
            var world = Shader.Find("Crpg/World/Lit");
            var creature = Make("Wildlife", world);
            creature.SetFloat("_VertexColorUse", 1f);
            creature.EnableKeyword("_VERTEXCOLORUSE_TINT");
            creature.SetColor("_BaseColor", Color.white);
            creature.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(creature);

            var leafTexture = SaveTexture("leaf.png", LeafPixels(64), 64);
            var softTexture = SaveTexture("soft.png", SoftPixels(64), 64);

            var simpleLit = Shader.Find("Universal Render Pipeline/Particles/Simple Lit");
            var leaf = Make("Leaf", simpleLit);
            leaf.SetTexture("_BaseMap", leafTexture);
            leaf.SetFloat("_AlphaClip", 1f);
            leaf.SetFloat("_Cutoff", 0.5f);
            leaf.EnableKeyword("_ALPHATEST_ON");
            leaf.SetFloat("_Cull", (float)CullMode.Off);
            EditorUtility.SetDirty(leaf);

            var unlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var moth = Make("Moth", unlit);
            Transparent(moth, additive: true);
            moth.SetTexture("_BaseMap", softTexture);
            moth.SetColor("_BaseColor", new Color(1f, 0.95f, 0.8f, 0.8f));
            EditorUtility.SetDirty(moth);

            var mist = Make("Mist", unlit);
            Transparent(mist, additive: false);
            mist.SetTexture("_BaseMap", softTexture);
            mist.SetColor("_BaseColor", new Color(0.85f, 0.88f, 0.9f, 0.3f));
            EditorUtility.SetDirty(mist);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Turns the leaves and drops litter in every outdoor scene, then saves them. Returns report lines.</summary>
        public static List<string> ApplyToScenes()
        {
            var report = new List<string> { $"FF-1 nature {System.DateTime.Now:yyyy-MM-dd HH:mm}" };
            var settings = Nature.Settings(Crpg.Data.ContentLoader.LoadFolder(Crpg.Unity.Content.ContentSource.DataRoot).Registry);
            Directory.CreateDirectory(AutumnFolder);
            foreach (var path in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var (turned, counts) = TurnLeaves(scene, settings);
                var litter = LeafLitter(scene);
                report.Add($"{scene.name}: {turned} trees turned (green {counts[0]}, gold {counts[1]}, rust {counts[2]}), {litter} patches of leaf litter");
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Directory.CreateDirectory("Logs");
            File.WriteAllLines(ReportPath, report);
            return report;
        }

        // ---- Turning leaves ----

        private static bool IsBroadleaf(Transform tree) => IsBroadleafName(tree.name);

        /// <summary>A broadleaf tree by its object's name (a pine, yew, dead tree, stump, thorn or burnt tree isn't).</summary>
        public static bool IsBroadleafName(string name)
        {
            var n = name.ToLowerInvariant();
            return (n.StartsWith("tree") || n.Contains("tree-") || n.Contains("tree_")) && !n.Contains("pine") && !n.Contains("yew")
                && !n.Contains("dead") && !n.Contains("stump") && !n.Contains("thorn") && !n.Contains("burnt");
        }

        private static bool IsFoliage(Material m) => m != null && TurnsWithTheSeason(m.name);

        /// <summary>A green leaf material that takes a turned copy (not needles, moor scrub, or a copy already turned).</summary>
        public static bool TurnsWithTheSeason(string materialName)
        {
            var n = materialName.ToLowerInvariant();
            return (n.Contains("foliage") || n.Contains("leaves") || n.Contains("canopy") || n.Contains("crown"))
                && !n.Contains("pine") && !n.Contains("moor") && !n.Contains("autumn") && !n.EndsWith("_gold") && !n.EndsWith("_rust")
                && !TurnedTags.Any(t => n.EndsWith("_" + t));
        }

        private static (int Turned, int[] Counts) TurnLeaves(UnityEngine.SceneManagement.Scene scene, Crpg.Data.NatureSettingsData settings)
        {
            var counts = new int[3];
            var turned = 0;
            var trees = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Where(IsBroadleaf)
                .Where(t => t.parent == null || !IsBroadleaf(t.parent)).ToList();
            foreach (var tree in trees)
            {
                var p = tree.position;
                var number = Mathf.RoundToInt(p.x * 7.31f) ^ (Mathf.RoundToInt(p.z * 3.17f) << 10);
                var colour = Nature.LeafColour(number, settings);
                // QB-4 round 2: at the map's edge the wood sinks back: half its turned trees stay green, and every tree
                // there stands in the wood's shade (darker, greyer), so the edge reads as depth, not as bright balls.
                var edge = InEdgeShade(scene.name, p);
                if (edge && colour != 0 && ((number >> 3) & 1) == 0)
                {
                    colour = 0;
                }

                counts[colour]++;
                if (colour == 0 && !edge)
                {
                    continue;
                }

                var changed = false;
                foreach (var renderer in tree.GetComponentsInChildren<Renderer>(true))
                {
                    var materials = renderer.sharedMaterials;
                    for (var i = 0; i < materials.Length; i++)
                    {
                        if (IsFoliage(materials[i]))
                        {
                            materials[i] = Autumn(materials[i], colour, edge);
                            changed = true;
                        }
                        else if (edge && IsLeafy(materials[i]))
                        {
                            // A pack's own autumn leaves (already orange): only the shade.
                            materials[i] = Autumn(materials[i], 0, true);
                            changed = true;
                        }
                    }

                    renderer.sharedMaterials = materials;
                }

                turned += changed ? 1 : 0;
            }

            return (turned, counts);
        }

        /// <summary>
        /// The tags of the turned copies. QB-4 round 2 muted FF-1's gold and rust (they read as bright solid balls from
        /// the game camera) into ochre and russet with more of the old green left in, and added the edge's shaded
        /// copies. New tags rather than new colours under the old names, so a copy made before is never reused.
        /// </summary>
        public static readonly string[] TurnedTags = { "ochre", "russet", "shade", "ochre_shade", "russet_shade" };

        /// <summary>The copy's tag: green (0), ochre (1) or russet (2), in the edge's shade or not.</summary>
        public static string TagFor(int colour, bool shade) =>
            colour == 0 ? "shade" : (colour == 1 ? "ochre" : "russet") + (shade ? "_shade" : string.Empty);

        /// <summary>
        /// Silverdell's map edge: the Dellwood thickening to the west (the camera spot qb.silverdell.map-edge looks at
        /// x -104). Trees past x -94 stand in the wood's shade.
        /// </summary>
        public static bool InEdgeShade(string scene, Vector3 at) => scene == "Silverdell" && at.x < EdgeShadeX;

        public const float EdgeShadeX = -94f;

        /// <summary>
        /// One pixel of a turned leaf texture. Keeps the painted light and shade (its brightness) and paints it in
        /// autumn's colours: ochre and russet, dark and not far from brown, with a good share of the old green left in
        /// the darker leaves (a turning tree, not a painted ball). In the edge's shade, darker and greyer again.
        /// </summary>
        public static Color AutumnPixel(Color c, int colour, bool shade)
        {
            var result = c;
            if (colour != 0)
            {
                var light = Mathf.Clamp01(Luma(c) * 1.45f);
                var dark = colour == 1 ? new Color(0.2f, 0.16f, 0.08f) : new Color(0.17f, 0.09f, 0.05f);
                var bright = colour == 1 ? new Color(0.56f, 0.45f, 0.22f) : new Color(0.47f, 0.27f, 0.14f);
                var hue = Color.Lerp(dark, bright, light);
                result = Color.Lerp(hue, c, 0.22f + (0.25f * (1f - light)));
            }

            if (shade)
            {
                var grey = Luma(result);
                result = Color.Lerp(result, new Color(grey, grey, grey), 0.3f) * 0.72f;
            }

            result.a = c.a;
            return result;
        }

        private static float Luma(Color c) => (0.3f * c.r) + (0.59f * c.g) + (0.11f * c.b);

        /// <summary>Any leaf material, a pack's own autumn ones included (never bark, trunk or wood).</summary>
        private static bool IsLeafy(Material m) => m != null && IsLeafyName(m.name);

        /// <summary>Whether a material at the wood's edge takes a shade copy (any leaves; never bark, wood or pine).</summary>
        public static bool IsLeafyName(string materialName)
        {
            var n = materialName.ToLowerInvariant();
            return !n.Contains("bark") && !n.Contains("trunk") && !n.Contains("wood") && !n.Contains("pine") && !TurnedTags.Any(t => n.EndsWith("_" + t));
        }

        /// <summary>A turned copy of a foliage material (see <see cref="TagFor"/>), its colour map recoloured: made once, then reused.</summary>
        private static Material Autumn(Material source, int colour, bool shade)
        {
            var tag = TagFor(colour, shade);
            var path = $"{AutumnFolder}/{source.name}_{tag}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                return existing;
            }

            var copy = new Material(source) { name = $"{source.name}_{tag}" };
            var map = source.HasProperty("_BaseMap") ? source.GetTexture("_BaseMap") as Texture2D : null;
            if (map != null)
            {
                copy.SetTexture("_BaseMap", Recoloured(map, colour, shade, tag));
            }
            else if (copy.HasProperty("_BaseColor"))
            {
                var baseColor = copy.GetColor("_BaseColor");
                copy.SetColor("_BaseColor", AutumnPixel(colour == 0 ? baseColor : new Color(0.3f, 0.45f, 0.2f, baseColor.a), colour, shade));
            }

            AssetDatabase.CreateAsset(copy, path);
            return copy;
        }

        private static Texture2D Recoloured(Texture2D map, int colour, bool shade, string tag)
        {
            var sourcePath = AssetDatabase.GetAssetPath(map);
            var outPath = $"{AutumnFolder}/{Path.GetFileNameWithoutExtension(sourcePath)}_{tag}.png";

            var read = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!File.Exists(sourcePath) || !read.LoadImage(File.ReadAllBytes(sourcePath)))
            {
                return map;
            }

            var pixels = read.GetPixels32();
            for (var i = 0; i < pixels.Length; i++)
            {
                pixels[i] = AutumnPixel(pixels[i], colour, shade);
            }

            read.SetPixels32(pixels);
            File.WriteAllBytes(outPath, read.EncodeToPNG());
            AssetDatabase.ImportAsset(outPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(outPath);
            var sourceImporter = AssetImporter.GetAtPath(sourcePath) as TextureImporter;
            if (importer != null)
            {
                importer.alphaIsTransparency = sourceImporter == null || sourceImporter.alphaIsTransparency;
                importer.sRGBTexture = true;
                importer.maxTextureSize = sourceImporter?.maxTextureSize ?? 1024;
                // QB-13: alpha-cut leaves keep their coverage in the mips, as the green map does, or turned crowns thin out far off.
                importer.mipMapsPreserveCoverage = sourceImporter != null && sourceImporter.mipMapsPreserveCoverage;
                importer.alphaTestReferenceValue = sourceImporter?.alphaTestReferenceValue ?? 0.5f;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }

        // ---- Leaf litter ----

        private static int LeafLitter(UnityEngine.SceneManagement.Scene scene)
        {
            var litter = FindModel("leaf-litter-patch");
            var pile = FindModel("leaf-pile-01");
            if (litter == null)
            {
                return 0;
            }

            var dressing = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Dressing") ?? new GameObject("Dressing");
            var old = dressing.transform.Find("Leaf Litter");
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }

            var root = new GameObject("Leaf Litter");
            root.transform.SetParent(dressing.transform, false);
            var trees = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Where(IsBroadleaf)
                .Where(t => t.parent == null || !IsBroadleaf(t.parent)).ToList();
            var random = new System.Random(812);
            var count = 0;
            Physics.SyncTransforms();
            foreach (var tree in trees)
            {
                var patches = random.NextDouble() < 0.7 ? 1 : 2;
                for (var i = 0; i < patches; i++)
                {
                    var angle = random.NextDouble() * Mathf.PI * 2f;
                    var reach = 0.8f + ((float)random.NextDouble() * 1.8f);
                    var at = tree.position + new Vector3(Mathf.Cos((float)angle) * reach, 0f, Mathf.Sin((float)angle) * reach);
                    if (!Ground(at, out var ground))
                    {
                        continue;
                    }

                    var model = pile != null && random.NextDouble() < 0.2 ? pile : litter;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                    go.name = model.name;
                    go.transform.SetPositionAndRotation(ground, Quaternion.Euler(0f, (float)(random.NextDouble() * 360.0), 0f) * model.transform.localRotation);
                    go.transform.localScale = model.transform.localScale * (0.8f + ((float)random.NextDouble() * 0.5f));
                    foreach (var r in go.GetComponentsInChildren<Renderer>())
                    {
                        r.shadowCastingMode = ShadowCastingMode.Off;
                    }

                    count++;
                }
            }

            return count;
        }

        private static bool Ground(Vector3 at, out Vector3 ground)
        {
            ground = at;
            var hits = Physics.RaycastAll(at + (Vector3.up * 40f), Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore);
            if (hits.Length == 0)
            {
                return false;
            }

            // The lowest hit is the ground (not a roof, a crown or a box collider).
            var lowest = hits.OrderBy(h => h.point.y).First();
            if (lowest.collider.name.Contains("Water"))
            {
                return false;
            }

            ground = lowest.point + (Vector3.up * 0.01f);
            return true;
        }

        private static GameObject FindModel(string name)
        {
            var guid = AssetDatabase.FindAssets($"{name} t:Model", new[] { "Assets/_Project/Art/Generated" })
                .FirstOrDefault(g => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == name);
            return guid == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
        }

        // ---- Small textures and materials ----

        private static Material Make(string name, Shader shader)
        {
            var path = $"{WildlifeFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            return material;
        }

        private static void Transparent(Material m, bool additive)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
        }

        private static Texture2D SaveTexture(string file, Color32[] pixels, int size)
        {
            var path = $"{WildlifeFolder}/{file}";
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>A soft round spot, white, fading to nothing at the edge (moths, mist).</summary>
        private static Color32[] SoftPixels(int size)
        {
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                    var a = Mathf.Clamp01(1f - d);
                    pixels[(y * size) + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
                }
            }

            return pixels;
        }

        /// <summary>A leaf: a pointed oval with a darker midrib, white (the particles tint it gold to brown).</summary>
        private static Color32[] LeafPixels(int size)
        {
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var u = ((x + 0.5f) / size * 2f) - 1f;
                    var v = ((y + 0.5f) / size * 2f) - 1f;
                    var width = 0.55f * Mathf.Sin(Mathf.Clamp01((v + 1f) / 2f) * Mathf.PI);
                    var inside = Mathf.Abs(u) < width && v < 0.95f;
                    var rib = Mathf.Abs(u) < 0.04f ? 0.75f : 1f;
                    var shade = (byte)(255 * rib * (0.85f + (0.15f * (1f - Mathf.Abs(u) / Mathf.Max(0.01f, width)))));
                    pixels[(y * size) + x] = new Color32(shade, shade, shade, (byte)(inside ? 255 : 0));
                }
            }

            return pixels;
        }
    }
}
