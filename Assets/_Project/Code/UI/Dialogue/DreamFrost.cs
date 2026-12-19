using Crpg.Game.Story;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.UI.Dialogue
{
    /// <summary>
    /// PT-1 (owner playtest item 5): the Mark's cold on screen. Two full-screen layers behind the dialogue panel: the
    /// dream's violet veil (<see cref="DreamVignette"/>), and frost that creeps in from the screen's edges, ragged
    /// where fronds of it reach further, with a bright front where it is still growing and a slow cold shimmer once it
    /// has come in. How far it has come is <see cref="Crpg.Unity.Story.MarkChill.Amount"/> (its timing and the
    /// coverage rule are <see cref="MarkChillCurve"/>); the dimming and greying of the scene itself is MarkChill's
    /// post-process volume. The frost is a small generated texture, redrawn only while it is moving.
    /// </summary>
    public sealed class DreamFrost
    {
        public const int Width = 256;
        public const int Height = 144;

        /// <summary>Pale violet ice (W17: the Mark is violet), its brighter front, and the deeper violet under thin frost.</summary>
        private static readonly Color Ice = new Color(0.80f, 0.74f, 1f);
        private static readonly Color Front = new Color(0.96f, 0.93f, 1f);
        private static readonly Color Deep = new Color(0.42f, 0.28f, 0.72f);

        /// <summary>How much of the dream's veil shows for a touch of the Mark outside a dream (the frost and greying do the rest).</summary>
        private const float TouchVeil = 0.4f;

        private readonly VisualElement _layer;
        private readonly VisualElement _veil;
        private readonly VisualElement _frost;
        private readonly float[] _edge = new float[Width * Height];
        private readonly float[] _pattern = new float[Width * Height];
        private readonly float[] _crystal = new float[Width * Height];
        private readonly Color32[] _pixels = new Color32[Width * Height];
        private Texture2D _texture;
        private float _drawn = -1f;

        /// <param name="layer">The full-screen element the two layers go in (behind the panel).</param>
        public DreamFrost(VisualElement layer)
        {
            _layer = layer;
            _veil = Fill("dream-vignette-veil");
            _veil.style.backgroundImage = new StyleBackground(DreamVignette.Texture);
            _frost = Fill("dream-vignette-frost");
            _layer.Add(_veil);
            _layer.Add(_frost);
            BuildField();
        }

        /// <summary>True while any of it shows.</summary>
        public bool Visible => _layer.style.display == DisplayStyle.Flex;

        /// <summary>Each frame: <paramref name="amount"/> 0 to 1 (eased), the shimmer 0 to 1, and whether a dream is on.</summary>
        public void Update(float amount, float shimmer, bool dream)
        {
            if (amount <= 0.001f)
            {
                _layer.style.display = DisplayStyle.None;
                _drawn = -1f;
                return;
            }

            _layer.style.display = DisplayStyle.Flex;
            _veil.style.opacity = amount * (dream ? 1f : TouchVeil);
            // The frost breathes a little: its reach and brightness move with the shimmer.
            var reach = amount * (0.96f + (0.04f * shimmer));
            if (Mathf.Abs(reach - _drawn) > 0.004f)
            {
                Draw(reach);
            }

            _frost.style.opacity = 0.78f + (0.22f * shimmer);
            _frost.style.unityBackgroundImageTintColor = Color.Lerp(new Color(0.9f, 0.88f, 1f), Color.white, shimmer);
        }

        private static VisualElement Fill(string className)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.AddToClassList(className);
            element.style.position = Position.Absolute;
            element.style.left = 0f;
            element.style.right = 0f;
            element.style.top = 0f;
            element.style.bottom = 0f;
            element.style.unityBackgroundScaleMode = ScaleMode.StretchToFill;
            return element;
        }

        /// <summary>Per pixel, once: how far from the edge, the frost pattern, and the fine crystal streaks.</summary>
        private void BuildField()
        {
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    var u = (x + 0.5f) / Width;
                    var v = (y + 0.5f) / Height;
                    var i = (y * Width) + x;
                    _edge[i] = Edge(u, v);
                    // Noise in pixel space (the texture is stretched to a screen of about its shape, so it stays round).
                    var px = x / 40f;
                    var py = y / 40f;
                    var broad = Mathf.PerlinNoise(px + 3.1f, py + 7.7f);
                    var fine = Mathf.PerlinNoise((px * 2.7f) + 11.3f, (py * 2.7f) + 5.2f);
                    var fronds = 1f - Mathf.Abs((2f * Mathf.PerlinNoise((px * 5.3f) + 1.9f, (py * 5.3f) + 23.1f)) - 1f);
                    _pattern[i] = Mathf.Clamp01((broad * 0.55f) + (fine * 0.3f) + ((1f - fronds) * 0.25f) - 0.05f);
                    // QA 0.1.10: the veins were ridged noise at a high frequency, cubed, which tiled the ice into a
                    // maze once the small texture was stretched to the screen. Now they are stretched along the line
                    // to the screen's centre (fast round the screen, slow inward), so they read as fronds of frost
                    // growing in from the edge. Sampled on a circle, so there is no seam.
                    var angle = Mathf.Atan2((v - 0.5f) * Height / Width, u - 0.5f);
                    var inward = 1f - _edge[i];
                    var streak = 1f - Mathf.Abs((2f * Mathf.PerlinNoise((Mathf.Cos(angle) * 9f) + (inward * 2.6f) + 40.4f, (Mathf.Sin(angle) * 9f) + (inward * 1.9f) + 2.6f)) - 1f);
                    // Broken up by the broad noise, so fronds vary in length and strength instead of ringing the screen.
                    _crystal[i] = Mathf.Pow(streak, 7f) * Mathf.Clamp01((broad * 1.6f) - 0.35f);
                }
            }
        }

        /// <summary>0 at the screen's edge, 1 in the middle; corners are reached first.</summary>
        private static float Edge(float u, float v)
        {
            var dx = Mathf.Min(u, 1f - u) * 2f;
            var dy = Mathf.Min(v, 1f - v) * 2f;
            return (Mathf.Min(dx, dy) * 0.7f) + (dx * dy * 0.3f);
        }

        private void Draw(float reach)
        {
            if (_texture == null)
            {
                _texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
                {
                    name = "Mark frost",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.DontSave,
                };
                _frost.style.backgroundImage = new StyleBackground(_texture);
            }

            for (var i = 0; i < _pixels.Length; i++)
            {
                var cover = (float)MarkChillCurve.FrostCover(_edge[i], _pattern[i], reach);
                if (cover <= 0f)
                {
                    _pixels[i] = default;
                    continue;
                }

                // The front (half-covered) glints; behind it the ice thickens with its streaks.
                var front = cover * (1f - cover) * 4f;
                var crystal = _crystal[i];
                var colour = Color.Lerp(Color.Lerp(Deep, Ice, (cover * 0.6f) + (crystal * 0.4f)), Front, front * 0.7f);
                // Thickest at the screen's edge, thinning towards the front, where the scene shows through.
                var thick = Mathf.Clamp01(1f - (_edge[i] * 2.2f));
                var mottle = 0.75f + (0.5f * (_pattern[i] - 0.5f));
                colour.a = Mathf.Clamp01((cover * ((0.24f + (0.32f * thick)) * mottle + (0.3f * crystal))) + (front * 0.3f));
                _pixels[i] = colour;
            }

            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
            _drawn = reach;
        }
    }
}
