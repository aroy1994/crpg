using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.Text;

namespace Crpg.Editor
{
    /// <summary>
    /// V-3: the painted UI skin, made by script so it can be remade or retuned: dark wood and parchment panels with
    /// brass and iron frames (9-sliced in the USS), buttons, a menu backdrop, and simple painted icons for actions,
    /// item types and conditions. Also turns the OFL fonts in UI/Fonts into font assets with their bold and italic
    /// faces. Everything lands in UI/Skin and UI/Fonts; the USS (UI/Styles/crpg.uss) decides where each piece is used.
    /// </summary>
    public static class UiSkinBuilder
    {
        public const string SkinFolder = "Assets/_Project/UI/Skin";
        public const string IconFolder = SkinFolder + "/Icons";
        public const string FontFolder = "Assets/_Project/UI/Fonts";

        [MenuItem("CRPG/Art/Build UI Skin")]
        public static void Build()
        {
            Directory.CreateDirectory(SkinFolder);
            Directory.CreateDirectory(IconFolder);
            var written = new List<string>();

            void Save(string name, Texture2D texture, string folder = SkinFolder)
            {
                var path = $"{folder}/{name}.png";
                File.WriteAllBytes(path, texture.EncodeToPNG());
                written.Add(path);
                UnityEngine.Object.DestroyImmediate(texture);
            }

            Save("panel_wood", Panel(512, 24, Wood, Brass, 7));
            Save("panel_parchment", Panel(512, 20, Parchment, Iron, 13));
            Save("panel_dark", Panel(256, 14, (x, y, s) => Wood(x, y, s) * 0.7f, Iron, 21));
            Save("button", Panel(128, 8, Wood, ThinBrass, 3, rivets: false));
            Save("button_hover", Panel(128, 8, (x, y, s) => Wood(x, y, s) * 1.35f, BrightBrass, 3, rivets: false));
            Save("button_primary", Panel(128, 8, Leather, BrightBrass, 5, rivets: false));
            Save("slot", Panel(64, 4, (x, y, s) => Wood(x, y, s) * 0.55f, Inset, 9, rivets: false));
            Save("menu_backdrop", Backdrop(1024, 576));

            foreach (var (name, glyph) in Glyphs())
            {
                Save(name, Icon(glyph), IconFolder);
            }

            AssetDatabase.Refresh();
            foreach (var path in written)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Default;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            BuildFonts();
            AssetDatabase.SaveAssets();
            Debug.Log($"Built the UI skin: {written.Count} textures");
        }

        public static void BuildFromCommandLine()
        {
            try
            {
                AssetDatabase.Refresh();
                Build();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        // ---- Fonts ----

        /// <summary>Font assets for Alegreya (body: regular, bold, italic) and Cinzel (titles), dynamic, bold faces linked.</summary>
        private static void BuildFonts()
        {
            FontAsset Make(string file, string asset)
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>($"{FontFolder}/{file}");
                if (font == null)
                {
                    throw new InvalidOperationException($"Missing font {FontFolder}/{file}");
                }

                var path = $"{FontFolder}/{asset}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<FontAsset>(path);
                if (existing != null)
                {
                    return existing;
                }

                var fontAsset = FontAsset.CreateFontAsset(font, 64, 6, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
                fontAsset.name = asset;
                AssetDatabase.CreateAsset(fontAsset, path);
                fontAsset.material.name = asset + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
                foreach (var atlas in fontAsset.atlasTextures)
                {
                    atlas.name = asset + " Atlas";
                    AssetDatabase.AddObjectToAsset(atlas, fontAsset);
                }

                return fontAsset;
            }

            var body = Make("Alegreya-Regular.ttf", "Alegreya SDF");
            var bold = Make("Alegreya-Bold.ttf", "Alegreya Bold SDF");
            var italic = Make("Alegreya-Italic.ttf", "Alegreya Italic SDF");
            var title = Make("Cinzel-SemiBold.ttf", "Cinzel SDF");
            var titleBold = Make("Cinzel-Bold.ttf", "Cinzel Bold SDF");
            Link(body, bold, italic);
            Link(title, titleBold, null);

            // Alegreya and Cinzel have no arrows, diamonds or ticks (→ ◆ ▸ ✓ ≤), which the HUD uses: Noto Sans Math
            // (OFL) fills those in.
            var fallback = Make("NotoSansMath-Regular.ttf", "Noto Sans Math SDF");

            foreach (var font in new[] { body, bold, italic, title, titleBold })
            {
                font.fallbackFontAssetTable = new List<FontAsset> { fallback };
                EditorUtility.SetDirty(font);
            }
        }

        /// <summary>Points a font asset's weight table at its bold (700) and italic (400 italic) faces.</summary>
        private static void Link(FontAsset regular, FontAsset bold, FontAsset italic)
        {
            var data = new SerializedObject(regular);
            var table = data.FindProperty("m_FontWeightTable");
            if (table == null || table.arraySize < 8)
            {
                Debug.LogWarning($"{regular.name}: no weight table to link (bold will be synthesized)");
                return;
            }

            table.GetArrayElementAtIndex(7).FindPropertyRelative("regularTypeface").objectReferenceValue = bold;
            if (italic != null)
            {
                table.GetArrayElementAtIndex(4).FindPropertyRelative("italicTypeface").objectReferenceValue = italic;
            }

            data.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- Surfaces ----

        private delegate Color Surface(float x, float y, int seed);

        private delegate Color Frame(float depth, float along, int seed);

        private static float Noise(float x, float y, int seed) => Mathf.PerlinNoise(x + (seed * 13.7f), y + (seed * 7.3f));

        /// <summary>Dark oiled wood: long grain along x, a few knots of darker streaks.</summary>
        private static Color Wood(float x, float y, int seed)
        {
            var grain = (Noise(x * 0.012f, y * 0.16f, seed) * 0.7f) + (Noise(x * 0.04f, y * 0.5f, seed + 1) * 0.3f);
            var streak = Mathf.Pow(Mathf.Abs(Mathf.Sin((y * 0.11f) + (grain * 9f))), 6f) * 0.25f;
            var t = Mathf.Clamp01((grain * 0.85f) - streak + 0.1f);
            return Color.Lerp(new Color(0.09f, 0.065f, 0.05f), new Color(0.24f, 0.17f, 0.115f), t);
        }

        /// <summary>Old parchment: warm, blotchy, darker towards the edges (the frame does the edges).</summary>
        private static Color Parchment(float x, float y, int seed)
        {
            var blot = (Noise(x * 0.015f, y * 0.015f, seed) * 0.6f) + (Noise(x * 0.07f, y * 0.07f, seed + 2) * 0.4f);
            var fibre = Noise(x * 0.3f, y * 0.02f, seed + 3) * 0.05f;
            return Color.Lerp(new Color(0.74f, 0.64f, 0.47f), new Color(0.9f, 0.83f, 0.68f), Mathf.Clamp01(blot + fibre));
        }

        /// <summary>Dark red-brown leather for primary buttons.</summary>
        private static Color Leather(float x, float y, int seed)
        {
            var n = (Noise(x * 0.08f, y * 0.08f, seed) * 0.6f) + (Noise(x * 0.3f, y * 0.3f, seed + 4) * 0.4f);
            return Color.Lerp(new Color(0.27f, 0.1f, 0.07f), new Color(0.45f, 0.2f, 0.11f), n);
        }

        /// <summary>A brass frame: dark outer lip, a bright bevelled band, a dark inner line.</summary>
        private static Color Brass(float depth, float along, int seed) => Metal(depth, along, seed, new Color(0.36f, 0.26f, 0.12f), new Color(0.74f, 0.58f, 0.32f));

        private static Color BrightBrass(float depth, float along, int seed) => Metal(depth, along, seed, new Color(0.46f, 0.34f, 0.16f), new Color(0.9f, 0.74f, 0.42f));

        private static Color ThinBrass(float depth, float along, int seed) => Metal(depth, along, seed, new Color(0.3f, 0.23f, 0.12f), new Color(0.58f, 0.46f, 0.27f));

        /// <summary>Blackened iron for parchment and dark panels.</summary>
        private static Color Iron(float depth, float along, int seed) => Metal(depth, along, seed, new Color(0.16f, 0.16f, 0.17f), new Color(0.42f, 0.42f, 0.44f));

        /// <summary>A sunken edge for slots.</summary>
        private static Color Inset(float depth, float along, int seed) => Color.Lerp(new Color(0.04f, 0.03f, 0.02f), new Color(0.3f, 0.24f, 0.16f), depth);

        private static Color Metal(float depth, float along, int seed, Color dark, Color light)
        {
            // depth: 0 at the outer edge, 1 at the inner edge of the frame.
            var bevel = depth < 0.15f ? 0.15f : depth > 0.85f ? 0.05f : 0.55f + (0.45f * Mathf.Sin((depth - 0.15f) / 0.7f * Mathf.PI));
            var wear = (Noise(along * 0.08f, depth * 3f, seed) - 0.5f) * 0.3f;
            return Color.Lerp(dark * 0.5f, light, Mathf.Clamp01(bevel + wear));
        }

        /// <summary>A square panel: the surface inside, a frame <paramref name="border"/> pixels wide, rivets at the corners.</summary>
        private static Texture2D Panel(int size, int border, Surface surface, Frame frame, int seed, bool rivets = true)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(size - 1 - x, size - 1 - y));
                    Color c;
                    if (edge < border)
                    {
                        var along = (x < border || x >= size - border) ? y : x;
                        c = frame(edge / (float)border, along, seed);
                        // Corner rivets.
                        if (rivets)
                        {
                            var cx = x < size / 2 ? border * 0.5f : size - (border * 0.5f);
                            var cy = y < size / 2 ? border * 0.5f : size - (border * 0.5f);
                            var d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                            if (d < border * 0.32f)
                            {
                                c = Color.Lerp(new Color(0.15f, 0.12f, 0.08f), new Color(1f, 0.9f, 0.6f), Mathf.Clamp01(1f - (d / (border * 0.32f)) + ((y - cy) / border)));
                            }
                        }
                    }
                    else
                    {
                        // The surface, a soft shadow just inside the frame.
                        var shade = Mathf.Clamp01((edge - border) / (border * 1.5f));
                        c = surface(x, y, seed) * Mathf.Lerp(0.55f, 1f, shade);
                    }

                    c.a = 1f;
                    pixels[(y * size) + x] = c;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>The main menu's backdrop: dark, warm, a lit haze low in the middle, brushy, vignetted.</summary>
        private static Texture2D Backdrop(int w, int h)
        {
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var u = x / (float)w;
                    var v = y / (float)h;
                    var brush = (Noise((u * 3f) + (v * 1.5f), v * 6f, 31) - 0.5f) * 0.25f;
                    var haze = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u, v * 1.6f), new Vector2(0.5f, 0.45f)) * 1.6f);
                    var dx = (u - 0.5f) * 2f;
                    var dy = (v - 0.5f) * 2f;
                    var vignette = Mathf.Clamp01(1f - (0.55f * ((dx * dx) + (dy * dy))));
                    var c = Color.Lerp(new Color(0.03f, 0.025f, 0.03f), new Color(0.32f, 0.2f, 0.11f), Mathf.Clamp01((haze * 0.9f) + brush)) * vignette;
                    c.a = 1f;
                    pixels[(y * w) + x] = c;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        // ---- Icons ----

        /// <summary>A shape in a 64x64 box (y down), as a signed distance in pixels: negative inside.</summary>
        private delegate float Shape(Vector2 p);

        private static Shape Disc(float x, float y, float r) => p => Vector2.Distance(p, new Vector2(x, y)) - r;

        private static Shape Ring(float x, float y, float r, float w) => p => Mathf.Abs(Vector2.Distance(p, new Vector2(x, y)) - r) - (w / 2f);

        private static Shape Line(float x1, float y1, float x2, float y2, float w) => p =>
        {
            var a = new Vector2(x1, y1);
            var ab = new Vector2(x2, y2) - a;
            var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + (ab * t)) - (w / 2f);
        };

        private static Shape Box(float x, float y, float w, float h) => p =>
        {
            var d = new Vector2(Mathf.Abs(p.x - (x + (w / 2f))) - (w / 2f), Mathf.Abs(p.y - (y + (h / 2f))) - (h / 2f));
            return Vector2.Max(d, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f);
        };

        private static Shape Poly(params float[] xy) => p =>
        {
            var n = xy.Length / 2;
            var d = float.MaxValue;
            var inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                var a = new Vector2(xy[i * 2], xy[(i * 2) + 1]);
                var b = new Vector2(xy[j * 2], xy[(j * 2) + 1]);
                var ab = b - a;
                var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                d = Mathf.Min(d, Vector2.Distance(p, a + (ab * t)));
                if ((a.y > p.y) != (b.y > p.y) && p.x < ((b.x - a.x) * (p.y - a.y) / (b.y - a.y)) + a.x)
                {
                    inside = !inside;
                }
            }

            return inside ? -d : d;
        };

        private static Shape Union(params Shape[] shapes) => p => shapes.Min(s => s(p));

        private static Shape Cut(Shape shape, params Shape[] holes) => p => Mathf.Max(shape(p), -holes.Min(h => h(p)));

        private static Shape Both(Shape a, Shape b) => p => Mathf.Max(a(p), b(p));

        private static Shape Sword() => Union(
            Line(22, 42, 50, 14, 7), Poly(46, 10, 54, 10, 54, 18), Line(13, 35, 29, 51, 5), Line(20, 44, 11, 53, 5), Disc(9, 55, 4.5f));

        private static Shape ShieldShape() => Union(Cut(Poly(13, 10, 51, 10, 51, 30, 32, 56, 13, 30), Ring(32, 26, 9, 3)), Disc(32, 26, 4));

        private static Shape Potion() => Union(Disc(32, 41, 15), Box(26, 13, 12, 16), Box(24, 8, 16, 6));

        private static Shape Hand() => Union(
            Disc(32, 42, 12), Line(23, 36, 23, 18, 6), Line(30, 34, 30, 12, 6), Line(37, 34, 37, 14, 6), Line(43, 38, 43, 22, 6), Line(22, 46, 13, 36, 6));

        private static Shape Hourglass() => Union(Poly(16, 12, 48, 12, 33, 32, 31, 32), Poly(31, 32, 33, 32, 48, 52, 16, 52), Box(13, 7, 38, 6), Box(13, 51, 38, 6));

        private static Shape Hood() => Cut(Union(Poly(12, 58, 52, 58, 46, 30, 32, 8, 18, 30)), Disc(32, 34, 9));

        private static Shape Star(float cx, float cy, float r) =>
            Poly(cx, cy - r, cx + (r * 0.22f), cy - (r * 0.22f), cx + r, cy, cx + (r * 0.22f), cy + (r * 0.22f), cx, cy + r, cx - (r * 0.22f), cy + (r * 0.22f), cx - r, cy, cx - (r * 0.22f), cy - (r * 0.22f));

        private static Shape Diamond() => Poly(32, 8, 54, 32, 32, 56, 10, 32);

        private static Shape Skull() => Cut(Union(Disc(32, 27, 17), Box(22, 36, 20, 16)), Disc(25, 28, 5), Disc(39, 28, 5), Box(31, 40, 2, 12), Box(26, 44, 2, 8), Box(36, 44, 2, 8));

        private static Shape Drop() => Union(Disc(32, 40, 14), Poly(32, 6, 44, 33, 20, 33));

        /// <summary>The icon set: actions, item types and conditions (names are what the USS refers to).</summary>
        private static IEnumerable<(string name, Shape shape)> Glyphs()
        {
            // Actions.
            yield return ("action-strike", Sword());
            yield return ("action-move", Union(Line(12, 14, 28, 32, 7), Line(28, 32, 12, 50, 7), Line(32, 14, 48, 32, 7), Line(48, 32, 32, 50, 7), Line(46, 32, 56, 32, 3)));
            yield return ("action-step", Union(Line(22, 16, 40, 32, 7), Line(40, 32, 22, 48, 7), Box(10, 54, 44, 3)));
            yield return ("action-shield", ShieldShape());
            yield return ("action-seek", Union(Cut(Both(Disc(32, 50, 28), Disc(32, 14, 28)), Disc(32, 32, 9)), Disc(32, 32, 5)));
            yield return ("action-hide", Hood());
            yield return ("action-spell", Union(Star(30, 34, 24), Star(50, 14, 8)));
            yield return ("action-item", Potion());
            yield return ("action-maneuver", Hand());
            yield return ("action-delay", Hourglass());
            yield return ("action-end", Union(Cut(Ring(32, 32, 17, 7), Poly(32, 32, 64, 10, 64, 32)), Poly(42, 4, 58, 18, 40, 24)));
            yield return ("action-stand", Union(Poly(32, 6, 52, 30, 40, 30, 40, 58, 24, 58, 24, 30, 12, 30)));
            yield return ("action-other", Diamond());

            // Item types.
            yield return ("item-weapon", Sword());
            yield return ("item-armor", Cut(Poly(14, 14, 25, 9, 32, 15, 39, 9, 50, 14, 47, 42, 32, 56, 17, 42), Line(32, 22, 32, 48, 2)));
            yield return ("item-shield", ShieldShape());
            yield return ("item-consumable", Potion());
            yield return ("item-ammo", Union(Line(12, 52, 46, 18, 4), Poly(42, 12, 54, 10, 52, 22), Line(10, 46, 18, 54, 3), Line(14, 44, 20, 50, 3)));
            yield return ("item-gear", Cut(Union(Box(15, 20, 34, 36), Ring(32, 18, 8, 4)), Line(15, 32, 49, 32, 2)));
            yield return ("item-treasure", Cut(Disc(32, 32, 20), Ring(32, 32, 13, 2.5f)));
            yield return ("item-scroll", Union(Box(16, 16, 32, 32), Disc(16, 32, 6), Disc(48, 32, 6)));
            yield return ("item-magic", Poly(32, 6, 50, 22, 44, 54, 20, 54, 14, 22));

            // Conditions.
            yield return ("condition-frightened", Union(Cut(Disc(32, 32, 24), Disc(32, 32, 19)), Line(32, 18, 32, 36, 6), Disc(32, 45, 3.5f)));
            yield return ("condition-off-guard", Cut(ShieldShape(), Line(20, 8, 44, 58, 4)));
            yield return ("condition-prone", Union(Line(14, 44, 46, 44, 9), Disc(52, 40, 6)));
            yield return ("condition-dying", Skull());
            yield return ("condition-wounded", Drop());
            yield return ("condition-unconscious", Union(Line(14, 14, 34, 14, 5), Line(34, 14, 14, 34, 5), Line(14, 34, 34, 34, 5), Line(36, 36, 50, 36, 4), Line(50, 36, 36, 50, 4), Line(36, 50, 50, 50, 4)));
            yield return ("condition-sickened", Union(Line(12, 22, 22, 32, 5), Line(22, 32, 32, 22, 5), Line(32, 22, 42, 32, 5), Line(42, 32, 52, 22, 5), Line(12, 40, 22, 50, 5), Line(22, 50, 32, 40, 5), Line(32, 40, 42, 50, 5), Line(42, 50, 52, 40, 5)));
            yield return ("condition-slowed", Hourglass());
            yield return ("condition-stunned", Union(Star(20, 22, 11), Star(44, 20, 9), Star(32, 44, 12)));
            yield return ("condition-grabbed", Hand());
            yield return ("condition-hidden", Hood());
            yield return ("condition-burning", Union(Disc(32, 42, 13), Poly(32, 4, 45, 38, 19, 38), Poly(44, 16, 50, 36, 40, 34)));
            yield return ("condition-other", Diamond());
        }

        /// <summary>A glyph painted like an inked brass stamp: warm light-to-dark fill, a dark outline, a little wear.</summary>
        private static Texture2D Icon(Shape shape)
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    var d = shape(p);
                    var fill = Mathf.Clamp01(0.5f - d);
                    var outline = Mathf.Clamp01(0.5f - (d - 2.5f));
                    var t = y / (float)size;
                    var wear = (Noise(x * 0.15f, y * 0.15f, 5) - 0.5f) * 0.18f;
                    var inner = Color.Lerp(new Color(0.98f, 0.9f, 0.7f), new Color(0.72f, 0.55f, 0.3f), Mathf.Clamp01(t + wear));
                    var c = Color.Lerp(new Color(0.1f, 0.07f, 0.05f), inner, fill);
                    c.a = outline;
                    // Texture rows run bottom-up; the shapes are drawn top-down.
                    pixels[((size - 1 - y) * size) + x] = c;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }
    }
}
