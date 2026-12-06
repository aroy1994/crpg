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
