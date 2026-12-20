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

        private static readonly string[] DebugViews = { "normal", "depth", "scene-colour", "reflection", "body", "nan", "vertex-data" };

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

                    swatch.Render();
                    var active = RenderTexture.active;
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, 960, 540), 0, 0, false);
                    image.Apply();
                    RenderTexture.active = active;
                    var centre = image.GetPixel(480, 270);
                    var path = Path.Combine("Logs", $"water-swatch-{DebugViews[view]}.png");
                    File.WriteAllBytes(path, image.EncodeToPNG());
                    report.AppendLine($"{DebugViews[view]}: {path}, centre pixel {centre}");
                }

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
            }

            Directory.CreateDirectory("Logs");
            File.WriteAllText(Path.Combine("Logs", "water-swatch.txt"), report.ToString());
            Debug.Log(report.ToString());
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(0);
            }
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
