using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// B-2: builds the Windows (64-bit) player with its Addressables content built first. See docs/building.md.
    /// Batch mode: -executeMethod Crpg.Editor.PlayerBuild.BuildWindowsFromCommandLine [-withTestDlc] [-buildOutput folder]
    /// </summary>
    public static class PlayerBuild
    {
        public const string DefaultOutput = "Builds/Windows";
        public const string ExeName = "Crpg.exe";

        [MenuItem("CRPG/Build/Windows Player")]
        public static void BuildWindowsMenu() => BuildWindows(DefaultOutput, false);

        [MenuItem("CRPG/Build/Windows Player With Test DLC")]
        public static void BuildWindowsWithDlcMenu() => BuildWindows(DefaultOutput + "-TestDlc", true);

        /// <summary>
        /// Builds the content (with or without the test DLC), then the player into <paramref name="output"/>. The
        /// "Include Test DLC in Builds" setting is put back as it was afterwards.
        /// </summary>
        public static BuildReport BuildWindows(string output, bool withTestDlc)
        {
            // DD-0: a build that would start on Direct3D 12 can hang at startup on the owner's laptop.
            if (!GraphicsApiSetup.IsApplied())
            {
                throw new InvalidOperationException("Windows graphics APIs are not Direct3D 11 then Direct3D 12. Run CRPG > Build > Use Direct3D 11 First.");
            }

            var before = EditorPrefs.GetBool(ContentPackMenu.IncludeInBuildsPref, false);
            try
            {
                EditorPrefs.SetBool(ContentPackMenu.IncludeInBuildsPref, withTestDlc);
                ContentPackMenu.BuildContent();
                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = Path.Combine(output, ExeName),
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    options = BuildOptions.None,
                };
                var report = BuildPipeline.BuildPlayer(options);
                var summary = report.summary;
                Debug.Log($"Player build {summary.result}: {summary.outputPath}, {summary.totalSize / (1024 * 1024)} MB, {summary.totalErrors} errors, {summary.totalTime.TotalSeconds:0}s, {scenes.Length} scenes, test DLC {(withTestDlc ? "in" : "out")}");
                if (summary.result != BuildResult.Succeeded)
                {
                    throw new InvalidOperationException($"Player build {summary.result} with {summary.totalErrors} errors.");
                }

                return report;
            }
            finally
            {
                EditorPrefs.SetBool(ContentPackMenu.IncludeInBuildsPref, before);
                ContentPackMenu.UpdateGroups();
            }
        }

        /// <summary>
        /// V-7: the build to share: the player (no test DLC) in Builds/ChroniclesOfTellune-TheUnwrittenDoor-&lt;version&gt;-win64
        /// (X-1), with README.txt (its {version} filled in) and a Licenses folder (the ORC notice and the font licences)
        /// beside it, zipped to the same name with .zip.
        /// Unity's "DoNotShip" debug folders stay out of the zip.
        /// </summary>
        /// <summary>Unity's product name for the real game: it names the player's data folder, so it never changes.</summary>
        public const string ReleaseProductName = "CRPG";

        [MenuItem("CRPG/Build/Release Zip")]
        public static string BuildRelease()
        {
            // AA-2: the test player is built under another product name; a release must never carry it, or players'
            // options and logs would go to the wrong folder.
            if (PlayerSettings.productName != ReleaseProductName)
            {
                throw new InvalidOperationException($"The product name is \"{PlayerSettings.productName}\", not \"{ReleaseProductName}\": a test build left it changed. Put ProjectSettings back first.");
            }

            // X-1: the release zip carries the game's name (the exe and data folder keep theirs).
            var name = $"{Crpg.Unity.Session.GameTitle.FileStem}-{Application.version}-win64";
            var folder = Path.Combine("Builds", name);
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }

            BuildWindows(folder, false);
            var readme = File.ReadAllText(Path.Combine("docs", "release", "README.txt")).Replace("{version}", Application.version);
            File.WriteAllText(Path.Combine(folder, "README.txt"), readme);
            // HH-15: the launcher passes -logFile; the start-up freeze has only ever happened without it.
            File.Copy(Path.Combine("docs", "release", "Start CRPG.cmd"), Path.Combine(folder, "Start CRPG.cmd"), true);
            var licences = Directory.CreateDirectory(Path.Combine(folder, "Licenses")).FullName;
            File.Copy(Path.Combine("LICENSES", "ORC-NOTICE.md"), Path.Combine(licences, "ORC-NOTICE.md"), true);
            // HH-8: UMA is MIT; its notice travels with the game. (Assets/UMA is git-ignored; Tools/Setup/install-uma.ps1 puts it there.)
            if (File.Exists(Path.Combine("Assets", "UMA", "LICENSE.md")))
            {
                File.Copy(Path.Combine("Assets", "UMA", "LICENSE.md"), Path.Combine(licences, "UMA-LICENSE.md"), true);
                File.Copy(Path.Combine("Assets", "UMA", "CONTENT_LICENSE.md"), Path.Combine(licences, "UMA-CONTENT_LICENSE.md"), true);
            }
            foreach (var ofl in Directory.GetFiles(Path.Combine("Assets", "_Project", "UI", "Fonts"), "OFL-*.txt"))
            {
                File.Copy(ofl, Path.Combine(licences, Path.GetFileName(ofl)), true);
            }

            var zip = Path.Combine("Builds", name + ".zip");
            if (File.Exists(zip))
            {
                File.Delete(zip);
            }

            using (var archive = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create))
            {
                foreach (var file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
                {
                    var relative = file.Substring(folder.Length + 1).Replace(Path.DirectorySeparatorChar, '/');
                    if (relative.Contains("DoNotShip") || relative.Contains("DontShip"))
                    {
                        continue;
                    }

                    System.IO.Compression.ZipFileExtensions.CreateEntryFromFile(archive, file, name + "/" + relative, System.IO.Compression.CompressionLevel.Optimal);
                }
            }

            Debug.Log($"Release zip: {Path.GetFullPath(zip)} ({new FileInfo(zip).Length / (1024 * 1024)} MB)");
            return zip;
        }

        public static void BuildReleaseFromCommandLine()
        {
            try
            {
                BuildRelease();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static void BuildWindowsFromCommandLine()
        {
            try
            {
                var args = Environment.GetCommandLineArgs();
                var index = Array.IndexOf(args, "-buildOutput");
                var withDlc = args.Contains("-withTestDlc");
                var output = index >= 0 && index + 1 < args.Length ? args[index + 1] : DefaultOutput + (withDlc ? "-TestDlc" : string.Empty);
                BuildWindows(output, withDlc);
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }
    }
}
