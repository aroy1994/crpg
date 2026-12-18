using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Data;
using Crpg.Unity.Content;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

namespace Crpg.UI.Menu
{
    /// <summary>
    /// FF-17: a long unattended run of the valley, in the built game: <c>Crpg.exe -soaktest [minutes] [table path]</c>.
    /// A four-person party walks between the valley's areas while the clock runs (ten game minutes every ten seconds, so
    /// the townsfolk's schedules turn over), the weather changes every five minutes, and the game quicksaves every 15
    /// minutes. Every minute it records memory (managed, Unity's total, the process) and the frame rate; errors are
    /// counted. The table goes to the path given, or to the data folder.
    /// </summary>
    public sealed class SoakProbe : MonoBehaviour
    {
        public const string Flag = "-soaktest";

        private static readonly Crpg.Game.World.WeatherKind[] Weathers =
        {
            Crpg.Game.World.WeatherKind.Clear, Crpg.Game.World.WeatherKind.Overcast, Crpg.Game.World.WeatherKind.Rain, Crpg.Game.World.WeatherKind.Fog,
        };

        private readonly List<string> _errors = new List<string>();
        private string _path;
        private float _minutes = 120f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void StartIfAsked()
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, Flag);
            if (index < 0)
            {
                return;
            }

            var host = new GameObject("Soak Probe");
            DontDestroyOnLoad(host);
            var probe = host.AddComponent<SoakProbe>();
            var next = index + 1;
            if (next < args.Length && float.TryParse(args[next], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var minutes))
            {
                probe._minutes = minutes;
                next++;
            }

            probe._path = next < args.Length && !args[next].StartsWith("-") ? args[next] : Path.Combine(Crpg.Game.Saves.DataFolder.Persistent(Application.persistentDataPath), "soaktest.md");
        }

        private IEnumerator Start()
        {
            SaveService.FolderOverride = Path.Combine(Application.temporaryCachePath, "soaktest-saves");
            Application.runInBackground = true;
            Application.logMessageReceived += (message, stack, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                {
                    _errors.Add(message);
                }
            };
            yield return null;
            var registry = ContentSource.Registry;
            var party = GameSession.NewGame(registry.Get<BuildData>("build.quickstart-fighter").Clone());
            foreach (var flag in new[] { "flag.m1-start", "flag.m1-arrived", "flag.m1-blast", "flag.m1-marked", "flag.m1-escaped", "flag.m1-woke", "flag.m2-leads-done" })
            {
                party.Flags.Set(flag, true);
            }

            foreach (var companion in new[] { "companion.wren-ashby", "companion.tobias-underhill", "companion.aurelian-vance" })
            {
                party.JoinParty(companion);
            }

            Crpg.Game.Settings.GameplayOptions.Hints = false;
            Crpg.Game.Settings.GameplayOptions.Weather = true;
            QualitySettings.vSyncCount = 1;
            GameSession.Travel(SceneNames.Silverdell, null);
            var waited = Time.realtimeSinceStartup;
            while ((SceneManager.GetActiveScene().name != SceneNames.Silverdell || FindAnyObjectByType<PartyController>() == null) && Time.realtimeSinceStartup - waited < 60f)
            {
                yield return null;
            }

            var spots = FindObjectsByType<Crpg.Unity.Exploration.AreaZone>(FindObjectsSortMode.None)
                .Where(z => !z.CoversEverything && z.Size.x * z.Size.z > 400f).Select(z => z.transform.position).ToList();
            var rows = new List<string>();
            var start = Time.realtimeSinceStartup;
            var nextMinute = 0f;
            var nextSave = 15f;
            var nextWeather = 5f;
            var nextWalk = 0f;
            var nextClock = 0f;
            var saves = 0;
            var frames = 0;
            var frameStart = Time.realtimeSinceStartup;
            long firstManaged = 0, firstTotal = 0, firstProcess = 0;
            var weather = 0;
            var spot = 0;
            while (true)
            {
                var minutes = (Time.realtimeSinceStartup - start) / 60f;
                if (minutes >= _minutes)
                {
                    break;
                }

                frames++;
                if (minutes >= nextClock / 60f)
                {
                    // Ten game minutes every ten real seconds.
                    party.Clock.Advance(10);
                    nextClock += 10f;
                }

                if (minutes >= nextWeather)
                {
                    weather = (weather + 1) % Weathers.Length;
                    party.WeatherOverride = Weathers[weather];
                    nextWeather += 5f;
                }

                if (minutes >= nextWalk && spots.Count > 0)
                {
                    var controller = FindAnyObjectByType<PartyController>();
                    if (controller != null && UnityEngine.AI.NavMesh.SamplePosition(spots[spot % spots.Count], out var hit, 12f, UnityEngine.AI.NavMesh.AllAreas))
                    {
                        controller.Leader?.Agent.SetDestination(hit.position);
                    }

                    spot++;
                    nextWalk += 1.5f;
                }

                if (minutes >= nextSave && SaveService.Instance != null)
                {
                    SaveService.Instance.QuickSave();
                    saves++;
                    nextSave += 15f;
                }

                if (minutes >= nextMinute)
                {
                    var fps = frames / Mathf.Max(0.001f, Time.realtimeSinceStartup - frameStart);
                    frames = 0;
                    frameStart = Time.realtimeSinceStartup;
                    var managed = GC.GetTotalMemory(false) / (1024 * 1024);
                    var total = Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);
                    var process = System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64 / (1024 * 1024);
                    // The first ten minutes are the warm-up (shaders, pools, the first save); growth is measured from there.
                    if (nextMinute == 10f)
                    {
                        firstManaged = managed;
                        firstTotal = total;
                        firstProcess = process;
                    }

                    if (nextMinute % 5f == 0f)
                    {
                        rows.Add($"| {nextMinute:0} | {party.Clock.Minutes / 60 % 24:00}:{party.Clock.Minutes % 60:00} | {Weathers[weather]} | {fps:0} | {managed} | {total} | {process} | {_errors.Count} |");
                    }

                    nextMinute += 1f;
                }

                yield return null;
            }

            long lastManaged = GC.GetTotalMemory(false) / (1024 * 1024);
            long lastTotal = Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);
            long lastProcess = System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64 / (1024 * 1024);
            string Growth(long from, long to) => from <= 0 ? "n/a" : $"{(to - from) * 100f / from:+0.0;-0.0}%";
            var text = new StringBuilder();
            text.AppendLine($"# Soak test: {GameLog.VersionLine}");
            text.AppendLine();
            text.AppendLine($"{_minutes:0} minutes in Silverdell · {SystemInfo.graphicsDeviceName} · {Screen.width}×{Screen.height} · vsync on · {DateTime.Now:yyyy-MM-dd HH:mm}");
            text.AppendLine($"Quicksaves: {saves} · errors: {_errors.Count} · memory growth from minute 10: managed {Growth(firstManaged, lastManaged)}, Unity total {Growth(firstTotal, lastTotal)}, process {Growth(firstProcess, lastProcess)}");
            text.AppendLine();
            text.AppendLine("| Minute | Game time | Weather | fps | Managed MB | Unity total MB | Process MB | Errors so far |");
            text.AppendLine("|---|---|---|---|---|---|---|---|");
            text.AppendLine(string.Join(Environment.NewLine, rows));
            text.AppendLine();
            text.Append(string.Concat(_errors.Distinct().Take(20).Select(e => "- " + e + Environment.NewLine)));
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path)));
            File.WriteAllText(_path, text.ToString());
            Debug.Log("SOAKTEST DONE\n" + text);
            Application.Quit(0);
        }
    }
}
