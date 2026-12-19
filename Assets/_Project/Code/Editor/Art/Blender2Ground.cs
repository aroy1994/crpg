using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// CC-1.3 (Batch 11): the ground and floor materials made from the Blender 2 library, on Crpg/World/Ground (textures
    /// laid in world metres, layers mixed so the tiling doesn't show).
    ///  - "Town Ground": grass, packed mud, wet mud and gravel mixed by the painted ground's vertex colours;
    ///  - one material per entry of <see cref="Blender2Surfaces"/> (mine floors, the chapel, the Elder floor, cobbles).
    /// The importer makes them; the scene builders ask for them by name and get null wherever the library's maps aren't
    /// on the computer (a fresh clone), so they fall back to the old flat materials.
    /// </summary>
    public static class Blender2Ground
    {
        public const string MaterialFolder = Blender2Names.GroundMaterialFolder;

        private static readonly string[] MapSuffix = { "BaseColor", "Normal", "Mask" };

        private static Blender2Library _library;

        /// <summary>CC-1.3 can be switched off with the old kit (<c>-oldKit</c>): the scenes then build as before Batch 11.</summary>
        private static bool Wanted => KitLibrary.UseBlender2;

        /// <summary>
        /// The town ground (four layers it can't do without, QB-1's leaf litter and bare rock on top, each borrowing a
        /// stand-in's maps where its own aren't here), or null when it can't be made here.
        /// </summary>
        public static Material TownGround() => Load(Blender2Surfaces.TownGround, Blender2GroundMix.Layers);

        /// <summary>QB-1: the six library slots the town ground is built from (an extra layer's stand-in when its maps are missing).</summary>
        public static string[] TownGroundSlots()
        {
            var slots = Blender2GroundMix.AllLayers;
            for (var i = 0; i < Blender2GroundMix.ExtraLayers.Length; i++)
            {
                var at = Blender2GroundMix.Layers.Length + i;
                if (!File.Exists(MapPath(slots[at], MapSuffix[0])))
                {
                    slots[at] = Blender2GroundMix.ExtraFallbacks[i];
                }
            }

            return slots;
        }

        /// <summary>The library surface standing in for a greybox material ("Mine Floor"), or null (no such surface, or no maps here).</summary>
        public static Material Surface(string name)
        {
            var surface = Blender2Surfaces.Find(name);
            return surface == null ? null : Load(name, Slots(surface));
        }

        /// <summary>Each town-ground layer's average colour (sRGB) from the library table (all six), for the tint; null without the table.</summary>
        public static float[][] LayerMeans()
        {
            _library ??= Blender2Library.Load();
            var entries = TownGroundSlots().Select(_library.Get).ToArray();
            return entries.Any(e => e == null) ? null : entries.Select(e => new[] { e.MeanRed, e.MeanGreen, e.MeanBlue }).ToArray();
        }

        /// <summary>Makes (or updates) every ground material whose maps are here. Returns one report line each.</summary>
        public static List<string> BuildMaterials(List<string> notes)
        {
            var lines = new List<string>();
            _library = Blender2Library.Load();
            var shader = Shader.Find(Blender2Shaders.Ground);
            if (shader == null)
            {
                notes.Add($"Shader {Blender2Shaders.Ground} not found: no ground materials made (the scenes keep the old ground).");
                return lines;
            }

            lines.Add(Build(shader, Blender2Surfaces.TownGround, TownGroundSlots(), splat: true, patch: 0f, edge: false, edgeWidth: 0.45f));
            foreach (var surface in Blender2Surfaces.All)
            {
                lines.Add(Build(shader, surface.Name, Slots(surface), splat: false, surface.Patch != null ? surface.PatchAmount : 0f, surface.RaggedEdge, surface.EdgeWidth));
            }

            return lines;
        }

        private static string[] Slots(Blender2Surface surface) => surface.Patch != null ? new[] { surface.Base, surface.Patch } : new[] { surface.Base };

        private static string MaterialPath(string name) => $"{MaterialFolder}/{name}.mat";

        private static string MapPath(string slot, string suffix) => $"{Blender2Names.LibraryFolder}/Textures/T_{slot}_{suffix}.png";

        /// <summary>The material, when it was built and every map of its layers is still on this computer.</summary>
        private static Material Load(string name, string[] slots)
        {
            if (!Wanted || !File.Exists(MaterialPath(name)) || slots.Any(s => !File.Exists(MapPath(s, MapSuffix[0]))))
            {
                return null;
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath(name));
            return material != null && material.shader != null && material.shader.name == Blender2Shaders.Ground ? material : null;
        }

        private static string Build(Shader shader, string name, string[] slots, bool splat, float patch, bool edge, float edgeWidth)
        {
            var missing = slots.Where(s => !File.Exists(MapPath(s, MapSuffix[0]))).ToList();
            if (missing.Count > 0)
            {
                return $"{name}: NOT MADE, no maps for {string.Join(", ", missing)}";
            }

            KitLibrary.EnsureFolder(MaterialFolder);
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath(name));
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, MaterialPath(name));
            }

            material.shader = shader;
            for (var i = 0; i < slots.Length; i++)
            {
                material.SetTexture(Blender2Shaders.LayerMap[i], AssetDatabase.LoadAssetAtPath<Texture2D>(MapPath(slots[i], "BaseColor")));
                material.SetTexture(Blender2Shaders.LayerNormal[i], AssetDatabase.LoadAssetAtPath<Texture2D>(MapPath(slots[i], "Normal")));
                material.SetTexture(Blender2Shaders.LayerMask[i], AssetDatabase.LoadAssetAtPath<Texture2D>(MapPath(slots[i], "Mask")));
                material.SetFloat(Blender2Shaders.LayerTiling[i], _library.TilingOf(slots[i]));
                material.SetColor(Blender2Shaders.LayerTint[i], Color.white);
            }

            Toggle(material, Blender2Shaders.SplatToggle, Blender2Shaders.GroundSplatKeyword, splat);
            Toggle(material, Blender2Shaders.PatchToggle, Blender2Shaders.GroundPatchKeyword, !splat && patch > 0f);
            Toggle(material, Blender2Shaders.EdgeToggle, Blender2Shaders.GroundEdgeKeyword, edge);
            material.SetFloat(Blender2Shaders.EdgeWidth, edgeWidth);
            material.SetFloat(Blender2Shaders.PatchAmount, patch);
            // CC-4: at the shader's default (0.12) the grass tile still showed as a faint grid from the game camera.
            material.SetFloat(Blender2Shaders.MacroStrength, 0.2f);
            EditorUtility.SetDirty(material);
            var tiles = string.Join(", ", slots.Select(s => $"{s} (1 tile = {1f / _library.TilingOf(s):0.#} m)"));
            return $"{name}: {tiles}{(splat ? "; mixed by the painted ground" : patch > 0f ? $"; second layer in patches over {patch:0%}" : string.Empty)}{(edge ? "; ragged edge" : string.Empty)}";
        }

        private static void Toggle(Material material, string property, string keyword, bool on)
        {
            material.SetFloat(property, on ? 1f : 0f);
            if (on)
            {
                material.EnableKeyword(keyword);
            }
            else
            {
                material.DisableKeyword(keyword);
            }
        }
    }
}
