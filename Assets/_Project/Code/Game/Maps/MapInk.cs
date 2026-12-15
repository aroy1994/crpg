using System;

namespace Crpg.Game.Maps
{
    /// <summary>
    /// BB-6: every number that decides how a baked map looks, in one place. Change them here and bake again
    /// (CRPG > Bake Maps); nothing else needs to change.
    /// </summary>
    public sealed class MapInkStyle
    {
        /// <summary>The parchment: the colour of bare, brightly lit ground (0-255 per channel).</summary>
        public byte[] Paper { get; set; } = { 226, 212, 182 };

        /// <summary>The ink of outlines, the frame and the floor plan's walls.</summary>
        public byte[] Ink { get; set; } = { 58, 40, 24 };

        /// <summary>The colour dark parts of the picture are washed towards (a thinned sepia).</summary>
        public byte[] Wash { get; set; } = { 150, 124, 86 };

        /// <summary>How many flat tones the picture's light and dark are cut into. Fewer reads more like a drawing.</summary>
        public int Tones { get; set; } = 4;

        /// <summary>How strongly the darkest tone takes the wash colour (0 none, 1 fully).</summary>
        public float WashStrength { get; set; } = 0.55f;

        /// <summary>Brightness steps between neighbouring pixels below this draw no line (0-1 scale after blurring).</summary>
        public float EdgeLow { get; set; } = 0.06f;

        /// <summary>Steps above this draw a full-strength line.</summary>
        public float EdgeHigh { get; set; } = 0.22f;

        /// <summary>How dark a full-strength line is (1 is pure ink).</summary>
        public float InkStrength { get; set; } = 0.85f;

        /// <summary>Where the darkening towards the corners begins, as a fraction of the way from centre to corner.</summary>
        public float VignetteStart { get; set; } = 0.55f;

        /// <summary>How much darker the very corners are (0 none, 1 black).</summary>
        public float VignetteStrength { get; set; } = 0.32f;

        /// <summary>The frame: a ruled ink line this many pixels in from the edge (0 for none).</summary>
        public int FrameInset { get; set; } = 10;

        /// <summary>The frame line's thickness in pixels.</summary>
        public int FrameWidth { get; set; } = 2;

        /// <summary>
        /// Colours are rounded to multiples of this. PNG packs flat colour far better than smooth gradients, and the
        /// maps have a size budget; 6 is invisible on parchment.
        /// </summary>
        public int ColourStep { get; set; } = 6;

        /// <summary>Floor plans: how much darker solid rock is than the floor (0-1).</summary>
        public float RockShade { get; set; } = 0.16f;

        /// <summary>Floor plans: pixels between the hatching lines drawn across solid rock (0 for none).</summary>
        public int HatchSpacing { get; set; } = 7;

        /// <summary>Floor plans: how dark the hatching is (0-1).</summary>
        public float HatchStrength { get; set; } = 0.22f;

        /// <summary>Floor plans: the thickness of the wall line round the floor, in pixels.</summary>
        public int WallWidth { get; set; } = 2;
    }

    /// <summary>
    /// BB-6: turns a top-down picture of a scene, or the shape of its walkable floor, into a map that looks drawn in
    /// ink on parchment. Pictures are plain byte arrays, three bytes a pixel (red, green, blue), rows from the top, so
    /// this needs nothing from Unity and can be tested by itself; the editor's bake does the rendering and the saving.
    /// </summary>
    public static class MapInk
    {
        /// <summary>A rendered picture as an ink-and-wash drawing: posterised tones, ink where the picture has edges.</summary>
        public static byte[] FromRender(byte[] rgb, int width, int height, MapInkStyle style)
        {
            Check(rgb, width, height);
            var light = Blur(Stretch(Luminance(rgb, width, height)), width, height);
            var result = new byte[rgb.Length];
            var tones = Math.Max(2, style.Tones);
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var i = (y * width) + x;
                    var tone = (float)Math.Round(light[i] * (tones - 1)) / (tones - 1);
                    var ink = Smooth(style.EdgeLow, style.EdgeHigh, Sobel(light, width, height, x, y)) * style.InkStrength;
                    for (var c = 0; c < 3; c++)
                    {
                        var washed = Mix(style.Paper[c], style.Wash[c], (1f - tone) * style.WashStrength);
                        result[(i * 3) + c] = ToByte(Mix(washed, style.Ink[c], ink));
                    }
                }
            }

            return Finish(result, width, height, style);
        }

        /// <summary>A floor plan: pale floor where the party can walk, hatched rock elsewhere, an ink wall between.</summary>
        public static byte[] FromPlan(bool[] walkable, int width, int height, MapInkStyle style)
        {
            if (walkable == null || walkable.Length != width * height)
            {
                throw new ArgumentException("The floor mask must have one entry per pixel.");
            }

            var result = new byte[width * height * 3];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var i = (y * width) + x;
                    var floor = walkable[i];
                    var wall = !floor && NearFloor(walkable, width, height, x, y, Math.Max(1, style.WallWidth));
                    var hatch = !floor && style.HatchSpacing > 0 && (x + y) % style.HatchSpacing == 0;
                    for (var c = 0; c < 3; c++)
                    {
                        float value = style.Paper[c];
                        if (wall)
                        {
                            value = Mix(value, style.Ink[c], style.InkStrength);
                        }
                        else if (!floor)
                        {
                            value = Mix(value * (1f - style.RockShade), style.Ink[c], hatch ? style.HatchStrength : 0f);
                        }

                        result[(i * 3) + c] = ToByte(value);
                    }
                }
            }

            return Finish(result, width, height, style);
        }

        /// <summary>
        /// True when a rendered picture is as good as one flat colour (nothing was drawn: no graphics device, a
        /// camera that saw nothing). The bake then draws a floor plan instead.
        /// </summary>
        public static bool LooksEmpty(byte[] rgb, int width, int height)
        {
            Check(rgb, width, height);
            var light = Luminance(rgb, width, height);
            double sum = 0, squares = 0;
            foreach (var value in light)
            {
                sum += value;
                squares += value * value;
            }

            var mean = sum / light.Length;
            return Math.Sqrt(Math.Max(0, (squares / light.Length) - (mean * mean))) < 0.02;
        }

        /// <summary>Marks the pixels inside a triangle (pixel coordinates; corners in any order).</summary>
        public static void FillTriangle(bool[] mask, int width, int height, float ax, float ay, float bx, float by, float cx, float cy)
        {
            var minX = Math.Max(0, (int)Math.Floor(Math.Min(ax, Math.Min(bx, cx))));
            var maxX = Math.Min(width - 1, (int)Math.Ceiling(Math.Max(ax, Math.Max(bx, cx))));
            var minY = Math.Max(0, (int)Math.Floor(Math.Min(ay, Math.Min(by, cy))));
            var maxY = Math.Min(height - 1, (int)Math.Ceiling(Math.Max(ay, Math.Max(by, cy))));
            var area = Cross(ax, ay, bx, by, cx, cy);
            if (Math.Abs(area) < 1e-6f)
            {
                return;
            }

            for (var y = minY; y <= maxY; y++)
            {
                for (var x = minX; x <= maxX; x++)
                {
                    // The pixel's centre, with half a pixel of slack so neighbouring triangles leave no seam.
                    var px = x + 0.5f;
                    var py = y + 0.5f;
                    var w0 = Cross(bx, by, cx, cy, px, py) / area;
                    var w1 = Cross(cx, cy, ax, ay, px, py) / area;
                    var w2 = Cross(ax, ay, bx, by, px, py) / area;
                    const float slack = -0.02f;
                    if (w0 >= slack && w1 >= slack && w2 >= slack)
                    {
                        mask[(y * width) + x] = true;
                    }
                }
            }
        }

        // ---- Shared finishing: darker corners, the ruled frame, rounded colours ----

        private static byte[] Finish(byte[] rgb, int width, int height, MapInkStyle style)
        {
            var step = Math.Max(1, style.ColourStep);
            var halfW = width / 2f;
            var halfH = height / 2f;
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var i = ((y * width) + x) * 3;
                    var dx = (x + 0.5f - halfW) / halfW;
                    var dy = (y + 0.5f - halfH) / halfH;
                    var fromCentre = (float)Math.Sqrt(((dx * dx) + (dy * dy)) / 2f);
                    var dark = Smooth(style.VignetteStart, 1f, fromCentre) * style.VignetteStrength;
                    var edge = Math.Min(Math.Min(x, width - 1 - x), Math.Min(y, height - 1 - y));
                    var frame = style.FrameInset > 0 && edge >= style.FrameInset && edge < style.FrameInset + style.FrameWidth;
                    for (var c = 0; c < 3; c++)
                    {
                        var value = frame ? Mix(rgb[i + c], style.Ink[c], style.InkStrength) : rgb[i + c];
                        value *= 1f - dark;
                        rgb[i + c] = ToByte((float)Math.Round(value / step) * step);
                    }
                }
            }

            return rgb;
        }

        // ---- Picture helpers ----

        private static void Check(byte[] rgb, int width, int height)
        {
            if (rgb == null || width < 3 || height < 3 || rgb.Length != width * height * 3)
            {
                throw new ArgumentException("The picture must be three bytes a pixel and at least 3 by 3.");
            }
        }

        private static float[] Luminance(byte[] rgb, int width, int height)
        {
            var light = new float[width * height];
            for (var i = 0; i < light.Length; i++)
            {
                light[i] = ((0.299f * rgb[i * 3]) + (0.587f * rgb[(i * 3) + 1]) + (0.114f * rgb[(i * 3) + 2])) / 255f;
            }

            return light;
        }

        /// <summary>
        /// Spreads the picture's brightness over the whole range, ignoring the darkest and brightest 2% of pixels, so a
        /// scene lit for dusk bakes as clearly as one lit for noon.
        /// </summary>
        private static float[] Stretch(float[] light)
        {
            var counts = new int[256];
            foreach (var value in light)
            {
                counts[(int)(Math.Max(0f, Math.Min(1f, value)) * 255f)]++;
            }

            var cut = light.Length / 50;
            int low = 0, high = 255, seen = 0;
            for (; low < 255 && seen + counts[low] <= cut; low++)
            {
                seen += counts[low];
            }

            seen = 0;
            for (; high > low && seen + counts[high] <= cut; high--)
            {
                seen += counts[high];
            }

            var range = Math.Max(1, high - low) / 255f;
            var result = new float[light.Length];
            for (var i = 0; i < light.Length; i++)
            {
                result[i] = Math.Max(0f, Math.Min(1f, (light[i] - (low / 255f)) / range));
            }

            return result;
        }

        /// <summary>A light 3x3 blur: ground textures and dithering would otherwise each draw their own ink speckle.</summary>
        private static float[] Blur(float[] light, int width, int height)
        {
            var result = new float[light.Length];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var sum = 0f;
                    for (var oy = -1; oy <= 1; oy++)
                    {
                        for (var ox = -1; ox <= 1; ox++)
                        {
                            sum += At(light, width, height, x + ox, y + oy);
                        }
                    }

                    result[(y * width) + x] = sum / 9f;
                }
            }

            return result;
        }

        private static float Sobel(float[] light, int width, int height, int x, int y)
        {
            var gx = At(light, width, height, x + 1, y - 1) + (2f * At(light, width, height, x + 1, y)) + At(light, width, height, x + 1, y + 1)
                - At(light, width, height, x - 1, y - 1) - (2f * At(light, width, height, x - 1, y)) - At(light, width, height, x - 1, y + 1);
            var gy = At(light, width, height, x - 1, y + 1) + (2f * At(light, width, height, x, y + 1)) + At(light, width, height, x + 1, y + 1)
                - At(light, width, height, x - 1, y - 1) - (2f * At(light, width, height, x, y - 1)) - At(light, width, height, x + 1, y - 1);
            return (float)Math.Sqrt((gx * gx) + (gy * gy)) / 4f;
        }

        private static float At(float[] light, int width, int height, int x, int y)
        {
            x = Math.Max(0, Math.Min(width - 1, x));
            y = Math.Max(0, Math.Min(height - 1, y));
            return light[(y * width) + x];
        }

        private static bool NearFloor(bool[] walkable, int width, int height, int x, int y, int reach)
        {
            for (var oy = -reach; oy <= reach; oy++)
            {
                for (var ox = -reach; ox <= reach; ox++)
                {
                    var nx = x + ox;
                    var ny = y + oy;
                    if (nx >= 0 && ny >= 0 && nx < width && ny < height && walkable[(ny * width) + nx])
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static float Cross(float ax, float ay, float bx, float by, float px, float py) => ((bx - ax) * (py - ay)) - ((by - ay) * (px - ax));

        private static float Mix(float from, float to, float amount) => from + ((to - from) * Math.Max(0f, Math.Min(1f, amount)));

        private static float Smooth(float low, float high, float value)
        {
            if (high <= low)
            {
                return value >= high ? 1f : 0f;
            }

            var t = Math.Max(0f, Math.Min(1f, (value - low) / (high - low)));
            return t * t * (3f - (2f * t));
        }

        private static byte ToByte(float value) => (byte)Math.Max(0, Math.Min(255, (int)Math.Round(value)));
    }
}
