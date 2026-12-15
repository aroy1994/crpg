using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Unity.Art;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Crpg.Editor.Art
{
    /// <summary>
    /// CC-1 (Batch 11): "Convert To URP Lit". Every one of our materials on the painted world shader becomes URP Lit
    /// (or Crpg/World/Lit where it needs vertex colours or the wall fade), every character material on MaskTint
    /// becomes Crpg/Art/FigureLit, and a copy of each as it was goes to the Legacy folder first (ArtLegacy).
    /// Pack files (anything outside Assets/_Project) are never changed, only listed.
    ///
    /// The scene builders call <see cref="Finish"/> and <see cref="FinishFigure"/> on each material they set up, so a
    /// rebuilt scene stays in the look that is live (Legacy/art-look.json).
    /// Batch mode: -executeMethod Crpg.Editor.Art.ArtLookConverter.ConvertFromCommandLine
    /// Report: Logs/art-convert-report.txt
    /// </summary>
    public static class ArtLookConverter
    {
        public const string ReportPath = "Logs/art-convert-report.txt";

        [MenuItem("CRPG/Art/Convert To URP Lit")]
        public static void ConvertMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var report = Convert();
            EditorUtility.DisplayDialog("Convert To URP Lit", report.Summary + "\n\nDetails: " + ReportPath, "OK");
        }

        /// <summary>Batch mode entry point. Exit code 1 only when the conversion could not run (a missing shader).</summary>
        public static void ConvertFromCommandLine() => RunAndExit(() =>
        {
            Convert();
            return true;
        });

        internal static void RunAndExit(Func<bool> action)
        {
            try
            {
                EditorApplication.Exit(action() ? 0 : 1);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        // ---- The report ----

        public sealed class Report
        {
            public readonly List<string> ToUrpLit = new List<string>();
            public readonly List<string> ToWorldLit = new List<string>();
            public readonly List<string> ToFigureLit = new List<string>();
            public readonly List<string> Promoted = new List<string>();
            public readonly List<string> Demoted = new List<string>();
            public readonly List<string> GlowKept = new List<string>();
            public readonly List<string> GlowDropped = new List<string>();
            public readonly List<string> Problems = new List<string>();
            public readonly SortedDictionary<string, int> LeftByShader = new SortedDictionary<string, int>(StringComparer.Ordinal);
            public int AlreadyNew;
            public int Copies;

            public int Changed => ToUrpLit.Count + ToWorldLit.Count + ToFigureLit.Count + Promoted.Count + Demoted.Count;

            public string Summary =>
                $"{ToUrpLit.Count} to URP Lit, {ToWorldLit.Count} to {ArtLookRules.WorldLitShader}, {ToFigureLit.Count} characters to {ArtLookRules.FigureLitShader}, " +
                $"{Promoted.Count} URP Lit given the wall fade, {Demoted.Count} moved back to plain URP Lit; {AlreadyNew} were already in the new look; " +
                $"{Copies} legacy copies made; glow kept on {GlowKept.Count}, dropped on {GlowDropped.Count}; {Problems.Count} problems.";
        }

        // ---- Everything ----

        /// <summary>Converts every material of ours and writes the report. Safe to run twice (the second run changes nothing).</summary>
        public static Report Convert()
        {
            RequireShaders();
            AssetDatabase.SaveAssets();
            var report = new Report();

            // Which materials are on a wall or roof that fades: those keep _Fade, so they go on Crpg/World/Lit.
            var scan = ArtLookScenes.Run(ArtLookScenes.AllProjectScenes());
            var fading = scan.FadingGuids();

            var paths = AssetDatabase.FindAssets("t:Material", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".mat", StringComparison.OrdinalIgnoreCase)).Distinct().OrderBy(p => p, StringComparer.Ordinal).ToList();
            var ours = paths.Where(ArtLookRules.MayChange).ToList();
            foreach (var path in ours)
            {
                ConvertAsset(path, fading, ArtLegacy.Map, report);
            }

            // From here on the builders build in the lit look, and know which world materials may stay on plain
            // URP Lit: the ones that came from the painted shader and ended there.
            var state = ArtLegacy.State;
            state.Look = ArtLookRules.LookState.Lit;
            state.Plain = ours.Where(p => ArtLegacy.Map.ForOriginal(p, AssetDatabase.AssetPathToGUID(p)) != null && ShaderNameAt(p) == ArtLookRules.UrpLitShader)
                .Select(AssetDatabase.AssetPathToGUID).OrderBy(g => g, StringComparer.Ordinal).ToList();
            ArtLegacy.SaveState();

            EnsureFigureRimSettings();
            ArtLegacy.SaveMap();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            WriteReport(report, scan, paths, fading.Count);
            Debug.Log("ART CONVERT: " + report.Summary + " Report: " + ReportPath);
            return report;
        }

        private static string ShaderNameAt(string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            return material != null && material.shader != null ? material.shader.name : null;
        }

        private static void RequireShaders()
        {
            foreach (var name in new[] { ArtLookRules.UrpLitShader, ArtLookRules.WorldLitShader, ArtLookRules.FigureLitShader })
            {
                var shader = Shader.Find(name);
                if (shader == null || ShaderUtil.ShaderHasError(shader))
                {
                    throw new InvalidOperationException($"The shader {name} is missing or does not compile: nothing was converted.");
                }
            }
        }

        /// <summary>
        /// Converts one material asset if it needs it, copying it to the legacy store first. Returns true when it
        /// changed. <paramref name="fading"/> holds the GUIDs of the materials found on a fading wall or roof;
        /// <paramref name="map"/> is the legacy map the copy is recorded in (the self-test passes its own).
        /// </summary>
        public static bool ConvertAsset(string path, HashSet<string> fading, ArtLookRules.LegacyMap map, Report report)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shaderName = material != null && material.shader != null ? material.shader.name : null;
            if (material == null || shaderName == null)
            {
                report.Problems.Add($"{path}: could not be loaded, or has no shader");
                return false;
            }

            var guid = AssetDatabase.AssetPathToGUID(path);
            switch (shaderName)
            {
                case ArtLookRules.PaintedShader:
                {
                    BackUp(path, map, report);
                    var plan = ApplyWorld(material, fading.Contains(guid));
                    (plan.Shader == ArtLookRules.UrpLitShader ? report.ToUrpLit : report.ToWorldLit).Add($"{path}  [{Describe(plan, fading.Contains(guid))}]");
                    NoteGlow(path, plan, report);
                    return true;
                }

                case ArtLookRules.MaskTintShader:
                    BackUp(path, map, report);
                    ApplyFigure(material);
                    report.ToFigureLit.Add($"{path}  [{(material.IsKeywordEnabled("_BASE_ONLY") ? "colour texture only" : "Polytope masks")}{(material.IsKeywordEnabled("_CLOTH_TINT") ? ", clothes tint kept" : string.Empty)}, metal guess {material.GetFloat("_MetalGuess"):0.##}]");
                    return true;

                case ArtLookRules.UrpLitShader when fading.Contains(guid):
                    // One of ours on a wall or roof that fades: URP Lit has no _Fade, so it could not turn see-through.
                    BackUp(path, map, report);
                    SwapWorldShader(material, ArtLookRules.WorldLitShader);
                    report.Promoted.Add(path);
                    return true;

                case ArtLookRules.WorldLitShader when !fading.Contains(guid) && !UsesVertexColours(material) && map.ForOriginal(path, guid) != null:
                    // One we converted earlier that no longer stands on a fading wall: plain URP Lit will do.
                    // (A material with no legacy copy was made new on this shader by someone, on purpose: left alone.)
                    SwapWorldShader(material, ArtLookRules.UrpLitShader);
                    report.Demoted.Add(path);
                    return true;

                default:
                    if (ArtLookRules.IsNewLook(shaderName))
                    {
                        report.AlreadyNew++;
                    }
                    else
                    {
                        report.LeftByShader[shaderName] = report.LeftByShader.TryGetValue(shaderName, out var n) ? n + 1 : 1;
                    }

                    return false;
            }
        }

        private static void BackUp(string path, ArtLookRules.LegacyMap map, Report report)
        {
            if (ArtLegacy.BackUpFile(path, map))
            {
                report.Copies++;
            }
        }

        private static string Describe(ArtLookRules.LitPlan plan, bool fading)
        {
            var parts = new List<string>();
            if (plan.VertexTint) parts.Add("vertex colours");
            if (fading && plan.Shader == ArtLookRules.WorldLitShader) parts.Add("wall fade");
            if (plan.NormalMap) parts.Add("normal");
            if (plan.MaskMap) parts.Add("mask");
            parts.Add($"smoothness {plan.Smoothness:0.##}");
            if (plan.EmissionNote != "none") parts.Add("glow " + plan.EmissionNote);
            return string.Join(", ", parts);
        }

        private static void NoteGlow(string path, ArtLookRules.LitPlan plan, Report report)
        {
            if (plan.EmissionNote.StartsWith("kept", StringComparison.Ordinal))
            {
                report.GlowKept.Add($"{path}  {plan.EmissionNote}");
            }
            else if (plan.EmissionNote.StartsWith("dropped", StringComparison.Ordinal))
            {
                report.GlowDropped.Add($"{path}  {plan.EmissionNote}");
            }
        }

        // ---- For the scene builders ----

        /// <summary>
        /// Call on a world material a builder has just set up in the painted way. While the lit look is live it is
        /// turned into its lit form on the spot (with a legacy copy of the painted form the first time); while the
        /// painted look is live nothing happens.
        /// </summary>
        public static void Finish(Material material)
        {
            if (material == null || !ArtLegacy.State.IsLit || material.shader == null || material.shader.name != ArtLookRules.PaintedShader)
            {
                return;
            }

            if (!ShadersReady())
            {
                return;
            }

            var path = AssetDatabase.GetAssetPath(material);
            var guid = string.IsNullOrEmpty(path) ? string.Empty : AssetDatabase.AssetPathToGUID(path);
            CopyOnce(material, path);
            ApplyWorld(material, ArtLegacy.State.NeedsFade(guid));
        }

        /// <summary>The same for a character material a builder has just set up on Crpg/Art/MaskTint.</summary>
        public static void FinishFigure(Material material)
        {
            if (material == null || !ArtLegacy.State.IsLit || material.shader == null || material.shader.name != ArtLookRules.MaskTintShader)
            {
                return;
            }

            if (!ShadersReady())
            {
                return;
            }

            CopyOnce(material, AssetDatabase.GetAssetPath(material));
            ApplyFigure(material);
        }

        private static bool _warnedAboutShaders;

        private static bool ShadersReady()
        {
            if (Shader.Find(ArtLookRules.WorldLitShader) != null && Shader.Find(ArtLookRules.FigureLitShader) != null && Shader.Find(ArtLookRules.UrpLitShader) != null)
            {
                return true;
            }

            if (!_warnedAboutShaders)
            {
                _warnedAboutShaders = true;
                Debug.LogError("ART LOOK: the lit shaders are missing, so materials are staying in the painted look.");
            }

            return false;
        }

        private static void CopyOnce(Material material, string path)
        {
            if (string.IsNullOrEmpty(path) || !ArtLookRules.MayChange(path) || ArtLegacy.HasCopy(path))
            {
                return;
            }

            // The painted form the builder has just set must be on disk before the file is copied.
            AssetDatabase.SaveAssetIfDirty(material);
            if (ArtLegacy.BackUpFile(path))
            {
                ArtLegacy.SaveMap();
            }
        }

        // ---- The world: Crpg/World/Painted to URP Lit or Crpg/World/Lit ----

        public static ArtLookRules.PaintedSource ReadPainted(Material material)
        {
            var glowMap = material.IsKeywordEnabled("_EMISSIONMAP") ? material.GetTexture("_EmissionMap") : null;
            return new ArtLookRules.PaintedSource
            {
                Name = material.name,
                VertexColors = material.IsKeywordEnabled("_VERTEX_COLORS"),
                HasNormalMap = material.IsKeywordEnabled("_NORMALMAP") && material.GetTexture("_BumpMap") != null,
                HasMaskMap = material.IsKeywordEnabled("_MASKMAP") && material.GetTexture("_MaskMap") != null,
                HasEmissionMap = glowMap != null,
                EmissionMapName = glowMap != null ? glowMap.name : string.Empty,
                Sheen = material.GetFloat("_Smoothness"),
                EmissionStrength = material.GetColor("_EmissionColor").maxColorComponent,
            };
        }

        /// <summary>Turns a material on the painted shader into its lit form, in place. Returns what it did.</summary>
        public static ArtLookRules.LitPlan ApplyWorld(Material material, bool usedByAFadingWall)
        {
            var source = ReadPainted(material);
            var plan = ArtLookRules.PlanWorld(source, usedByAFadingWall);
            var mask = plan.MaskMap ? material.GetTexture("_MaskMap") : null;
            var normal = plan.NormalMap ? material.GetTexture("_BumpMap") : null;
            var glowMap = source.HasEmissionMap ? material.GetTexture("_EmissionMap") : null;

            // _BaseMap (with its tiling), _BaseColor, _BumpMap, _EmissionColor and _EmissionMap have the same names on
            // all three shaders, so they carry over by themselves.
            material.shader = Shader.Find(plan.Shader);
            material.renderQueue = -1;
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 1f);
            Keyword(material, "_NORMALMAP", normal != null);

            // The Mask (R metal, G occlusion, A smoothness) is used as it is in both of URP Lit's slots.
            material.SetTexture("_MetallicGlossMap", mask);
            material.SetTexture("_OcclusionMap", mask);
            material.SetFloat("_Metallic", plan.Metallic);
            material.SetFloat("_Smoothness", plan.Smoothness);
            material.SetFloat("_OcclusionStrength", 1f);
            Keyword(material, "_METALLICSPECGLOSSMAP", mask != null);
            Keyword(material, "_OCCLUSIONMAP", mask != null);

            // A dropped glow keeps its colour and map on the material (switched off), so it is one tick to bring back.
            material.SetTexture("_EmissionMap", glowMap);
            Keyword(material, "_EMISSION", plan.Emission);
            material.globalIlluminationFlags = plan.Emission ? MaterialGlobalIlluminationFlags.BakedEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;

            if (plan.Shader == ArtLookRules.WorldLitShader)
            {
                SetVertexColourUse(material, plan.VertexTint ? 1 : 0);
                material.SetFloat("_Fade", 0f);
            }

            SyncShaderSettings(material);
            foreach (var old in new[] { "_VERTEX_COLORS", "_MASKMAP", "_EMISSIONMAP" })
            {
                material.DisableKeyword(old);
            }

            EditorUtility.SetDirty(material);
            return plan;
        }

        /// <summary>
        /// Moves a lit world material between URP Lit and Crpg/World/Lit. They share property names and keywords, so
        /// only the shader and each one's own switches change.
        /// </summary>
        public static void SwapWorldShader(Material material, string shaderName)
        {
            material.shader = Shader.Find(shaderName);
            material.renderQueue = -1;
            if (shaderName == ArtLookRules.WorldLitShader)
            {
                SetVertexColourUse(material, 0);
                material.SetFloat("_Fade", 0f);
            }

            SyncShaderSettings(material);
            EditorUtility.SetDirty(material);
        }

        /// <summary>The switches each shader keeps beside the shared keywords (opaque, back-face culled, metallic workflow).</summary>
        private static void SyncShaderSettings(Material material)
        {
            var clip = material.IsKeywordEnabled("_ALPHATEST_ON");
            if (material.shader.name == ArtLookRules.WorldLitShader)
            {
                material.SetFloat("_UseNormalMap", material.IsKeywordEnabled("_NORMALMAP") ? 1f : 0f);
                material.SetFloat("_UseMaskMap", material.IsKeywordEnabled("_METALLICSPECGLOSSMAP") ? 1f : 0f);
                material.SetFloat("_UseOcclusion", material.IsKeywordEnabled("_OCCLUSIONMAP") ? 1f : 0f);
                material.SetFloat("_UseEmission", material.IsKeywordEnabled("_EMISSION") ? 1f : 0f);
                material.SetFloat("_AlphaClip", clip ? 1f : 0f);
                if (!clip)
                {
                    material.SetFloat("_Cull", 2f);
                }
            }
            else
            {
                material.SetFloat("_WorkflowMode", 1f);
                material.SetFloat("_Surface", 0f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_AlphaClip", clip ? 1f : 0f);
                material.SetFloat("_ZWrite", 1f);
                material.SetFloat("_SrcBlend", 1f);
                material.SetFloat("_DstBlend", 0f);
                material.SetFloat("_ReceiveShadows", 1f);
                material.SetFloat("_SmoothnessTextureChannel", 0f);
                material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.SetOverrideTag("RenderType", clip ? "TransparentCutout" : "Opaque");
                if (!clip)
                {
                    material.SetFloat("_Cull", 2f);
                }
            }
        }

        private static readonly string[] VertexColourKeywords = { "_VERTEXCOLORUSE_NONE", "_VERTEXCOLORUSE_TINT", "_VERTEXCOLORUSE_WEAR", "_VERTEXCOLORUSE_SWAY" };

        /// <summary>0 none, 1 tint, 2 the Blender 2 `wear` layer, 3 the foliage `sway` layer (Crpg/World/Lit only).</summary>
        public static void SetVertexColourUse(Material material, int use)
        {
            material.SetFloat("_VertexColorUse", use);
            for (var i = 0; i < VertexColourKeywords.Length; i++)
            {
                Keyword(material, VertexColourKeywords[i], i == use);
            }
        }

        private static bool UsesVertexColours(Material material) =>
            material.IsKeywordEnabled("_VERTEXCOLORUSE_TINT") || material.IsKeywordEnabled("_VERTEXCOLORUSE_WEAR") || material.IsKeywordEnabled("_VERTEXCOLORUSE_SWAY");

        private static void Keyword(Material material, string keyword, bool on)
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

        // ---- Characters: Crpg/Art/MaskTint to Crpg/Art/FigureLit ----

        /// <summary>
        /// The figure shader keeps MaskTint's property names (base texture, masks, region colours, the clothes tint),
        /// so only the shader changes and the surface constants are set: skin soft, cloth matte, metal worn.
        /// </summary>
        public static void ApplyFigure(Material material)
        {
            material.shader = Shader.Find(ArtLookRules.FigureLitShader);
            material.renderQueue = -1;
            material.DisableKeyword("_PAINTED");
            material.SetFloat("_BaseSmoothness", ArtLookRules.FigureClothSmoothness);
            material.SetFloat("_SkinSmoothness", ArtLookRules.FigureSkinSmoothness);
            material.SetFloat("_MetalSmoothness", ArtLookRules.FigureMetalSmoothness);
            material.SetFloat("_MetalGuess", material.IsKeywordEnabled("_BASE_ONLY") ? ArtLookRules.MetalGuessFor(material.name) : 0f);
            EditorUtility.SetDirty(material);
        }

        // ---- The readable-figures rim ----

        public const string FigureRimAssetPath = "Assets/_Project/Art/Resources/" + FigureRimSettings.ResourceName + ".asset";

        /// <summary>Makes the settings asset the first time (gentle defaults) and applies it.</summary>
        public static FigureRimSettings EnsureFigureRimSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<FigureRimSettings>(FigureRimAssetPath);
            if (settings == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FigureRimAssetPath));
                settings = ScriptableObject.CreateInstance<FigureRimSettings>();
                AssetDatabase.CreateAsset(settings, FigureRimAssetPath);
            }

            settings.Apply();
            return settings;
        }

        [InitializeOnLoadMethod]
        private static void ApplyFigureRimInTheEditor()
        {
            // The editor's own views (scene view, the builders' screenshots) need the rim too, not just Play mode.
            EditorApplication.delayCall += FigureRimSettings.ApplyFromResources;
        }

        // ---- The report file ----

        private static void WriteReport(Report report, ArtLookScenes.Scan scan, List<string> allMaterialPaths, int fadingCount)
        {
            var lines = new List<string>
            {
                "Convert To URP Lit (" + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ")",
                report.Summary,
                string.Empty,
                "HOW THE MAPS MOVE",
                "  BaseColor -> Base Map (with the material's colour tint and tiling). Normal -> Normal Map (OpenGL, as Unity wants).",
                "  Mask -> used AS IT IS in both URP Lit slots: Metallic Map (metal from R, smoothness from A) and Occlusion Map (G).",
                "  No channel is converted and no texture is rewritten: the Blender packing (R metal, G occlusion, B curvature, A smoothness)",
                "  already matches what URP Lit reads. Blue (curvature) is not used by either shader.",
                $"  Smoothness scale with a mask: {ArtLookRules.MaskSmoothnessScale}. Without a mask: {ArtLookRules.PlainSmoothness} (a hand-set sheen keeps up to {ArtLookRules.MaxPlainSmoothness}). Metallic without a mask: 0.",
                "  The painted shader's bands, shadow tint and saturation have no successor: the lighting does that work now.",
                $"  A material goes on {ArtLookRules.WorldLitShader} only for vertex colours or the wall fade; otherwise plain URP Lit.",
                $"  Legacy copies: {ArtLookRules.LegacyRoot} (map: {ArtLegacy.MapPath}). Undo with CRPG > Art > Restore Painted Look.",
                string.Empty,
                $"SCENES SCANNED ({scan.Scenes.Count}): " + string.Join(", ", scan.Scenes.Select(Path.GetFileNameWithoutExtension)),
            };
            if (scan.MissingScenes.Count > 0)
            {
                lines.Add("  missing (in the build list but not on disk): " + string.Join(", ", scan.MissingScenes));
            }

            lines.Add($"  materials on a fading wall or roof: {fadingCount}; world materials on plain URP Lit: {ArtLegacy.State.Plain.Count}");
            Section(lines, "PROBLEMS", report.Problems);
            Section(lines, "GLOW KEPT (fire, lamps, spells, ward-light, the Mark)", report.GlowKept);
            Section(lines, "GLOW DROPPED (switched off; the colour and map stay on the material)", report.GlowDropped);

            // Materials made inside a scene by a builder are not assets: only a rebuild of the scene converts them.
            var embedded = scan.Uses.Where(u => string.IsNullOrEmpty(u.MaterialPath) && ArtLookRules.IsOldLook(u.Shader))
                .GroupBy(u => $"{Path.GetFileNameWithoutExtension(u.Scene)}: \"{u.MaterialName}\" on {u.Shader}").Select(g => $"{g.Key} ({g.Count()} renderers, e.g. {g.First().Object})").ToList();
            Section(lines, "OLD-LOOK MATERIALS MADE INSIDE A SCENE (rebuild that scene to convert them)", embedded);

            lines.AddRange(Leftovers(scan));

            lines.Add(string.Empty);
            lines.Add("LEFT ON OTHER SHADERS (effects, particles, the look test's own; not part of the switch)");
            lines.AddRange(report.LeftByShader.Select(pair => $"  {pair.Value,4}  {pair.Key}"));
            var packs = allMaterialPaths.Count(ArtLookRules.IsPackFile);
            lines.Add($"  {packs,4}  pack materials outside Assets/_Project (never changed)");

            Section(lines, $"TO {ArtLookRules.FigureLitShader}", report.ToFigureLit);
            Section(lines, $"TO {ArtLookRules.WorldLitShader}", report.ToWorldLit);
            Section(lines, "URP LIT GIVEN THE WALL FADE (moved to " + ArtLookRules.WorldLitShader + ")", report.Promoted);
            Section(lines, "MOVED BACK TO PLAIN URP LIT (no longer on a fading wall)", report.Demoted);
            Section(lines, "TO URP LIT", report.ToUrpLit);

            Directory.CreateDirectory("Logs");
            File.WriteAllLines(ReportPath, lines);
        }

        /// <summary>
        /// CC-1 item 4: what is still in the scenes that the switch could not bring up to the new look. The exact
        /// list for docs/art/needs.md.
        /// </summary>
        private static List<string> Leftovers(ArtLookScenes.Scan scan)
        {
            var lines = new List<string> { string.Empty, "CC-1 LEFTOVERS (for docs/art/needs.md)" };
            var scenesOf = scan.ScenesByMaterialPath();
            var inBuild = new HashSet<string>(ArtLookScenes.BuildScenes().Select(Path.GetFileNameWithoutExtension));
            string Where(string path) => string.Join(", ", scenesOf[path].Distinct().OrderBy(s => s, StringComparer.Ordinal).Select(s => inBuild.Contains(s) ? s : s + " (dev)"));

            var packMaterials = scenesOf.Select(g => g.Key).Where(ArtLookRules.IsPackFile).OrderBy(p => p, StringComparer.Ordinal).ToList();
            lines.Add($"  Pack materials used in scenes ({packMaterials.Count}; pack files are never edited):");
            foreach (var path in packMaterials)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                var shader = material != null && material.shader != null ? material.shader.name : "(missing)";
                var note = shader.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal) || shader.StartsWith("Crpg/", StringComparison.Ordinal)
                    ? "draws under URP as it is"
                    : "NOT a URP shader: needs a copy under Assets/_Project/Art/Converted and the scene pointed at it";
                lines.Add($"    {path}  [{shader}; {note}]  in {Where(path)}");
            }

            // Ours, in a scene, lit, textured, but with no mask: metal, smoothness and occlusion are one flat value.
            var noMask = new List<string>();
            var flat = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var path in scenesOf.Select(g => g.Key).Where(p => !ArtLookRules.IsPackFile(p)).OrderBy(p => p, StringComparer.Ordinal))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null || material.shader == null || (material.shader.name != ArtLookRules.UrpLitShader && material.shader.name != ArtLookRules.WorldLitShader))
                {
                    continue;
                }

                var hasBase = material.GetTexture("_BaseMap") != null;
                var hasMask = material.IsKeywordEnabled("_METALLICSPECGLOSSMAP") && material.GetTexture("_MetallicGlossMap") != null;
                if (hasBase && !hasMask)
                {
                    noMask.Add($"    {path}  [{(material.IsKeywordEnabled("_NORMALMAP") ? "colour + normal" : "colour only")}]  in {Where(path)}");
                }
                else if (!hasBase)
                {
                    var folder = Path.GetDirectoryName(path).Replace('\\', '/');
                    flat[folder] = flat.TryGetValue(folder, out var n) ? n + 1 : 1;
                }
            }

            lines.Add($"  Our textured materials with no mask map ({noMask.Count}: the bot kits bake colour and normal only; they are lit with one flat smoothness):");
            lines.AddRange(noMask);
            lines.Add("  Our flat-coloured materials with no texture at all, by folder (greybox boxes and the old flat-coloured kit; they wait for textured pieces or ground materials):");
            lines.AddRange(flat.Select(pair => $"    {pair.Value,4}  {pair.Key}"));
            return lines;
        }

        private static void Section(List<string> lines, string title, List<string> items)
        {
            lines.Add(string.Empty);
            lines.Add($"{title} ({items.Count})");
            lines.AddRange(items.Select(i => "  " + i));
        }
    }
}
