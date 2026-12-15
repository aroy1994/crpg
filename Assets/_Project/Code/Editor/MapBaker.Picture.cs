using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Data;
using Crpg.Game.Maps;
using Crpg.Unity.Combat;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Editor
{
    /// <summary>
    /// BB-6: makes a map's picture. "render" maps are photographed from straight above with a temporary camera and
    /// handed to <see cref="MapInk"/> to be drawn as ink and wash; "plan" maps (and a render that came back blank)
    /// are drawn from the NavMesh's triangles as a floor plan. The scene is only looked at: what is hidden or relit
    /// for the photograph is never saved.
    /// </summary>
    public static partial class MapBaker
    {
        private static readonly List<NavMeshDataInstance> AddedNavMeshes = new List<NavMeshDataInstance>();

        /// <summary>Makes and saves the picture; returns the PNG's size in bytes (0 if none could be made).</summary>
        private static long SavePicture(MapData map, NavMeshTriangulation navMesh, StringBuilder report)
        {
            var projection = new MapProjection(map.Bounds);
            var (width, height) = projection.PixelSize(LongSide);
            byte[] picture = null;
            if (map.Style == MapData.Render)
            {
                var photo = Photograph(projection, width, height, report);
                if (photo != null && !MapInk.LooksEmpty(photo, width, height))
                {
                    picture = MapInk.FromRender(photo, width, height, Style);
                    report.AppendLine("  Picture: rendered from above, drawn as ink and wash.");
                }
                else
                {
                    report.AppendLine("  The render came back blank (no graphics device?): drawing a floor plan instead.");
                }
            }

            if (picture == null)
            {
                if (navMesh.vertices == null || navMesh.vertices.Length == 0)
                {
                    report.AppendLine("  NO PICTURE: the scene has no NavMesh to draw a floor plan from.");
                    return 0;
                }

                picture = MapInk.FromPlan(FloorMask(navMesh, projection, width, height), width, height, Style);
                report.AppendLine("  Picture: floor plan from the NavMesh.");
            }

            var path = $"{ImageFolder}/{map.ImageName}.png";
            File.WriteAllBytes(path, ToPng(picture, width, height));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            ConfigureImport(path);
            var bytes = new FileInfo(path).Length;
            report.AppendLine($"  {path}: {width} x {height}, {bytes / 1024} KB.");
            return bytes;
        }

        // ---- The photograph ----

        /// <summary>
        /// Renders the rectangle from straight above, north at the top. Returns three bytes a pixel, rows from the
        /// top, or null if the camera couldn't render at all.
        /// </summary>
        private static byte[] Photograph(MapProjection projection, int width, int height, StringBuilder report)
        {
            report.AppendLine("  Hidden for the picture: " + HideForPicture());
            LightFromAbove();
            var renderers = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(r => !r.forceRenderingOff).ToList();
            var top = renderers.Count > 0 ? renderers.Max(r => r.bounds.max.y) : 20f;
            var bottom = renderers.Count > 0 ? renderers.Min(r => r.bounds.min.y) : 0f;

            var holder = new GameObject("Map Bake Camera") { hideFlags = HideFlags.HideAndDontSave };
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            var asyncShaders = ShaderUtil.allowAsyncCompilation;
            var fog = RenderSettings.fog;
            var active = RenderTexture.active;
            try
            {
                // Shaders still compiling would draw as flat cyan; make the editor finish them first.
                ShaderUtil.allowAsyncCompilation = false;
                RenderSettings.fog = false;

                var camera = holder.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = projection.Depth / 2f;
                camera.aspect = projection.Aspect;
                camera.transform.position = new Vector3((projection.XMin + projection.XMax) / 2f, top + 10f, (projection.ZMin + projection.ZMax) / 2f);

                // Looking straight down with the top of the picture to the north (+Z), so east (+X) is on the right.
                camera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                camera.nearClipPlane = 0.5f;
                camera.farClipPlane = (top - bottom) + 30f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.42f, 0.42f, 0.36f);
                camera.allowHDR = false;
                camera.allowMSAA = false;

                // Hover-name boxes (Ignore Raycast) and anything on the UI layer are not part of the place.
                camera.cullingMask = ~((1 << PlaceName.Layer) | (1 << 5));
                camera.targetTexture = target;
                camera.Render();

                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                var pixels = texture.GetPixels32();
                var rgb = new byte[width * height * 3];
                for (var y = 0; y < height; y++)
                {
                    // Unity's rows run from the bottom; the map's from the top.
                    var from = (height - 1 - y) * width;
                    for (var x = 0; x < width; x++)
                    {
                        var i = ((y * width) + x) * 3;
                        rgb[i] = pixels[from + x].r;
                        rgb[i + 1] = pixels[from + x].g;
                        rgb[i + 2] = pixels[from + x].b;
                    }
                }

                return rgb;
            }
            catch (System.Exception e)
            {
                report.AppendLine("  The render failed: " + e.Message);
                return null;
            }
            finally
            {
                RenderTexture.active = active;
                RenderSettings.fog = fog;
                ShaderUtil.allowAsyncCompilation = asyncShaders;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(holder);
            }
        }

        /// <summary>
        /// Takes out of the photograph what isn't part of the place: people and creatures, the party, developer
        /// labels, particles and trails, and the click markers and selection rings. Returns what it hid, for the report.
        /// </summary>
        private static string HideForPicture()
        {
            var counts = new SortedDictionary<string, int>();
            foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var why = WhyHidden(renderer);
                if (why != null)
                {
                    renderer.forceRenderingOff = true;
                    counts[why] = counts.TryGetValue(why, out var n) ? n + 1 : 1;
                }
            }

            return counts.Count == 0 ? "nothing." : string.Join(", ", counts.Select(c => $"{c.Value} {c.Key}")) + " (renderers).";
        }

        private static string WhyHidden(Renderer renderer)
        {
            if (renderer is ParticleSystemRenderer || renderer is TrailRenderer || renderer is LineRenderer)
            {
                return "effects";
            }

            if (renderer.GetComponent<TextMesh>() != null || renderer.GetComponentInParent<DevOnly>() != null)
            {
                return "developer labels";
            }

            if (renderer.GetComponentInParent<Crpg.Unity.Movement.PartyMember>() != null || renderer.GetComponentInParent<CombatantView>() != null)
            {
                return "party and creatures";
            }

            // People: anyone to talk to or buy from, the townsfolk on their rounds, and any other human figure (a
            // humanoid rig; a prop that merely has an Animator stays in the picture).
            var thing = renderer.GetComponentInParent<Interactable>();
            var animator = renderer.GetComponentInParent<Animator>();
            if (renderer.GetComponentInParent<RoutineWalker>() != null || renderer.GetComponentInParent<TownsfolkRound>() != null || (animator != null && animator.isHuman)
                || (thing != null && (thing.Kind == InteractableKind.Talk || thing.Kind == InteractableKind.Merchant)))
            {
                return "people";
            }

            // The click marker ("Destination Marker") and the selection and turn rings ("Selection Ring", "Turn Ring").
            var name = renderer.name;
            return name.EndsWith("Marker") || name.EndsWith(" Ring") ? "markers and rings" : null;
        }

        /// <summary>
        /// Lights the scene for a drawing rather than for mood: no shadows (their edges would be inked as if they were
        /// walls), and the sun high in the south-east so the two sides of a roof take different tones.
        /// </summary>
        private static void LightFromAbove()
        {
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                light.shadows = LightShadows.None;
                if (light.type == LightType.Directional)
                {
                    light.transform.rotation = Quaternion.Euler(62f, 315f, 0f);
                    light.color = Color.white;
                    light.intensity = Mathf.Max(light.intensity, 1f);
                }
            }
        }

        // ---- The floor plan ----

        /// <summary>
        /// The scene's walkable ground. A scene opened in the editor normally has its NavMesh loaded by its
        /// NavMeshSurface; if not, the surfaces' saved data is loaded for the bake and released afterwards.
        /// </summary>
        private static NavMeshTriangulation NavMeshTriangles()
        {
            var triangles = NavMesh.CalculateTriangulation();
            if (triangles.vertices != null && triangles.vertices.Length > 0)
            {
                return triangles;
            }

            foreach (var surface in Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(s => s.navMeshData != null))
            {
                AddedNavMeshes.Add(NavMesh.AddNavMeshData(surface.navMeshData, surface.transform.position, surface.transform.rotation));
            }

            return NavMesh.CalculateTriangulation();
        }

        private static void ReleaseNavMesh()
        {
            foreach (var instance in AddedNavMeshes)
            {
                instance.Remove();
            }

            AddedNavMeshes.Clear();
        }

        private static bool[] FloorMask(NavMeshTriangulation navMesh, MapProjection projection, int width, int height)
        {
            var mask = new bool[width * height];
            for (var i = 0; i + 2 < navMesh.indices.Length; i += 3)
            {
                var a = Pixel(projection, navMesh.vertices[navMesh.indices[i]], width, height);
                var b = Pixel(projection, navMesh.vertices[navMesh.indices[i + 1]], width, height);
                var c = Pixel(projection, navMesh.vertices[navMesh.indices[i + 2]], width, height);
                MapInk.FillTriangle(mask, width, height, a.x, a.y, b.x, b.y, c.x, c.y);
            }

            return mask;
        }

        private static Vector2 Pixel(MapProjection projection, Vector3 world, int width, int height)
        {
            var (u, v) = projection.ToMap(world.x, world.z);
            return new Vector2(u * width, v * height);
        }

        // ---- Saving ----

        private static byte[] ToPng(byte[] rgb, int width, int height)
        {
            // Back to Unity's bottom-first rows for the encoder.
            var flipped = new byte[rgb.Length];
            var row = width * 3;
            for (var y = 0; y < height; y++)
            {
                System.Buffer.BlockCopy(rgb, y * row, flipped, (height - 1 - y) * row, row);
            }

            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                texture.LoadRawTextureData(flipped);
                texture.Apply();
                return texture.EncodeToPNG();
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        /// <summary>A map is a flat picture shown at its own size: no mipmaps, no stretching to a power of two, no tiling.</summary>
        private static void ConfigureImport(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                return;
            }

            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = LongSide;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }
    }
}
