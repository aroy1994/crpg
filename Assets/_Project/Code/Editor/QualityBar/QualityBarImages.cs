using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Game.Dev;
using Crpg.Unity.World;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// QB-0: drawing the game camera into the 1920x1080 target with the UI left out, reading it back, telling a blank
    /// picture from a real one, and laying shots out on a contact sheet.
    /// </summary>
    internal static class QualityBarImages
    {
        private const int UiLayer = 5;

        /// <summary>
        /// Renders the camera into its target (as the map baker does: Camera.Render on a camera with a target texture)
        /// and reads it into <paramref name="into"/>. Screen-space UI is never in a camera's picture; world-space words
        /// (name boxes, barks, build labels), click markers and selection rings are switched off for the shot.
        /// </summary>
        public static void Grab(Camera camera, RenderTexture target, Texture2D into, bool hideUi)
        {
            var hidden = hideUi ? HideUi() : new List<Renderer>();
            var mask = camera.cullingMask;
            var active = RenderTexture.active;
            try
            {
                if (hideUi)
                {
                    camera.cullingMask &= ~((1 << UiLayer) | (1 << PlaceName.Layer));
                }

                if (camera.targetTexture != target)
                {
                    camera.targetTexture = target;
                }

                camera.Render();
                RenderTexture.active = target;
                into.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                into.Apply(false);
            }
            finally
            {
                RenderTexture.active = active;
                camera.cullingMask = mask;
                foreach (var renderer in hidden)
                {
                    if (renderer != null)
                    {
                        renderer.forceRenderingOff = false;
                    }
                }
            }
        }

        private static List<Renderer> HideUi()
        {
            var hidden = new List<Renderer>();
            foreach (var renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (renderer.forceRenderingOff)
                {
                    continue;
                }

                var name = renderer.name;
                if (renderer.GetComponent<TextMesh>() != null || name.EndsWith("Marker", StringComparison.Ordinal) || name.EndsWith(" Ring", StringComparison.Ordinal))
                {
                    renderer.forceRenderingOff = true;
                    hidden.Add(renderer);
                }
            }

            return hidden;
        }

        /// <summary>
        /// A picture is blank when it's one colour (or nearly): a camera that drew nothing, a black screen, a fully
        /// fogged view. Samples a 64x36 grid; blank if the brightness spread is under 3% or there are under 4 colours.
        /// </summary>
        public static bool IsBlank(Texture2D texture, out string why)
        {
            var pixels = texture.GetPixels32();
            var width = texture.width;
            var height = texture.height;
            var colours = new HashSet<int>();
            var low = 255f;
            var high = 0f;
            for (var gy = 0; gy < 36; gy++)
            {
                for (var gx = 0; gx < 64; gx++)
                {
                    var p = pixels[(((gy * height) / 36) * width) + ((gx * width) / 64)];
                    var luma = (0.2126f * p.r) + (0.7152f * p.g) + (0.0722f * p.b);
                    low = Mathf.Min(low, luma);
                    high = Mathf.Max(high, luma);
                    colours.Add(((p.r >> 4) << 8) | ((p.g >> 4) << 4) | (p.b >> 4));
                }
            }

            why = $"brightness {low:0}-{high:0}, {colours.Count} colours";
            return high - low < 8f || colours.Count < 4;
        }

        // ---- Contact sheets ----

        private const int Columns = 6;
        private const int Rows = 4;
        private const int SheetWidth = 1920;
        private const int CellWidth = SheetWidth / Columns; // 320
        private const int CellImageHeight = 180;
        private const int CellLabelHeight = 22;
        private const int TitleHeight = 30;
        private static readonly Color32 Background = new Color32(24, 22, 20, 255);
        private static readonly Color32 Ink = new Color32(232, 224, 205, 255);
        private static readonly Color32 Missing = new Color32(90, 30, 30, 255);

        /// <summary>
        /// All of a time's shots on 1920-wide JPGs (6 across, each labelled), from the PNGs in the output folder, written
        /// to the sheet folder: the slice's 24 on one 6 x 4 sheet (as since QB-0), QB-13's bigger area set on even pages
        /// (<see cref="QualityBar.SheetPages"/>). Returns the paths; <paramref name="missing"/> counts spots with no picture.
        /// </summary>
        public static List<string> ContactSheets(CameraSpotFile file, QualityBarJob job, string time, out int missing)
        {
            var all = file.Spots.ToList();
            var pages = QualityBar.SheetPages(all.Count);
            var written = new List<string>();
            missing = 0;
            var first = 0;
            for (var page = 0; page < pages.Length; page++)
            {
                written.Add(ContactSheet(all.GetRange(first, pages[page]), first, job, time, page + 1, pages.Length, out var gone));
                missing += gone;
                first += pages[page];
            }

            return written;
        }

        /// <summary>One page: <paramref name="spots"/>, numbered on from <paramref name="first"/> (the set's order).</summary>
        private static string ContactSheet(List<CameraSpot> spots, int first, QualityBarJob job, string time, int page, int pages, out int missing)
        {
            var rows = Mathf.Max(Rows, (spots.Count + Columns - 1) / Columns);
            var height = TitleHeight + (rows * (CellImageHeight + CellLabelHeight));
            var sheet = new Color32[SheetWidth * height];
            for (var i = 0; i < sheet.Length; i++)
            {
                sheet[i] = Background;
            }

            missing = 0;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                for (var n = 0; n < spots.Count; n++)
                {
                    var spot = spots[n];
                    var cellX = (n % Columns) * CellWidth;
                    var cellTop = TitleHeight + ((n / Columns) * (CellImageHeight + CellLabelHeight));
                    var path = Path.Combine(job.outDir, job.ShotName(spot.Slug, time));
                    if (File.Exists(path) && texture.LoadImage(File.ReadAllBytes(path)))
                    {
                        Shrink(texture, sheet, height, cellX + 2, cellTop + 1, CellWidth - 4, CellImageHeight - 2);
                    }
                    else
                    {
                        missing++;
                        Fill(sheet, height, cellX + 2, cellTop + 1, CellWidth - 4, CellImageHeight - 2, Missing);
                        Text(sheet, height, "MISSING", cellX + 110, cellTop + 80, 2);
                    }

                    // The scene part of a long name goes first (the sheet runs in the file's order, scene by scene).
                    var maxChars = (CellWidth - 8) / 12;
                    var tag = $"{first + n + 1} {spot.Slug}";
                    if (tag.Length > maxChars && spot.Slug.Contains("-"))
                    {
                        tag = $"{first + n + 1} {spot.Slug.Substring(spot.Slug.IndexOf('-') + 1)}";
                    }

                    Text(sheet, height, tag, cellX + 4, cellTop + CellImageHeight + 4, 2, maxChars);
                }

                var set = string.IsNullOrEmpty(job.SetTag) ? string.Empty : job.set + "  ";
                var pageNote = pages > 1 ? $"  page {page}/{pages}" : string.Empty;
                Text(sheet, height, $"QB-{job.task}  {set}{time}  {job.phase}  {DateTime.Now:yyyy-MM-dd HH:mm}  {spots.Count - missing}/{spots.Count} shots{pageNote}", 8, 8, 2);
                var output = new Texture2D(SheetWidth, height, TextureFormat.RGB24, false);
                output.SetPixels32(Flip(sheet, SheetWidth, height));
                output.Apply(false);
                Directory.CreateDirectory(job.sheetDir);
                var sheetPath = Path.Combine(job.sheetDir, job.SheetName(time, page));
                File.WriteAllBytes(sheetPath, ImageConversion.EncodeToJPG(output, 80));
                UnityEngine.Object.DestroyImmediate(output);
                return sheetPath;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        /// <summary>Box-filters a picture into a cell of the sheet (the sheet's rows run top-down; a texture's bottom-up).</summary>
        private static void Shrink(Texture2D source, Color32[] sheet, int sheetHeight, int left, int top, int width, int height)
        {
            var pixels = source.GetPixels32();
            var sw = source.width;
            var sh = source.height;
            for (var y = 0; y < height; y++)
            {
                var y0 = (y * sh) / height;
                var y1 = Mathf.Max(y0 + 1, ((y + 1) * sh) / height);
                for (var x = 0; x < width; x++)
                {
                    var x0 = (x * sw) / width;
                    var x1 = Mathf.Max(x0 + 1, ((x + 1) * sw) / width);
                    int r = 0, g = 0, b = 0, count = 0;
                    for (var sy = y0; sy < y1; sy++)
                    {
                        // Row y of the cell counts from the top; the texture's row 0 is the bottom.
                        var row = (sh - 1 - sy) * sw;
                        for (var sx = x0; sx < x1; sx++)
                        {
                            var p = pixels[row + sx];
                            r += p.r;
                            g += p.g;
                            b += p.b;
                            count++;
                        }
                    }

                    sheet[((top + y) * SheetWidth) + left + x] = new Color32((byte)(r / count), (byte)(g / count), (byte)(b / count), 255);
                }
            }
        }

        private static void Fill(Color32[] sheet, int sheetHeight, int left, int top, int width, int height, Color32 colour)
        {
            for (var y = top; y < top + height && y < sheetHeight; y++)
            {
                for (var x = left; x < left + width && x < SheetWidth; x++)
                {
                    sheet[(y * SheetWidth) + x] = colour;
                }
            }
        }

        /// <summary>The sheet is built top-down; a texture wants bottom-up rows.</summary>
        private static Color32[] Flip(Color32[] topDown, int width, int height)
        {
            var result = new Color32[topDown.Length];
            for (var y = 0; y < height; y++)
            {
                Array.Copy(topDown, y * width, result, (height - 1 - y) * width, width);
            }

            return result;
        }

        /// <summary>Writes capitals, digits and a little punctuation in a 5x7 pixel font, <paramref name="scale"/> times as big.</summary>
        private static void Text(Color32[] sheet, int sheetHeight, string text, int left, int top, int scale, int maxChars = int.MaxValue)
        {
            var shown = text.ToUpperInvariant();
            if (shown.Length > maxChars)
            {
                shown = shown.Substring(0, Math.Max(0, maxChars - 1)) + ".";
            }

            var x = left;
            foreach (var c in shown)
            {
                var glyph = Glyph(c);
                for (var row = 0; row < 7; row++)
                {
                    for (var col = 0; col < 5; col++)
                    {
                        if (glyph[row][col] != '#')
                        {
                            continue;
                        }

                        for (var dy = 0; dy < scale; dy++)
                        {
                            for (var dx = 0; dx < scale; dx++)
                            {
                                var px = x + (col * scale) + dx;
                                var py = top + (row * scale) + dy;
                                if (px >= 0 && px < SheetWidth && py >= 0 && py < sheetHeight)
                                {
                                    sheet[(py * SheetWidth) + px] = Ink;
                                }
                            }
                        }
                    }
                }

                x += 6 * scale;
            }
        }

        private static string[] Glyph(char c) => Glyphs.TryGetValue(c, out var glyph) ? glyph : Glyphs['?'];

        private static readonly Dictionary<char, string[]> Glyphs = new Dictionary<char, string[]>
        {
            [' '] = new[] { "     ", "     ", "     ", "     ", "     ", "     ", "     " },
            ['A'] = new[] { " ### ", "#   #", "#   #", "#####", "#   #", "#   #", "#   #" },
            ['B'] = new[] { "#### ", "#   #", "#   #", "#### ", "#   #", "#   #", "#### " },
            ['C'] = new[] { " ### ", "#   #", "#    ", "#    ", "#    ", "#   #", " ### " },
            ['D'] = new[] { "#### ", "#   #", "#   #", "#   #", "#   #", "#   #", "#### " },
            ['E'] = new[] { "#####", "#    ", "#    ", "#### ", "#    ", "#    ", "#####" },
            ['F'] = new[] { "#####", "#    ", "#    ", "#### ", "#    ", "#    ", "#    " },
            ['G'] = new[] { " ### ", "#   #", "#    ", "# ###", "#   #", "#   #", " ####" },
            ['H'] = new[] { "#   #", "#   #", "#   #", "#####", "#   #", "#   #", "#   #" },
            ['I'] = new[] { " ### ", "  #  ", "  #  ", "  #  ", "  #  ", "  #  ", " ### " },
            ['J'] = new[] { "  ###", "   # ", "   # ", "   # ", "   # ", "#  # ", " ##  " },
            ['K'] = new[] { "#   #", "#  # ", "# #  ", "##   ", "# #  ", "#  # ", "#   #" },
            ['L'] = new[] { "#    ", "#    ", "#    ", "#    ", "#    ", "#    ", "#####" },
            ['M'] = new[] { "#   #", "## ##", "# # #", "# # #", "#   #", "#   #", "#   #" },
            ['N'] = new[] { "#   #", "##  #", "# # #", "#  ##", "#   #", "#   #", "#   #" },
            ['O'] = new[] { " ### ", "#   #", "#   #", "#   #", "#   #", "#   #", " ### " },
            ['P'] = new[] { "#### ", "#   #", "#   #", "#### ", "#    ", "#    ", "#    " },
            ['Q'] = new[] { " ### ", "#   #", "#   #", "#   #", "# # #", "#  # ", " ## #" },
            ['R'] = new[] { "#### ", "#   #", "#   #", "#### ", "# #  ", "#  # ", "#   #" },
            ['S'] = new[] { " ####", "#    ", "#    ", " ### ", "    #", "    #", "#### " },
            ['T'] = new[] { "#####", "  #  ", "  #  ", "  #  ", "  #  ", "  #  ", "  #  " },
            ['U'] = new[] { "#   #", "#   #", "#   #", "#   #", "#   #", "#   #", " ### " },
            ['V'] = new[] { "#   #", "#   #", "#   #", "#   #", "#   #", " # # ", "  #  " },
            ['W'] = new[] { "#   #", "#   #", "#   #", "# # #", "# # #", "# # #", " # # " },
            ['X'] = new[] { "#   #", "#   #", " # # ", "  #  ", " # # ", "#   #", "#   #" },
            ['Y'] = new[] { "#   #", "#   #", " # # ", "  #  ", "  #  ", "  #  ", "  #  " },
            ['Z'] = new[] { "#####", "    #", "   # ", "  #  ", " #   ", "#    ", "#####" },
            ['0'] = new[] { " ### ", "#   #", "#  ##", "# # #", "##  #", "#   #", " ### " },
            ['1'] = new[] { "  #  ", " ##  ", "  #  ", "  #  ", "  #  ", "  #  ", " ### " },
            ['2'] = new[] { " ### ", "#   #", "    #", "   # ", "  #  ", " #   ", "#####" },
            ['3'] = new[] { "#####", "   # ", "  #  ", "   # ", "    #", "#   #", " ### " },
            ['4'] = new[] { "   # ", "  ## ", " # # ", "#  # ", "#####", "   # ", "   # " },
            ['5'] = new[] { "#####", "#    ", "#### ", "    #", "    #", "#   #", " ### " },
            ['6'] = new[] { "  ## ", " #   ", "#    ", "#### ", "#   #", "#   #", " ### " },
            ['7'] = new[] { "#####", "    #", "   # ", "  #  ", " #   ", " #   ", " #   " },
            ['8'] = new[] { " ### ", "#   #", "#   #", " ### ", "#   #", "#   #", " ### " },
            ['9'] = new[] { " ### ", "#   #", "#   #", " ####", "    #", "   # ", " ##  " },
            ['-'] = new[] { "     ", "     ", "     ", "#####", "     ", "     ", "     " },
            ['.'] = new[] { "     ", "     ", "     ", "     ", "     ", " ##  ", " ##  " },
            ['/'] = new[] { "     ", "    #", "   # ", "  #  ", " #   ", "#    ", "     " },
            [':'] = new[] { "     ", " ##  ", " ##  ", "     ", " ##  ", " ##  ", "     " },
            ['('] = new[] { "   # ", "  #  ", " #   ", " #   ", " #   ", "  #  ", "   # " },
            [')'] = new[] { " #   ", "  #  ", "   # ", "   # ", "   # ", "  #  ", " #   " },
            [','] = new[] { "     ", "     ", "     ", "     ", " ##  ", "  #  ", " #   " },
            ['\''] = new[] { "  #  ", "  #  ", " #   ", "     ", "     ", "     ", "     " },
            ['?'] = new[] { " ### ", "#   #", "    #", "   # ", "  #  ", "     ", "  #  " },
        };
    }
}
