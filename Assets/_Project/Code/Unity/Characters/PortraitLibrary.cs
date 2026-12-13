using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using UnityEngine;

namespace Crpg.Unity.Characters
{
    /// <summary>
    /// Portrait images. The cast's portraits (V-2, <c>portrait.*</c>) are rendered in the editor into
    /// Resources/Portraits; portraits of the player's own appearance ("appearance:*") are rendered in play; the
    /// placeholder portraits are drawn in code (a painted-looking gradient with a silhouette); custom portraits are PNG
    /// or JPG files the player picks, by default from Documents/CRPG/Portraits (CG-3).
    /// </summary>
    public static class PortraitLibrary
    {
        public const int Width = 192;
        public const int Height = 256;

        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        private static readonly Dictionary<string, (Color top, Color bottom)> Palettes = new Dictionary<string, (Color, Color)>
        {
            ["portrait.placeholder-1"] = (new Color(0.75f, 0.38f, 0.2f), new Color(0.2f, 0.08f, 0.06f)),
            ["portrait.placeholder-2"] = (new Color(0.38f, 0.52f, 0.3f), new Color(0.08f, 0.14f, 0.08f)),
            ["portrait.placeholder-3"] = (new Color(0.45f, 0.5f, 0.56f), new Color(0.1f, 0.12f, 0.15f)),
            ["portrait.placeholder-4"] = (new Color(0.62f, 0.32f, 0.22f), new Color(0.16f, 0.09f, 0.07f)),
            ["portrait.placeholder-5"] = (new Color(0.42f, 0.32f, 0.55f), new Color(0.1f, 0.07f, 0.16f)),
            ["portrait.placeholder-6"] = (new Color(0.55f, 0.68f, 0.78f), new Color(0.12f, 0.17f, 0.24f)),
            ["portrait.placeholder-7"] = (new Color(0.8f, 0.62f, 0.3f), new Color(0.22f, 0.15f, 0.06f)),
            ["portrait.placeholder-8"] = (new Color(0.5f, 0.48f, 0.45f), new Color(0.12f, 0.11f, 0.1f)),
        };

        /// <summary>Where the picker opens: Documents/CRPG/Portraits (created on first use).</summary>
        public static string DefaultFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "CRPG", "Portraits");

        /// <summary>PNG and JPG files in a folder, newest first. Empty if the folder doesn't exist.</summary>
        public static IReadOnlyList<string> ImageFiles(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
            {
                return Array.Empty<string>();
            }

            return Directory.EnumerateFiles(folder)
                .Where(IsImageFile)
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .ToList();
        }

        public static bool IsImageFile(string path)
        {
            var extension = Path.GetExtension(path)?.ToLowerInvariant();
            return extension == ".png" || extension == ".jpg" || extension == ".jpeg";
        }

        /// <summary>The texture for a portrait ID ("portrait.*" or "file:path"); a placeholder if a file can't be read.</summary>
        public static Texture2D Get(string portrait)
        {
            portrait = portrait ?? CreationCatalog.Portraits[0].Id;
            if (Cache.TryGetValue(portrait, out var cached) && cached != null)
            {
                return cached;
            }

            var texture = CreationCatalog.IsCustomPortrait(portrait) ? Load(portrait.Substring(CreationCatalog.CustomPortraitPrefix.Length)) : Rendered(portrait);
            texture = texture != null ? texture : Placeholder(portrait);
            Cache[portrait] = texture;
            return texture;
        }

        /// <summary>
        /// A cast portrait ("portrait.wren-ashby"): the owner's painted one if there is one (X-2), otherwise the rendered
        /// one; null if there's neither.
        /// </summary>
        public static Texture2D Rendered(string portraitId) =>
            string.IsNullOrEmpty(portraitId) || Palettes.ContainsKey(portraitId) ? null
                : PaintedPortraits.For(portraitId) ?? Resources.Load<Texture2D>("Portraits/" + portraitId);

        /// <summary>
        /// A character's portrait: their chosen one, or one rendered from their appearance when they picked that. Use
        /// this rather than <see cref="Get"/> wherever a build is at hand.
        /// </summary>
        public static Texture2D For(BuildData build, AncestryData ancestry = null)
        {
            if (build == null)
            {
                return Get(null);
            }

            if (!CreationCatalog.IsAppearancePortrait(build.Portrait))
            {
                return Get(build.Portrait);
            }

            if (ancestry == null)
            {
                Crpg.Unity.Content.ContentSource.Registry.TryGet(build.AncestryId, out ancestry);
            }

            return AppearancePortraits.Get(build.Portrait, build.Appearance, ancestry) ?? Get(null);
        }

        /// <summary>The cast portrait for a dialogue speaker's name ("Inquisitor Rook", "Rook"); null if they have none.</summary>
        public static Texture2D ForSpeaker(string speaker, ContentRegistry registry)
        {
            if (string.IsNullOrEmpty(speaker) || registry == null)
            {
                return null;
            }

            var portrait = registry.OfType<PortraitData>().FirstOrDefault(p => p.Speakers.Contains(speaker) || p.Name == speaker);
            return portrait == null ? null : Rendered(portrait.Id);
        }

        /// <summary>Reads an image file. Null if it's missing or not a PNG/JPG.</summary>
        public static Texture2D Load(string path)
        {
            try
            {
                if (!IsImageFile(path) || !File.Exists(path))
                {
                    return null;
                }

                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = Path.GetFileName(path) };
                if (!texture.LoadImage(File.ReadAllBytes(path)))
                {
                    UnityEngine.Object.Destroy(texture);
                    return null;
                }

                return texture;
            }
            catch (IOException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
        }

        private static Texture2D Placeholder(string id)
        {
            var (top, bottom) = Palettes.TryGetValue(id, out var palette) ? palette : Palettes.Values.First();
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { name = id, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[Width * Height];
            var shadow = Color.Lerp(bottom, Color.black, 0.55f);
            for (var y = 0; y < Height; y++)
            {
                var t = y / (float)(Height - 1);
                for (var x = 0; x < Width; x++)
                {
                    // Soft brushy gradient with a vignette, and a dark head-and-shoulders silhouette.
                    var noise = Mathf.PerlinNoise(x * 0.045f + id.Length, y * 0.03f) * 0.12f - 0.06f;
                    var dx = (x - Width / 2f) / (Width / 2f);
                    var dy = (y - Height / 2f) / (Height / 2f);
                    var vignette = Mathf.Clamp01(1f - 0.35f * (dx * dx + dy * dy));
                    var color = Color.Lerp(bottom, top, t + noise) * vignette;

                    var headX = (x - Width / 2f) / 44f;
                    var headY = (y - Height * 0.58f) / 54f;
                    var inHead = headX * headX + headY * headY <= 1f;
                    var shoulderY = Height * 0.34f;
                    var shoulderX = (x - Width / 2f) / (Width * 0.42f);
                    var inShoulders = y < shoulderY && shoulderX * shoulderX + Mathf.Pow((y - shoulderY) / (Height * 0.38f), 2f) <= 1f;
                    if (inHead || inShoulders)
                    {
                        color = Color.Lerp(shadow, color, 0.18f);
                    }

                    color.a = 1f;
                    pixels[y * Width + x] = color;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
