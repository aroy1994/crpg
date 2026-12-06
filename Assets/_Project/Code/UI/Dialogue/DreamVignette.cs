using UnityEngine;

namespace Crpg.UI.Dialogue
{
    /// <summary>
    /// A-2: the dream scenes' violet vignette as one smooth radial gradient: a deep violet veil in the middle that
    /// darkens to near black at the edges. Generated once (no art asset) and stretched over the screen, so the
    /// ellipse follows the screen's shape.
    /// </summary>
    public static class DreamVignette
    {
        public const int Size = 256;

        /// <summary>The middle of the screen: the dream's violet, still letting the scene show through a little.</summary>
        public static readonly Color Center = new Color(22f / 255f, 6f / 255f, 38f / 255f, 0.80f);

        /// <summary>The corners: almost black.</summary>
        public static readonly Color Edge = new Color(6f / 255f, 1f / 255f, 14f / 255f, 0.97f);

        private static Texture2D _texture;

        public static Texture2D Texture => _texture != null ? _texture : _texture = Build();

        /// <summary>The color at (u, v) in 0..1: distance from the middle (1 at the edge midpoints) eased with a smoothstep.</summary>
        public static Color Sample(float u, float v)
        {
            var dx = (u - 0.5f) * 2f;
            var dy = (v - 0.5f) * 2f;
            var distance = Mathf.Sqrt((dx * dx) + (dy * dy));
            var t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 1.35f, distance));
            return Color.Lerp(Center, Edge, t);
        }

        private static Texture2D Build()
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "Dream vignette",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var pixels = new Color[Size * Size];
            for (var y = 0; y < Size; y++)
            {
                for (var x = 0; x < Size; x++)
                {
                    pixels[(y * Size) + x] = Sample((x + 0.5f) / Size, (y + 0.5f) / Size);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }
    }
}
