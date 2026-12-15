using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Crpg.Editor
{
    /// <summary>
    /// CC-0b (Batch 11): turns the Blender 2 rebuilds that Tools/Blender/import_blender2.sh copied into
    /// Art/Generated/Blender/b2-&lt;set&gt;/ into Unity materials and kit prefabs.
    ///  - one shared material per library slot name (plaster_clean, trim_timber, elder_stone...) in
    ///    Art/Generated/Materials/Blender2/Library, tiled 1 / tile size because the pieces' UVs are in metres;
    ///  - one per detail atlas and per glow or frost part, and one per baked prop, in Materials/Blender2/&lt;Set&gt;;
    ///  - every FBX's slots pointed at them;
    ///  - a prefab per piece beside the old kit's (Prefabs/Blender2/&lt;Set&gt;/), with the old piece's colliders, which
    ///    KitLibrary.Find() then prefers;
    ///  - the ground materials (Blender2Ground);
    ///  - Logs/blender2-import.txt: per set what was found, replaced and missing, and any size that differs from the
    ///    old piece by more than 5 %.
    /// It takes whatever sets are on this computer and is safe to run again. Nothing under the old tracked folders
    /// (Art/Generated/Town, Boomtown...) is touched.
    /// Batch mode: -executeMethod Crpg.Editor.Blender2Importer.ImportFromCommandLine
    /// </summary>
    public static class Blender2Importer
    {
        public const string ReportPath = "Logs/blender2-import.txt";

        /// <summary>A new piece may differ from the old one by this much on an axis before the report flags it.</summary>
        public const float SizeTolerance = 0.05f;

        /// <summary>Pieces this tall get a Fadeable (KitLibrary), so their materials must be on the shader that fades.</summary>
        private const float FadeHeight = 1.8f;

        private static readonly string[] Maps = { "BaseColor", "Normal", "Mask", "Emission" };

        public sealed class Piece
        {
            public string Set;
            public string Name;
            public string Fbx;
            public Vector3 Size;
            public Vector3 Min;
            public Vector3 Center;
            public int Triangles;
            public int Lod1Triangles;
            public bool HasOld;
            public Vector3 OldSize;
            public bool Replaced;
            public List<string> Slots = new List<string>();
            public List<string> Problems = new List<string>();
        }

        [MenuItem("CRPG/Art/Import Blender 2 Rebuilds")]
        public static void Import()
        {
            // The copy step may have just run: let Unity import the new files (the postprocessor below sets them up).
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var library = Blender2Library.Load();
            var notes = new List<string>();
            if (library.Count == 0)
            {
                notes.Add($"No {Blender2Names.LibraryJson}: run Tools/Blender/import_blender2.sh first. Library slots can't be made.");
            }

            var textures = IndexTextures();
            var pieces = FindPieces();
            var slots = SlotsInUse(pieces);
            var materials = new Dictionary<string, Material>(StringComparer.Ordinal);
            var looks = new Dictionary<string, Blender2Slot>(StringComparer.Ordinal);
            foreach (var piece in pieces)
            {
                Remap(piece, library, textures, slots, materials, looks);
            }

            AssetDatabase.SaveAssets();
            foreach (var piece in pieces)
            {
                Measure(piece);
            }

            // The old kit's prefabs must exist for the new ones to copy their colliders from.
            KitLibrary.Build();
            foreach (var piece in pieces)
            {
                CompareWithOld(piece);
            }

            var ground = Blender2Ground.BuildMaterials(notes);
            AssetDatabase.SaveAssets();
            WriteReport(pieces, looks, library, textures, ground, notes);
        }

        public static void ImportFromCommandLine()
        {
            try
            {
                Import();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Whether the importer has pointed this FBX's slots at its materials (a prefab made before that would be blank).</summary>
        public static bool IsRemapped(string fbx)
        {
            return AssetImporter.GetAtPath(fbx) is ModelImporter importer && importer.GetExternalObjectMap().Keys.Any(k => k.type == typeof(Material));
        }

        // ---- What is on this computer ----

        /// <summary>Texture base name ("cobbles", "town_detail", "cart") to the set folder that holds it and the maps it has.</summary>
        private static Dictionary<string, (string set, HashSet<string> maps)> IndexTextures()
        {
            var index = new Dictionary<string, (string, HashSet<string>)>(StringComparer.Ordinal);
            foreach (var set in new[] { "materials" }.Concat(Blender2Names.Sets))
            {
                var folder = TextureFolder(set);
                if (!Directory.Exists(folder))
                {
                    continue;
                }

                foreach (var file in Directory.GetFiles(folder, "T_*.png"))
                {
                    var name = Path.GetFileNameWithoutExtension(file).Substring(2);
                    var map = Maps.FirstOrDefault(m => name.EndsWith("_" + m, StringComparison.Ordinal));
                    if (map == null)
                    {
                        continue;
                    }

                    var baseName = name.Substring(0, name.Length - map.Length - 1);
                    if (!index.TryGetValue(baseName, out var entry))
                    {
                        index[baseName] = entry = (set, new HashSet<string>());
                    }

                    entry.Item2.Add(map);
                }
            }

            return index;
        }

        private static string TextureFolder(string set) => set == "materials" ? Blender2Names.LibraryFolder + "/Textures" : Blender2Names.TextureFolder(set);

        private static string MaterialFolder(string set) => set == "materials" ? Blender2Names.LibraryMaterialFolder : Blender2Names.MaterialFolder(set);

        private static List<Piece> FindPieces()
        {
            var pieces = new List<Piece>();
            foreach (var set in Blender2Names.Sets)
            {
                var folder = Blender2Names.ModelFolder(set);
                if (!Directory.Exists(folder))
                {
                    continue;
                }

                foreach (var fbx in Directory.GetFiles(folder, "*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal))
                {
                    pieces.Add(new Piece { Set = set, Name = Path.GetFileNameWithoutExtension(fbx), Fbx = fbx });
                }
            }

            return pieces;
        }

        private sealed class SlotUse
        {
            public bool WithColours;
            public bool WithoutColours;
            public bool Tall;
        }

        /// <summary>
        /// Every slot name in every FBX (cleaned of Blender's "M_"), with whether the meshes that use it carry a colour
        /// layer and whether any of them is on a piece tall enough to fade.
        /// </summary>
        private static Dictionary<string, SlotUse> SlotsInUse(List<Piece> pieces)
        {
            var uses = new Dictionary<string, SlotUse>(StringComparer.Ordinal);
            foreach (var piece in pieces)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(piece.Fbx);
                if (model == null)
                {
                    piece.Problems.Add("the FBX didn't import");
                    continue;
                }

                var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
                var tall = renderers.Length > 0 && renderers.Max(r => r.bounds.max.y) >= FadeHeight;
                foreach (var renderer in renderers)
                {
                    var mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
                    var coloured = mesh != null && mesh.HasVertexAttribute(VertexAttribute.Color);
                    foreach (var material in renderer.sharedMaterials.Where(m => m != null))
                    {
                        var name = Blender2Slots.Clean(material.name);
                        if (!uses.TryGetValue(name, out var use))
                        {
                            uses[name] = use = new SlotUse();
                        }

                        use.WithColours |= coloured;
                        use.WithoutColours |= !coloured;
                        use.Tall |= tall;
                        if (!piece.Slots.Contains(name))
                        {
                            piece.Slots.Add(name);
                        }
                    }
                }
            }

            return uses;
        }

        // ---- Materials ----

        private static void Remap(Piece piece, Blender2Library library, Dictionary<string, (string set, HashSet<string> maps)> textures,
            Dictionary<string, SlotUse> uses, Dictionary<string, Material> materials, Dictionary<string, Blender2Slot> looks)
        {
            if (!(AssetImporter.GetAtPath(piece.Fbx) is ModelImporter importer))
            {
                return;
            }

            // The FBX's own slot names: its embedded materials on a first run, the remapped names after that.
            var existing = importer.GetExternalObjectMap();
            var sourceNames = AssetDatabase.LoadAllAssetsAtPath(piece.Fbx).OfType<Material>().Select(m => m.name)
                .Concat(existing.Keys.Where(k => k.type == typeof(Material)).Select(k => k.name)).Distinct().ToList();
            var changed = false;
            foreach (var source in sourceNames)
            {
                var name = Blender2Slots.Clean(source);
                if (!materials.TryGetValue(name, out var material))
                {
                    uses.TryGetValue(name, out var use);
                    var look = Blender2Slots.Resolve(source, piece.Set, library,
                        b => textures.TryGetValue(b, out var t) && t.maps.Contains("BaseColor") ? t.set : null,
                        b => textures.TryGetValue(b, out var t) && t.maps.Contains("Emission"),
                        uses.Keys, use != null && use.WithColours);
                    looks[name] = look;
                    if (look.Kind == Blender2SlotKind.Unknown)
                    {
                        materials[name] = null;
                    }
                    else
                    {
                        if (use != null && use.WithColours && use.WithoutColours && look.Colours != Blender2ColourLayer.None)
                        {
                            piece.Problems.Add($"slot {name} is on meshes with and without a colour layer: the ones without will read as fully worn");
                        }

                        materials[name] = material = MakeMaterial(look, textures[look.TextureBase].maps, use != null && use.Tall);
                    }
                }

                if (material == null)
                {
                    piece.Problems.Add($"no maps for slot {name}");
                    continue;
                }

                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), source);
                if (!existing.TryGetValue(id, out var mapped) || mapped != material)
                {
                    importer.AddRemap(id, material);
                    changed = true;
                }
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        /// <summary>
        /// The lit shader for a slot. Batch 11's own lit shader where the slot needs what URP Lit can't do (the wear or
        /// sway colours, alpha-cut foliage, or fading on a tall piece); URP Lit otherwise, and whenever that shader
        /// isn't in the project.
        /// </summary>
        public static Shader ShaderFor(Blender2Slot look, bool tall)
        {
            var needsOurs = look.Colours != Blender2ColourLayer.None || look.AlphaClip || tall;
            var ours = needsOurs ? Shader.Find(Blender2Shaders.LitPainted) : null;
            return ours != null ? ours : Shader.Find(Blender2Shaders.UrpLit);
        }

        private static Material MakeMaterial(Blender2Slot look, HashSet<string> maps, bool tall)
        {
            var folder = MaterialFolder(look.TextureSet);
            KitLibrary.EnsureFolder(folder);
            var path = $"{folder}/{look.MaterialName}.mat";
            var shader = ShaderFor(look, tall);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = look.MaterialName };
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            Texture2D Map(string map) => maps.Contains(map)
                ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder(look.TextureSet)}/T_{look.TextureBase}_{map}.png")
                : null;
            Apply(material, look, Map("BaseColor"), Map("Normal"), Map("Mask"), look.Emission ? Map("Emission") : null);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Sets one lit material up from its maps: the same calls work for URP Lit and for Crpg/World/LitPainted.</summary>
        public static void Apply(Material material, Blender2Slot look, Texture colour, Texture normal, Texture mask, Texture emission)
        {
            SetTexture(material, Blender2Shaders.BaseMap, colour);
            SetColor(material, Blender2Shaders.BaseColor, Color.white);
            var tiling = new Vector2(look.Tiling, look.Tiling);
            foreach (var map in new[] { Blender2Shaders.BaseMap, Blender2Shaders.BumpMap, Blender2Shaders.MetallicGlossMap, Blender2Shaders.OcclusionMap, Blender2Shaders.EmissionMap })
            {
                if (material.HasProperty(map))
                {
                    material.SetTextureScale(map, tiling);
                }
            }

            SetTexture(material, Blender2Shaders.BumpMap, normal);
            SetKeyword(material, Blender2Shaders.NormalMapKeyword, normal != null);

            // The Mask's packing is URP Lit's own: metal in R and smoothness in A of the metallic map, occlusion in G.
            SetTexture(material, Blender2Shaders.MetallicGlossMap, mask);
            SetKeyword(material, Blender2Shaders.MetallicMapKeyword, mask != null);
            SetTexture(material, Blender2Shaders.OcclusionMap, mask);
            SetKeyword(material, Blender2Shaders.OcclusionMapKeyword, mask != null);
            // With the map these scale it; without it they are the values (matte, not metal: no plastic shine).
            SetFloat(material, Blender2Shaders.Smoothness, mask != null ? 1f : 0.15f);
            SetFloat(material, Blender2Shaders.Metallic, mask != null ? 1f : 0f);
            SetFloat(material, Blender2Shaders.OcclusionStrength, 1f);
            SetFloat(material, Blender2Shaders.SmoothnessTextureChannel, 0f);
            SetFloat(material, Blender2Shaders.WorkflowMode, 1f);

            SetTexture(material, Blender2Shaders.EmissionMap, emission);
            SetColor(material, Blender2Shaders.EmissionColor, emission != null ? Color.white * look.EmissionStrength : Color.black);
            SetKeyword(material, Blender2Shaders.EmissionKeyword, emission != null);
            // URP's material check turns _EMISSION off again on a material whose flag says "emissive is black".
            material.globalIlluminationFlags = emission != null ? MaterialGlobalIlluminationFlags.BakedEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;

            // Crpg/World/Lit's own switches (URP Lit has none of these properties, so the calls do nothing there).
            SetFloat(material, "_UseNormalMap", normal != null ? 1f : 0f);
            SetFloat(material, "_UseMaskMap", mask != null ? 1f : 0f);
            SetFloat(material, "_UseOcclusion", mask != null ? 1f : 0f);
            SetFloat(material, "_UseEmission", emission != null ? 1f : 0f);
            if (material.HasProperty("_VertexColorUse"))
            {
                // 0 none, 2 wear, 3 sway (1 is the old kit's tint, which rebuilt pieces don't carry).
                var use = look.Colours == Blender2ColourLayer.Wear ? 2 : look.Colours == Blender2ColourLayer.Sway ? 3 : 0;
                Art.ArtLookConverter.SetVertexColourUse(material, use);
            }

            SetToggle(material, Blender2Shaders.AlphaClip, look.AlphaClip);
            SetFloat(material, Blender2Shaders.Cutoff, 0.5f);
            SetFloat(material, Blender2Shaders.Cull, look.DoubleSided ? (float)CullMode.Off : (float)CullMode.Back);
            material.doubleSidedGI = look.DoubleSided;
            material.SetOverrideTag("RenderType", look.AlphaClip ? "TransparentCutout" : "Opaque");
            material.renderQueue = look.AlphaClip ? (int)RenderQueue.AlphaTest : (int)RenderQueue.Geometry;
        }

        private static void SetTexture(Material material, string property, Texture texture)
        {
            if (material.HasProperty(property))
            {
                material.SetTexture(property, texture);
            }
        }

        private static void SetColor(Material material, string property, Color color)
        {
            if (material.HasProperty(property))
            {
                material.SetColor(property, color);
            }
        }

        private static void SetFloat(Material material, string property, float value)
        {
            if (material.HasProperty(property))
            {
                material.SetFloat(property, value);
            }
        }

        private static void SetKeyword(Material material, string keyword, bool on)
        {
            if (on)
            {
                material.EnableKeyword(keyword);
            }
            else
            {
                material.DisableKeyword(keyword);
            }
        }

        /// <summary>A float toggle, and the keyword spellings it may go by in the lit shader.</summary>
        private static void SetToggle(Material material, string property, bool on)
        {
            SetFloat(material, property, on ? 1f : 0f);
            if (Blender2Shaders.ToggleKeywords.TryGetValue(property, out var keywords))
            {
                foreach (var keyword in keywords)
                {
                    SetKeyword(material, keyword, on);
                }
            }
        }

        // ---- Sizes ----

        private static void Measure(Piece piece)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(piece.Fbx);
            if (model == null)
            {
                return;
            }

            var group = model.GetComponentInChildren<LODGroup>();
            var lod0 = Lod0Of(model);
            if (lod0.Length == 0)
            {
                piece.Problems.Add("no meshes");
                return;
            }

            var bounds = lod0[0].bounds;
            foreach (var renderer in lod0.Skip(1))
            {
                bounds.Encapsulate(renderer.bounds);
            }

            piece.Size = bounds.size;
            piece.Min = bounds.min;
            piece.Center = bounds.center;
            piece.Triangles = Triangles(lod0);
            if (group != null && group.lodCount > 1)
            {
                piece.Lod1Triangles = Triangles(group.GetLODs()[1].renderers);
            }
            else if (piece.Triangles > 2000)
            {
                piece.Problems.Add("over 2,000 triangles and no LOD1");
            }

            if (lod0.Any(r => r.sharedMaterials.Any(m => m == null)))
            {
                piece.Problems.Add("a slot has no material");
            }
        }

        private static Renderer[] Lod0Of(GameObject root)
        {
            var group = root.GetComponentInChildren<LODGroup>();
            return group != null && group.lodCount > 0 ? group.GetLODs()[0].renderers.Where(r => r != null).ToArray() : root.GetComponentsInChildren<Renderer>();
        }

        private static int Triangles(IEnumerable<Renderer> renderers)
        {
            // GetIndexCount works on meshes that aren't readable (mesh.triangles does not).
            return renderers.Select(r => r.GetComponent<MeshFilter>()).Where(f => f != null && f.sharedMesh != null)
                .Sum(f => Enumerable.Range(0, f.sharedMesh.subMeshCount).Sum(i => (int)f.sharedMesh.GetIndexCount(i)) / 3);
        }

        /// <summary>The new prefab against the old kit's prefab of the same name: same bounds within 5 % on each axis?</summary>
        private static void CompareWithOld(Piece piece)
        {
            if (piece.Set == Blender2Names.Figures)
            {
                // Figures have no kit prefab: compare the models (the greybox builder puts them on combatants itself).
                var oldModel = AssetDatabase.LoadAssetAtPath<GameObject>($"{GreyboxBuilder.FigureFolder}/{piece.Name}.fbx");
                piece.HasOld = oldModel != null;
                piece.Replaced = piece.HasOld && piece.Problems.Count == 0;
                if (oldModel != null)
                {
                    Compare(piece, KitLibrary.BoundsOf(oldModel), piece.Size);
                }

                return;
            }

            var newPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Blender2Names.PrefabPath(piece.Set, piece.Name));
            if (newPrefab == null)
            {
                piece.Problems.Add("no prefab was made");
                return;
            }

            var oldPrefab = KitLibrary.FindOld(piece.Name);
            piece.HasOld = oldPrefab != null;
            piece.Replaced = oldPrefab != null;
            if (oldPrefab != null)
            {
                var lod0 = Lod0Of(newPrefab);
                var bounds = lod0[0].bounds;
                foreach (var renderer in lod0.Skip(1))
                {
                    bounds.Encapsulate(renderer.bounds);
                }

                var old = KitLibrary.BoundsOf(oldPrefab);
                Compare(piece, old, bounds.size);
                if ((bounds.center - old.center).magnitude > 0.05f * Mathf.Max(1f, old.size.magnitude))
                {
                    piece.Problems.Add($"centre moved {bounds.center - old.center} m against the old piece");
                }
            }
        }

        private static void Compare(Piece piece, Bounds old, Vector3 size)
        {
            piece.OldSize = old.size;
            for (var axis = 0; axis < 3; axis++)
            {
                var was = old.size[axis];
                // A sheet of paper a few millimetres thick may double without anyone seeing it.
                if (was > 0.05f && Mathf.Abs(size[axis] - was) / was > SizeTolerance)
                {
                    piece.Problems.Add($"{"xyz"[axis]} is {size[axis]:0.00} m, the old piece {was:0.00} m ({(size[axis] - was) / was:+0%;-0%})");
                }
            }
        }

        // ---- Report ----

        private static void WriteReport(List<Piece> pieces, Dictionary<string, Blender2Slot> looks, Blender2Library library,
            Dictionary<string, (string set, HashSet<string> maps)> textures, List<string> ground, List<string> notes)
        {
            var text = new StringBuilder();
            text.AppendLine("Blender 2 import (CRPG > Art > Import Blender 2 Rebuilds), " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            var litPainted = Shader.Find(Blender2Shaders.LitPainted) != null;
            text.AppendLine($"Lit shader {Blender2Shaders.LitPainted}: {(litPainted ? "found" : "NOT FOUND: every material is on " + Blender2Shaders.UrpLit + " (no wear, no sway, no wall fading on the new pieces)")}");
            text.AppendLine($"Ground shader {Blender2Shaders.Ground}: {(Shader.Find(Blender2Shaders.Ground) != null ? "found" : "NOT FOUND")}");
            text.AppendLine($"Pieces: {pieces.Count} in {pieces.Select(p => p.Set).Distinct().Count()} sets, {pieces.Count(p => p.Replaced)} replace an old piece, {pieces.Count(p => !p.HasOld)} are new, {pieces.Sum(p => p.Triangles):N0} triangles at full detail.");
            text.AppendLine($"Materials: {looks.Values.Count(l => l.Kind == Blender2SlotKind.Library)} library, {looks.Values.Count(l => l.Kind == Blender2SlotKind.Atlas)} atlas, {looks.Values.Count(l => l.Kind == Blender2SlotKind.Piece)} per piece, {looks.Values.Count(l => l.Emission)} with emission.");
            foreach (var note in notes)
            {
                text.AppendLine("NOTE: " + note);
            }

            text.AppendLine();
            foreach (var set in Blender2Names.Sets)
            {
                var mine = pieces.Where(p => p.Set == set).ToList();
                text.AppendLine($"== {set} ==");
                if (mine.Count == 0)
                {
                    text.AppendLine("  not on this computer (no FBX in " + Blender2Names.ModelFolder(set) + ")");
                    text.AppendLine();
                    continue;
                }

                var oldNames = OldPieces(set);
                var missing = oldNames.Where(o => mine.All(p => p.Name != Blender2Names.NewName(o)) && Blender2Names.SetOf(o) == null).ToList();
                text.AppendLine($"  found {mine.Count}, replaced {mine.Count(p => p.Replaced)}, new {mine.Count(p => !p.HasOld)}, old pieces with no rebuild {missing.Count}{(missing.Count > 0 ? ": " + string.Join(", ", missing) : string.Empty)}");
                foreach (var renamed in oldNames.Where(o => Blender2Names.NewName(o) != o))
                {
                    text.AppendLine($"  {renamed} -> {Blender2Names.NewName(renamed)} ({Blender2Names.SetOf(renamed) ?? "not here"})");
                }

                foreach (var p in mine)
                {
                    var lod = p.Lod1Triangles > 0 ? $"{p.Triangles:N0} / {p.Lod1Triangles:N0}" : $"{p.Triangles:N0}";
                    var old = p.HasOld ? $"old {p.OldSize.x:0.00} x {p.OldSize.y:0.00} x {p.OldSize.z:0.00}" : "new piece";
                    text.AppendLine($"  {p.Name,-28} {p.Size.x:0.00} x {p.Size.y:0.00} x {p.Size.z:0.00} m  ({old})  tris {lod}  slots {string.Join(", ", p.Slots)}");
                    foreach (var problem in p.Problems)
                    {
                        text.AppendLine($"      ! {problem}");
                    }
                }

                text.AppendLine();
            }

            text.AppendLine("== Materials ==");
            foreach (var look in looks.Values.OrderBy(l => l.Kind).ThenBy(l => l.MaterialName, StringComparer.Ordinal))
            {
                var flags = new List<string>();
                if (look.Colours != Blender2ColourLayer.None)
                {
                    flags.Add(look.Colours.ToString().ToLowerInvariant());
                }

                if (look.AlphaClip)
                {
                    flags.Add("alpha clip, two-sided");
                }

                if (look.Emission)
                {
                    flags.Add($"emission x{look.EmissionStrength:0.0}");
                }

                var maps = look.TextureBase != null && textures.TryGetValue(look.TextureBase, out var t) ? string.Join("+", Maps.Where(t.maps.Contains)) : "NO MAPS";
                text.AppendLine($"  {look.Kind,-8} {look.MaterialName,-28} tiling {look.Tiling:0.###}  {maps}  {string.Join("; ", flags)}");
            }

            text.AppendLine();
            text.AppendLine("== Library slots nothing uses yet (ground and spare) ==");
            text.AppendLine("  " + string.Join(", ", library.Entries.Where(e => !looks.ContainsKey(e.Name)).Select(e => e.Name)));
            text.AppendLine();
            text.AppendLine("== Ground materials ==");
            foreach (var line in ground)
            {
                text.AppendLine("  " + line);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, text.ToString());
            Debug.Log($"Blender 2 import: {pieces.Count} pieces, {looks.Count} materials. Report: {ReportPath}");
        }

        /// <summary>The old kit's pieces of a category (the tracked FBX files in Art/Generated/&lt;Set&gt;/).</summary>
        private static List<string> OldPieces(string set)
        {
            var folder = $"{KitLibrary.GeneratedFolder}/{set}";
            return Directory.Exists(folder)
                ? Directory.GetFiles(folder, "*.fbx").Select(Path.GetFileNameWithoutExtension).OrderBy(n => n, StringComparer.Ordinal).ToList()
                : new List<string>();
        }
    }

    /// <summary>CC-0b: the Blender 2 pieces' kit prefabs (Prefabs/Blender2/&lt;Set&gt;/), built whenever the old kit's are.</summary>
    public static class Blender2Prefabs
    {
        /// <summary>
        /// A prefab for every Blender 2 piece whose model and materials are on this computer; none otherwise, so a
        /// fresh clone builds its scenes from the old kit as before. Figures have no prefab (as in the old kit).
        /// </summary>
        public static int Build()
        {
            var count = 0;
            var waiting = 0;
            foreach (var set in Blender2Names.Sets.Where(s => s != Blender2Names.Figures))
            {
                var folder = Blender2Names.ModelFolder(set);
                if (!Directory.Exists(folder))
                {
                    continue;
                }

                foreach (var fbx in Directory.GetFiles(folder, "*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal))
                {
                    var name = Path.GetFileNameWithoutExtension(fbx);
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(fbx) == null || !Blender2Importer.IsRemapped(fbx))
                    {
                        waiting++;
                        continue;
                    }

                    // A new piece that is another state of an old one (the mended stone, the opened chest) blocks as that one does.
                    var like = Blender2Names.CollidesLike.TryGetValue(name, out var other) ? other : name;
                    KitLibrary.MakePrefab(fbx, set, name, null, Blender2Names.PrefabPath(set, name), KitLibrary.FindOld(like));
                    count++;
                }
            }

            if (waiting > 0)
            {
                Debug.LogWarning($"{waiting} Blender 2 models have no materials yet (the old pieces are used for them): run CRPG > Art > Import Blender 2 Rebuilds.");
            }

            return count;
        }
    }

    /// <summary>
    /// CC-0b: import settings for the Blender 2 files (Art/Generated/Blender/b2-*). Runs after Y-1's
    /// BlenderModelsPostprocessor, which already covers that root (metres, no animation, imported normals, LOD
    /// distances), and sets the sizes a laptop can carry.
    /// </summary>
    public sealed class Blender2Postprocessor : AssetPostprocessor
    {
        private static Blender2Library _library;

        private bool Ours => assetPath.StartsWith(Blender2Names.AssetRoot + "/b2-", StringComparison.Ordinal);

        public override int GetPostprocessOrder() => 10;

        private void OnPreprocessTexture()
        {
            if (!Ours)
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            var name = Path.GetFileNameWithoutExtension(assetPath);
            var normal = name.EndsWith("_Normal", StringComparison.Ordinal);
            var mask = name.EndsWith("_Mask", StringComparison.Ordinal);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            // Mask is data (metal, occlusion, curvature, smoothness): linear. BaseColor and Emission are colours.
            importer.sRGBTexture = !normal && !mask;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.alphaIsTransparency = false;

            var inLibrary = assetPath.StartsWith(Blender2Names.LibraryFolder + "/", StringComparison.Ordinal);
            var foliage = name.StartsWith("T_" + Blender2Slots.Foliage + "_", StringComparison.Ordinal);
            if (inLibrary)
            {
                // The game camera looks down at about 50 degrees: the ground and roofs need the filtering.
                importer.anisoLevel = 4;
                _library ??= Blender2Library.Load();
                var entry = _library.Entries.FirstOrDefault(e => name.StartsWith("T_" + e.Name + "_", StringComparison.Ordinal)
                    && name.Length - e.Name.Length - 3 <= "BaseColor".Length);
                importer.maxTextureSize = entry?.ImportSize ?? 1024;
            }
            else
            {
                // Props are baked at 256 to 1K (a few at 2K): 1K is plenty at the game camera's distance. The leaf atlas
                // keeps its 2K: sixteen cells share it.
                importer.maxTextureSize = foliage ? 2048 : 1024;
            }

            if (foliage && name.EndsWith("_BaseColor", StringComparison.Ordinal))
            {
                // Alpha-cut leaves thin out in the distance unless the mips keep the cut-off's coverage.
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.mipMapsPreserveCoverage = true;
                importer.alphaTestReferenceValue = 0.5f;
            }
        }

        private void OnPreprocessModel()
        {
            if (!Ours)
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = false; // as the old kit: scenes turn the pieces the same way
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            // The foliage cards carry bent normals, and hard edges are split in the file: keep them.
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = false;
            importer.addCollider = false;
            importer.generateSecondaryUV = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            // The wear and sway layers are the mesh's vertex colours: Unity imports them as they are (linear).
        }
    }
}
