using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Data;
using Crpg.Game.Maps;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// DD-2: brings Graphic Design's painted map set into the game in one step (Crpg > Maps > Re-import Atlas). It copies
    /// the four pictures into a Resources folder (laptop-only: they are git-ignored like the other big art, and only
    /// their .meta files are committed), keeps a copy of GD's position files beside it (committed), and writes the
    /// atlas content file (atlas.world) from those files and the hand-written setup. Nothing about a place is typed
    /// in code, so a reworked map set (the Thornvale moving south, W22) is just a re-import.
    /// </summary>
    public static class AtlasImporter
    {
        public const string Folder = "Assets/_Project/Art/Maps/Atlas";
        public const string SetupFile = Folder + "/atlas-setup.json";
        public const string PictureFolder = Folder + "/Resources/Atlas";
        public const string SourceCopyFolder = Folder + "/Source";
        public const string ContentFile = "Assets/_Project/Data/Atlases/atlas.world.json";
        public const string AtlasId = "atlas.world";

        private static readonly string[] PositionFiles = { "empire_layout.json", "roads_world.json", "thornvale_places.json" };

        [MenuItem("Crpg/Maps/Re-import Atlas")]
        public static void Reimport()
        {
            var report = Run();
            Debug.Log(report);
        }

        /// <summary>Batch mode: -executeMethod Crpg.Editor.AtlasImporter.ReimportFromCommandLine</summary>
        public static void ReimportFromCommandLine()
        {
            try
            {
                File.WriteAllText("Logs/atlas-import.txt", Run());
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                File.WriteAllText("Logs/atlas-import.txt", e.ToString());
                EditorApplication.Exit(1);
            }
        }

        public static string Run()
        {
            var log = new StringBuilder();
            var setup = JObject.Parse(File.ReadAllText(SetupFile));
            var source = (string)setup["source"];
            Directory.CreateDirectory(PictureFolder);
            Directory.CreateDirectory(SourceCopyFolder);

            // GD's position files: copied in when the set is there, otherwise the copies already in the project are used.
            foreach (var name in PositionFiles)
            {
                var from = Path.Combine(source, name);
                if (File.Exists(from))
                {
                    File.Copy(from, Path.Combine(SourceCopyFolder, name), true);
                    log.AppendLine($"copied {name}");
                }
            }

            var layout = JObject.Parse(File.ReadAllText(Path.Combine(SourceCopyFolder, "empire_layout.json")));
            var thornvale = JObject.Parse(File.ReadAllText(Path.Combine(SourceCopyFolder, "thornvale_places.json")));
            var miPerPxX = (float)layout["mi_per_px_x"];
            var miPerPxY = (float)layout["mi_per_px_y"];

            var atlas = new AtlasData
            {
                Id = AtlasId,
                SchemaVersion = 1,
                Pack = "base",
                Name = "The Atlas",
                Description = "The painted maps of the known world, down to the Thornvale (written by Crpg > Maps > Re-import Atlas).",
                Here = (string)setup["here"],
            };

            foreach (var entry in setup["layers"])
            {
                var image = (string)entry["image"];
                var (pixelWidth, pixelHeight) = CopyPicture(source, image, log);
                var layer = new AtlasLayerData
                {
                    Id = (string)entry["id"],
                    Name = (string)entry["name"],
                    Image = image,
                    PixelWidth = pixelWidth,
                    PixelHeight = pixelHeight,
                };

                if ((bool?)entry["fromLayout"] == true)
                {
                    // The Thornvale: its north-west corner is in the layout, its size in miles in the places file.
                    var origin = layout["thornvale_origin_world"];
                    var milesWide = (float)thornvale["miles"][0];
                    var size = thornvale["size_px"];
                    layer.PixelWidth = (int)size[0];
                    layer.PixelHeight = (int)size[1];
                    var milesHigh = milesWide * layer.PixelHeight / layer.PixelWidth;
                    layer.X = (float)origin[0];
                    layer.Y = (float)origin[1];
                    layer.Width = milesWide / miPerPxX;
                    layer.Height = milesHigh / miPerPxY;
                    layer.Miles = milesWide;
                }
                else
                {
                    layer.X = (float)entry["x"];
                    layer.Y = (float)entry["y"];
                    layer.Width = (float)entry["width"];
                    layer.Height = (bool?)entry["squareMiles"] == true
                        ? layer.Width * miPerPxX / miPerPxY * layer.PixelHeight / Math.Max(1, layer.PixelWidth)
                        : (float)entry["height"];
                }

                atlas.Layers.Add(layer);
                log.AppendLine(string.Format(CultureInfo.InvariantCulture, "layer {0}: {1}x{2} px at ({3:0.##}, {4:0.##}) size {5:0.##} x {6:0.##}", layer.Id, layer.PixelWidth, layer.PixelHeight, layer.X, layer.Y, layer.Width, layer.Height));
            }

            AddPlaces(atlas, setup, layout, thornvale, log);
            var problems = atlas.CheckFields().ToList();
            if (problems.Count > 0)
            {
                throw new InvalidOperationException("The atlas doesn't check out:\n" + string.Join("\n", problems));
            }

            WriteContent(atlas);
            AssetDatabase.Refresh();
            foreach (var layer in atlas.Layers)
            {
                SetPictureImport($"{PictureFolder}/{layer.Image}.png");
            }

            log.AppendLine($"{atlas.Places.Count} names; wrote {ContentFile}");
            return log.ToString();
        }

        private static void AddPlaces(AtlasData atlas, JObject setup, JObject layout, JObject thornvale, StringBuilder log)
        {
            var thornLevel = atlas.Layers.FindIndex(l => l.Miles > 0f);
            var thornLayer = thornLevel >= 0 ? atlas.Layers[thornLevel] : null;

            foreach (var region in setup["regions"])
            {
                var place = new AtlasPlaceData
                {
                    Id = (string)region["id"],
                    Name = (string)region["name"],
                    Kind = (string)region["kind"],
                    MinLevel = (int)region["minLevel"],
                    MaxLevel = (int)region["maxLevel"],
                };

                var fromLayout = (string)region["fromLayout"];
                if (fromLayout != null)
                {
                    // A rectangle [x, y, width, height] in the layout: the name goes in its middle.
                    var rect = layout[fromLayout];
                    place.X = (float)rect[0] + ((float)rect[2] / 2f);
                    place.Y = (float)rect[1] + ((float)rect[3] / 2f);
                }
                else
                {
                    place.X = (float)region["x"];
                    place.Y = (float)region["y"];
                }

                atlas.Places.Add(place);
            }

            var names = setup["townNames"] as JObject ?? new JObject();
            foreach (var town in (JObject)layout["towns"])
            {
                var size = (string)town.Value[2];
                var levels = setup["townLevels"][size];
                var name = (string)names[town.Key] ?? town.Key;
                atlas.Places.Add(new AtlasPlaceData
                {
                    Id = Slug(name),
                    Name = name,
                    Kind = (string)setup["townKinds"][size] ?? "town",
                    X = (float)town.Value[0],
                    Y = (float)town.Value[1],
                    MinLevel = (int)levels[0],
                    MaxLevel = (int)levels[1],
                });
            }

            foreach (var riverName in setup["rivers"].Select(r => (string)r))
            {
                var points = layout["rivers"]?[riverName] as JArray;
                if (points == null || points.Count == 0)
                {
                    log.AppendLine($"river {riverName}: not in the layout");
                    continue;
                }

                var middle = points[points.Count / 2];
                var x = (float)middle[0];
                var y = (float)middle[1];
                var inThornvale = thornLayer != null && thornLayer.Contains(x, y);
                atlas.Places.Add(new AtlasPlaceData
                {
                    Id = "river-" + Slug(riverName),
                    Name = "the " + riverName,
                    Kind = "river",
                    X = x,
                    Y = y,
                    // A river inside the Thornvale is named on its own map only: on the Empire map that corner is crowded.
                    MinLevel = inThornvale ? 3 : 2,
                    MaxLevel = inThornvale ? 3 : 2,
                });
            }

            if (thornLayer == null)
            {
                return;
            }

            foreach (var spot in thornvale["places"])
            {
                var east = (float)spot["x_mi"];
                var south = (float)spot["y_mi"];
                var (x, y) = WorldAtlas.FromMiles(thornLayer, east, south);
                if (!thornLayer.Contains(x, y))
                {
                    log.AppendLine($"{spot["name"]}: off the Thornvale map, left out");
                    continue;
                }

                var name = (string)spot["name"];
                var id = Slug(name);
                var existing = atlas.Places.FirstOrDefault(p => p.Id == id);
                if (existing != null)
                {
                    // A town on both the Empire and Thornvale maps (Silverdell): one name, at the closer map's spot.
                    existing.X = x;
                    existing.Y = y;
                    existing.MaxLevel = Math.Max(existing.MaxLevel, thornLevel);
                    continue;
                }

                atlas.Places.Add(new AtlasPlaceData
                {
                    Id = id,
                    Name = name,
                    Kind = (string)spot["type"],
                    X = x,
                    Y = y,
                    MinLevel = thornLevel,
                    MaxLevel = thornLevel,
                });
            }
        }

        private static (int width, int height) CopyPicture(string source, string image, StringBuilder log)
        {
            var from = Path.Combine(source, image + ".png");
            var to = $"{PictureFolder}/{image}.png";
            if (File.Exists(from))
            {
                File.Copy(from, to, true);
                log.AppendLine($"copied {image}.png");
            }
            else if (!File.Exists(to))
            {
                log.AppendLine($"{image}.png: not in {source} or the project; the atlas shows a plain sheet for it");
                return (0, 0);
            }

            return PngSize(to);
        }

        /// <summary>A PNG's size from its header (width and height are the first fields of the IHDR chunk).</summary>
        public static (int width, int height) PngSize(string file)
        {
            using (var stream = File.OpenRead(file))
            {
                var header = new byte[24];
                stream.Read(header, 0, header.Length);
                int Read(int at) => (header[at] << 24) | (header[at + 1] << 16) | (header[at + 2] << 8) | header[at + 3];
                return (Read(16), Read(20));
            }
        }

        private static void SetPictureImport(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                return;
            }

            // Full size: the Thornvale layer is read up close. Mipmaps keep it clean when the atlas shows it small.
            importer.textureType = TextureImporterType.Default;
            importer.maxTextureSize = 4096;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.sRGBTexture = true;
            importer.SaveAndReimport();
        }

        private static void WriteContent(AtlasData atlas)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ContentFile));
            var json = JObject.FromObject(atlas, JsonSerializer.Create(ContentLoader.Settings));

            // The common fields first, as in the hand-written content files.
            foreach (var name in new[] { "description", "name", "pack", "schemaVersion", "id" })
            {
                var property = json.Property(name);
                property.Remove();
                json.AddFirst(property);
            }

            json.Remove("traits");
            File.WriteAllText(ContentFile, json.ToString(Formatting.Indented).Replace("\r\n", "\n") + "\n");
        }

        private static string Slug(string name)
        {
            var text = new string(name.ToLowerInvariant().Where(c => char.IsLetterOrDigit(c) || c == ' ' || c == '-').ToArray());
            return string.Join("-", text.Split(new[] { ' ', '-' }, StringSplitOptions.RemoveEmptyEntries));
        }
    }
}
