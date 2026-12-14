using UnityEngine;

namespace Crpg.UI.Dialogue
{
    /// <summary>
    /// Z-4 (R5-24): the Mark's portrait. Never a face: a ring of violet frost, broken open at one side (the wardens'
    /// sign is the closed ring; this is the ring opened), glowing in the dark, in the same violet as the Mark's lines
    /// and the dream vignette (elder-age-look.md). Generated once, no art asset.
    /// </summary>
    public static class MarkPortrait
    {
        public const int Width = 96;
        public const int Height = 128;

        /// <summary>The Prisoner's violet (#7A4FB0).</summary>
        public static readonly Color Violet = new Color(122f / 255f, 79f / 255f, 176f / 255f, 1f);

        public static readonly Color Dark = new Color(20f / 255f, 11f / 255f, 28f / 255f, 1f);

        /// <summary>The ring's radius and half-thickness, as fractions of the picture's width.</summary>
        public const float RingRadius = 0.3f;

        public const float RingHalfWidth = 0.035f;

        /// <summary>Where the ring stands open (degrees, counter-clockwise from the right), and how wide the gap is.</summary>
        public const float GapAngle = 55f;

        public const float GapDegrees = 50f;

        private static Texture2D _texture;

        public static Texture2D Texture => _texture != null ? _texture : _texture = Build();

        /// <summary>How strongly the ring's own line shows at (u, v) in 0..1: 1 on the ring, 0 off it and in the gap.</summary>
        public static float Ring(float u, float v)
        {
            // In width units, so the ring is round on the tall picture; its centre sits a little above the middle.
            var x = u - 0.5f;
            var y = (v - 0.54f) * Height / Width;
            var distance = Mathf.Abs(Mathf.Sqrt((x * x) + (y * y)) - RingRadius);
            var line = 1f - Edge(RingHalfWidth * 0.6f, RingHalfWidth * 1.4f, distance);
            var angle = Mathf.Atan2(y, x) * Mathf.Rad2Deg;
            var fromGap = Mathf.Abs(Mathf.DeltaAngle(angle, GapAngle));

            // The ends of the ring taper into the gap like frost thinning out.
            return line * Edge(GapDegrees * 0.5f, GapDegrees * 0.5f + 14f, fromGap);
        }

        /// <summary>
        /// 0 below <paramref name="from"/>, 1 above <paramref name="to"/>, smooth between. (Unity's Mathf.SmoothStep
        /// is a different thing: it blends between its first two arguments.)
        /// </summary>
        private static float Edge(float from, float to, float value)
        {
            var t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3f - (2f * t));
        }

        public static Color Sample(float u, float v)
        {
            var x = u - 0.5f;
            var y = (v - 0.54f) * Height / Width;
            var fromCentre = Mathf.Sqrt((x * x) + (y * y));
            var glow = Mathf.Exp(-Mathf.Pow((fromCentre - RingRadius) / 0.16f, 2f)) * 0.45f;
            var vignette = 1f - Edge(0.35f, 0.95f, fromCentre);
            var back = Color.Lerp(Dark * 0.5f, Dark, vignette);
            var color = Color.Lerp(back, Violet, glow);
            color = Color.Lerp(color, Color.Lerp(Violet, Color.white, 0.45f), Ring(u, v));
            color.a = 1f;
            return color;
        }

        private static Texture2D Build()
        {
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                name = "Mark portrait",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var pixels = new Color[Width * Height];
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    pixels[(y * Width) + x] = Sample((x + 0.5f) / Width, (y + 0.5f) / Height);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }
    }
}
