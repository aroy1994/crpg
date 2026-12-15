using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Editor.Art
{
    /// <summary>
    /// CC-1 (Batch 11): the plain rules of the art switch, with no Unity calls, so they can be unit tested:
    /// which shader a material moves to, how the painted shader's properties map onto URP Lit's, which glows are
    /// allowed, and where a material's legacy copy lives.
    /// </summary>
    public static class ArtLookRules
    {
        // ---- Shader names ----

        /// <summary>The old world shader (bands, shadow tint; kept for the rollback).</summary>
        public const string PaintedShader = "Crpg/World/Painted";

        /// <summary>The old character shader (painted look and ink outline; kept for the rollback).</summary>
        public const string MaskTintShader = "Crpg/Art/MaskTint";

        public const string UrpLitShader = "Universal Render Pipeline/Lit";

        /// <summary>URP-Lit-like, with fading, vertex colours, wear, alpha clip and sway (CrpgWorldLit.shader).</summary>
        public const string WorldLitShader = "Crpg/World/Lit";

        /// <summary>The lit successor of MaskTint, with the readable-figures rim (CrpgFigureLit.shader).</summary>
        public const string FigureLitShader = "Crpg/Art/FigureLit";

        /// <summary>The asset paths of the old-look shaders: a scene that depends on one of these is not converted.</summary>
        public static readonly string[] OldLookShaderPaths =
        {
            "Assets/_Project/Art/Shaders/CrpgWorldPainted.shader",
            "Assets/_Project/Art/Shaders/CrpgMaskTint.shader",
        };

        public const string ConvertHint = "run CRPG > Art > Convert To URP Lit (Crpg.Editor.Art.ArtLookConverter.ConvertFromCommandLine)";

        public static bool IsOldLook(string shaderName) => shaderName == PaintedShader || shaderName == MaskTintShader;

        public static bool IsNewLook(string shaderName) => shaderName == UrpLitShader || shaderName == WorldLitShader || shaderName == FigureLitShader;

        // ---- Ownership ----

        public const string ProjectRoot = "Assets/_Project/";
        public const string LegacyRoot = "Assets/_Project/Art/Legacy";
        public const string LookTestRoot = "Assets/_Project/Art/LookTest/";

        /// <summary>
        /// Only our own materials are ever changed. Asset Store packs live outside <c>Assets/_Project/</c>
        /// (docs/third-party-assets.md) and are never edited; the legacy copies and the Batch 9 look test's own
        /// materials are left alone too.
        /// </summary>
        public static bool MayChange(string assetPath)
        {
            var path = Normalize(assetPath);
            return path.StartsWith(ProjectRoot, StringComparison.Ordinal)
                && !path.StartsWith(LegacyRoot + "/", StringComparison.Ordinal)
                && !path.StartsWith(LookTestRoot, StringComparison.Ordinal);
        }

        public static bool IsPackFile(string assetPath)
        {
            var path = Normalize(assetPath);
            return path.StartsWith("Assets/", StringComparison.Ordinal) && !path.StartsWith(ProjectRoot, StringComparison.Ordinal);
        }

        // ---- The world: Crpg/World/Painted to URP Lit or Crpg/World/Lit ----

        /// <summary>
        /// A baked mask's smoothness is used a little under full strength (the look test found fresh bakes read as wet
        /// at 1; Art Direction: no plastic shine).
        /// </summary>
        public const float MaskSmoothnessScale = 0.85f;

        /// <summary>Surfaces with no mask (flat colours, the kit): matte, as rough timber, plaster and stone are.</summary>
        public const float PlainSmoothness = 0.12f;

        /// <summary>The most a hand-set sheen (water, polished stone) keeps: wet, not a mirror.</summary>
        public const float MaxPlainSmoothness = 0.7f;

        /// <summary>What the converter reads off a material on the painted shader.</summary>
        public sealed class PaintedSource
        {
            public string Name = string.Empty;
            public bool VertexColors;
            public bool HasNormalMap;
            public bool HasMaskMap;
            public bool HasEmissionMap;
            public string EmissionMapName = string.Empty;
            public float Sheen;
            public float EmissionStrength;
        }

        /// <summary>What the material becomes.</summary>
        public sealed class LitPlan
        {
            public string Shader = UrpLitShader;
            public bool VertexTint;
            public bool NormalMap;
            public bool MaskMap;
            public float Smoothness;
            public float Metallic;
            public bool Emission;
            /// <summary>"none", "kept (why)" or "dropped (why)", for the report.</summary>
            public string EmissionNote = "none";
        }

        /// <summary>
        /// The mapping, in one place. BaseColor and Normal keep their slots (the two shaders share the names). The
        /// Mask (R metal, G occlusion, B curvature, A smoothness) goes UNCHANGED into both of URP Lit's slots:
        /// Lit reads metal from R and smoothness from A of the metallic map and occlusion from G of the occlusion
        /// map, so no channel is converted and no texture is rewritten. Plain URP Lit unless the material needs
        /// something URP Lit lacks: vertex colours, or the wall fade.
        /// </summary>
        public static LitPlan PlanWorld(PaintedSource source, bool usedByAFadingWall)
        {
            var plan = new LitPlan
            {
                VertexTint = source.VertexColors,
                NormalMap = source.HasNormalMap,
                MaskMap = source.HasMaskMap,
                Metallic = 0f,
            };
            plan.Shader = source.VertexColors || usedByAFadingWall ? WorldLitShader : UrpLitShader;
            plan.Smoothness = source.HasMaskMap ? MaskSmoothnessScale : SmoothnessFromSheen(source.Sheen);

            if (source.EmissionStrength > 0.001f || source.HasEmissionMap)
            {
                var allowed = EmissionAllowed(source.Name, source.EmissionMapName, source.HasEmissionMap, out var why);
                plan.Emission = allowed && source.EmissionStrength > 0.001f;
                plan.EmissionNote = plan.Emission ? $"kept ({why})" : source.EmissionStrength > 0.001f ? $"dropped ({why})" : "dropped (its glow colour is black)";
            }

            return plan;
        }

        /// <summary>The painted shader's "sheen" (0 for nearly everything, 0.5 and up for water and polished stone).</summary>
        public static float SmoothnessFromSheen(float sheen) =>
            sheen <= 0.001f ? PlainSmoothness : Math.Min(MaxPlainSmoothness, Math.Max(PlainSmoothness, sheen * 0.85f));

        // ---- Emission: fire, lamps, spells, ward-light and the Mark only (Art Direction, section 2) ----

        /// <summary>Words in a material's or glow map's name that say it is one of the allowed light sources.</summary>
        public static readonly string[] AllowedGlowWords =
        {
            // fire
            "fire", "flame", "campfire", "brazier", "torch", "torches", "cooking", "ember", "hearth", "forge", "candle", "candelabra", "sconce",
            // lamps and lit windows (warm windows at dusk are in the area table)
            "lamp", "lantern", "window", "glow",
            // spells and enchanted things
            "spell", "magic", "wand", "staff", "arcane", "enchant",
            // ward-light, the Vigil, the Touched's frost
            "ward", "rune", "vigil", "breach", "frost",
            // the Mark
            "mark",
        };

        /// <summary>Words that allow a glow only when the piece has a glow MAP (so only its channels and gems glow).</summary>
        public static readonly string[] AllowedGlowWordsWithAMap = { "elder", "regalia", "shrine", "sun", "relic", "artifact", "crystal", "gem" };

        public static bool EmissionAllowed(string materialName, string emissionMapName, bool hasEmissionMap, out string why)
        {
            var words = Words(materialName).Concat(Words(emissionMapName)).ToList();
            var word = AllowedGlowWords.FirstOrDefault(allowed => words.Any(w => w == allowed || w == allowed + "s"));
            if (word != null)
            {
                why = $"\"{word}\" in its name";
                return true;
            }

            word = hasEmissionMap ? AllowedGlowWordsWithAMap.FirstOrDefault(allowed => words.Any(w => w == allowed || w == allowed + "s")) : null;
            if (word != null)
            {
                why = $"\"{word}\" in its name and a glow map";
                return true;
            }

            why = "its name names no fire, lamp, spell, ward-light or Mark";
            return false;
        }

        /// <summary>"M_mine_lantern_post" and "Kit Glow" and "regaliaCrownPlinth" as lower-case words.</summary>
        public static IEnumerable<string> Words(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                yield break;
            }

            var word = new System.Text.StringBuilder();
            for (var i = 0; i < name.Length; i++)
            {
                var c = name[i];
                var startsNewWord = char.IsUpper(c) && i > 0 && char.IsLower(name[i - 1]);
                if (!char.IsLetter(c) || startsNewWord)
                {
                    if (word.Length > 0)
                    {
                        yield return word.ToString();
                        word.Clear();
                    }
                }

                if (char.IsLetter(c))
                {
                    word.Append(char.ToLowerInvariant(c));
                }
            }

            if (word.Length > 0)
            {
                yield return word.ToString();
            }
        }

        // ---- Characters: Crpg/Art/MaskTint to Crpg/Art/FigureLit ----

        /// <summary>A Meshy character has only a colour texture; these are its surface constants.</summary>
        public const float FigureClothSmoothness = 0.12f;
        public const float FigureSkinSmoothness = 0.3f;
        public const float FigureMetalSmoothness = 0.42f;

        /// <summary>How strongly bright grey pixels count as worn metal, for characters known to wear armour.</summary>
        public const float ArmouredMetalGuess = 0.4f;

        /// <summary>
        /// Words in a character's material name that mean visible armour. Everyone else gets no metal guess: grey
        /// wool, white linen and grey hair would turn to steel.
        /// </summary>
        public static readonly string[] ArmouredWords = { "guard", "arms", "captain", "knight", "soldier", "templar" };

        public static float MetalGuessFor(string materialName)
        {
            var words = Words(materialName).ToList();
            return ArmouredWords.Any(a => words.Contains(a)) ? ArmouredMetalGuess : 0f;
        }

        // ---- Legacy copies (CC-0) ----

        public const string LegacyMaterials = LegacyRoot + "/Materials";
        public const string LegacySettings = LegacyRoot + "/Settings";

        /// <summary>
        /// Where the copy of an asset goes: the same file name, under Legacy, in a folder that mirrors where the asset
        /// lives (two materials with one name in different folders don't collide). Materials go under
        /// Legacy/Materials, anything else (URP assets, Volume profiles) under Legacy/Settings.
        /// </summary>
        public static string LegacyPathFor(string originalPath)
        {
            var path = Normalize(originalPath);
            if (!path.StartsWith("Assets/", StringComparison.Ordinal))
            {
                throw new ArgumentException("Not an asset path: " + originalPath, nameof(originalPath));
            }

            var relative = path.StartsWith(ProjectRoot, StringComparison.Ordinal) ? path.Substring(ProjectRoot.Length) : path.Substring("Assets/".Length);
            var root = path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase) ? LegacyMaterials : LegacySettings;
            return root + "/" + relative;
        }

        public static string Normalize(string path) => (path ?? string.Empty).Replace('\\', '/');

        /// <summary>One legacy copy: where it is, which asset it is a copy of, and that asset's GUID (the asset may move).</summary>
        public sealed class LegacyEntry
        {
            [JsonProperty("legacy")] public string Legacy = string.Empty;
            [JsonProperty("original")] public string Original = string.Empty;
            [JsonProperty("guid")] public string Guid = string.Empty;
        }

        /// <summary>The JSON file beside the copies: legacy copy to original asset.</summary>
        public sealed class LegacyMap
        {
            [JsonProperty("version")] public int Version = 1;
            [JsonProperty("entries")] public List<LegacyEntry> Entries = new List<LegacyEntry>();

            public LegacyEntry ForOriginal(string originalPath, string guid) =>
                Entries.FirstOrDefault(e => (!string.IsNullOrEmpty(guid) && e.Guid == guid) || e.Original == Normalize(originalPath));

            /// <summary>Adds or updates the entry for an original (one entry per original, sorted so the file diffs cleanly).</summary>
            public LegacyEntry Set(string legacyPath, string originalPath, string guid)
            {
                var entry = ForOriginal(originalPath, guid);
                if (entry == null)
                {
                    entry = new LegacyEntry();
                    Entries.Add(entry);
                }

                entry.Legacy = Normalize(legacyPath);
                entry.Original = Normalize(originalPath);
                entry.Guid = guid ?? string.Empty;
                Entries = Entries.OrderBy(e => e.Original, StringComparer.Ordinal).ToList();
                return entry;
            }

            public string ToJson() => JsonConvert.SerializeObject(this, Formatting.Indented);

            public static LegacyMap FromJson(string json)
            {
                var map = string.IsNullOrWhiteSpace(json) ? null : JsonConvert.DeserializeObject<LegacyMap>(json);
                return map ?? new LegacyMap();
            }
        }

        // ---- Which look is live ----

        /// <summary>
        /// Kept in Legacy/art-look.json. The scene builders ask it, so a rebuild after "Convert" stays in the new
        /// look and a rebuild after "Restore Painted Look" stays in the old one.
        /// </summary>
        public sealed class LookState
        {
            public const string Painted = "painted";
            public const string Lit = "lit";

            [JsonProperty("version")] public int Version = 1;
            [JsonProperty("look")] public string Look = Painted;

            /// <summary>
            /// GUIDs of the world materials the last Convert put on plain URP Lit: they have no vertex colours and
            /// were on no fading wall or roof in any scene. Every other world material (a new one too) goes on
            /// Crpg/World/Lit, which has _Fade, so a wall can never lose its fade by being left off a list.
            /// </summary>
            [JsonProperty("plain")] public List<string> Plain = new List<string>();

            [JsonIgnore] public bool IsLit => Look == Lit;

            public bool NeedsFade(string guid) => string.IsNullOrEmpty(guid) || !Plain.Contains(guid);

            public string ToJson() => JsonConvert.SerializeObject(this, Formatting.Indented);

            public static LookState FromJson(string json)
            {
                var state = string.IsNullOrWhiteSpace(json) ? null : JsonConvert.DeserializeObject<LookState>(json);
                return state ?? new LookState();
            }
        }
    }
}
