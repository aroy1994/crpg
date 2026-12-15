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
    /// Y-1: brings the hand-built Blender models (Tools/Blender/Models/&lt;set&gt;/fbx and textures) into
    /// Assets/_Project/Art/Generated/Blender/&lt;set&gt;/, with the settings in Tools/Blender/Models/UNITY-NOTES.md.
    /// Each piece gets one material on our Crpg/World/Painted shader with its baked colour, normal, mask and glow maps.
    /// A developer scene (Scenes/Dev/BlenderModelsReview.unity) lays every set out under Silverdell's light, and a
    /// report of every piece goes to docs/art/blender-models.md. The FBX and PNG files stay on this computer
    /// (git-ignored, as in W-1b: no LFS room); their .meta files and the materials are committed.
    /// </summary>
    public static class BlenderModelsImporter
    {
        public const string SourceRoot = "Tools/Blender/Models";
        public const string TargetRoot = "Assets/_Project/Art/Generated/Blender";
        public const string ScenePath = "Assets/_Project/Scenes/Dev/BlenderModelsReview.unity";
        public const string ReportPath = "docs/art/blender-models.md";
        public const string PaintedShader = "Crpg/World/Painted";

        /// <summary>The maps Unity uses. The ORM copy is only for the GLB, so it stays behind.</summary>
        private static readonly string[] Maps = { "BaseColor", "Normal", "Mask", "Emission" };

        /// <summary>Kits whose pieces snap together: the review scene also shows three of each side by side.</summary>
        private static readonly string[] SnappingSets = { "mine-kit", "house-interior", "chapel-interior", "guild-interior", "fences", "docks", "bridges" };

        public sealed class Piece
        {
            public string Name;
            public string Fbx;
            public Vector3 Size;
            public Vector3 Min;
            public Vector3 Center;
            public int Triangles;
            public int Lod1Triangles;
            public List<string> MapsFound = new List<string>();
            public List<string> Problems = new List<string>();
            public GameObject Model;
        }

        public sealed class ModelSet
        {
            public string Name;
            public string Folder;
            public List<Piece> Pieces = new List<Piece>();
        }

        [MenuItem("CRPG/Art/Import Blender Models")]
        public static void ImportAll()
        {
            var sets = Directory.GetDirectories(SourceRoot)
                .Where(d => Directory.Exists(Path.Combine(d, "fbx")))
                .Select(Path.GetFileName).OrderBy(s => s, StringComparer.Ordinal).ToList();

            foreach (var set in sets)
            {
                CopyFiles(set);
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var report = sets.Select(BuildSet).ToList();
            AssetDatabase.SaveAssets();
            WriteReport(report);
            BuildScene(report);
            AssetDatabase.SaveAssets();
        }

        public static void ImportFromCommandLine() => Run(ImportAll);

        private static void Run(Action action)
        {
            try
            {
                action();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        private static void CopyFiles(string set)
        {
            var folder = $"{TargetRoot}/{set}";
            Directory.CreateDirectory(folder + "/Models");
            Directory.CreateDirectory(folder + "/Textures");
            Directory.CreateDirectory(folder + "/Materials");
            foreach (var fbx in Directory.GetFiles(Path.Combine(SourceRoot, set, "fbx"), "*.fbx"))
            {
                CopyIfChanged(fbx, Path.Combine(folder, "Models", Path.GetFileName(fbx)));
                var piece = Path.GetFileNameWithoutExtension(fbx);
                foreach (var map in Maps)
                {
                    var png = Path.Combine(SourceRoot, set, "textures", $"T_{piece}_{map}.png");
                    if (File.Exists(png))
                    {
                        CopyIfChanged(png, Path.Combine(folder, "Textures", Path.GetFileName(png)));
                    }
                }
            }
        }

        /// <summary>Leaves an unchanged file alone, so a second run doesn't make Unity import everything again.</summary>
        private static void CopyIfChanged(string from, string to)
        {
            var source = new FileInfo(from);
            var target = new FileInfo(to);
            if (target.Exists && target.Length == source.Length && target.LastWriteTimeUtc >= source.LastWriteTimeUtc)
            {
                return;
            }

            File.Copy(from, to, true);
        }

        private static ModelSet BuildSet(string set)
        {
            var result = new ModelSet { Name = set, Folder = $"{TargetRoot}/{set}" };
            var models = Directory.GetFiles(result.Folder + "/Models", "*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal);
            foreach (var fbx in models)
            {
                result.Pieces.Add(BuildPiece(result, fbx));
            }

            return result;
        }

        private static Piece BuildPiece(ModelSet set, string fbx)
        {
            var piece = new Piece { Name = Path.GetFileNameWithoutExtension(fbx), Fbx = fbx };
            var material = MakeMaterial(set, piece);
            var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
            var existing = importer.GetExternalObjectMap();
            var changed = false;
            foreach (var name in AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Material>().Select(m => m.name).Distinct())
            {
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), name);
                if (!existing.TryGetValue(id, out var mapped) || mapped != material)
                {
                    importer.AddRemap(id, material);
                    changed = true;
                }
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }

            piece.Model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            Measure(piece);
            return piece;
        }

        private static Material MakeMaterial(ModelSet set, Piece piece)
        {
            var path = $"{set.Folder}/Materials/M_{piece.Name}.mat";
            var shader = Shader.Find(PaintedShader);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            Texture2D Map(string map)
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{set.Folder}/Textures/T_{piece.Name}_{map}.png");
                if (texture != null)
                {
                    piece.MapsFound.Add(map);
                }

                return texture;
            }

            var color = Map("BaseColor");
            var normal = Map("Normal");
            var mask = Map("Mask");
            var glow = Map("Emission");
            if (color == null)
            {
                piece.Problems.Add("no BaseColor texture");
            }

            material.SetTexture("_BaseMap", color);
            material.SetColor("_BaseColor", Color.white);
            // The bakes carry all the colour: the meshes' vertex colours are not a paint layer here.
            SetToggle(material, "_VertexColors", "_VERTEX_COLORS", false);
            // The bakes are already muted, so they keep their full colour.
            material.SetFloat("_Saturation", 1f);
            material.SetTexture("_BumpMap", normal);
            SetToggle(material, "_UseNormalMap", "_NORMALMAP", normal != null);
            material.SetTexture("_MaskMap", mask);
            SetToggle(material, "_UseMaskMap", "_MASKMAP", mask != null);
            material.SetTexture("_EmissionMap", glow);
            SetToggle(material, "_UseEmissionMap", "_EMISSIONMAP", glow != null);
            material.SetColor("_EmissionColor", glow != null ? new Color(1.6f, 1.6f, 1.6f) : Color.black);
            EditorUtility.SetDirty(material);
            // CC-1: while the lit look is live, the material is turned into its lit form here (ArtLookConverter).
            Art.ArtLookConverter.Finish(material);
            return material;
        }

        private static void SetToggle(Material material, string property, string keyword, bool on)
        {
            material.SetFloat(property, on ? 1f : 0f);
            if (on)
            {
                material.EnableKeyword(keyword);
            }
            else
            {
                material.DisableKeyword(keyword);
            }
        }

        private static void Measure(Piece piece)
        {
            if (piece.Model == null)
            {
                piece.Problems.Add("the FBX didn't import");
                return;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(piece.Model);
            try
            {
                var group = instance.GetComponentInChildren<LODGroup>();
                var lod0 = group != null ? group.GetLODs()[0].renderers : instance.GetComponentsInChildren<Renderer>();
                if (lod0.Length == 0)
                {
                    piece.Problems.Add("no meshes");
                    return;
                }

                var bounds = lod0[0].bounds;
                foreach (var r in lod0.Skip(1))
                {
                    bounds.Encapsulate(r.bounds);
                }

                piece.Size = bounds.size;
                piece.Min = bounds.min;
                piece.Center = bounds.center;
                piece.Triangles = Triangles(lod0);
                if (group == null)
                {
                    piece.Problems.Add("no LOD group");
                }
                else if (group.lodCount > 1)
                {
                    piece.Lod1Triangles = Triangles(group.GetLODs()[1].renderers);
                }

                if (piece.Size.magnitude < 0.004f || piece.Size.magnitude > 60f)
                {
                    piece.Problems.Add($"odd size {piece.Size} (scale?)");
                }

                foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
                {
                    // CC-1: the painted shader, or its lit successors once the art switch has run.
                    if (renderer.sharedMaterials.Any(m => m == null || m.shader == null || (m.shader.name != PaintedShader && !Art.ArtLookRules.IsNewLook(m.shader.name))))
                    {
                        piece.Problems.Add($"{renderer.name} isn't on the piece's own material");
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static int Triangles(IEnumerable<Renderer> renderers)
        {
            return renderers.Select(r => r.GetComponent<MeshFilter>()).Where(f => f != null && f.sharedMesh != null).Sum(f => f.sharedMesh.triangles.Length / 3);
        }

        private static void WriteReport(List<ModelSet> sets)
        {
            var text = new StringBuilder();
            text.AppendLine("# The Blender models in Unity (Y-1)");
            text.AppendLine();
            text.AppendLine("Made by **CRPG > Art > Import Blender Models** (`Code/Editor/BlenderModelsImporter.cs`). Sizes are Unity's, in metres (1 unit = 1 m; x wide, y tall, z deep). \"Lowest point\" is how far the bottom of the piece sits from its pivot: 0 means it stands on the ground. None of the pieces has colliders: add them when a piece goes into a real scene.");
            text.AppendLine();
            text.AppendLine($"{sets.Count} sets, {sets.Sum(s => s.Pieces.Count)} pieces, {sets.Sum(s => s.Pieces.Sum(p => p.Triangles)):N0} triangles at full detail.");
            text.AppendLine();
            foreach (var set in sets)
            {
                text.AppendLine($"## {set.Name}");
                text.AppendLine();
                text.AppendLine($"`{set.Folder}`. Pieces: {set.Pieces.Count}, triangles in all: {set.Pieces.Sum(p => p.Triangles):N0}.");
                text.AppendLine();
                text.AppendLine("| Piece | Size (x × y × z m) | Lowest point (m) | Triangles (LOD0 / LOD1) | Maps | Problems |");
                text.AppendLine("|---|---|---|---|---|---|");
                foreach (var p in set.Pieces)
                {
                    text.AppendLine($"| {p.Name} | {p.Size.x:0.00} × {p.Size.y:0.00} × {p.Size.z:0.00} | {p.Min.y:0.00} | {p.Triangles:N0} / {p.Lod1Triangles:N0} | {string.Join(", ", p.MapsFound)} | {(p.Problems.Count == 0 ? "none" : string.Join("; ", p.Problems))} |");
                }

                text.AppendLine();
            }

            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, text.ToString());
        }

        private struct SceneLight
        {
            public Color Sun;
            public float Intensity;
            public Quaternion Rotation;
            public AmbientMode AmbientMode;
            public Color Ambient, AmbientSky, AmbientEquator, AmbientGround, Fog;
        }

        /// <summary>Silverdell's saved sun and ambient light, so the models are judged under the light they'll be used in.</summary>
        private static SceneLight SilverdellLight()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Silverdell.unity", OpenSceneMode.Single);
            var sun = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(l => l.type == LightType.Directional).OrderByDescending(l => l.intensity).FirstOrDefault();
            return new SceneLight
            {
                Sun = sun != null ? sun.color : Color.white,
                Intensity = sun != null ? sun.intensity : 1f,
                Rotation = sun != null ? sun.transform.rotation : Quaternion.Euler(48f, 70f, 0f),
                AmbientMode = RenderSettings.ambientMode,
                Ambient = RenderSettings.ambientLight,
                AmbientSky = RenderSettings.ambientSkyColor,
                AmbientEquator = RenderSettings.ambientEquatorColor,
                AmbientGround = RenderSettings.ambientGroundColor,
                Fog = RenderSettings.fogColor,
            };
        }

        private static void BuildScene(List<ModelSet> sets)
        {
            var light = SilverdellLight();
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Sun (Silverdell's)").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = light.Sun;
            sun.intensity = light.Intensity;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = light.Rotation;
            RenderSettings.ambientMode = light.AmbientMode == AmbientMode.Skybox ? AmbientMode.Flat : light.AmbientMode;
            RenderSettings.ambientLight = light.Ambient;
            RenderSettings.ambientSkyColor = light.AmbientSky;
            RenderSettings.ambientEquatorColor = light.AmbientEquator;
            RenderSettings.ambientGroundColor = light.AmbientGround;
            RenderSettings.fog = false;

            var root = new GameObject("Blender models").transform;
            var z = 0f;
            var width = 0f;
            foreach (var set in sets)
            {
                var row = LayOut(set, root, z);
                width = Mathf.Max(width, row.width);
                z -= row.depth + 6f;
            }

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            // A little under the pieces: a kit floor at exactly ground height would flicker against it.
            ground.transform.position = new Vector3(width / 2f, -0.02f, z / 2f);
            ground.transform.localScale = new Vector3(width / 10f + 4f, 1f, -z / 10f + 4f);
            var groundPath = Path.GetDirectoryName(ScenePath).Replace('\\', '/') + "/BlenderModelsReview_Ground.mat";
            var groundMaterial = AssetDatabase.LoadAssetAtPath<Material>(groundPath);
            if (groundMaterial == null)
            {
                groundMaterial = new Material(Shader.Find(PaintedShader));
                AssetDatabase.CreateAsset(groundMaterial, groundPath);
            }

            groundMaterial.SetColor("_BaseColor", new Color(0.36f, 0.34f, 0.29f));
            groundMaterial.SetFloat("_VertexColors", 0f);
            groundMaterial.DisableKeyword("_VERTEX_COLORS");
            EditorUtility.SetDirty(groundMaterial);
            Art.ArtLookConverter.Finish(groundMaterial);
            ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;

            var camera = new GameObject("Game Camera").AddComponent<Camera>();
            camera.fieldOfView = GameFieldOfView;
            camera.transform.rotation = Quaternion.Euler(50f, 45f, 0f);
            camera.transform.position = new Vector3(4f, 0f, -2f) - (camera.transform.forward * 20f);
            camera.backgroundColor = light.Fog;
            camera.clearFlags = CameraClearFlags.SolidColor;

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        /// <summary>The story scenes' camera lens (GreyboxBuilder's rig).</summary>
        private const float GameFieldOfView = 40f;

        /// <summary>One set as a block: a 1.8 m figure block, then the pieces in lines, then (for kits) the snap test.</summary>
        private static (float width, float depth) LayOut(ModelSet set, Transform root, float z)
        {
            var row = new GameObject(set.Name).transform;
            row.SetParent(root, false);
            row.localPosition = new Vector3(0f, 0f, z);

            var figure = GameObject.CreatePrimitive(PrimitiveType.Cube);
            figure.name = "Scale figure (1.8 m)";
            UnityEngine.Object.DestroyImmediate(figure.GetComponent<Collider>());
            figure.transform.SetParent(row, false);
            figure.transform.localScale = new Vector3(0.45f, 1.8f, 0.3f);
            figure.transform.localPosition = new Vector3(0f, 0.9f, -0.5f);

            var pieces = set.Pieces.Where(p => p.Model != null && p.Size.sqrMagnitude > 0f).ToList();
            // Small things stand close together and big ones far apart, so every set is a block the camera can frame.
            var typical = pieces.Count > 0 ? pieces.Select(p => Mathf.Max(p.Size.x, p.Size.z)).OrderBy(s => s).ElementAt(pieces.Count / 2) : 1f;
            var gap = Mathf.Clamp(typical * 0.5f, 0.12f, 1.5f);
            var area = pieces.Sum(p => (p.Size.x + gap) * (p.Size.z + gap));
            var lineLength = Mathf.Clamp(Mathf.Sqrt(area) * 1.6f, 2.5f, 26f);

            var x = 1.2f;
            var lineZ = 0f;
            var lineDepth = 0f;
            var widest = 0f;
            foreach (var piece in pieces)
            {
                if (x > 1.2f && x + piece.Size.x > lineLength)
                {
                    widest = Mathf.Max(widest, x);
                    x = 1.2f;
                    lineZ -= lineDepth + gap;
                    lineDepth = 0f;
                }

                Place(piece, row, new Vector3(x + (piece.Size.x / 2f), 0f, lineZ - (piece.Size.z / 2f)));
                x += piece.Size.x + gap;
                lineDepth = Mathf.Max(lineDepth, piece.Size.z);
            }

            widest = Mathf.Max(widest, x);
            var depth = -lineZ + lineDepth;

            if (SnappingSets.Contains(set.Name))
            {
                // Three of each module-sized piece touching side by side: seams and z-fighting show here.
                var snap = new GameObject("Snap test").transform;
                snap.SetParent(row, false);
                var snapZ = -(depth + 3f);
                x = 1.2f;
                var snapDepth = 0f;
                foreach (var piece in pieces.Where(IsModule))
                {
                    if (x > 1.2f && x + (piece.Size.x * 3f) > 40f)
                    {
                        x = 1.2f;
                        snapZ -= snapDepth + 1.5f;
                        snapDepth = 0f;
                    }

                    var pitch = Mathf.Round(piece.Size.x);
                    for (var i = 0; i < 3; i++)
                    {
                        // By pivot, not by bounds: this is how a level builder snaps them.
                        var instance = (GameObject)PrefabUtility.InstantiatePrefab(piece.Model);
                        instance.transform.SetParent(snap, false);
                        instance.transform.localPosition = new Vector3(x + (pitch / 2f) + (i * pitch), 0f, snapZ - (piece.Size.z / 2f));
                    }

                    x += (pitch * 3f) + 1.5f;
                    snapDepth = Mathf.Max(snapDepth, piece.Size.z);
                    widest = Mathf.Max(widest, x);
                }

                depth = -snapZ + snapDepth;
            }

            return (widest, depth);
        }

        /// <summary>A piece as wide as a whole number of metres (1, 2, 4...), within 2 cm: a module that snaps.</summary>
        private static bool IsModule(Piece piece)
        {
            var rounded = Mathf.Round(piece.Size.x);
            return rounded >= 1f && Mathf.Abs(piece.Size.x - rounded) < 0.02f;
        }

        /// <summary>Stands the piece with its footprint centred on <paramref name="spot"/> and its lowest point on the ground.</summary>
        private static void Place(Piece piece, Transform row, Vector3 spot)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(piece.Model);
            instance.transform.SetParent(row, false);
            instance.transform.localPosition = new Vector3(spot.x - piece.Center.x, -piece.Min.y, spot.z - piece.Center.z);
        }

        /// <summary>
        /// Game-camera shots of the review scene. "-sets a+b" picks the sets (all by default), "-zoom 8+20" the camera
        /// distances, "-out folder" where the JPGs go, "-prefix name" names them name-1.jpg, name-2.jpg...; without a
        /// prefix each is "set-z8.jpg". "-snap" frames the set's snap test instead of the whole set.
        /// </summary>
        public static void ShotsFromCommandLine() => Run(() =>
        {
            var args = Environment.GetCommandLineArgs();
            string Arg(string name) => Array.IndexOf(args, name) >= 0 ? args[Array.IndexOf(args, name) + 1] : null;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var root = GameObject.Find("Blender models").transform;
            var sets = Arg("-sets")?.Split('+') ?? Enumerable.Range(0, root.childCount).Select(i => root.GetChild(i).name).ToArray();
            var zooms = (Arg("-zoom") ?? "20").Split('+').Select(float.Parse).ToArray();
            var folder = Arg("-out") ?? "Temp/BlenderModelsReview";
            var prefix = Arg("-prefix");
            var snap = args.Contains("-snap");
            Directory.CreateDirectory(folder);
            var camera = UnityEngine.Object.FindAnyObjectByType<Camera>();
            var n = 1;
            foreach (var set in sets)
            {
                var target = root.Find(snap ? set + "/Snap test" : set);
                if (target == null)
                {
                    Debug.LogWarning("No set " + set);
                    continue;
                }

                var renderers = target.GetComponentsInChildren<Renderer>();
                var bounds = renderers[0].bounds;
                foreach (var r in renderers)
                {
                    bounds.Encapsulate(r.bounds);
                }

                foreach (var zoom in zooms)
                {
                    // zoom 0 frames the whole set; otherwise the game's own camera distance, looking at the set's middle.
                    var distance = zoom > 0f ? zoom : bounds.extents.magnitude / Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.7f;
                    camera.transform.position = new Vector3(bounds.center.x, 0f, bounds.center.z) - (camera.transform.forward * distance);
                    camera.farClipPlane = Mathf.Max(200f, distance * 4f);
                    var name = prefix != null ? $"{prefix}-{n++}" : $"{set}{(snap ? "-snap" : string.Empty)}-z{zoom:0}";
                    Shoot(camera, $"{folder}/{name}.jpg");
                }
            }
        });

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
            File.WriteAllBytes(path, image.EncodeToJPG(85));
            UnityEngine.Object.DestroyImmediate(image);
            target.Release();
        }
    }

    /// <summary>
    /// Import settings for everything under Art/Generated/Blender, from Tools/Blender/Models/UNITY-NOTES.md. Set while
    /// Unity imports the file, so a fresh checkout (or a file added later) gets them without running the importer.
    /// </summary>
    public sealed class BlenderModelsPostprocessor : AssetPostprocessor
    {
        /// <summary>
        /// Screen heights where the detail steps down. UNITY-NOTES asks for 50 % / 20 % / cull at 2 %, but from the game
        /// camera (8–20 m away) a barrel fills 9–23 % of the screen and a coin under 1 %, so those numbers would show
        /// LOD1 nearly always and hide the small props. These keep full detail for anything over 3 % and never cull
        /// what the camera can still see.
        /// </summary>
        public const float Lod0Until = 0.03f;
        public const float Lod1Until = 0.001f;

        private bool Ours => assetPath.StartsWith(BlenderModelsImporter.TargetRoot + "/", StringComparison.Ordinal);

        private void OnPreprocessTexture()
        {
            if (!Ours)
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            var name = Path.GetFileNameWithoutExtension(assetPath);
            var normal = name.EndsWith("_Normal", StringComparison.Ordinal);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normal && !name.EndsWith("_Mask", StringComparison.Ordinal);
            importer.maxTextureSize = 2048;
            importer.mipmapEnabled = true;
        }

        private void OnPreprocessModel()
        {
            if (!Ours)
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = false;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.addCollider = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        }

        private void OnPostprocessModel(GameObject model)
        {
            if (!Ours)
            {
                return;
            }

            var group = model.GetComponent<LODGroup>();
            if (group == null)
            {
                return;
            }

            var lods = group.GetLODs();
            for (var i = 0; i < lods.Length; i++)
            {
                lods[i].screenRelativeTransitionHeight = i == lods.Length - 1 ? Lod1Until : Lod0Until * Mathf.Pow(0.4f, i);
            }

            group.SetLODs(lods);
            group.RecalculateBounds();
        }
    }
}
