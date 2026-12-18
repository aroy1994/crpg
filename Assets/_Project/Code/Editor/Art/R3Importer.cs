using System;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Editor.Dressing;
using UnityEditor;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// FF-18: sets up the r3 art pass (C:\Users\antho\CRPG-blender-out\r3, see Tools/Blender/r3/SUMMARY.md) after
    /// Tools/Blender/import_blender2.js has copied its props into b2-props and the 12 ground-cover FBX over the old ones.
    ///  - the ground-cover atlas (alpha-cut cards: mipmaps keep their coverage at the 0.5 cut, so far clumps don't thin)
    ///    and M_GroundCover pointed at it;
    ///  - the r3 props through the Blender 2 importer (materials and prefabs);
    ///  - the second material of the pieces with a lamp (lantern_post, lychgate): their horn panes, lit and dark
    ///    (<see cref="GlassLit"/>, <see cref="GlassDark"/>), which the game swaps.
    /// Report: Logs/r3-import.txt. Safe to run again.
    /// Batch mode: -executeMethod Crpg.Editor.R3Importer.ImportFromCommandLine
    /// </summary>
    public static class R3Importer
    {
        public const string GroundCoverTextures = GroundCoverPlacer.Folder + "/Textures";
        public const string GlassFolder = "Assets/_Project/Art/Generated/Materials/Blender2/Props";

        /// <summary>The pieces whose second slot is a lamp's panes.</summary>
        public static readonly string[] GlassPieces = { "lantern_post", "lychgate" };

        public static string GlassLit(string piece) => $"{GlassFolder}/{piece}_glass_lit.mat";

        public static string GlassDark(string piece) => $"{GlassFolder}/{piece}_glass_dark.mat";

        [MenuItem("CRPG/Art/Import r3 Pieces")]
        public static void Import()
        {
            var report = new StringBuilder();
            report.AppendLine($"FF-18 r3 import {DateTime.Now:yyyy-MM-dd HH:mm}");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            GroundCover(report);
            Blender2Importer.Import();
            report.AppendLine("Blender 2 importer: see Logs/blender2-import.txt");
            foreach (var piece in GlassPieces)
            {
                Glass(piece, report);
            }

            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Logs");
            File.WriteAllText(Path.Combine("Logs", "r3-import.txt"), report.ToString());
            Debug.Log(report.ToString());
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

        private static void GroundCover(StringBuilder report)
        {
            Texture(GroundCoverTextures + "/T_ground_cover_BaseColor.png", true, false, report);
            Texture(GroundCoverTextures + "/T_ground_cover_Normal.png", false, true, report);
            Texture(GroundCoverTextures + "/T_ground_cover_Mask.png", false, false, report);
            foreach (var name in GroundCoverPlacer.KindNames)
            {
                if (AssetImporter.GetAtPath($"{GroundCoverPlacer.Folder}/{name}.fbx") is ModelImporter model)
                {
                    // The cards' normals are bent up and out of the clump in Blender: keep them.
                    if (model.importNormals != ModelImporterNormals.Import)
                    {
                        model.importNormals = ModelImporterNormals.Import;
                        model.SaveAndReimport();
                    }

                    var mesh = AssetDatabase.LoadAllAssetsAtPath(model.assetPath).OfType<Mesh>().FirstOrDefault();
                    report.AppendLine($"{name}: {(mesh == null ? "no mesh" : $"{mesh.triangles.Length / 3} tris, {mesh.bounds.size.x:0.00} x {mesh.bounds.size.y:0.00} x {mesh.bounds.size.z:0.00}, uv {mesh.uv.Length > 0}, colours {mesh.colors.Length > 0}")}");
                }
                else
                {
                    report.AppendLine($"!! no {name}.fbx");
                }
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(GroundCoverPlacer.MaterialPath);
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(GroundCoverTextures + "/T_ground_cover_BaseColor.png");
            if (material == null || atlas == null)
            {
                report.AppendLine("!! M_GroundCover or the atlas is missing");
                return;
            }

            material.SetTexture("_BaseMap", atlas);
            material.SetFloat("_Cutoff", 0.5f);
            material.SetColor("_BaseColor", Color.white);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            report.AppendLine("M_GroundCover: atlas set, cut 0.5");
        }

        private static void Texture(string path, bool colour, bool normal, StringBuilder report)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                report.AppendLine($"!! no {path}");
                return;
            }

            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = colour;
            importer.alphaSource = colour ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.mipmapEnabled = true;
            importer.mipMapsPreserveCoverage = colour;
            importer.alphaTestReferenceValue = 0.5f;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
            report.AppendLine($"{Path.GetFileName(path)}: {(colour ? "sRGB, coverage kept at 0.5" : normal ? "normal map" : "linear")}");
        }

        /// <summary>The panes of a piece's lamp: lit (its emission map, warm) and dark (no glow, base colour dimmed).</summary>
        private static void Glass(string piece, StringBuilder report)
        {
            var fbx = $"Assets/_Project/Art/Generated/Blender/b2-props/Models/{piece}.fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var renderer = prefab != null ? prefab.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.sharedMaterials.Length > 1) : null;
            var body = renderer != null ? renderer.sharedMaterials[0] : null;
            if (body == null)
            {
                report.AppendLine($"!! {piece}: no second slot found");
                return;
            }

            var lit = Copy(body, GlassLit(piece));
            var emission = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Generated/Blender/b2-props/Textures/T_{piece}_Emission.png");
            if (emission != null)
            {
                lit.SetTexture("_EmissionMap", emission);
                lit.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.4f) * 2.2f);
                lit.EnableKeyword("_EMISSION");
                lit.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (lit.HasProperty("_UseEmission"))
                {
                    lit.SetFloat("_UseEmission", 1f);
                }
            }

            var dark = Copy(body, GlassDark(piece));
            dark.SetColor("_EmissionColor", Color.black);
            dark.DisableKeyword("_EMISSION");
            dark.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            if (dark.HasProperty("_UseEmission"))
            {
                dark.SetFloat("_UseEmission", 0f);
            }

            if (dark.HasProperty("_BaseColor"))
            {
                dark.SetColor("_BaseColor", dark.GetColor("_BaseColor") * 0.6f);
            }

            // The FBX's own second slot shows the panes lit, as most lamps are at night; the game swaps to dark.
            if (AssetImporter.GetAtPath(fbx) is ModelImporter importer)
            {
                // The lychgate's panes are two slots (lychgate_Glass and lychgate_Glass.001): every one gets the panes.
                var sources = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Material>().Select(m => m.name)
                    .Concat(importer.GetExternalObjectMap().Keys.Where(k => k.type == typeof(Material)).Select(k => k.name))
                    .Where(n => n.IndexOf("_Glass", StringComparison.OrdinalIgnoreCase) >= 0).Distinct().ToList();
                foreach (var source in sources)
                {
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), source), lit);
                }

                if (sources.Count > 0)
                {
                    importer.SaveAndReimport();
                }
            }

            report.AppendLine($"{piece}: glass lit and dark ({(emission != null ? "emission map" : "no emission map")})");
        }

        private static Material Copy(Material from, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(from);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.CopyPropertiesFromMaterial(from);
                material.shader = from.shader;
            }

            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
