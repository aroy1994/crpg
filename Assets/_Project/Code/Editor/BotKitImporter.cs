using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Crpg.Editor
{
    /// <summary>
    /// W-1: brings the bot computer's Blender kits (Tools/Blender/Imported/&lt;kit&gt;/) into
    /// Assets/_Project/Art/Generated/Bot/&lt;Region&gt;/&lt;Kit&gt;/ for future arcs. Each kit's single-piece FBX files and baked
    /// textures are copied (the showcase, combined, set and assembly-demo files are left out: they repeat the pieces).
    /// Every source material gets two materials: "Baked" (URP Lit with the baked color, normal and glow maps, as made) and
    /// "Painted" (our Crpg/World/Painted shader on the same color map). The pieces use Baked. One scratch scene per region
    /// lays the kits out beside a Polytope figure under that region's light, from the game camera's angle; none is in the
    /// build. A report of every piece (size, triangles, textures, problems) goes to docs/art/bot-kits.md.
    /// </summary>
    public static class BotKitImporter
    {
        public const string SourceRoot = "Tools/Blender/Imported";
        public const string TargetRoot = "Assets/_Project/Art/Generated/Bot";
        public const string SceneFolder = "Assets/_Project/Scenes/ArtFuture";
        public const string ReportPath = "docs/art/bot-kits.md";

        private static readonly Regex Duplicates = new Regex("showcase|combined|assembly", RegexOptions.IgnoreCase);
        private static readonly Regex TextureSuffix = new Regex("[_-](basecolor|color|normal|emissive|emission)$", RegexOptions.IgnoreCase);

        [MenuItem("CRPG/Art/Import Bot Kits")]
        public static void ImportAll()
        {
            var kits = Directory.GetDirectories(SourceRoot).Select(Path.GetFileName).OrderBy(k => k, StringComparer.Ordinal).ToList();
            var report = new List<KitReport>();
            foreach (var kit in kits)
            {
                report.Add(ImportKit(kit));
            }

            WriteReport(report);
            foreach (var region in report.Select(r => r.Region).Distinct())
            {
                BuildScene(region, report.Where(r => r.Region == region).ToList());
            }

            AssetDatabase.SaveAssets();
        }

        public static void ImportFromCommandLine()
        {
            try
            {
                ImportAll();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// True for files that only repeat a kit's pieces: showcases, combined and assembly files, and the whole kit put
        /// together as "&lt;kit&gt;-set" or "&lt;kit&gt;-full". A piece that is itself a set (barrow-offerings-set,
        /// earthenware-bowls-set) is kept, because it exists nowhere else.
        /// </summary>
        public static bool IsDuplicate(string kit, string stem)
        {
            return Duplicates.IsMatch(stem)
                || string.Equals(stem, kit + "-set", StringComparison.OrdinalIgnoreCase)
                || string.Equals(stem, kit + "-full", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Ravenhold, Elder or World, from the "Scope:" line of the kit's NOTES.md.</summary>
        public static string RegionOf(string kit)
        {
            var notes = Path.Combine(SourceRoot, kit, "NOTES.md");
            var scope = File.Exists(notes) ? File.ReadLines(notes).FirstOrDefault(l => l.StartsWith("Scope:", StringComparison.OrdinalIgnoreCase)) ?? string.Empty : string.Empty;
            scope = scope.Substring(Math.Min(scope.Length, 6)).Trim().ToLowerInvariant();
            if (scope.StartsWith("ravenhold")) return "Ravenhold";
            if (scope.StartsWith("elder")) return "Elder";
            if (scope.StartsWith("skarn")) return "Skarn";
            return "World";
        }

        private sealed class PieceReport
        {
            public string Name;
            public Vector3 Size;
            public Vector3 PivotOffset;
            public int Triangles;
            public List<string> Materials = new List<string>();
            public List<string> Problems = new List<string>();
            public GameObject Model;
        }

        private sealed class KitReport
        {
            public string Kit;
            public string Region;
            public string Folder;
            public List<PieceReport> Pieces = new List<PieceReport>();
            public List<string> Problems = new List<string>();
        }

        private static KitReport ImportKit(string kit)
        {
            var region = RegionOf(kit);
            var report = new KitReport { Kit = kit, Region = region, Folder = $"{TargetRoot}/{region}/{kit}" };
            var source = Path.Combine(SourceRoot, kit, "exports");
            var models = report.Folder + "/Models";
            var textures = report.Folder + "/Textures";
            Directory.CreateDirectory(models);
            Directory.CreateDirectory(textures);
            Directory.CreateDirectory(report.Folder + "/Materials/Baked");
            Directory.CreateDirectory(report.Folder + "/Materials/Painted");

            var fbxs = Directory.GetFiles(source, "*.fbx").Where(f => !IsDuplicate(kit, Path.GetFileNameWithoutExtension(f))).ToList();
            foreach (var fbx in fbxs)
            {
                File.Copy(fbx, Path.Combine(models, Path.GetFileName(fbx)), true);
            }

            var textureSource = Path.Combine(source, "textures");
            if (Directory.Exists(textureSource))
            {
                foreach (var png in Directory.GetFiles(textureSource, "*.png"))
                {
                    File.Copy(png, Path.Combine(textures, Path.GetFileName(png)), true);
                }
            }
            else
            {
                report.Problems.Add("no exports/textures folder");
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var path in Directory.GetFiles(textures, "*.png").Select(p => p.Replace('\\', '/')))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                var normal = Regex.IsMatch(Path.GetFileNameWithoutExtension(path), "normal$", RegexOptions.IgnoreCase);
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !normal;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
            }

            var textureSets = Directory.GetFiles(textures, "*.png").Select(p => p.Replace('\\', '/'))
                .GroupBy(p => Key(TextureSuffix.Replace(Path.GetFileNameWithoutExtension(p), string.Empty)))
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var fbx in Directory.GetFiles(models, "*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal))
            {
                report.Pieces.Add(ImportPiece(fbx, report, textureSets));
            }

            return report;
        }

        /// <summary>Lower case, letters and digits only, without a T_/M_/MAT_ prefix: so "T_moor-field_gate" and "M_moor_field_gate" match.</summary>
        private static string Key(string name)
        {
            var key = Regex.Replace(name.ToLowerInvariant(), "^(t|m|mat|mi)[_-]", string.Empty);
            return Regex.Replace(key, "[^a-z0-9]", string.Empty);
        }

        private static PieceReport ImportPiece(string fbx, KitReport kit, Dictionary<string, List<string>> textureSets)
        {
            var piece = new PieceReport { Name = Path.GetFileNameWithoutExtension(fbx) };
            var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.addCollider = false;
            // The kits were baked against the tangents Blender exported with them: use those, not Unity's own.
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = Environment.GetCommandLineArgs().Contains("-mikk") ? ModelImporterTangents.CalculateMikk : ModelImporterTangents.Import;
            importer.SaveAndReimport();

            var sourceMaterials = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Material>().Select(m => m.name).Distinct().ToList();
            foreach (var name in sourceMaterials)
            {
                var set = MatchTextures(name, piece.Name, textureSets);
                if (set == null)
                {
                    piece.Problems.Add($"no baked textures found for material \"{name}\"");
                }

                var baked = MakeMaterial($"{kit.Folder}/Materials/Baked/{name}.mat", "Universal Render Pipeline/Lit", set, painted: false);
                MakeMaterial($"{kit.Folder}/Materials/Painted/{name}.mat", "Crpg/World/Painted", set, painted: true);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), baked);
                piece.Materials.Add(name + (set == null ? " (no textures)" : $" ({string.Join(", ", set.Select(t => Path.GetFileNameWithoutExtension(t)))})"));
            }

            importer.SaveAndReimport();
            piece.Model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            Measure(piece);
            return piece;
        }

        private static List<string> MatchTextures(string material, string piece, Dictionary<string, List<string>> sets)
        {
            var materialKey = Key(material);
            var pieceKey = Key(piece);
            if (sets.TryGetValue(materialKey, out var exact)) return exact;
            if (sets.TryGetValue(pieceKey, out var byPiece) && sets.Count == 1) return byPiece;

            // The longest texture name found inside the material's name, then inside the piece's name.
            var best = sets.Keys.Where(k => materialKey.Contains(k) || k.Contains(materialKey)).OrderByDescending(k => k.Length).FirstOrDefault()
                ?? sets.Keys.Where(k => pieceKey.Contains(k) || k.Contains(pieceKey)).OrderByDescending(k => k.Length).FirstOrDefault();
            return best != null ? sets[best] : null;
        }

        private static Material MakeMaterial(string path, string shaderName, List<string> textures, bool painted)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shaderName));
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = Shader.Find(shaderName);
            Texture2D Find(string pattern) => textures?.Where(t => Regex.IsMatch(Path.GetFileNameWithoutExtension(t), pattern, RegexOptions.IgnoreCase))
                .Select(AssetDatabase.LoadAssetAtPath<Texture2D>).FirstOrDefault();
            var color = Find("(basecolor|color)$");
            var normal = Find("normal$");
            var glow = Find("(emissive|emission)$");
            material.SetTexture("_BaseMap", color);
            material.SetColor("_BaseColor", Color.white);
            if (painted)
            {
                material.SetFloat("_VertexColors", 0f);
                material.DisableKeyword("_VERTEX_COLORS");
                material.SetColor("_EmissionColor", glow != null ? new Color(0.6f, 0.6f, 0.6f) : Color.black);
            }
            else
            {
                material.SetFloat("_Smoothness", 0.1f);
                if (normal != null)
                {
                    material.SetTexture("_BumpMap", normal);
                    material.EnableKeyword("_NORMALMAP");
                }

                if (glow != null)
                {
                    material.SetTexture("_EmissionMap", glow);
                    material.SetColor("_EmissionColor", Color.white);
                    material.EnableKeyword("_EMISSION");
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
            }

            EditorUtility.SetDirty(material);
            // CC-1: the "Painted" variant follows the look that is live (a no-op for the Baked one, already URP Lit).
            Art.ArtLookConverter.Finish(material);
            return material;
        }

        private static void Measure(PieceReport piece)
        {
            if (piece.Model == null)
            {
                piece.Problems.Add("the FBX didn't import");
                return;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(piece.Model);
            try
            {
                var renderers = instance.GetComponentsInChildren<Renderer>();
                var bounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds();
                foreach (var r in renderers.Skip(1))
                {
                    bounds.Encapsulate(r.bounds);
                }

                piece.Size = bounds.size;
                piece.PivotOffset = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                piece.Triangles = instance.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh != null).Sum(f => f.sharedMesh.triangles.Length / 3);
                if (piece.Size.y > piece.Size.z * 6f && piece.Size.y > 6f && piece.Size.x < 3f)
                {
                    piece.Problems.Add("looks lying down or tall and thin: check the up axis");
                }

                if (Mathf.Abs(bounds.min.y) > 0.15f)
                {
                    piece.Problems.Add($"pivot is {bounds.min.y:0.00} m from the bottom (not on the ground)");
                }

                if (piece.Size.magnitude < 0.05f || piece.Size.magnitude > 200f)
                {
                    piece.Problems.Add($"odd size {piece.Size} (scale?)");
                }

                if (instance.GetComponentsInChildren<LODGroup>().Length == 0)
                {
                    piece.Problems.Add("no LODs");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static void WriteReport(List<KitReport> kits)
        {
            var text = new StringBuilder();
            text.AppendLine("# The bot computer's kits in Unity (W-1)");
            text.AppendLine();
            text.AppendLine("Made by **CRPG > Art > Import Bot Kits** (`Code/Editor/BotKitImporter.cs`). Sizes are Unity's, in metres (1 unit = 1 m). \"Pivot\" is where the bottom-centre of the piece sits relative to its origin. None of the pieces has colliders: add them when a piece goes into a real scene.");
            text.AppendLine();
            foreach (var region in kits.GroupBy(k => k.Region))
            {
                text.AppendLine($"## {region.Key}");
                text.AppendLine();
                foreach (var kit in region)
                {
                    text.AppendLine($"### {kit.Kit}");
                    text.AppendLine();
                    text.AppendLine($"`{kit.Folder}`. Pieces: {kit.Pieces.Count}, triangles in all: {kit.Pieces.Sum(p => p.Triangles):N0}.{(kit.Problems.Count > 0 ? " Kit problems: " + string.Join("; ", kit.Problems) + "." : string.Empty)}");
                    text.AppendLine();
                    text.AppendLine("| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |");
                    text.AppendLine("|---|---|---|---|---|---|");
                    foreach (var p in kit.Pieces)
                    {
                        var problems = p.Problems.Where(x => x != "no LODs").ToList();
                        text.AppendLine($"| {p.Name} | {p.Size.x:0.00} × {p.Size.y:0.00} × {p.Size.z:0.00} | {p.PivotOffset.x:0.00}, {p.PivotOffset.y:0.00}, {p.PivotOffset.z:0.00} | {p.Triangles:N0} | {string.Join("; ", p.Materials)} | {(problems.Count == 0 ? "none" : string.Join("; ", problems))} |");
                    }

                    text.AppendLine();
                }
            }

            text.AppendLine("No piece has LODs. The heaviest are listed by triangle count above; the game's own props run 200–2,000 triangles.");
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, text.ToString());
        }

        /// <summary>The light for each region's scratch scene: Ravenhold at dusk, the Elder Age like the Breach, the rest by day.</summary>
        private static (Color sun, float intensity, Vector3 angles, Color ambient, Color fog) LightFor(string region)
        {
            switch (region)
            {
                case "Ravenhold": return (new Color(1f, 0.62f, 0.4f), 1.1f, new Vector3(16f, 80f, 0f), new Color(0.24f, 0.22f, 0.3f), new Color(0.32f, 0.27f, 0.3f));
                case "Elder": return (new Color(0.7f, 0.64f, 0.9f), 1.0f, new Vector3(50f, 95f, 0f), new Color(0.22f, 0.2f, 0.3f), new Color(0.1f, 0.09f, 0.14f));
                case "Skarn": return (new Color(0.85f, 0.9f, 1f), 0.9f, new Vector3(22f, 75f, 0f), new Color(0.35f, 0.38f, 0.45f), new Color(0.7f, 0.74f, 0.8f));
                default: return (new Color(1f, 0.94f, 0.84f), 1.2f, new Vector3(48f, 70f, 0f), new Color(0.38f, 0.38f, 0.4f), new Color(0.5f, 0.52f, 0.55f));
            }
        }

        private static void BuildScene(string region, List<KitReport> kits)
        {
            Directory.CreateDirectory(SceneFolder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var light = LightFor(region);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = light.sun;
            sun.intensity = light.intensity;
            sun.shadows = LightShadows.Soft;
            sun.transform.eulerAngles = light.angles;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = light.ambient;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = light.fog;
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 220f;

            var root = new GameObject($"{region} kits").transform;
            var z = 0f;
            var width = 0f;
            foreach (var kit in kits)
            {
                var row = LayOut(kit, kit.Kit, root, z, "Baked");
                width = Mathf.Max(width, row.width);
                z -= row.depth + 14f;

                // The comparison the task asks for: the wall kit again, in our painted look.
                if (kit.Kit == "ravenhold-wall-kit")
                {
                    row = LayOut(kit, kit.Kit + " (painted look)", root, z, "Painted");
                    z -= row.depth + 14f;
                }
            }

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = new Vector3(width / 2f, 0f, z / 2f);
            ground.transform.localScale = new Vector3(width / 10f + 4f, 1f, -z / 10f + 4f);
            var groundPath = $"{SceneFolder}/Ground_{region}.mat";
            var groundMaterial = AssetDatabase.LoadAssetAtPath<Material>(groundPath);
            if (groundMaterial == null)
            {
                groundMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(groundMaterial, groundPath);
            }

            groundMaterial.color = region == "Skarn" ? new Color(0.85f, 0.87f, 0.9f) : new Color(0.34f, 0.31f, 0.26f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;

            var camera = new GameObject("Game Camera").AddComponent<Camera>();
            camera.fieldOfView = 30f;
            camera.transform.rotation = Quaternion.Euler(50f, 45f, 0f);
            camera.backgroundColor = light.fog;
            camera.clearFlags = CameraClearFlags.SolidColor;

            var path = $"{SceneFolder}/Art_Future_{region}.unity";
            EditorSceneManager.SaveScene(scene, path);
        }

        /// <summary>One kit in a row along x at depth z, with a Polytope figure (or a 1.8 m block) at the start for scale.</summary>
        private static (float width, float depth) LayOut(KitReport kit, string label, Transform root, float z, string look)
        {
            var row = new GameObject(label).transform;
            row.SetParent(root, false);
            row.localPosition = new Vector3(0f, 0f, z);
            var figure = ArtLookTestBuilder.BuildTownsperson("Scale figure", false, new[] { "head_01", "hair_01", "beard_01", "cloth_00_body", "cloth_00_legs", "cloth_00_boots", "cloth_00_gauntlets" }, new Dictionary<string, Color>(), row.position, 180f);
            if (figure == null)
            {
                figure = GameObject.CreatePrimitive(PrimitiveType.Cube);
                figure.transform.localScale = new Vector3(0.45f, 1.8f, 0.3f);
                figure.transform.position = row.position + new Vector3(0f, 0.9f, 0f);
            }

            foreach (var component in figure.GetComponents<MonoBehaviour>().Where(c => c != null && c.GetType().Name == "LookTestWalker"))
            {
                UnityEngine.Object.DestroyImmediate(component);
            }

            var agent = figure.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null)
            {
                UnityEngine.Object.DestroyImmediate(agent);
            }

            figure.name = "Scale figure (1.8 m)";
            figure.transform.SetParent(row, true);

            // Pieces in lines about 20 m long, so a kit of small props stays a compact block the camera can frame.
            const float lineLength = 20f;
            var x = 2f;
            var lineZ = 0f;
            var lineDepth = 2f;
            var widest = 0f;
            foreach (var piece in kit.Pieces.Where(p => p.Model != null))
            {
                if (x > 2f && x + piece.Size.x > lineLength)
                {
                    widest = Mathf.Max(widest, x);
                    x = 2f;
                    lineZ -= lineDepth + 2f;
                    lineDepth = 2f;
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(piece.Model);
                instance.transform.SetParent(row, false);
                x += piece.Size.x / 2f;
                instance.transform.localPosition = new Vector3(x - piece.PivotOffset.x, -piece.PivotOffset.y, lineZ - (piece.Size.z / 2f) - piece.PivotOffset.z);
                x += piece.Size.x / 2f + 1.5f;
                lineDepth = Mathf.Max(lineDepth, piece.Size.z);
                if (look == "Painted")
                {
                    foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
                    {
                        renderer.sharedMaterials = renderer.sharedMaterials.Select(m => m == null ? null
                            : AssetDatabase.LoadAssetAtPath<Material>($"{kit.Folder}/Materials/Painted/{m.name}.mat") ?? m).ToArray();
                    }
                }
            }

            return (Mathf.Max(widest, x), -lineZ + lineDepth);
        }

        /// <summary>
        /// Shots of each region's scene from the game camera's angle, framed on one kit row each: writes
        /// docs/screenshots/W-1-&lt;n&gt;.png. Rows are named in <paramref name="rows"/> as "Region/row name".
        /// </summary>
        public static void Screenshots(IEnumerable<string> rows, string prefix = "W-1")
        {
            var n = 1;
            foreach (var group in rows.Select(r => r.Split('/')).GroupBy(r => r[0]))
            {
                EditorSceneManager.OpenScene($"{SceneFolder}/Art_Future_{group.Key}.unity", OpenSceneMode.Single);
                var camera = UnityEngine.Object.FindAnyObjectByType<Camera>();
                foreach (var row in group)
                {
                    var target = GameObject.Find($"{group.Key} kits/{row[1]}");
                    if (target == null)
                    {
                        Debug.LogWarning("No row " + row[1]);
                        continue;
                    }

                    var renderers = target.GetComponentsInChildren<Renderer>();
                    var bounds = renderers[0].bounds;
                    foreach (var r in renderers)
                    {
                        bounds.Encapsulate(r.bounds);
                    }

                    var distance = bounds.extents.magnitude / Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.62f;
                    camera.transform.position = bounds.center - (camera.transform.forward * distance);
                    camera.farClipPlane = distance * 4f;
                    RenderSettings.fogStartDistance = distance * 1.2f;
                    RenderSettings.fogEndDistance = distance * 4f;
                    Shoot(camera, $"docs/screenshots/{prefix}-{n++}.png");
                }
            }
        }

        /// <summary>
        /// Builds the player and lists anything from the bot kits or the scratch scenes that went into it (there should
        /// be nothing: no scene in the build refers to them). Logs "BOT KITS IN BUILD: n" and the build's size.
        /// </summary>
        public static void CheckBuildFromCommandLine()
        {
            try
            {
                var report = PlayerBuild.BuildWindows("Builds/W1-check", false);
                var found = report.packedAssets.SelectMany(p => p.contents).Select(c => c.sourceAssetPath)
                    .Where(p => p.Contains("Generated/Bot") || p.Contains("Scenes/ArtFuture")).Distinct().ToList();
                Debug.Log($"BOT KITS IN BUILD: {found.Count}; build {report.summary.totalSize / (1024 * 1024)} MB\n{string.Join("\n", found.Take(50))}");
                EditorApplication.Exit(found.Count == 0 ? 0 : 2);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static void ScreenshotsFromCommandLine()
        {
            try
            {
                var args = Environment.GetCommandLineArgs();
                var index = Array.IndexOf(args, "-rows");
                var prefixIndex = Array.IndexOf(args, "-prefix");
                Screenshots(args[index + 1].Split(';'), prefixIndex >= 0 ? args[prefixIndex + 1] : "W-1");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        private static void Shoot(Camera camera, string path)
        {
            const int width = 1920, height = 1080;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            camera.targetTexture = null;
            RenderTexture.active = null;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            target.Release();
        }
    }
}
