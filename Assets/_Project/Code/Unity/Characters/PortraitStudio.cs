using UnityEngine;

namespace Crpg.Unity.Characters
{
    /// <summary>
    /// V-2: takes a head-and-shoulders portrait of a figure. A camera three-quarters to the figure's right, a warm key
    /// light from the upper left and a cool rim light from behind; the figure is rendered over a key color, which is
    /// then replaced by a soft painted background in the person's color (a brushy gradient, a glow behind the head and
    /// a vignette). Used by the editor for the cast's portraits and in play for portraits of the player's appearance.
    /// </summary>
    public static class PortraitStudio
    {
        public const int ShotWidth = 384;
        public const int ShotHeight = 512;

        private static readonly Color Key = new Color(1f, 0f, 1f, 1f);

        /// <summary>
        /// Renders <paramref name="subject"/> (facing +Z) framed on <paramref name="head"/>; <paramref name="scale"/> is
        /// the figure's size (1 for a human, about 0.6 for a halfling), so smaller people fill the frame the same way.
        /// </summary>
        public static Texture2D Shoot(Vector3 head, float scale, Color background, int seed)
        {
            var rig = new GameObject("Portrait Studio");
            var target = RenderTexture.GetTemporary(ShotWidth, ShotHeight, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            try
            {
                var camera = rig.AddComponent<Camera>();
                camera.enabled = false;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Key;
                camera.fieldOfView = 20f;
                camera.nearClipPlane = 0.05f;
                camera.farClipPlane = 12f;
                camera.allowMSAA = false;
                camera.allowHDR = false;
                camera.targetTexture = target;

                // Three-quarter view, a little above eye level, framed from the crown to the chest.
                var aim = head + (Vector3.down * (0.16f * scale));
                var toCamera = Quaternion.Euler(-8f, 30f, 0f) * Vector3.forward;
                camera.transform.position = aim + (toCamera * ((1.75f * scale) + 0.15f));
                camera.transform.LookAt(aim);

                Light(rig, "Key", new Color(1f, 0.86f, 0.68f), 1.5f, Quaternion.Euler(35f, 215f, 0f));
                Light(rig, "Rim", new Color(0.55f, 0.66f, 1f), 1.1f, Quaternion.Euler(20f, 30f, 0f));
                Light(rig, "Fill", new Color(0.5f, 0.42f, 0.4f), 0.25f, Quaternion.Euler(10f, 135f, 0f));

                camera.Render();
                RenderTexture.active = target;
                var shot = new Texture2D(ShotWidth, ShotHeight, TextureFormat.RGBA32, false);
                shot.ReadPixels(new Rect(0, 0, ShotWidth, ShotHeight), 0, 0);
                shot.Apply();
                Paint(shot, background, seed);
                return shot;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                // At once, even in play: the studio's lights mustn't light the scene for the rest of the frame.
                Object.DestroyImmediate(rig);
            }
        }

        /// <summary>Swaps the key color for a painted background; slightly darkens the figure's lower edge into it.</summary>
        public static void Paint(Texture2D shot, Color background, int seed)
        {
            var pixels = shot.GetPixels();
            var w = shot.width;
            var h = shot.height;
            var light = Color.Lerp(background, new Color(0.95f, 0.88f, 0.75f), 0.22f);
            var dark = Color.Lerp(background, new Color(0.04f, 0.03f, 0.04f), 0.72f);
            for (var y = 0; y < h; y++)
            {
                var t = y / (float)(h - 1);
                for (var x = 0; x < w; x++)
                {
                    var i = (y * w) + x;
                    var dx = (x - (w * 0.5f)) / (w * 0.5f);
                    var dy = (y - (h * 0.5f)) / (h * 0.5f);
                    var vignette = Mathf.Clamp01(1f - (0.45f * ((dx * dx) + (dy * dy))));
                    var p = pixels[i];
                    if (IsKey(p))
                    {
                        // Broad diagonal brush strokes over a dark-to-light gradient, a glow behind the head.
                        var stroke = (Mathf.PerlinNoise((x * 0.012f) + (y * 0.02f) + seed, (y * 0.006f) + seed * 0.37f) - 0.5f) * 0.28f;
                        var grain = (Mathf.PerlinNoise(x * 0.09f + seed, y * 0.09f) - 0.5f) * 0.06f;
                        var gx = (x - (w * 0.55f)) / (w * 0.5f);
                        var gy = (y - (h * 0.66f)) / (h * 0.4f);
                        var glow = Mathf.Clamp01(1f - Mathf.Sqrt((gx * gx) + (gy * gy))) * 0.35f;
                        var color = Color.Lerp(dark, light, Mathf.Clamp01((t * 0.8f) + stroke + grain + glow));
                        pixels[i] = (color * vignette) + new Color(0f, 0f, 0f, 1f);
                        pixels[i].a = 1f;
                    }
                    else
                    {
                        // The figure settles into the dark at the bottom of the frame.
                        var settle = Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(t * 3f));
                        var c = p * Mathf.Lerp(vignette, 1f, 0.5f) * settle;
                        c.a = 1f;
                        pixels[i] = c;
                    }
                }
            }

            shot.SetPixels(pixels);
            shot.Apply();
        }

        private static bool IsKey(Color p) => p.r > 0.85f && p.b > 0.85f && p.g < 0.15f;

        private static void Light(GameObject rig, string name, Color color, float intensity, Quaternion rotation)
        {
            var go = new GameObject(name);
            go.transform.SetParent(rig.transform, false);
            go.transform.rotation = rotation;
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }
    }
}
