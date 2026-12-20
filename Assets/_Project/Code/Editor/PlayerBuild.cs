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
    /// Batch mode: -executeMethod Crpg.Editor.PlayerBuild.BuildWindowsFromCommandLine [-withTestDlc] [-development] [-buildOutput folder]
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
        /// <param name="development">QB-13: a development player (the profiler can record it: <c>-profiler-enable
        /// -profiler-log-file x.raw</c>). Its developer switch is on, so its debug panels show; use it to find a hitch,
        /// never to measure the frame rate the player gets.</param>
        public static BuildReport BuildWindows(string output, bool withTestDlc, bool development = false)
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
                    options = development ? BuildOptions.Development : BuildOptions.None,
                };
                var report = BuildPipeline.BuildPlayer(options);
                var summary = report.summary;
                Debug.Log($"Player build {summary.result}: {summary.outputPath}, {summary.totalSize / (1024 * 1024)} MB, {summary.totalErrors} errors, {summary.totalTime.TotalSeconds:0}s, {scenes.Length} scenes, test DLC {(withTestDlc ? "in" : "out")}{(development ? ", development" : "")}");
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
            // HH-15: Crpg.exe started from a Windows shortcut deadlocks in Unity's input start-up (see
            // Tools/Launcher/CrpgLauncher.cs). The launcher starts it without the shortcut flag, so shortcuts point at
            // the launcher; Start CRPG.cmd does the same from a script.
            BuildLauncher(folder);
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

        /// <summary>The launcher shortcuts point at, compiled from Tools/Launcher with Windows' own C# compiler.</summary>
        public const string LauncherFileName = "Chronicles of Tellune.exe";

        private static void BuildLauncher(string folder)
        {
            var script = Path.GetFullPath(Path.Combine("Tools", "Launcher", "build-launcher.cmd"));
            var run = new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c \"\"{script}\" \"{Path.GetFullPath(folder)}\"\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
            };
            using (var process = System.Diagnostics.Process.Start(run))
            {
                var output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0 || !File.Exists(Path.Combine(folder, LauncherFileName)))
                {
                    // Without it a shortcut straight to Crpg.exe freezes at start-up, so a release can't ship.
                    throw new InvalidOperationException("The launcher didn't build: " + output);
                }
            }
        }

        public static void BuildReleaseFromCommandLine()
        {
            // QA 0.1.10.1: "-buildVersion 0.1.10.1" builds a point release under that version for this run only. The
            // project's own version (ProjectSettings) is put back afterwards, so the settings file isn't changed.
            var args = Environment.GetCommandLineArgs();
            var at = Array.IndexOf(args, "-buildVersion");
            var kept = PlayerSettings.bundleVersion;
            try
            {
                if (at >= 0 && at + 1 < args.Length)
                {
                    PlayerSettings.bundleVersion = args[at + 1];
                }

                BuildRelease();
                PlayerSettings.bundleVersion = kept;
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                PlayerSettings.bundleVersion = kept;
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
                // QB-13: "-development" builds a development player (for a profiler capture); without it, the release build as before.
                var development = args.Contains("-development");
                var output = index >= 0 && index + 1 < args.Length ? args[index + 1] : DefaultOutput + (withDlc ? "-TestDlc" : string.Empty) + (development ? "-Dev" : string.Empty);
                BuildWindows(output, withDlc, development);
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
