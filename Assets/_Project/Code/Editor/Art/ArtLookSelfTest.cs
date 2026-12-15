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
    /// CC-0 (Batch 11): "test the restore once on a copy of one scene". Copies one scene and the materials it uses to
    /// a scratch folder, converts the copies, restores them from their legacy copies, checks that every file came
    /// back byte for byte, and deletes the scratch folder. The real materials, the real legacy map and the look that
    /// is live are not touched.
    /// Works before the switch (the scene's materials are still painted) and after it (the painted form of each
    /// material is taken from its legacy copy).
    /// Batch mode: -executeMethod Crpg.Editor.Art.ArtLookSelfTest.RestoreSelfTestFromCommandLine [-scene Assets/.../X.unity]
    /// Report: Logs/art-restore-selftest.txt (exit code 1 when a material did not come back identical).
    /// </summary>
    public static class ArtLookSelfTest
    {
        public const string Folder = ArtLookRules.LegacyRoot + "/SelfTest";
        public const string ReportPath = "Logs/art-restore-selftest.txt";
        public const string DefaultScene = "Assets/_Project/Scenes/Chapel_StWendel.unity";

        [MenuItem("CRPG/Art/Test The Restore (on a copy of one scene)")]
        public static void RestoreSelfTestMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var passed = Run(DefaultScene, out var summary);
            EditorUtility.DisplayDialog("Restore self-test", (passed ? "PASS. " : "FAIL. ") + summary + "\n\nDetails: " + ReportPath, "OK");
        }

        public static void RestoreSelfTestFromCommandLine() => ArtLookConverter.RunAndExit(() =>
        {
            var args = Environment.GetCommandLineArgs();
            var at = Array.IndexOf(args, "-scene");
            return Run(at >= 0 && at + 1 < args.Length ? args[at + 1] : DefaultScene, out _);
        });

        public static bool Run(string scenePath, out string summary)
        {
            var lines = new List<string> { "Restore self-test (" + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ")", "Scene: " + scenePath };
            var passed = false;
            summary = string.Empty;
            try
            {
                passed = Test(scenePath, lines, out summary);
            }
            catch (Exception e)
            {
                summary = "It stopped with an error: " + e.Message;
                lines.Add("ERROR " + e);
                Debug.LogException(e);
            }
            finally
            {
                CleanUp(lines);
            }

            lines.Insert(1, (passed ? "PASS: " : "FAIL: ") + summary);
            Directory.CreateDirectory("Logs");
            File.WriteAllLines(ReportPath, lines);
            Debug.Log("ART RESTORE SELF-TEST: " + (passed ? "PASS. " : "FAIL. ") + summary + " Report: " + ReportPath);
            return passed;
        }

        private static bool Test(string scenePath, List<string> lines, out string summary)
        {
            if (!File.Exists(scenePath))
            {
                summary = "the scene does not exist";
                return false;
            }

            AssetDatabase.SaveAssets();
            CleanUp(null);
            Directory.CreateDirectory(Folder + "/Materials");
            AssetDatabase.Refresh();

            // 1. A copy of the scene, and a copy of each of our materials it uses, in its painted form.
            var sceneCopy = Folder + "/" + Path.GetFileName(scenePath);
            if (!AssetDatabase.CopyAsset(scenePath, sceneCopy))
            {
                summary = "the scene could not be copied";
                return false;
            }

            var scene = EditorSceneManager.OpenScene(sceneCopy, OpenSceneMode.Single);
            var renderers = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Renderer>(true)).ToList();
            var originals = renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct()
                .Select(m => AssetDatabase.GetAssetPath(m)).Where(p => !string.IsNullOrEmpty(p) && p.EndsWith(".mat", StringComparison.OrdinalIgnoreCase) && ArtLookRules.MayChange(p))
                .Distinct().OrderBy(p => p, StringComparer.Ordinal).ToList();

            var copyOf = new Dictionary<string, string>();
            var fromLegacy = 0;
            foreach (var original in originals)
            {
                // After the switch the painted form is the legacy copy; before it, it is the material itself.
                var entry = ArtLegacy.Map.ForOriginal(original, AssetDatabase.AssetPathToGUID(original));
                var painted = entry != null && File.Exists(entry.Legacy) ? entry.Legacy : original;
                fromLegacy += painted != original ? 1 : 0;
                var copy = $"{Folder}/Materials/{copyOf.Count:000}_{Path.GetFileName(original)}";
                File.Copy(painted, copy, true);
                copyOf[original] = copy;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // The copied scene draws with the copies, so it is a true copy of "one scene and its materials".
            foreach (var renderer in renderers)
            {
                var materials = renderer.sharedMaterials;
                var changed = false;
                for (var i = 0; i < materials.Length; i++)
                {
                    var path = materials[i] != null ? AssetDatabase.GetAssetPath(materials[i]) : null;
                    if (!string.IsNullOrEmpty(path) && copyOf.TryGetValue(path, out var copy))
                    {
                        materials[i] = AssetDatabase.LoadAssetAtPath<Material>(copy);
                        changed = true;
                    }
                }

                if (changed)
                {
                    renderer.sharedMaterials = materials;
                }
            }

            EditorSceneManager.SaveScene(scene);
            // Unity may write a material slightly differently from the file it was copied from (a newer serialized
            // version): save once first, so "before" is what Unity itself writes for the untouched material.
            foreach (var copy in copyOf.Values)
            {
                EditorUtility.SetDirty(AssetDatabase.LoadAssetAtPath<Material>(copy));
            }

            AssetDatabase.SaveAssets();
            var before = copyOf.Values.ToDictionary(c => c, File.ReadAllBytes);
            var shaderBefore = copyOf.Values.ToDictionary(c => c, ShaderAt);
            lines.Add($"Materials of ours in the scene: {originals.Count} ({fromLegacy} taken from their legacy copies, so the test starts from the painted look).");

            // 2. Convert the copies, with their own legacy map (the real one is not touched).
            var map = new ArtLookRules.LegacyMap();
            var report = new ArtLookConverter.Report();
            var fading = new HashSet<string>();
            var converted = copyOf.Values.Count(copy => ArtLookConverter.ConvertAsset(copy, fading, map, report));
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var stillOld = copyOf.Values.Where(c => ArtLookRules.IsOldLook(ShaderAt(c))).ToList();
            var changedOnDisk = copyOf.Values.Count(c => !File.ReadAllBytes(c).SequenceEqual(before[c]));
            lines.Add($"Converted: {converted} ({report.Summary})");
            lines.Add($"Files that changed on disk: {changedOnDisk}. Still on an old-look shader after converting: {stillOld.Count}.");
            lines.AddRange(report.Problems.Select(p => "  problem: " + p));

            // 3. Restore them and compare.
            var restore = new ArtLegacy.RestoreReport();
            ArtLegacy.RestoreEntries(map, restore);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var different = copyOf.Values.Where(c => !File.ReadAllBytes(c).SequenceEqual(before[c])).ToList();
            var wrongShader = copyOf.Values.Where(c => ShaderAt(c) != shaderBefore[c]).ToList();
            lines.Add($"Restored: {restore.Summary}");
            lines.Add($"Not identical to before: {different.Count}. Shader not back: {wrongShader.Count}.");
            lines.AddRange(different.Select(d => "  DIFFERENT " + d));
            lines.AddRange(wrongShader.Select(w => $"  SHADER {w}: {ShaderAt(w)} (was {shaderBefore[w]})"));
            lines.AddRange(restore.Failed.Select(f => "  FAILED " + f));

            // The scene copy must draw in the old look again: it depends on an old-look shader once more.
            var dependsOnOld = AssetDatabase.GetDependencies(sceneCopy, true).Any(d => ArtLookRules.OldLookShaderPaths.Contains(d));
            lines.Add("The scene copy depends on an old-look shader again: " + (dependsOnOld ? "yes" : "no (it has no painted material of ours)"));

            var passed = converted > 0 && stillOld.Count == 0 && changedOnDisk == converted && different.Count == 0 && wrongShader.Count == 0 && restore.Failed.Count == 0;
            summary = converted == 0
                ? "nothing in the scene could be converted, so nothing was tested"
                : $"{converted} materials converted and restored, {different.Count} came back different, {stillOld.Count} did not convert.";
            return passed;
        }

        private static string ShaderAt(string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            return material != null && material.shader != null ? material.shader.name : "(none)";
        }

        /// <summary>Deletes only what this test makes: its own folder and the legacy copies of its own copies.</summary>
        private static void CleanUp(List<string> lines)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // The copies' copies mirror the self-test folder under Legacy/Materials (see ArtLookRules.LegacyPathFor).
            var legacyOfCopies = ArtLookRules.LegacyPathFor(Folder + "/Materials/x.mat");
            legacyOfCopies = legacyOfCopies.Substring(0, legacyOfCopies.LastIndexOf("/Materials/x.mat", StringComparison.Ordinal));
            foreach (var path in new[] { Folder, legacyOfCopies })
            {
                if (Directory.Exists(path))
                {
                    FileUtil.DeleteFileOrDirectory(path);
                    FileUtil.DeleteFileOrDirectory(path + ".meta");
                }
            }

            // Legacy/Materials/Art/Legacy is left empty by the line above: remove the empty shells too.
            for (var parent = Path.GetDirectoryName(legacyOfCopies).Replace('\\', '/'); parent.StartsWith(ArtLookRules.LegacyMaterials + "/", StringComparison.Ordinal); parent = Path.GetDirectoryName(parent).Replace('\\', '/'))
            {
                if (!Directory.Exists(parent) || Directory.EnumerateFileSystemEntries(parent).Any())
                {
                    break;
                }

                FileUtil.DeleteFileOrDirectory(parent);
                FileUtil.DeleteFileOrDirectory(parent + ".meta");
            }

            AssetDatabase.Refresh();
            lines?.Add("The scratch copies were deleted.");
        }
    }
}
