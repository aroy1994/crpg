using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Crpg.Editor.Art
{
    /// <summary>
    /// CC-1 (Batch 11): "Check Look". Opens every scene of the build list and reports any renderer still on an
    /// old-look shader, any glow that is not a fire, lamp, spell, ward-light or the Mark, any texture slot whose
    /// file is gone, and any wall that could not fade. It reads; it changes nothing.
    /// Batch mode: -executeMethod Crpg.Editor.Art.ArtLookCheck.CheckFromCommandLine (exit code 1 when it finds a problem;
    /// add -allScenes to include the developer scenes under Assets/_Project/Scenes).
    /// Report: Logs/art-check.txt
    /// </summary>
    public static class ArtLookCheck
    {
        public const string ReportPath = "Logs/art-check.txt";

        [MenuItem("CRPG/Art/Check Look")]
        public static void CheckMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var result = Check(ArtLookScenes.BuildScenes());
            EditorUtility.DisplayDialog("Check Look", result.Summary + "\n\nDetails: " + ReportPath, "OK");
        }

        public static void CheckFromCommandLine() => ArtLookConverter.RunAndExit(() =>
        {
            var all = Environment.GetCommandLineArgs().Contains("-allScenes");
            return Check(all ? ArtLookScenes.AllProjectScenes() : ArtLookScenes.BuildScenes()).Problems == 0;
        });

        public sealed class Result
        {
            public readonly List<string> OldLook = new List<string>();
            public readonly List<string> BrokenShader = new List<string>();
            public readonly List<string> Glow = new List<string>();
            public readonly List<string> MissingTextures = new List<string>();
            public readonly List<string> EmptySlots = new List<string>();
            public readonly List<string> CannotFade = new List<string>();
            public readonly List<string> MissingScenes = new List<string>();
            public int Scenes;
            public int Renderers;
            public int OldLookAssets;

            public int Problems => OldLook.Count + BrokenShader.Count + Glow.Count + MissingTextures.Count + CannotFade.Count + MissingScenes.Count;

            public string Summary =>
                $"{Scenes} scenes, {Renderers} material uses: {OldLook.Count} old-look, {BrokenShader.Count} broken shaders, {Glow.Count} glows off the allow-list, " +
                $"{MissingTextures.Count} with a missing texture, {CannotFade.Count} walls that cannot fade" +
                (MissingScenes.Count > 0 ? $", {MissingScenes.Count} scenes missing" : string.Empty) + (Problems == 0 ? ". All clear." : ".");
        }

        public static Result Check(IEnumerable<string> scenes)
        {
            AssetDatabase.SaveAssets();
            var scan = ArtLookScenes.Run(scenes);
            var result = new Result { Scenes = scan.Scenes.Count, Renderers = scan.Uses.Count };
            result.MissingScenes.AddRange(scan.MissingScenes);
            result.EmptySlots.AddRange(scan.EmptySlots);

            // One line per material and scene, with how many renderers and one of them to look at.
            foreach (var group in scan.Uses.GroupBy(u => (u.Scene, Key: string.IsNullOrEmpty(u.MaterialPath) ? "(made in the scene) " + u.MaterialName : u.MaterialPath)))
            {
                var use = group.First();
                var where = $"{Path.GetFileNameWithoutExtension(use.Scene)}: {group.Key.Key}  ({group.Count()} renderers, e.g. {use.Object})";
                if (ArtLookRules.IsOldLook(use.Shader))
                {
                    result.OldLook.Add($"{where}  on {use.Shader}");
                }

                if (use.Shader == "Hidden/InternalErrorShader" || use.Shader == "(no shader)")
                {
                    result.BrokenShader.Add($"{where}  its shader is missing or failed to compile");
                }

                if (use.Glows && !ArtLookRules.EmissionAllowed(use.MaterialName, use.GlowMapName, !string.IsNullOrEmpty(use.GlowMapName), out var why))
                {
                    result.Glow.Add($"{where}  glows, but {why}");
                }

                if (!string.IsNullOrEmpty(use.MissingTextures))
                {
                    result.MissingTextures.Add($"{where}  missing: {use.MissingTextures}");
                }

                var fading = group.Where(u => u.Fading).ToList();
                // World labels (developer switch only) are text meshes on Unity's own text shader: nothing to fade.
                if (fading.Count > 0 && !use.CanFade && use.Shader != "GUI/Text Shader")
                {
                    result.CannotFade.Add($"{Path.GetFileNameWithoutExtension(use.Scene)}: {group.Key.Key}  ({fading.Count} renderers on a fading wall, e.g. {fading[0].Object})  its shader {use.Shader} has no _Fade");
                }
            }

            // Not only what the scenes hold: prefabs brought in during play (the party, hand props) use material assets too.
            result.OldLookAssets = AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project" }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(ArtLookRules.MayChange).Select(AssetDatabase.LoadAssetAtPath<Material>)
                .Count(m => m != null && m.shader != null && ArtLookRules.IsOldLook(m.shader.name));

            Write(result, scan);
            Debug.Log("ART CHECK: " + result.Summary + " Report: " + ReportPath);
            return result;
        }

        private static void Write(Result result, ArtLookScenes.Scan scan)
        {
            var lines = new List<string>
            {
                "Check Look (" + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ")",
                result.Summary,
                "The look that is live: " + ArtLegacy.State.Look,
                "Scenes: " + string.Join(", ", scan.Scenes.Select(Path.GetFileNameWithoutExtension)),
            };
            Section(lines, "SCENES IN THE BUILD LIST THAT ARE NOT ON DISK", result.MissingScenes, null);
            Section(lines, "STILL ON AN OLD-LOOK SHADER", result.OldLook, ArtLookRules.ConvertHint + "; a material made inside a scene needs that scene rebuilt");
            Section(lines, "BROKEN SHADERS (these draw magenta)", result.BrokenShader, null);
            Section(lines, "GLOWS THAT ARE NOT FIRE, A LAMP, A SPELL, WARD-LIGHT OR THE MARK", result.Glow,
                "untick the glow on the material, or add its word to ArtLookRules.AllowedGlowWords if it really is one of those");
            Section(lines, "MISSING TEXTURES", result.MissingTextures, "the file a slot points at is gone (FBX and PNG of the Blender sets are laptop-only: is this a fresh clone?)");
            Section(lines, "WALLS THAT CANNOT FADE", result.CannotFade, ArtLookRules.ConvertHint + " again: it moves materials on fading walls to " + ArtLookRules.WorldLitShader);
            Section(lines, "EMPTY MATERIAL SLOTS (not counted as problems)", result.EmptySlots, null);
            lines.Add(string.Empty);
            lines.Add($"Material assets of ours still on an old-look shader, in a scene or not: {result.OldLookAssets}" + (result.OldLookAssets > 0 ? "  (" + ArtLookRules.ConvertHint + ")" : string.Empty));

            Directory.CreateDirectory("Logs");
            File.WriteAllLines(ReportPath, lines);
        }

        private static void Section(List<string> lines, string title, List<string> items, string fix)
        {
            lines.Add(string.Empty);
            lines.Add($"{title} ({items.Count})");
            if (items.Count > 0 && fix != null)
            {
                lines.Add("  Fix: " + fix);
            }

            lines.AddRange(items.OrderBy(i => i, StringComparer.Ordinal).Select(i => "  " + i));
        }
    }
}
