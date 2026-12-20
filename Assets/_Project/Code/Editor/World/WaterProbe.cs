using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Crpg.Editor
{
    /// <summary>
    /// QB-2 diagnostic: why the Silverrun and the race draw flat and dark. Opens Silverdell and, at the footbridge and three
    /// other river points, lists every renderer over the point (top first) with its material, shader and support, then the
    /// water shader's compile state and messages and the render pipeline's depth/opaque texture settings.
    /// Run: -executeMethod Crpg.Editor.WaterProbe.RunFromCommandLine. Report: Logs/water-probe.txt.
    /// </summary>
    public static class WaterProbe
    {
        private static readonly (string name, Vector2 at)[] Points =
        {
            ("footbridge", new Vector2(-81.6f, 0f)),
            ("north reach", new Vector2(-30f, 57f)),
            ("below the footbridge", new Vector2(-83.4f, -36f)),
            ("mill race by the wheel", new Vector2(-71.6f, -14f)),
        };

        public static void RunFromCommandLine()
        {
            var report = new StringBuilder();
            try
            {
                Run(report);
            }
            catch (Exception e)
            {
                report.AppendLine("FAILED: " + e);
            }

            Directory.CreateDirectory("Logs");
            File.WriteAllText(Path.Combine("Logs", "water-probe.txt"), report.ToString());
            Debug.Log("[WaterProbe] wrote Logs/water-probe.txt");
            EditorApplication.Exit(0);
        }

        [MenuItem("CRPG/Dev/Water Probe")]
        public static void RunFromMenu()
        {
            var report = new StringBuilder();
            Run(report);
            Directory.CreateDirectory("Logs");
            File.WriteAllText(Path.Combine("Logs", "water-probe.txt"), report.ToString());
            Debug.Log(report.ToString());
        }

        private static void Run(StringBuilder report)
        {
            report.AppendLine($"QB-2 water probe {DateTime.Now:yyyy-MM-dd HH:mm}");
            var pipeline = GraphicsSettings.currentRenderPipeline;
            report.AppendLine($"Pipeline: {(pipeline != null ? pipeline.name : "none")} (quality level {QualitySettings.GetQualityLevel()} {QualitySettings.names[QualitySettings.GetQualityLevel()]}; default {(GraphicsSettings.defaultRenderPipeline != null ? GraphicsSettings.defaultRenderPipeline.name : "none")})");
            if (pipeline != null)
            {
                foreach (var property in new[] { "supportsCameraDepthTexture", "supportsCameraOpaqueTexture", "opaqueDownsampling", "renderScale", "msaaSampleCount", "supportsHDR" })
                {
                    var info = pipeline.GetType().GetProperty(property);
                    report.AppendLine($"  {property}: {(info != null ? info.GetValue(pipeline) : "(no such property)")}");
                }
            }

            foreach (var shaderName in new[] { "Crpg/Water", "Crpg/World/Ground" })
            {
                var shader = Shader.Find(shaderName);
                if (shader == null)
                {
                    report.AppendLine($"Shader {shaderName}: NOT FOUND");
                    continue;
                }

                report.AppendLine($"Shader {shaderName}: path {AssetDatabase.GetAssetPath(shader)}, isSupported {shader.isSupported}, passCount {shader.passCount}, renderQueue {shader.renderQueue}, hasError {ShaderUtil.ShaderHasError(shader)}");
                foreach (var message in ShaderUtil.GetShaderMessages(shader))
                {
                    report.AppendLine($"  [{message.severity}] {message.platform} line {message.line}: {message.message} {message.messageDetails}");
                }
            }

            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Silverdell.unity", OpenSceneMode.Single);
            report.AppendLine($"Scene: {scene.path}");
            var renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include);
            report.AppendLine($"Renderers in the scene: {renderers.Length}");

            foreach (var (name, at) in Points)
            {
                report.AppendLine();
                report.AppendLine($"== {name} ({at.x}, {at.y}) ==");
                var over = renderers
                    .Where(r => r.bounds.min.x <= at.x && r.bounds.max.x >= at.x && r.bounds.min.z <= at.y && r.bounds.max.z >= at.y)
                    .OrderByDescending(r => SurfaceY(r, at) ?? r.bounds.max.y)
                    .ToList();
                foreach (var renderer in over)
                {
                    var surface = SurfaceY(renderer, at);
                    var size = renderer.bounds.size;
                    if (size.x > 400f && size.z > 400f && surface == null)
                    {
                        continue;
                    }

                    report.AppendLine($"- {PathOf(renderer.transform)} [{renderer.GetType().Name}] active {renderer.gameObject.activeInHierarchy} enabled {renderer.enabled} layer {LayerMask.LayerToName(renderer.gameObject.layer)}");
                    report.AppendLine($"    bounds y {renderer.bounds.min.y:0.00}..{renderer.bounds.max.y:0.00}, surface here {(surface.HasValue ? surface.Value.ToString("0.00") : "?")}, shadows {renderer.shadowCastingMode}");
                    foreach (var material in renderer.sharedMaterials)
                    {
                        if (material == null)
                        {
                            report.AppendLine("    material: (null)");
                            continue;
                        }

                        var shader = material.shader;
                        report.AppendLine($"    material {material.name} ({AssetDatabase.GetAssetPath(material)}), queue {material.renderQueue}, shader {(shader != null ? shader.name : "null")} supported {(shader != null && shader.isSupported)} passes {(shader != null ? shader.passCount : 0)} error {(shader != null && ShaderUtil.ShaderHasError(shader))}, keywords [{string.Join(" ", material.shaderKeywords)}]");
                    }
                }
            }

            report.AppendLine();
            foreach (var camera in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                report.AppendLine($"Camera {PathOf(camera.transform)}: enabled {camera.enabled}, depthTextureMode {camera.depthTextureMode}, far {camera.farClipPlane}, targetTexture {(camera.targetTexture != null ? camera.targetTexture.name : "none")}");
                foreach (var data in camera.GetComponents<MonoBehaviour>().Where(b => b != null && b.GetType().Name == "UniversalAdditionalCameraData"))
                {
                    foreach (var property in new[] { "requiresColorOption", "requiresDepthOption", "requiresColorTexture", "requiresDepthTexture", "renderType", "renderPostProcessing" })
                    {
                        var info = data.GetType().GetProperty(property);
                        report.AppendLine($"  {property}: {(info != null ? info.GetValue(data) : "(none)")}");
                    }
                }
            }
        }

        private static readonly string[] DebugViews = { "normal", "depth", "scene-colour", "reflection", "body", "nan", "vertex-data", "magenta" };
        private static readonly int GlobalDebugId = Shader.PropertyToID("_CrpgWaterDebug");

        /// <summary>
        /// Renders the footbridge from the game camera (50 degrees down, yaw 45, 40 degree lens) once per Crpg/Water debug
        /// view, to Logs/water-swatch-&lt;view&gt;.png: normal; depth (r water depth /2 m, g eye distance through it /20 m, b
        /// scene depth /200 m); the opaque colour under it; the reflection probe (magenta = unrendered or invalid, so the sky
        /// tint is used); the water body colour; NaN (magenta where the colour is not a number); vertex data (r grey water,
        /// g flow, b how much of the bed shows). Run: -executeMethod Crpg.Editor.WaterProbe.RenderSwatch.
        /// </summary>
        public static void RenderSwatch()
        {
            var report = new StringBuilder();
            report.AppendLine($"QB-2 water swatch {DateTime.Now:yyyy-MM-dd HH:mm}");
            var materials = new[] { "Water Silverrun", "Water Mill Race", "Water Clearspring", "Water Tailings" }
                .Select(name => AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Art/Water/Materials/{name}.mat")).Where(m => m != null).ToList();
            try
            {
                EditorSceneManager.OpenScene("Assets/_Project/Scenes/Silverdell.unity", OpenSceneMode.Single);
                foreach (var camera in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
                {
                    camera.enabled = false;
                }

                var focus = new Vector3(-81.5f, -1.05f, -9f); // the river just below the footbridge, so the centre pixel is water
                var rotation = Quaternion.Euler(50f, 45f, 0f);
                var go = new GameObject("Water Swatch Camera");
                var swatch = go.AddComponent<Camera>();
                swatch.fieldOfView = 40f;
                swatch.nearClipPlane = 0.3f;
                swatch.farClipPlane = 200f;
                go.transform.SetPositionAndRotation(focus - (rotation * Vector3.forward * 22f), rotation);
                var target = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 };
                swatch.targetTexture = target;
                var image = new Texture2D(960, 540, TextureFormat.RGB24, false);
                for (var view = 0; view < DebugViews.Length; view++)
                {
                    foreach (var material in materials)
                    {
                        material.SetFloat("_Debug", view);
                    }

                    // The global as well: it reaches the water whatever copy of the material the renderer holds.
                    Shader.SetGlobalFloat(GlobalDebugId, view);
                    swatch.Render();
                    var active = RenderTexture.active;
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, 960, 540), 0, 0, false);
                    image.Apply();
                    RenderTexture.active = active;
                    var centre = image.GetPixel(480, 270);
                    var magenta = 0;
                    for (var y = 0; y < 540; y += 6)
                    {
                        for (var x = 0; x < 960; x += 6)
                        {
                            var c = image.GetPixel(x, y);
                            magenta += c.r > 0.8f && c.g < 0.2f && c.b > 0.8f ? 1 : 0;
                        }
                    }
                    var path = Path.Combine("Logs", $"water-swatch-{DebugViews[view]}.png");
                    File.WriteAllBytes(path, image.EncodeToPNG());
                    report.AppendLine($"{DebugViews[view]}: {path}, centre pixel {centre}, magenta samples {magenta} of {(960 / 6) * (540 / 6)}");
                }

                Shader.SetGlobalFloat(GlobalDebugId, 0f);
                foreach (var material in materials)
                {
                    material.SetFloat("_Debug", 0f);
                }

                CullingExperiments(report, swatch, target, image, focus);
                swatch.targetTexture = null;
                target.Release();
            }
            catch (Exception e)
            {
                report.AppendLine("FAILED: " + e);
            }
            finally
            {
                foreach (var material in materials)
                {
                    material.SetFloat("_Debug", 0f);
                }

                Shader.SetGlobalFloat(GlobalDebugId, 0f);
            }

            Directory.CreateDirectory("Logs");
            File.WriteAllText(Path.Combine("Logs", "water-swatch.txt"), report.ToString());
            Debug.Log(report.ToString());
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(0);
            }
        }

        /// <summary>
        /// Run C: the water draws nothing in this path, even forced to magenta. Is it the renderer (culled, hidden) or the
        /// shader? Logs every water renderer's state and the camera's culling, then renders four test cases and counts
        /// magenta: the river renderer with a plain URP Unlit magenta; a fresh object with the river's mesh and that
        /// material; a fresh quad over the river with Crpg/Water forced to magenta; the same quad with the Unlit magenta.
        /// </summary>
        private static void CullingExperiments(StringBuilder report, Camera swatch, RenderTexture target, Texture2D image, Vector3 focus)
        {
            report.AppendLine();
            report.AppendLine($"Swatch camera: cullingMask {swatch.cullingMask}, layerCullDistances {string.Join(",", swatch.layerCullDistances.Select(d => d.ToString("0")))}, useOcclusionCulling {swatch.useOcclusionCulling}, far {swatch.farClipPlane}");
            foreach (var camera in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include).Where(c => c != swatch))
            {
                report.AppendLine($"Scene camera {PathOf(camera.transform)}: cullingMask {camera.cullingMask}, layerCullDistances {string.Join(",", camera.layerCullDistances.Select(d => d.ToString("0")))}, useOcclusionCulling {camera.useOcclusionCulling}");
            }

            var waters = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)
                .Where(r => r.sharedMaterial != null && r.sharedMaterial.shader != null && r.sharedMaterial.shader.name == "Crpg/Water").ToList();
            var unlit = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            unlit.SetColor("_BaseColor", Color.magenta);
            unlit.color = Color.magenta;

            int Shoot(string label)
            {
                swatch.Render();
                var active = RenderTexture.active;
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 960, 540), 0, 0, false);
                image.Apply();
                RenderTexture.active = active;
                var count = 0;
                for (var y = 0; y < 540; y += 6)
                {
                    for (var x = 0; x < 960; x += 6)
                    {
                        var c = image.GetPixel(x, y);
                        count += c.r > 0.8f && c.g < 0.2f && c.b > 0.8f ? 1 : 0;
                    }
                }

                File.WriteAllBytes(Path.Combine("Logs", $"water-swatch-test-{label}.png"), image.EncodeToPNG());
                report.AppendLine($"Test {label}: magenta samples {count}");
                return count;
            }

            int Count()
            {
                swatch.Render();
                var active = RenderTexture.active;
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 960, 540), 0, 0, false);
                image.Apply();
                RenderTexture.active = active;
                var count = 0;
                for (var y = 0; y < 540; y += 6)
                {
                    for (var x = 0; x < 960; x += 6)
                    {
                        var c = image.GetPixel(x, y);
                        count += c.r > 0.8f && c.g < 0.2f && c.b > 0.8f ? 1 : 0;
                    }
                }

                return count;
            }

            Shoot("baseline");
            foreach (var renderer in waters)
            {
                var filter = renderer.GetComponent<MeshFilter>();
                var mesh = filter != null ? filter.sharedMesh : null;
                var lod = renderer.GetComponentInParent<LODGroup>(true);
                report.AppendLine($"Water renderer {PathOf(renderer.transform)}: enabled {renderer.enabled}, active {renderer.gameObject.activeInHierarchy}, forceRenderingOff {renderer.forceRenderingOff}, isVisible {renderer.isVisible}, layer {renderer.gameObject.layer}, renderingLayerMask {renderer.renderingLayerMask}, staticBatch {renderer.isPartOfStaticBatch}, staticFlags {GameObjectUtility.GetStaticEditorFlags(renderer.gameObject)}, allowOcclusionWhenDynamic {renderer.allowOcclusionWhenDynamic}, sortingOrder {renderer.sortingOrder}, LODGroup {(lod != null ? PathOf(lod.transform) : "none")}, bounds {renderer.bounds}, scale {renderer.transform.lossyScale}, mesh {(mesh != null ? $"{mesh.name} v{mesh.vertexCount} sub{mesh.subMeshCount} idx{mesh.indexFormat} bounds {mesh.bounds}" : "none")}, materials {renderer.sharedMaterials.Length}, hasPropertyBlock {renderer.HasPropertyBlock()}");
            }

            var river = waters.FirstOrDefault(r => r.name == "Silverrun Water");
            if (river != null)
            {
                var keep = river.sharedMaterial;
                river.sharedMaterial = unlit;
                Shoot("river-renderer-unlit");
                report.AppendLine($"  river isVisible after that render: {river.isVisible}");
                river.sharedMaterial = keep;

                var copy = new GameObject("Water Swatch Mesh Copy");
                copy.transform.SetPositionAndRotation(river.transform.position, river.transform.rotation);
                copy.transform.localScale = river.transform.lossyScale;
                copy.AddComponent<MeshFilter>().sharedMesh = river.GetComponent<MeshFilter>().sharedMesh;
                copy.AddComponent<MeshRenderer>().sharedMaterial = unlit;
                river.enabled = false;
                Shoot("river-mesh-copy-unlit");
                copy.GetComponent<MeshRenderer>().sharedMaterial = keep;
                Shader.SetGlobalFloat(GlobalDebugId, 7f);
                Shoot("river-mesh-copy-water-forced");
                Shader.SetGlobalFloat(GlobalDebugId, 0f);
                river.enabled = true;
                UnityEngine.Object.DestroyImmediate(copy);
            }

            if (river != null)
            {
                OccluderHunt(report, river, unlit, Count, focus);
            }

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetPositionAndRotation(focus + (Vector3.up * 1.5f), Quaternion.Euler(90f, 0f, 0f));
            quad.transform.localScale = new Vector3(5f, 5f, 1f);
            var quadRenderer = quad.GetComponent<MeshRenderer>();
            var water = waters.Select(r => r.sharedMaterial).FirstOrDefault();
            if (water != null)
            {
                quadRenderer.sharedMaterial = water;
                Shader.SetGlobalFloat(GlobalDebugId, 7f);
                Shoot("quad-water-forced");
                Shader.SetGlobalFloat(GlobalDebugId, 0f);
                Shoot("quad-water-normal");
            }

            quadRenderer.sharedMaterial = unlit;
            Shoot("quad-unlit");
            UnityEngine.Object.DestroyImmediate(quad);
            UnityEngine.Object.DestroyImmediate(unlit);
        }

        /// <summary>
        /// Run C: the river mesh draws nothing even in plain Unlit. With the river in Unlit magenta: an Unlit quad at
        /// several heights over the focus (how high is whatever hides it?); the river alone with every other renderer off
        /// (is anything hiding it at all?); then each scene root, and inside any root whose switching-off brings the
        /// magenta back its children, down five levels, to name the renderer(s) in front of the water.
        /// </summary>
        private static void OccluderHunt(StringBuilder report, Renderer river, Material unlit, Func<int> count, Vector3 focus)
        {
            report.AppendLine();
            report.AppendLine("Occluder hunt (river in Unlit magenta):");
            var mesh = river.GetComponent<MeshFilter>().sharedMesh;
            var v = mesh.vertices;
            var t = mesh.triangles;
            var at = new Vector2(focus.x, focus.z);
            var heights = new System.Collections.Generic.List<float>();
            for (var k = 0; k + 2 < t.Length; k += 3)
            {
                if (TriangleHeight(river.transform.TransformPoint(v[t[k]]), river.transform.TransformPoint(v[t[k + 1]]), river.transform.TransformPoint(v[t[k + 2]]), at, out var y))
                {
                    heights.Add(y);
                }
            }

            var nan = v.Count(p => float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z));
            report.AppendLine($"  river mesh in memory over the focus: {(heights.Count == 0 ? "no triangle" : string.Join(", ", heights.Select(h => h.ToString("0.00"))))}; NaN vertices {nan}");

            var keep = river.sharedMaterial;
            river.sharedMaterial = unlit;
            try
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
                quad.GetComponent<MeshRenderer>().sharedMaterial = unlit;
                quad.transform.localScale = new Vector3(5f, 5f, 1f);
                river.enabled = false;
                foreach (var lift in new[] { -0.6f, -0.3f, 0f, 0.15f, 0.3f, 0.6f, 1.0f, 1.5f })
                {
                    quad.transform.SetPositionAndRotation(focus + (Vector3.up * lift), Quaternion.Euler(90f, 0f, 0f));
                    report.AppendLine($"  quad at y {focus.y + lift:0.00}: magenta {count()}");
                }

                river.enabled = true;
                UnityEngine.Object.DestroyImmediate(quad);

                report.AppendLine($"  river, all on: magenta {count()}");
                var others = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude).Where(r => r != river && r.enabled).ToList();
                foreach (var r in others)
                {
                    r.enabled = false;
                }

                report.AppendLine($"  river alone ({others.Count} other renderers off): magenta {count()}");
                foreach (var r in others)
                {
                    r.enabled = true;
                }

                // The first pass logs whatever, switched off, lets any magenta through; the second pass runs with those
                // found in the first switched off and logs whatever then adds more than 54 samples (about 0.4% of the frame; a tree or a
                // bridge in front is fine; a sheet over the channel is not).
                var baseline = 0;
                var found = new System.Collections.Generic.List<Renderer>();
                void Try(Transform node, int depth)
                {
                    var off = node.GetComponentsInChildren<Renderer>(false).Where(r => r != river && r.enabled).ToList();
                    if (off.Count == 0)
                    {
                        return;
                    }

                    foreach (var r in off)
                    {
                        r.enabled = false;
                    }

                    var n = count();
                    foreach (var r in off)
                    {
                        r.enabled = true;
                    }

                    if (n <= baseline + 54)
                    {
                        return;
                    }

                    if (node.GetComponent<Renderer>() != null && node.childCount == 0)
                    {
                        found.Add(node.GetComponent<Renderer>());
                    }

                    var own = node.GetComponents<Renderer>().Where(r => r != river).Select(Describe).ToList();
                    var indent = new string(' ', 2 + (depth * 2));
                    var detail = own.Count > 0 ? ", " + string.Join(" / ", own) : string.Empty;
                    report.AppendLine($"{indent}{PathOf(node)} ({off.Count} renderers{detail}) off: magenta {n}");
                    if (depth < 5)
                    {
                        foreach (Transform child in node)
                        {
                            Try(child, depth + 1);
                        }
                    }
                }

                foreach (var root in river.gameObject.scene.GetRootGameObjects())
                {
                    Try(root.transform, 0);
                }

                var sunk = found.Where(r => r.enabled).ToList();
                foreach (var r in sunk)
                {
                    r.enabled = false;
                }

                baseline = count();
                report.AppendLine($"  second pass, with {sunk.Count} found renderer(s) off: magenta {baseline}");
                foreach (var root in river.gameObject.scene.GetRootGameObjects())
                {
                    Try(root.transform, 0);
                }

                foreach (var r in sunk)
                {
                    r.enabled = true;
                }
            }
            finally
            {
                river.sharedMaterial = keep;
                river.enabled = true;
            }
        }

        private static string Describe(Renderer r)
        {
            var m = r.sharedMaterial;
            var shader = m != null && m.shader != null ? m.shader.name : "none";
            return $"{(m != null ? m.name : "null")} [{shader}] q{(m != null ? m.renderQueue : 0)} y {r.bounds.min.y:0.00}..{r.bounds.max.y:0.00}";
        }

        /// <summary>
        /// Run C: what lies over the water? Along the Silverrun, the race and the brook, every renderer whose triangles
        /// (world space, exact) cover the point is listed with its surface height there, its material, queue and shader,
        /// flagged OVER when it stands between the water and 2.5 m above it. Run: -executeMethod
        /// Crpg.Editor.WaterProbe.CoverRunFromCommandLine. Report: Logs/water-cover.txt.
        /// </summary>
        public static void CoverRunFromCommandLine()
        {
            var report = new StringBuilder();
            try
            {
                EditorSceneManager.OpenScene("Assets/_Project/Scenes/Silverdell.unity", OpenSceneMode.Single);
                var renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude)
                    .Where(r => r.enabled && r.GetComponent<MeshFilter>() != null && r.GetComponent<MeshFilter>().sharedMesh != null).ToList();
                var cache = new System.Collections.Generic.Dictionary<Renderer, (Vector3[] v, int[] t)>();
                (Vector3[] v, int[] t) World(Renderer r)
                {
                    if (!cache.TryGetValue(r, out var data))
                    {
                        var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                        var local = mesh.isReadable ? mesh.vertices : new Vector3[0];
                        var world = new Vector3[local.Length];
                        for (var i = 0; i < local.Length; i++)
                        {
                            world[i] = r.transform.TransformPoint(local[i]);
                        }

                        data = (world, mesh.isReadable ? mesh.triangles : new int[0]);
                        cache[r] = data;
                    }

                    return data;
                }

                var water = renderers.FirstOrDefault(r => r.name == "Silverrun Water");
                var points = new System.Collections.Generic.List<(string, Vector2)>();
                foreach (var (name, at) in Points)
                {
                    points.Add((name, at));
                }

                var course = GreyboxBuilder.SilverrunCourse;
                for (var i = 1; i < course.Length - 2; i++)
                {
                    points.Add(($"Silverrun {i}", Vector2.Lerp(course[i], course[i + 1], 0.5f)));
                }

                foreach (var (name, at) in points)
                {
                    var hits = new System.Collections.Generic.List<(float y, Renderer r)>();
                    foreach (var renderer in renderers)
                    {
                        var b = renderer.bounds;
                        if (at.x < b.min.x || at.x > b.max.x || at.y < b.min.z || at.y > b.max.z)
                        {
                            continue;
                        }

                        var (v, t) = World(renderer);
                        for (var k = 0; k + 2 < t.Length; k += 3)
                        {
                            if (TriangleHeight(v[t[k]], v[t[k + 1]], v[t[k + 2]], at, out var y))
                            {
                                hits.Add((y, renderer));
                            }
                        }
                    }

                    var waterY = hits.Where(h => h.r == water).Select(h => (float?)h.y).FirstOrDefault();
                    report.AppendLine($"== {name} ({at.x:0.0}, {at.y:0.0}): water {(waterY.HasValue ? waterY.Value.ToString("0.00") : "none")}");
                    foreach (var (y, r) in hits.OrderByDescending(h => h.y).GroupBy(h => (h.r, Mathf.Round(h.y * 20f))).Select(g => g.First()))
                    {
                        var over = waterY.HasValue && r != water && y > waterY.Value - 0.02f && y < waterY.Value + 2.5f;
                        var m = r.sharedMaterial;
                        report.AppendLine($"  {(over ? "OVER " : "     ")}{y,7:0.00} {PathOf(r.transform)} | {(m != null ? m.name : "null")} q{(m != null ? m.renderQueue : 0)} {(m != null && m.shader != null ? m.shader.name : "")}");
                    }
                }
            }
            catch (Exception e)
            {
                report.AppendLine("FAILED: " + e);
            }

            Directory.CreateDirectory("Logs");
            File.WriteAllText(Path.Combine("Logs", "water-cover.txt"), report.ToString());
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(0);
            }
        }

        private static bool TriangleHeight(Vector3 a, Vector3 b, Vector3 c, Vector2 at, out float y)
        {
            y = 0f;
            var den = ((b.z - c.z) * (a.x - c.x)) + ((c.x - b.x) * (a.z - c.z));
            if (Mathf.Abs(den) < 1e-9f)
            {
                return false;
            }

            var l1 = (((b.z - c.z) * (at.x - c.x)) + ((c.x - b.x) * (at.y - c.z))) / den;
            var l2 = (((c.z - a.z) * (at.x - c.x)) + ((a.x - c.x) * (at.y - c.z))) / den;
            var l3 = 1f - l1 - l2;
            if (l1 < -1e-5f || l2 < -1e-5f || l3 < -1e-5f)
            {
                return false;
            }

            y = (l1 * a.y) + (l2 * b.y) + (l3 * c.y);
            return true;
        }

        /// <summary>The height of a mesh renderer's surface over a point: the nearest vertex's y (enough to tell layers apart).</summary>
        private static float? SurfaceY(Renderer renderer, Vector2 at)
        {
            var filter = renderer.GetComponent<MeshFilter>();
            var mesh = filter != null ? filter.sharedMesh : null;
            if (mesh == null || !mesh.isReadable || mesh.vertexCount > 300000)
            {
                return null;
            }

            var best = float.MaxValue;
            float? y = null;
            foreach (var vertex in mesh.vertices)
            {
                var world = renderer.transform.TransformPoint(vertex);
                var d = ((world.x - at.x) * (world.x - at.x)) + ((world.z - at.y) * (world.z - at.y));
                if (d < best)
                {
                    best = d;
                    y = world.y;
                }
            }

            return best < 16f ? y : null;
        }

        private static string PathOf(Transform transform)
        {
            var path = transform.name;
            while (transform.parent != null)
            {
                transform = transform.parent;
                path = transform.name + "/" + path;
            }

            return path;
        }
    }
}
