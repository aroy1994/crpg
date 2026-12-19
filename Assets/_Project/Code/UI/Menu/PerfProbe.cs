using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Data;
using Crpg.Game.Story;
using Crpg.Unity.Content;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Settings;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Crpg.UI.Menu
{
    /// <summary>
    /// V-5: measures frame rate in every story scene, in the built game: <c>Crpg.exe -perftest [table path]</c>. A
    /// four-person party (after the opening, at midday, so Silverdell's crowd is out) visits each scene, the camera pans
    /// a slow circle around the party, and the frame times are recorded at each Quality level with vsync off. The
    /// table (average, 1% low and worst frame, draw calls) goes to the path given, or to the data folder.
    /// </summary>
    public sealed class PerfProbe : MonoBehaviour
    {
        public const string Flag = "-perftest";
        public static float SettleSeconds = 4f;
        public static float SampleSeconds = 10f;

        /// <summary>The story scenes, in story order.</summary>
        public static readonly string[] Scenes =
        {
            SceneNames.Opening, SceneNames.Chapel, SceneNames.Silverdell, SceneNames.MineUpperWorkings,
            SceneNames.MineDeepWorks, SceneNames.MineBreach, SceneNames.BurntMill,
        };

        private readonly List<string> _rows = new List<string>();
        private readonly List<string> _errors = new List<string>();
        private string _path;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void StartIfAsked()
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, Flag);
            if (index < 0)
            {
                return;
            }

            var path = index + 1 < args.Length && !args[index + 1].StartsWith("-") ? args[index + 1] : Path.Combine(Crpg.Game.Saves.DataFolder.Persistent(Application.persistentDataPath), "perftest.md");
            var host = new GameObject("Perf Probe");
            DontDestroyOnLoad(host);
            host.AddComponent<PerfProbe>()._path = path;
        }

        private IEnumerator Start()
        {
            SaveService.FolderOverride = Path.Combine(Application.temporaryCachePath, "perftest-saves");
            Application.runInBackground = true; // AA-2: keep measuring when the window isn't in front
            Application.logMessageReceived += (message, stack, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                {
                    _errors.Add($"{SceneManager.GetActiveScene().name}: {message}");
                }
            };
            yield return null;
            var registry = ContentSource.Registry;
            var party = GameSession.NewGame(registry.Get<BuildData>("build.quickstart-fighter").Clone());
            foreach (var flag in new[] { "flag.m1-start", "flag.m1-arrived", "flag.m1-blast", "flag.m1-marked", "flag.m1-escaped", "flag.m1-woke", "flag.m2-leads-done" })
            {
                party.Flags.Set(flag, true);
            }

            if (Environment.GetCommandLineArgs().Contains("-perfheroes"))
            {
                // HH-14: four generated (UMA) heroes instead of the companions' fixed models, the heaviest party to draw.
                foreach (var hero in new[] { "build.quickstart-rogue", "build.quickstart-cleric", "build.quickstart-sorcerer" })
                {
                    party.Add(registry.Get<BuildData>(hero).Clone());
                }
            }
            else
            {
                foreach (var companion in new[] { "companion.wren-ashby", "companion.tobias-underhill", "companion.aurelian-vance" })
                {
                    party.JoinParty(companion);
                }
            }

            party.Clock.Advance(Crpg.Game.Exploration.TimeOfDay.MinutesUntilHour(party.Clock.Minutes, 12));
            Crpg.Game.Settings.GameplayOptions.Hints = false;
            // DD-13: "-perfweather rain" (or overcast, fog) measures with that weather in the outdoor scenes.
            var weatherAt = Array.IndexOf(Environment.GetCommandLineArgs(), "-perfweather");
            if (weatherAt >= 0 && weatherAt + 1 < Environment.GetCommandLineArgs().Length
                && Enum.TryParse<Crpg.Game.World.WeatherKind>(Environment.GetCommandLineArgs()[weatherAt + 1], true, out var weather))
            {
                party.WeatherOverride = weather;
                Crpg.Game.Settings.GameplayOptions.Weather = true;
            }


            var header = new StringBuilder();
            header.AppendLine($"# Frame rate: {GameLog.VersionLine}");
            header.AppendLine();
            header.AppendLine($"{SystemInfo.graphicsDeviceName} · {SystemInfo.processorType} · {SystemInfo.systemMemorySize} MB · {Screen.width}×{Screen.height} · vsync off · {DateTime.Now:yyyy-MM-dd HH:mm}");
            header.AppendLine();
            header.AppendLine("Party: " + string.Join(", ", party.Members.Select(m => m.Name)) + (Environment.GetCommandLineArgs().Contains("-perfheroes") ? " (four generated heroes)" : ""));
            header.AppendLine();
            // FF-17: "-perfhours 8,14,21" measures each place at those hours; "-perfareas" also visits every area box
            // in a scene (the valley's fields, wood, graveyard, river...), not only where the party arrives; "-perfquick"
            // samples 6 s after a 3 s settle so the full table fits in about half an hour.
            var hours = new List<int> { 12 };
            var hoursAt = Array.IndexOf(Environment.GetCommandLineArgs(), "-perfhours");
            if (hoursAt >= 0 && hoursAt + 1 < Environment.GetCommandLineArgs().Length)
            {
                hours = Environment.GetCommandLineArgs()[hoursAt + 1].Split(',').Select(h => int.TryParse(h, out var n) ? n : -1).Where(n => n >= 0 && n < 24).ToList();
            }

            var areas = Environment.GetCommandLineArgs().Contains("-perfareas");
            if (Environment.GetCommandLineArgs().Contains("-perfquick"))
            {
                SettleSeconds = 3f;
                SampleSeconds = 6f;
            }

            header.AppendLine("| Scene | Place | Hour | Quality | Average fps | 1% low fps | Worst frame fps | Draw calls (avg) |");
            header.AppendLine("|---|---|---|---|---|---|---|---|");

            foreach (var hour in hours)
            {
                party.Clock.Advance(Crpg.Game.Exploration.TimeOfDay.MinutesUntilHour(party.Clock.Minutes, hour));
                foreach (var scene in Scenes)
                {
                    GameSession.Travel(scene, null);
                    var start = Time.realtimeSinceStartup;
                    while ((SceneManager.GetActiveScene().name != scene || FindAnyObjectByType<PartyController>() == null) && Time.realtimeSinceStartup - start < 60f)
                    {
                        yield return null;
                    }

                    var places = new List<(string name, Vector3? at)> { ("arrival", null) };
                    if (areas)
                    {
                        places.AddRange(FindObjectsByType<Crpg.Unity.Exploration.AreaZone>(FindObjectsSortMode.None)
                            .Where(z => !z.CoversEverything && z.Size.x * z.Size.z > 400f && registry.TryGet<AreaData>(z.AreaId, out _))
                            .GroupBy(z => z.AreaId).Select(g => g.OrderByDescending(z => z.Volume).First())
                            .OrderBy(z => z.AreaId).Select(z => (registry.Get<AreaData>(z.AreaId).Name, (Vector3?)z.transform.position)));
                    }

                    foreach (var (placeName, at) in places)
                    {
                        if (at.HasValue && !WarpParty(at.Value))
                        {
                            continue;
                        }

                        foreach (var level in GraphicsQuality.Levels.Reverse())
                        {
                            GraphicsQuality.Apply(level);
                            QualitySettings.vSyncCount = 0;
                            Application.targetFrameRate = -1;
                            yield return new WaitForSecondsRealtime(SettleSeconds);
                            yield return Measure(scene, level, placeName, hour);
                        }
                    }
                }
            }

            GraphicsQuality.Apply(GraphicsQuality.High);
            var text = header + string.Join(Environment.NewLine, _rows) + Environment.NewLine + Environment.NewLine
                + $"Errors logged during the tour: {_errors.Count}" + Environment.NewLine
                + string.Concat(_errors.Distinct().Take(20).Select(e => "- " + e + Environment.NewLine));
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path)));
            File.WriteAllText(_path, text);
            Debug.Log("PERFTEST DONE\n" + text);
            Application.Quit(0);
        }

        /// <summary>FF-17: the party to a walkable spot near a place (false if there is none).</summary>
        private static bool WarpParty(Vector3 at)
        {
            if (!UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 12f, UnityEngine.AI.NavMesh.AllAreas))
            {
                return false;
            }

            var members = FindAnyObjectByType<PartyController>().Members;
            for (var i = 0; i < members.Count; i++)
            {
                if (members[i].Agent.isOnNavMesh)
                {
                    members[i].Agent.Warp(hit.position + new Vector3(0f, 0f, i * 0.8f));
                }
            }

            return true;
        }

        private IEnumerator Measure(string scene, string level, string place, int hour)
        {
            var rig = FindAnyObjectByType<IsometricCameraRig>();
            var leader = FindAnyObjectByType<PartyController>()?.Leader;
            var centre = leader != null ? leader.transform.position : Vector3.zero;
            var times = new List<float>();
            var drawCalls = new List<long>();
            using (var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"))
            {
                var start = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - start < SampleSeconds)
                {
                    // A slow circle round the party, about 12 m out, so the wall fader and the crowd are all in play.
                    var angle = (Time.realtimeSinceStartup - start) / SampleSeconds * Mathf.PI * 2f;
                    rig?.LookAt(centre + (new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 12f));
                    yield return null;
                    times.Add(Time.unscaledDeltaTime);
                    if (draws.Valid)
                    {
                        drawCalls.Add(draws.LastValue);
                    }
                }
            }

            // The first frame after the settle can include leftovers of the load; skip it.
            times = times.Skip(1).ToList();
            var average = times.Count / times.Sum();
            var slowest = times.OrderByDescending(t => t).ToList();
            var onePercent = slowest.Take(Math.Max(1, slowest.Count / 100)).Average();
            var draw = drawCalls.Count > 0 ? drawCalls.Average().ToString("0") : "n/a";
            var name = LoadingTips.PlaceName(ContentSource.Registry, scene);
            _rows.Add($"| {(string.IsNullOrEmpty(name) ? scene : name)} | {place} | {hour:00}:00 | {GraphicsQuality.Label(level)} | {average:0} | {1f / onePercent:0} | {1f / slowest[0]:0} | {draw} |");
            Debug.Log("PERFTEST " + _rows[_rows.Count - 1]);
        }
    }
}
