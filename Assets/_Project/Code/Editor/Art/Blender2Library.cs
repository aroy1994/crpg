using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Crpg.Editor
{
    /// <summary>One tileable material of the Blender 2 library (materials/library.json) or one of its two trim sheets.</summary>
    public sealed class Blender2LibraryEntry
    {
        public string Name;

        /// <summary>The side of one tile in metres (4 for ground and walls, 2 for oak, 1 for metals and cloth).</summary>
        public float TileMetres;

        /// <summary>ground, wall, roof, rock, timber, metal, cloth, elder or trim.</summary>
        public string Kind;

        public bool IsTrim;

        /// <summary>The colour map's average, as stored (sRGB): the ground uses it to keep a painted tint in proportion.</summary>
        public float MeanRed, MeanGreen, MeanBlue;

        public float SmoothMedian;

        /// <summary>The pieces' UVs are in metres, so one tile takes 1 / tile size of a UV unit.</summary>
        public float Tiling => 1f / TileMetres;

        /// <summary>
        /// The import size that keeps about 256 px per metre, which is more than the game camera shows at its closest
        /// (about 185 px per metre at 1080p): 4 m tiles at 1K, smaller tiles at 512. The trim sheets keep 2K: their
        /// bands are only 9 to 56 cm tall.
        /// </summary>
        public int ImportSize => IsTrim ? 2048 : Math.Max(512, Math.Min(1024, (int)Math.Round(TileMetres * 256f)));
    }

    /// <summary>
    /// CC-1.3: the Blender 2 material library's table, read from the copies of library.json and trims.json that
    /// Tools/Blender/import_blender2.sh puts in Tools/Blender/Blender2/materials/ (committed, so it reads on any clone).
    /// </summary>
    public sealed class Blender2Library
    {
        private readonly Dictionary<string, Blender2LibraryEntry> _entries = new Dictionary<string, Blender2LibraryEntry>(StringComparer.Ordinal);

        public IEnumerable<Blender2LibraryEntry> Entries => _entries.Values.OrderBy(e => e.Name, StringComparer.Ordinal);

        public int Count => _entries.Count;

        public bool Has(string name) => _entries.ContainsKey(name);

        public Blender2LibraryEntry Get(string name) => _entries.TryGetValue(name, out var entry) ? entry : null;

        /// <summary>Unity tiling for a slot on metric UVs; 1 for anything that isn't a library material (atlases, bakes).</summary>
        public float TilingOf(string name) => Get(name)?.Tiling ?? 1f;

        public static Blender2Library Parse(string libraryJson, string trimsJson)
        {
            var library = new Blender2Library();
            library.Add(libraryJson, false);
            if (!string.IsNullOrEmpty(trimsJson))
            {
                library.Add(trimsJson, true);
            }

            return library;
        }

        /// <summary>The committed table; empty when the copy step has never run.</summary>
        public static Blender2Library Load(string root = "")
        {
            var libraryPath = Path.Combine(root, Blender2Names.LibraryJson);
            var trimsPath = Path.Combine(root, Blender2Names.TrimsJson);
            return File.Exists(libraryPath)
                ? Parse(File.ReadAllText(libraryPath), File.Exists(trimsPath) ? File.ReadAllText(trimsPath) : null)
                : new Blender2Library();
        }

        private void Add(string json, bool trim)
        {
            foreach (var property in JObject.Parse(json).Properties())
            {
                var value = (JObject)property.Value;
                var mean = value["base_mean"] as JArray;
                var smooth = value["smooth"] as JArray;
                var tile = (float?)value["tile_m"] ?? 0f;
                if (tile <= 0f)
                {
                    throw new FormatException($"Library material '{property.Name}' has no tile size (tile_m).");
                }

                _entries[property.Name] = new Blender2LibraryEntry
                {
                    Name = property.Name,
                    TileMetres = tile,
                    Kind = (string)value["kind"] ?? (trim ? "trim" : string.Empty),
                    IsTrim = trim,
                    MeanRed = mean != null && mean.Count == 3 ? (float)mean[0] : 0.5f,
                    MeanGreen = mean != null && mean.Count == 3 ? (float)mean[1] : 0.5f,
                    MeanBlue = mean != null && mean.Count == 3 ? (float)mean[2] : 0.5f,
                    SmoothMedian = smooth != null && smooth.Count == 3 ? (float)smooth[1] : 0.2f,
                };
            }
        }
    }

    public enum Blender2SlotKind
    {
        /// <summary>A shared library material or trim sheet: one Unity material for every piece that names it.</summary>
        Library,

        /// <summary>A set's small detail atlas (town_detail, elder_detail, nature_foliage...) or its glow or frost part.</summary>
        Atlas,

        /// <summary>A prop's own baked maps.</summary>
        Piece,

        /// <summary>Nothing matches: the importer reports it and leaves the slot alone.</summary>
        Unknown,
    }

    /// <summary>What the mesh's one colour layer means for a slot (Blender 2 exports either <c>wear</c> or <c>sway</c>, never both).</summary>
    public enum Blender2ColourLayer
    {
        None,

        /// <summary>R damp or mud, G soot or grime, B moss or dust; 0 is clean.</summary>
        Wear,

        /// <summary>R bend weight, G phase, B leaf flutter (Nature's trees, bushes and clumps).</summary>
        Sway,
    }

    /// <summary>How one FBX material slot becomes a Unity material.</summary>
    public sealed class Blender2Slot
    {
        public string Slot;
        public Blender2SlotKind Kind;

        /// <summary>The maps are T_&lt;TextureBase&gt;_BaseColor / Normal / Mask / Emission.</summary>
        public string TextureBase;

        /// <summary>The set whose Textures folder holds them ("materials" for the library).</summary>
        public string TextureSet;

        /// <summary>The Unity material's file name (the slot's name without Blender's "M_").</summary>
        public string MaterialName;

        public float Tiling = 1f;
        public bool Emission;

        /// <summary>HDR multiplier on the Emission map (the map carries the colour).</summary>
        public float EmissionStrength;

        public Blender2ColourLayer Colours;
        public bool AlphaClip;
        public bool DoubleSided;
    }

    /// <summary>
    /// CC-0b: the naming rules of the Blender 2 FBX slots (from each set's NOTES.md), as plain logic:
    /// library names; "&lt;set&gt;_detail" atlases with "&lt;set&gt;_glow" (and "elder_frost") on the same atlas plus its Emission
    /// map; "M_&lt;piece&gt;" or "&lt;piece&gt;" for a prop's own bake, with "&lt;piece&gt;_glow" / "&lt;piece&gt;_frost" on the same maps;
    /// "&lt;tree&gt;_bark" and "nature_foliage" in Nature.
    /// </summary>
    public static class Blender2Slots
    {
        public const string Foliage = "nature_foliage";
        private const string GlowSuffix = "_glow";
        private const string FrostSuffix = "_frost";
        private const string DetailSuffix = "_detail";
        private const string BarkSuffix = "_bark";

        /// <summary>Lit windows and lamps (warm; the previews used 6 in Blender's units, which is far too hot with bloom).</summary>
        public const float WindowGlow = 2.2f;

        /// <summary>Ward-light in carved channels (blue-white, in the map).</summary>
        public const float WardGlow = 2.6f;

        /// <summary>Violet frost: a faint shimmer, never a lamp.</summary>
        public const float FrostGlow = 0.9f;

        /// <summary>Flames baked into a prop's own maps (candles, dropped torches).</summary>
        public const float FlameGlow = 2f;

        public static string Clean(string slot) => slot.StartsWith("M_", StringComparison.Ordinal) ? slot.Substring(2) : slot;

        /// <summary>
        /// Works out one slot. <paramref name="textureSetOf"/> says which set holds T_&lt;base&gt;_BaseColor (null for none);
        /// <paramref name="hasEmission"/> whether T_&lt;base&gt;_Emission exists; <paramref name="allSlots"/> is every slot
        /// name in every FBX (cleaned or not); <paramref name="meshHasColours"/> whether the meshes using the slot carry
        /// a colour layer; <paramref name="set"/> the set of the piece being imported.
        /// </summary>
        public static Blender2Slot Resolve(string slot, string set, Blender2Library library, Func<string, string> textureSetOf,
            Func<string, bool> hasEmission, ICollection<string> allSlots, bool meshHasColours)
        {
            var name = Clean(slot);
            var result = new Blender2Slot { Slot = slot, MaterialName = name, Kind = Blender2SlotKind.Unknown };
            if (library != null && library.Has(name))
            {
                result.Kind = Blender2SlotKind.Library;
                result.TextureBase = name;
                result.TextureSet = "materials";
                result.Tiling = library.TilingOf(name);
                result.Colours = meshHasColours ? Blender2ColourLayer.Wear : Blender2ColourLayer.None;
                return result;
            }

            var glow = name.EndsWith(GlowSuffix, StringComparison.Ordinal);
            var frost = name.EndsWith(FrostSuffix, StringComparison.Ordinal);
            var stem = glow ? name.Substring(0, name.Length - GlowSuffix.Length) : frost ? name.Substring(0, name.Length - FrostSuffix.Length) : name;
            // A glow or frost part sits on its piece's own maps, or on its set's detail atlas (town_glow -> town_detail).
            var candidates = glow || frost ? new[] { name, stem, stem + DetailSuffix } : new[] { name };
            foreach (var candidate in candidates)
            {
                var textureSet = textureSetOf(candidate);
                if (textureSet == null)
                {
                    continue;
                }

                result.TextureBase = candidate;
                result.TextureSet = textureSet;
                break;
            }

            if (result.TextureBase == null)
            {
                return result;
            }

            var atlas = result.TextureBase.EndsWith(DetailSuffix, StringComparison.Ordinal) || result.TextureBase == Foliage;
            result.Kind = atlas ? Blender2SlotKind.Atlas : Blender2SlotKind.Piece;
            if (glow || frost)
            {
                // Emission only where the art rules allow: lamps and windows, ward-light, and the Elder frost.
                result.Emission = hasEmission(result.TextureBase);
                var lamp = stem == "town" || stem == "boomtown" || (!atlas && !IsWardLit(set));
                result.EmissionStrength = frost ? FrostGlow : lamp ? WindowGlow : WardGlow;
                return result;
            }

            // A prop baked with its flame in its own Emission map and no separate glow part (candles, dropped torches).
            var hasGlowPart = allSlots.Any(s => Clean(s) == name + GlowSuffix || Clean(s) == name + FrostSuffix);
            if (!atlas && !hasGlowPart && hasEmission(result.TextureBase))
            {
                result.Emission = true;
                result.EmissionStrength = FlameGlow;
            }

            if (name == Foliage)
            {
                result.AlphaClip = true;
                result.DoubleSided = true;
            }

            if (meshHasColours)
            {
                var sways = set == Blender2Names.Nature && (name == Foliage || name.EndsWith(BarkSuffix, StringComparison.Ordinal));
                result.Colours = sways ? Blender2ColourLayer.Sway : Blender2ColourLayer.Wear;
            }

            return result;
        }

        /// <summary>Sets whose glow parts are cold ward-light rather than a lamp's flame.</summary>
        private static bool IsWardLit(string set) => set == "Elder" || set == Blender2Names.Figures || set == "Props";
    }
}
