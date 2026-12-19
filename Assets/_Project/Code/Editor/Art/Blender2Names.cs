using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Crpg.Editor
{
    /// <summary>
    /// CC-0b / CC-1: every shader and material property name the Blender 2 import and the ground use, in one place.
    /// The lit shader is written by another part of Batch 11 at the same time as this, to the names below: if one
    /// differs, change it here and run the import again.
    /// </summary>
    public static class Blender2Shaders
    {
        /// <summary>Batch 11's lit shader: URP Lit plus vertex colours, the <c>wear</c> layer, alpha clip, sway and wall fading.</summary>
        public const string LitPainted = "Crpg/World/Lit";

        /// <summary>Used when <see cref="LitPainted"/> isn't in the project (it then has no wear, sway or wall fading).</summary>
        public const string UrpLit = "Universal Render Pipeline/Lit";

        /// <summary>The ground and floor shader (Art/Shaders/CrpgWorldGround.shader).</summary>
        public const string Ground = "Crpg/World/Ground";

        public const string BaseMap = "_BaseMap";
        public const string BaseColor = "_BaseColor";
        public const string BumpMap = "_BumpMap";
        public const string MetallicGlossMap = "_MetallicGlossMap";
        public const string OcclusionMap = "_OcclusionMap";
        public const string Smoothness = "_Smoothness";
        public const string Metallic = "_Metallic";
        public const string EmissionMap = "_EmissionMap";
        public const string EmissionColor = "_EmissionColor";
        public const string UseVertexColor = "_UseVertexColor";
        public const string UseWear = "_UseWear";
        public const string AlphaClip = "_AlphaClip";
        public const string Cutoff = "_Cutoff";
        public const string UseSway = "_UseSway";

        /// <summary>URP Lit's own switches (its inspector sets them; a script has to).</summary>
        public const string Cull = "_Cull";
        public const string OcclusionStrength = "_OcclusionStrength";
        public const string SmoothnessTextureChannel = "_SmoothnessTextureChannel";
        public const string WorkflowMode = "_WorkflowMode";

        // Keywords. The first four are URP Lit's; a shader that doesn't declare one ignores it.
        public const string NormalMapKeyword = "_NORMALMAP";
        public const string MetallicMapKeyword = "_METALLICSPECGLOSSMAP";
        public const string OcclusionMapKeyword = "_OCCLUSIONMAP";
        public const string EmissionKeyword = "_EMISSION";
        public const string AlphaTestKeyword = "_ALPHATEST_ON";

        /// <summary>
        /// The float toggles of <see cref="LitPainted"/> may also be keywords there; these are the likely spellings,
        /// all switched with the float (an undeclared keyword does nothing).
        /// </summary>
        public static readonly Dictionary<string, string[]> ToggleKeywords = new Dictionary<string, string[]>
        {
            [UseVertexColor] = new[] { "_USE_VERTEX_COLOR", "_USEVERTEXCOLOR", "_VERTEX_COLORS" },
            [UseWear] = new[] { "_USE_WEAR", "_USEWEAR", "_WEAR" },
            [UseSway] = new[] { "_USE_SWAY", "_USESWAY", "_SWAY" },
            [AlphaClip] = new[] { AlphaTestKeyword, "_ALPHA_CLIP", "_ALPHACLIP" },
        };

        // The ground shader's own names (this batch owns that shader, so these can't drift).
        // QB-1: six layers (layers 4 and 5, leaf litter and bare stone, are mixed in on the painted ground only).
        public static readonly string[] LayerMap = { "_BaseMap", "_Layer1Map", "_Layer2Map", "_Layer3Map", "_Layer4Map", "_Layer5Map" };
        public static readonly string[] LayerNormal = { "_BumpMap", "_Layer1Normal", "_Layer2Normal", "_Layer3Normal", "_Layer4Normal", "_Layer5Normal" };
        public static readonly string[] LayerMask = { "_MetallicGlossMap", "_Layer1Mask", "_Layer2Mask", "_Layer3Mask", "_Layer4Mask", "_Layer5Mask" };
        public static readonly string[] LayerTiling = { "_Tiling0", "_Tiling1", "_Tiling2", "_Tiling3", "_Tiling4", "_Tiling5" };
        public static readonly string[] LayerTint = { "_BaseColor", "_Layer1Tint", "_Layer2Tint", "_Layer3Tint", "_Layer4Tint", "_Layer5Tint" };
        public const string GroundSplatKeyword = "_GROUND_SPLAT";
        public const string GroundPatchKeyword = "_GROUND_PATCH";
        public const string GroundEdgeKeyword = "_GROUND_EDGE";
        public const string PatchAmount = "_PatchAmount";
        public const string PatchScale = "_PatchScale";
        public const string MacroStrength = "_MacroStrength";
        public const string MacroScale = "_MacroScale";
        public const string EdgeWidth = "_EdgeWidth";
        public const string SplatToggle = "_Splat";
        public const string PatchToggle = "_Patch";
        public const string EdgeToggle = "_Edge";
    }

    /// <summary>
    /// CC-0b: where the Blender 2 rebuilds live and how an old kit piece's name finds its new piece. Plain logic
    /// (no Unity calls), so the tests cover it on a computer that has none of the model files.
    /// </summary>
    public static class Blender2Names
    {
        /// <summary>The Y-1 root: FBX and PNG under it are git-ignored, .meta files and materials are committed.</summary>
        public const string AssetRoot = "Assets/_Project/Art/Generated/Blender";

        /// <summary>The shared library: 26 tileable materials and two trim sheets, one Unity material per slot name.</summary>
        public const string LibraryFolder = AssetRoot + "/b2-materials";

        public const string ScriptRoot = "Tools/Blender/Blender2";
        public const string LibraryJson = ScriptRoot + "/materials/library.json";
        public const string TrimsJson = ScriptRoot + "/materials/trims.json";

        /// <summary>New prefabs go beside the old ones, never over them: Prefabs/Blender2/&lt;Set&gt;/&lt;piece&gt;.prefab.</summary>
        public const string PrefabFolder = "Assets/_Project/Art/Generated/Prefabs/Blender2";

        public const string Figures = "Figures";
        public const string Nature = "Nature";

        /// <summary>The sets of docs/systems/blender-2.md. Keep in step with SETS in Tools/Blender/import_blender2.js.</summary>
        public static readonly string[] Sets = { "Town", "Boomtown", "Market", "Elder", "Nature", "Dressing", "Life", "Story", "Props", "Mine", Figures };

        /// <summary>
        /// Old pieces that were not rebuilt under their own name. The three Story market stalls were the Market set's
        /// stalls under story names (Story/NOTES.md): 3.10 x 1.85-1.92 m against 2.70 x 1.59 m.
        /// </summary>
        public static readonly Dictionary<string, string> Renamed = new Dictionary<string, string>
        {
            ["market_stall_cloth"] = "stall_cloth",
            ["market_stall_produce"] = "stall_produce",
            ["market_stall_tools"] = "stall_tools",
        };

        /// <summary>
        /// New pieces that are another state of an old piece: their prefab takes that piece's colliders, so swapping
        /// one for the other in a scene changes nothing about where anyone can walk.
        /// </summary>
        public static readonly Dictionary<string, string> CollidesLike = new Dictionary<string, string>
        {
            ["ward_stone_hero_mended"] = "ward_stone_hero",
            ["ward_stone_mended"] = "ward_stone_whole",
            ["evidence_chest_open"] = "strongbox",
        };

        public static string SetFolder(string set) => AssetRoot + "/b2-" + set.ToLowerInvariant();

        public static string ModelFolder(string set) => SetFolder(set) + "/Models";

        public static string TextureFolder(string set) => SetFolder(set) + "/Textures";

        /// <summary>
        /// Where the importer writes materials: outside Art/Generated/Blender (a Y-1 test holds every material under
        /// that root to the old painted shader), beside the kit's other generated materials.
        /// </summary>
        public const string MaterialRoot = "Assets/_Project/Art/Generated/Materials/Blender2";

        /// <summary>The shared library materials (one per slot name).</summary>
        public const string LibraryMaterialFolder = MaterialRoot + "/Library";

        /// <summary>The ground and floor materials (Blender2Ground).</summary>
        public const string GroundMaterialFolder = MaterialRoot + "/Ground";

        public static string MaterialFolder(string set) => MaterialRoot + "/" + set;

        public static string ModelPath(string set, string piece) => $"{ModelFolder(set)}/{piece}.fbx";

        public static string PrefabPath(string set, string piece) => $"{PrefabFolder}/{set}/{piece}.prefab";

        /// <summary>The name the rebuilt piece goes by (its own, unless the old piece was folded into another).</summary>
        public static string NewName(string oldName) => Renamed.TryGetValue(oldName, out var renamed) ? renamed : oldName;

        /// <summary>
        /// The set that holds the rebuilt piece on this computer, or null: then the old tracked piece is used (a fresh
        /// clone has only those). <paramref name="exists"/> is File.Exists outside tests.
        /// </summary>
        public static string SetOf(string oldName, Func<string, bool> exists)
        {
            var piece = NewName(oldName);
            return Sets.FirstOrDefault(set => exists(ModelPath(set, piece)));
        }

        public static string SetOf(string oldName) => SetOf(oldName, File.Exists);

        /// <summary>The rebuilt piece's FBX, or null when it isn't on this computer.</summary>
        public static string FindModel(string oldName, Func<string, bool> exists)
        {
            var set = SetOf(oldName, exists);
            return set == null ? null : ModelPath(set, NewName(oldName));
        }

        /// <summary>
        /// The prefab a scene builder should place: the new one when both it and its model are here, otherwise null
        /// (use the old prefab). A committed new prefab without its git-ignored model would show nothing.
        /// </summary>
        public static string FindPrefab(string oldName, Func<string, bool> exists)
        {
            var set = SetOf(oldName, exists);
            if (set == null)
            {
                return null;
            }

            var prefab = PrefabPath(set, NewName(oldName));
            return exists(prefab) ? prefab : null;
        }
    }
}
