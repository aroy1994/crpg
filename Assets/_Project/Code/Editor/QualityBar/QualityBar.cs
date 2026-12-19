using System;
using System.IO;
using System.Linq;
using Crpg.Game.Dev;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// QB-0: the quality bar's camera tools, run from the command line (or the CRPG > Quality Bar menu).
    /// <list type="bullet">
    /// <item><see cref="CaptureFromCommandLine"/>: plays the game, visits every fixed camera spot in
    /// <c>Data/Dev/camera-spots.json</c> at each time of day and saves a 1920x1080 PNG per shot (laptop-only folder),
    /// then a contact sheet per time (a JPG for <c>docs/screenshots/qb/</c>).</item>
    /// <item><see cref="RecordRunFromCommandLine"/>: plays the scripted walk in <c>Data/Dev/camera-run.json</c> and
    /// records it as an MP4 (with the game's sound when the editor gives it), or as a frame sequence.</item>
    /// <item><see cref="SheetsFromCommandLine"/>: only rebuilds the contact sheets from PNGs already shot.</item>
    /// </list>
    /// Arguments (each also as an environment variable, e.g. <c>QB_TASK</c>): <c>-qbTask 0</c>, <c>-qbPhase before</c>
    /// (or after), <c>-qbTimes noon,dusk</c>, <c>-qbSpots &lt;file&gt;</c>, <c>-qbRun &lt;file&gt;</c>,
    /// <c>-qbOut &lt;folder&gt;</c> (default <c>%USERPROFILE%\CRPG-shots\qb</c>), <c>-qbSheetDir &lt;folder&gt;</c>
    /// (default <c>docs/screenshots/qb</c>), <c>-qbOnly id,id</c>, <c>-qbSettle 4</c> (seconds), <c>-qbQuality Medium</c>,
    /// <c>-qbTimeout 90</c> (minutes), <c>-qbNoSheets</c>, <c>-qbNoAudio</c>, <c>-qbFrames png|jpg</c> (record a frame
    /// sequence instead of an MP4). Exit code: 0 all good, 1 a shot failed or was blank, 2 an error, 3 timed out.
    /// Never touches the owner's saves or options: the game's saves and options go to a temporary folder.
    /// </summary>
    public static partial class QualityBar
    {
        public const string KindCapture = "capture";
        public const string KindRun = "run";

        /// <summary>Exit codes (also the summary's last line).</summary>
        public const int ExitOk = 0;
        public const int ExitShotsFailed = 1;
        public const int ExitError = 2;
        public const int ExitTimedOut = 3;

        public static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        public static string DefaultOutDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "CRPG-shots", "qb");

        public static string DefaultSheetDir => Path.Combine(ProjectRoot, "docs", "screenshots", "qb");

        /// <summary>Command line: the before (or after) set of stills, at noon and dusk.</summary>
        public static void CaptureFromCommandLine() => StartJob(KindCapture);

        /// <summary>Command line: the recorded walk.</summary>
        public static void RecordRunFromCommandLine() => StartJob(KindRun);

        /// <summary>Command line: contact sheets from the PNGs already in the output folder (no play mode).</summary>
        public static void SheetsFromCommandLine()
        {
            var code = ExitOk;
            try
            {
                var job = JobFromArgs(KindCapture);
                var file = CameraSpots.Load(job.spotsPath);
                foreach (var time in job.times)
                {
                    var written = QualityBarImages.ContactSheet(file, job, time, out var missing);
                    Debug.Log($"[QB] sheet {written} ({missing} missing)");
                    if (missing > 0)
                    {
                        code = ExitShotsFailed;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError("[QB] sheets failed: " + e);
                code = ExitError;
            }

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(code);
            }
        }

        [MenuItem("CRPG/Quality Bar/Capture camera spots (noon, dusk)")]
        private static void CaptureMenu() => StartJob(KindCapture);

        [MenuItem("CRPG/Quality Bar/Record the scripted walk")]
        private static void RunMenu() => StartJob(KindRun);

        [MenuItem("CRPG/Quality Bar/Contact sheets from the last shots")]
        private static void SheetsMenu() => SheetsFromCommandLine();

        /// <summary>Writes the job down (it has to outlive entering play mode), opens the first scene and presses Play.</summary>
        private static void StartJob(string kind)
        {
            try
            {
                var job = JobFromArgs(kind);
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    throw new InvalidOperationException("Stop play mode first.");
                }

                var source = job.kind == KindRun ? job.runPath : job.spotsPath;
                if (!File.Exists(source))
                {
                    throw new FileNotFoundException("Not found: " + source);
                }

                Directory.CreateDirectory(job.outDir);
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    return;
                }

                job.Save();
                var first = EditorBuildSettings.scenes.FirstOrDefault(s => s.enabled);
                if (first == null)
                {
                    throw new InvalidOperationException("The build list has no scenes.");
                }

                EditorSceneManager.OpenScene(first.path, OpenSceneMode.Single);
                Debug.Log($"[QB] {job.kind}: task {job.task}, {job.phase}, times {string.Join(",", job.times)}; output {job.outDir}. Entering play mode.");
                QualityBarDriver.Armed(job);
                EditorApplication.EnterPlaymode();
            }
            catch (Exception e)
            {
                Debug.LogError("[QB] couldn't start: " + e);
                QualityBarJob.Delete();
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(ExitError);
                }
            }
        }

        private static QualityBarJob JobFromArgs(string kind)
        {
            var job = new QualityBarJob
            {
                kind = kind,
                pid = System.Diagnostics.Process.GetCurrentProcess().Id,
                startedTicks = DateTime.UtcNow.Ticks,
                task = Arg("qbTask", "0"),
                phase = Arg("qbPhase", "before"),
                spotsPath = FullPath(Arg("qbSpots", Path.Combine(Application.dataPath, CameraSpots.RelativePath))),
                runPath = FullPath(Arg("qbRun", Path.Combine(Application.dataPath, CameraSpots.RunRelativePath))),
                outDir = FullPath(Arg("qbOut", DefaultOutDir)),
                sheetDir = FullPath(Arg("qbSheetDir", DefaultSheetDir)),
                only = List(Arg("qbOnly", string.Empty)),
                settleSeconds = float.TryParse(Arg("qbSettle", "4"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var settle) ? settle : 4f,
                width = 1920,
                height = 1080,
                sheets = !Flag("qbNoSheets"),
                quality = Arg("qbQuality", string.Empty),
                timeoutMinutes = float.TryParse(Arg("qbTimeout", kind == KindRun ? "60" : "90"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var timeout) ? timeout : 90f,
                exitWhenDone = Application.isBatchMode,
                noAudio = Flag("qbNoAudio"),
                frames = Arg("qbFrames", string.Empty).ToLowerInvariant(),
            };

            var times = List(Arg("qbTimes", string.Empty));
            if (times.Length == 0 && File.Exists(job.spotsPath))
            {
                try
                {
                    times = CameraSpots.Load(job.spotsPath).Times.ToArray();
                }
                catch (Exception)
                {
                    // The capture itself reports a broken file.
                }
            }

            job.times = times.Length > 0 ? times : new[] { QualityBarTimes.Noon, QualityBarTimes.Dusk };
            var unknown = job.times.Where(t => !QualityBarTimes.IsKnown(t)).ToList();
            if (unknown.Count > 0)
            {
                throw new ArgumentException($"Unknown time(s) {string.Join(", ", unknown)}; use {string.Join(", ", QualityBarTimes.Names)}.");
            }

            if (job.phase != "before" && job.phase != "after")
            {
                throw new ArgumentException($"-qbPhase is before or after, not \"{job.phase}\".");
            }

            return job;
        }

        private static string FullPath(string path) => Path.IsPathRooted(path) ? Path.GetFullPath(path) : Path.GetFullPath(Path.Combine(ProjectRoot, path));

        private static string[] List(string text) =>
            (text ?? string.Empty).Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).Where(s => s.Length > 0).ToArray();

        /// <summary>A "-name value" argument, else the QB_NAME environment variable, else the default.</summary>
        private static string Arg(string name, string fallback)
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], "-" + name, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }

            var env = Environment.GetEnvironmentVariable(EnvName(name));
            return string.IsNullOrEmpty(env) ? fallback : env;
        }

        private static bool Flag(string name) =>
            Environment.GetCommandLineArgs().Any(a => string.Equals(a, "-" + name, StringComparison.OrdinalIgnoreCase))
            || Environment.GetEnvironmentVariable(EnvName(name)) == "1";

        /// <summary>"qbTask" becomes "QB_TASK"; "qbNoSheets" becomes "QB_NO_SHEETS".</summary>
        private static string EnvName(string name)
        {
            var rest = name.Substring(2);
            var text = new System.Text.StringBuilder("QB");
            foreach (var c in rest)
            {
                if (char.IsUpper(c))
                {
                    text.Append('_');
                }

                text.Append(char.ToUpperInvariant(c));
            }

            return text.ToString();
        }
    }

    /// <summary>
    /// QB-0: what a capture or recording run is to do, written to Temp/QualityBar/job.json before play mode starts and
    /// read back after (the game's code may reload). Only the editor process that wrote it runs it, and it's deleted
    /// when the run ends, so a later press of Play never picks up an old job.
    /// </summary>
    [Serializable]
    internal sealed class QualityBarJob
    {
        public string kind;
        public int pid;
        public long startedTicks;
        public string task;
        public string phase;
        public string spotsPath;
        public string runPath;
        public string outDir;
        public string sheetDir;
        public string[] only;
        public string[] times;
        public float settleSeconds;
        public int width;
        public int height;
        public bool sheets;
        public string quality;
        public float timeoutMinutes;
        public bool exitWhenDone;
        public bool noAudio;
        public string frames;

        public static string FilePath => Path.Combine(QualityBar.ProjectRoot, "Temp", "QualityBar", "job.json");

        /// <summary>The folder the game's saves and options go to during a run (never the owner's).</summary>
        public static string ScratchFolder => Path.Combine(QualityBar.ProjectRoot, "Temp", "QualityBar", "game-data");

        public DateTime Started => new DateTime(startedTicks, DateTimeKind.Utc);

        /// <summary>"qb-0-silverdell-green-noon-before.png".</summary>
        public string ShotName(string spotSlug, string time) => $"qb-{task}-{spotSlug}-{time}-{phase}.png";

        public string SheetName(string time) => $"qb-{task}-{time}-{phase}-sheet.jpg";

        public string RunName => $"qb-{task}-run-{phase}";

        public void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllText(FilePath, JsonUtility.ToJson(this, true));
        }

        /// <summary>The job waiting for this editor, or null.</summary>
        public static QualityBarJob Pending()
        {
            if (!File.Exists(FilePath))
            {
                return null;
            }

            try
            {
                var job = JsonUtility.FromJson<QualityBarJob>(File.ReadAllText(FilePath));
                if (job == null || job.pid != System.Diagnostics.Process.GetCurrentProcess().Id)
                {
                    Delete();
                    return null;
                }

                return job;
            }
            catch (Exception)
            {
                Delete();
                return null;
            }
        }

        public static void Delete()
        {
            if (File.Exists(FilePath))
            {
                File.Delete(FilePath);
            }
        }
    }
}
