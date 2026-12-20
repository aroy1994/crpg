using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Data;
using Crpg.Unity.Content;
using Crpg.Unity.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Crpg.Editor.Dressing
{
    /// <summary>
    /// DD-7: builds each scene's set dressing (Data/Dressing) into a "Set Dressing" group: vignettes of props set on
    /// the ground (or on what they're stacked on), each piece turned, scaled and tinted a little differently so no two
    /// neighbours match, and wear patches (paths, mud, straw, ruts, puddles on the ground; soot and moss on walls). No
    /// colliders, so the NavMesh and clicks are untouched. Rerunning replaces the group. Writes Logs/dressing-placed.txt.
    /// </summary>
    public static class DressingPlacer
    {
        public const string RootName = "Set Dressing";
        public const string Folder = "Assets/_Project/Art/Generated/Dressing";
        private const string ModelRoot = "Assets/_Project/Art/Generated/Blender";

        private static readonly Dictionary<string, Color> WearColors = new Dictionary<string, Color>
        {
            ["path"] = new Color(0.36f, 0.29f, 0.21f, 0.7f),
            ["mud"] = new Color(0.22f, 0.17f, 0.12f, 0.85f),
            ["straw"] = new Color(0.72f, 0.6f, 0.34f, 0.8f),
            ["soot"] = new Color(0.07f, 0.06f, 0.06f, 0.7f),
            ["moss"] = new Color(0.25f, 0.33f, 0.16f, 0.75f),
            ["ruts"] = new Color(0.27f, 0.21f, 0.15f, 0.75f),
            ["puddle"] = new Color(0.16f, 0.18f, 0.2f, 0.55f),
            // FF-7: hoarfrost on the grass late in Leaffall (plain white frost: violet frost is the Elder Age's alone).
            ["frost"] = new Color(0.86f, 0.89f, 0.92f, 0.42f),
            // QB-4: on the walls (BuildingWear): street mud thrown up, soot from doors and stacks, mended patches (newer,
            // lighter work), and on the ground the swept floor round Durgan's anvil (packed and pale, nothing on it).
            ["splash"] = new Color(0.27f, 0.21f, 0.15f, 0.8f),
            ["streak"] = new Color(0.06f, 0.055f, 0.05f, 0.62f),
            ["patch"] = new Color(0.6f, 0.52f, 0.4f, 0.7f),
            ["swept"] = new Color(0.52f, 0.45f, 0.36f, 0.55f),
        };

        /// <summary>Every wear kind's colour (a test checks each kind in DressingSetData.WearKinds has one).</summary>
        public static IReadOnlyDictionary<string, Color> WearColorsByKind => WearColors;

        [MenuItem("Crpg/World/Place Set Dressing")]
        public static void PlaceAll()
        {
            var registry = ContentLoader.LoadFolder(ContentSource.DataRoot).Registry;
            var report = new StringBuilder();
            foreach (var set in registry.OfType<DressingSetData>())
            {
                var path = AssetDatabase.FindAssets("t:Scene " + set.Scene).Select(AssetDatabase.GUIDToAssetPath)
                    .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == set.Scene);
                if (path == null)
                {
                    report.AppendLine($"!! no scene {set.Scene}");
                    continue;
                }

                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (var old in scene.GetRootGameObjects().Where(g => g.name == RootName))
                {
                    Object.DestroyImmediate(old);
                }

                Physics.SyncTransforms();
                var root = new GameObject(RootName);
                var placed = 0;
                foreach (var vignette in set.Vignettes)
                {
                    placed += Vignette(root.transform, vignette, report);
                }

                var wear = new GameObject("Wear");
                wear.transform.SetParent(root.transform, false);
                // QB-4 round 2: wear lies on the ground that is drawn (DrawnGround), so the painted ground never shows
                // through a patch where it sits a little above the walk collider.
                var drawn = DrawnGround.AddTemporary(scene);
                try
                {
                    for (var i = 0; i < set.Wear.Count; i++)
                    {
                        Wear(wear.transform, set.Wear[i], i, report);
                    }
                }
                finally
                {
                    DrawnGround.Remove(drawn);
                }

                // QB-4: the buildings' weather and lives (Silverdell, the opening yard), and no two mine rocks alike.
                BuildingWear.Place(root.transform, set.Scene, report);
                RockVariety.Apply(scene, report);

                report.AppendLine($"{set.Scene}: {set.Vignettes.Count} vignettes, {placed} pieces, {set.Wear.Count} wear patches");
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            File.WriteAllText(Path.Combine("Logs", "dressing-placed.txt"), report.ToString());
        }

        public static void PlaceFromCommandLine() => PlaceAll();

        /// <summary>
        /// A piece's asset: "clutter/barrel" is a Blender model, "meshy-animals/dog_lying" a Meshy animal prefab (MQ-7:
        /// the cat on the bakehouse stool, the hens, the lying dogs), which keeps its own animator and painted material.
        /// </summary>
        public static string ModelPath(string model)
        {
            var parts = model.Split('/');
            return parts[0] == MeshyAnimalImport.Set
                ? MeshyAnimalImport.PrefabPath(parts[1])
                : $"{ModelRoot}/{parts[0]}/Models/{parts[1]}.fbx";
        }

        internal static int Vignette(Transform root, VignetteData data, StringBuilder report)
        {
            var group = new GameObject("Vignette " + data.Name);
            group.transform.SetParent(root, false);
            var centre = new Vector3(data.At[0], 0f, data.At[1]);
            group.transform.position = new Vector3(centre.x, Ground(centre, null), centre.z);
            var random = new System.Random(Hash(data.Id));
            var turn = Quaternion.Euler(0f, data.Yaw, 0f);
            var count = 0;
            var index = 0;
            foreach (var piece in data.Pieces)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(piece.Model));
                if (model == null)
                {
                    report.AppendLine($"  {data.Id}: no model {piece.Model}");
                    continue;
                }

                var go = (GameObject)PrefabUtility.InstantiatePrefab(model, group.transform);
                var spot = centre + (turn * new Vector3(piece.Offset[0], 0f, piece.Offset[1]));
                // Variety: a few degrees and a few percent either way, and one of three tints, so repeats never match.
                var yaw = data.Yaw + piece.Yaw + ((float)random.NextDouble() * 16f) - 8f;
                var scale = (piece.Scale <= 0f ? 1f : piece.Scale) * (0.94f + ((float)random.NextDouble() * 0.12f));
                go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * model.transform.localRotation;
                go.transform.localScale = model.transform.localScale * scale;
                go.transform.position = spot;
                Tint(go, (index + random.Next(3)) % 3);
                foreach (var collider in go.GetComponentsInChildren<Collider>())
                {
                    Object.DestroyImmediate(collider);
                }

                // Sit the piece's base on the ground (or lift it onto what it's stacked on).
                var bounds = Bounds(go);
                // QB-1 round 3: settle where the piece actually lies (its bounds centre), not at its pivot. On the shaped
                // mine floor a flat piece whose pivot sits off to one side (the saboteurs' fuse coil) was buried uphill.
                var ground = Settle(new Vector3(bounds.center.x, spot.y, bounds.center.z), root, group.transform, go, piece.Lift);
                go.transform.position += Vector3.up * (ground - bounds.min.y);
                go.isStatic = go.GetComponentInChildren<Animator>() == null; // a lying dog still breathes
                count++;
                index++;
            }

            return count;
        }

        internal static void Wear(Transform root, WearData data, int index, StringBuilder report)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "Wear " + data.Kind;
            quad.transform.SetParent(root, false);
            quad.GetComponent<MeshRenderer>().sharedMaterial = WearMaterial(data.Kind);
            quad.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var at = new Vector3(data.At[0], 0f, data.At[1]);
            if (data.Lift > 0f && Wall(new Vector3(at.x, data.Lift, at.z), out var hit))
            {
                quad.transform.position = hit.point + (hit.normal * 0.02f);
                quad.transform.rotation = Quaternion.LookRotation(-hit.normal, Vector3.up) * Quaternion.Euler(0f, 0f, data.Yaw);
                quad.transform.localScale = new Vector3(data.Size[0], data.Size[1], 1f);
            }
            else
            {
                // On the ground, each patch a hair above the last so overlaps never flicker.
                var lift = 0.012f + ((index % 8) * 0.002f);
                quad.transform.position = new Vector3(at.x, Ground(at, root) + lift, at.z);
                quad.transform.rotation = Quaternion.Euler(90f, data.Yaw, 0f);
                quad.transform.localScale = new Vector3(data.Size[0], data.Size[1], 1f);
                // QB-1: the ground has a shape now; a flat quad would cut into a swale or float over a hollow.
                ConformToGround(quad, root, lift);
                if (data.Lift > 0f)
                {
                    report.AppendLine($"  wear {data.Kind} at {at.x},{at.z}: no wall within 3 m, laid on the ground");
                }
            }

            if (data.Kind == "puddle")
            {
                quad.AddComponent<RainPuddle>();
            }

            if (data.Lift <= 0f && (data.Kind == "mud" || data.Kind == "straw" || data.Kind == "puddle"))
            {
                quad.AddComponent<SurfacePatch>().Surface = data.Kind == "straw" ? Crpg.Game.Audio.Footsteps.Straw : Crpg.Game.Audio.Footsteps.Mud;
            }

            quad.isStatic = true;
        }

        /// <summary>
        /// Where a piece's base goes. A lift of 1.5 m or more hangs it (washing on a line). A smaller lift means it is
        /// stacked: it rests on the highest piece of its vignette (or any surface) under it, never in the air, since
        /// the data's lifts are only guesses at crate and table heights.
        /// </summary>
        private static float Settle(Vector3 spot, Transform root, Transform group, GameObject self, float lift)
        {
            var ground = Ground(spot, root);
            if (lift >= 1.5f)
            {
                return ground + lift;
            }

            if (lift <= 0f)
            {
                return ground;
            }

            var best = ground;
            foreach (var r in group.GetComponentsInChildren<Renderer>())
            {
                if (r.transform.IsChildOf(self.transform))
                {
                    continue;
                }

                var b = r.bounds;
                if (spot.x >= b.min.x && spot.x <= b.max.x && spot.z >= b.min.z && spot.z <= b.max.z && b.max.y <= ground + lift + 0.35f)
                {
                    best = Mathf.Max(best, b.max.y);
                }
            }

            var surface = Ground(new Vector3(spot.x, ground + lift + 0.3f, spot.z), root);
            return Mathf.Max(best, surface <= ground + lift + 0.3f ? surface : ground);
        }

        /// <summary>
        /// QB-1: bends a ground patch (a quad lying flat) over the ground under it: a 6 x 6 grid whose every point sits
        /// <paramref name="lift"/> above the ground. The quad's local -Z is world up (it is turned 90 degrees about X),
        /// so each point moves along -Z by its height difference. The mesh is saved inside the scene.
        /// </summary>
        private static void ConformToGround(GameObject quad, Transform skip, float lift)
        {
            // QB-4 round 2: a cell every half metre or so each way. A fixed 6 x 6 grid gave a 14 m rut patch 2.3 m cells,
            // and the shaped ground's hollows poked up through the straight runs between samples as pale polygons.
            var t = quad.transform;
            var cellsX = ConformCells(t.localScale.x);
            var cellsY = ConformCells(t.localScale.y);
            var vertices = new Vector3[(cellsX + 1) * (cellsY + 1)];
            var uv = new Vector2[vertices.Length];
            for (var iy = 0; iy <= cellsY; iy++)
            {
                for (var ix = 0; ix <= cellsX; ix++)
                {
                    var local = new Vector3(((float)ix / cellsX) - 0.5f, ((float)iy / cellsY) - 0.5f, 0f);
                    var world = t.TransformPoint(local);
                    var rise = Ground(world, skip) + lift - world.y;
                    // Never more than a few centimetres off the quad's own plane where a ray found something odd (a prop's top).
                    local.z = -Mathf.Clamp(rise, -0.6f, 0.6f);
                    vertices[(iy * (cellsX + 1)) + ix] = local;
                    uv[(iy * (cellsX + 1)) + ix] = new Vector2((float)ix / cellsX, (float)iy / cellsY);
                }
            }

            var triangles = new List<int>();
            for (var iy = 0; iy < cellsY; iy++)
            {
                for (var ix = 0; ix < cellsX; ix++)
                {
                    var a = (iy * (cellsX + 1)) + ix;
                    // The same winding as Unity's quad (it faces -Z).
                    triangles.AddRange(new[] { a, a + cellsX + 1, a + 1, a + 1, a + cellsX + 1, a + cellsX + 2 });
                }
            }

            var mesh = new Mesh { name = quad.name + " (on the ground)", vertices = vertices, uv = uv, triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            quad.GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        /// <summary>How many cells a ground patch this long (m) is bent over: about one every half metre, at least 4.</summary>
        public static int ConformCells(float length) => Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(length) / 0.5f), 4, 64);

        /// <summary>The ground height under a point, skipping clickable things and the dressing itself.</summary>
        public static float Ground(Vector3 at, Transform skip)
        {
            // QB-1: the shaped town rises up to a couple of metres; the ray starts that much higher too.
            var rise = Mathf.Max(0f, Crpg.Editor.GreyboxBuilder.ShapeLarge(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, at.x, at.z));
            var hits = Physics.RaycastAll(new Vector3(at.x, at.y + 3f + rise, at.z), Vector3.down, 12f + rise, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => (skip == null || !h.collider.transform.IsChildOf(skip)) && h.collider.GetComponentInParent<Interactable>() == null)
                .OrderBy(h => h.distance).ToList();
            return hits.Count > 0 ? hits[0].point.y : 0f;
        }

        private static bool Wall(Vector3 at, out RaycastHit best)
        {
            best = default;
            var found = false;
            for (var a = 0; a < 360; a += 30)
            {
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                if (Physics.Raycast(at, dir, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(hit.normal.y) < 0.3f && (!found || hit.distance < best.distance))
                {
                    best = hit;
                    found = true;
                }
            }

            return found;
        }

        private static Bounds Bounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            var bounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in renderers.Skip(1))
            {
                bounds.Encapsulate(r.bounds);
            }

            return bounds;
        }

        /// <summary>QB-4: the same three tints for scene builders (the market stalls), so repeats never match.</summary>
        public static void TintVariant(GameObject go, int variant) => Tint(go, variant % 3);

        /// <summary>
        /// QB-4: a wear mark flat on a wall at a point, facing out along the wall's normal, upright (its texture's up
        /// is world up). No collider, no shadow.
        /// </summary>
        public static GameObject WallQuad(Transform root, string kind, Vector3 point, Vector3 normal, Vector2 size)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(root, false);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = WearMaterial(kind);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var flat = new Vector3(normal.x, 0f, normal.z);
            quad.transform.position = point;
            quad.transform.rotation = Quaternion.LookRotation(flat.sqrMagnitude > 0.01f ? -flat.normalized : -normal, Vector3.up);
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            quad.isStatic = true;
            return quad;
        }

        /// <summary>Variant 0 is the piece as made; 1 and 2 are kept tinted copies of its materials (saved once).</summary>
        private static void Tint(GameObject go, int variant)
        {
            if (variant == 0)
            {
                return;
            }

            var tint = variant == 1 ? new Color(0.88f, 0.84f, 0.78f) : new Color(1.06f, 1.04f, 1.02f);
            foreach (var renderer in go.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m => m == null ? null : Tinted(m, variant, tint)).ToArray();
            }
        }

        private static Material Tinted(Material source, int variant, Color tint)
        {
            var folder = Folder + "/Tints";
            Directory.CreateDirectory(folder);
            var path = $"{folder}/{source.name}_v{variant}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                return existing;
            }

            var copy = new Material(source) { name = source.name + "_v" + variant };
            foreach (var name in new[] { "_BaseColor", "_Color" })
            {
                if (copy.HasProperty(name))
                {
                    copy.SetColor(name, copy.GetColor(name) * tint);
                }
            }

            AssetDatabase.CreateAsset(copy, path);
            return copy;
        }

        private static Material WearMaterial(string kind)
        {
            Directory.CreateDirectory(Folder);
            var path = $"{Folder}/Wear {kind}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var made = material == null;
            if (made)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Wear " + kind };
            }

            material.SetTexture("_BaseMap", WearShapes.Shaped.Contains(kind) ? ShapeTexture(kind) : Blob());
            material.SetColor("_BaseColor", WearColors[kind]);
            material.SetFloat("_Smoothness", kind == "puddle" ? 0.92f : kind == "mud" ? 0.45f : 0.08f);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            // Plain alpha blending: with "preserve specular" the sky's reflection lights the whole quad, blob or not, and
            // every patch shows as a rectangle.
            material.SetFloat("_BlendModePreserveSpecular", 0f);
            material.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.SetFloat("_EnvironmentReflections", kind == "puddle" ? 1f : 0f);
            material.SetFloat("_SpecularHighlights", kind == "puddle" || kind == "mud" ? 1f : 0f);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 50;
            if (made)
            {
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                EditorUtility.SetDirty(material);
            }

            return material;
        }

        /// <summary>A soft, ragged blob (alpha) shared by every wear patch, made once.</summary>
        private static Texture2D Blob()
        {
            var path = Folder + "/wear_blob.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
            {
                return existing;
            }

            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var u = ((x + 0.5f) / size * 2f) - 1f;
                    var v = ((y + 0.5f) / size * 2f) - 1f;
                    var edge = 0.78f + (0.18f * (Mathf.PerlinNoise(x * 0.06f, y * 0.06f) - 0.5f) * 2f);
                    var d = Mathf.Sqrt((u * u) + (v * v)) / edge;
                    var grain = 0.75f + (0.25f * Mathf.PerlinNoise((x * 0.21f) + 40f, (y * 0.21f) + 40f));
                    var alpha = Mathf.Clamp01((1f - d) * 2.2f) * grain;
                    texture.SetPixel(x, y, new Color(grain, grain, grain, alpha));
                }
            }

            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>QB-4: a wall mark's own shape (WearShapes), made once per kind.</summary>
        private static Texture2D ShapeTexture(string kind)
        {
            var path = $"{Folder}/wear_{kind}.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
            {
                return existing;
            }

            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var u = (x + 0.5f) / size;
                    var v = (y + 0.5f) / size;
                    var shade = Mathf.Clamp01(WearShapes.Shade(kind, u, v));
                    texture.SetPixel(x, y, new Color(shade, shade, shade, WearShapes.Alpha(kind, u, v)));
                }
            }

            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static int Hash(string text)
        {
            unchecked
            {
                var hash = (int)2166136261;
                foreach (var c in text)
                {
                    hash = (hash ^ c) * 16777619;
                }

                return hash;
            }
        }
    }
}
