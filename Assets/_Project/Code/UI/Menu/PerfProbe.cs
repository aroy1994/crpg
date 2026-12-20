using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Data;
using Crpg.Game.Diagnostics;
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
    /// QB-11: every scene load is timed too (load request to the first frame drawn in the new scene, loading card
    /// included; over 10 s is marked SLOW), and <c>-perfsoak &lt;minutes&gt; [table path]</c> runs a memory soak instead:
    /// the party keeps touring the story scenes at one Quality level (<c>-perfquality medium</c>, or the current one)
    /// and a memory row is written every minute, with a climb verdict at the end. Like <c>-perftest</c> it needs no
    /// developer switch: it shows nothing in the game, starts only from an explicit launch flag, and writes only to the
    /// table path and its own save folder (inside <c>-saveRoot</c> when given).
    /// </summary>
    public sealed class PerfProbe : MonoBehaviour
    {
        public const string Flag = "-perftest";

        /// <summary>QB-11: <c>-perfsoak &lt;minutes&gt; [table path]</c>.</summary>
        public const string SoakFlag = "-perfsoak";

        /// <summary>QB-11: <c>-perfquality medium</c> or <c>medium,high</c>: the levels the perftest measures, or the soak's level.</summary>
        public const string QualityFlag = "-perfquality";

        /// <summary>QB-13: <c>-perfscenes Opening,Chapel,BurntMill</c>: only those story scenes (by their scene names or a part of one).</summary>
        public const string ScenesFlag = "-perfscenes";

        public static float SettleSeconds = 4f;
        public static float SampleSeconds = 10f;

        /// <summary>QB-11: how long the soak stays in each scene before travelling on.</summary>
        public static float SoakStaySeconds = 90f;

        /// <summary>A load that hasn't reached the new scene by then is recorded as a timeout and the tour moves on.</summary>
        public const float LoadTimeoutSeconds = 60f;

        /// <summary>The story scenes, in story order.</summary>
        public static readonly string[] Scenes =
        {
            SceneNames.Opening, SceneNames.Chapel, SceneNames.Silverdell, SceneNames.MineUpperWorkings,
            SceneNames.MineDeepWorks, SceneNames.MineBreach, SceneNames.BurntMill,
        };

        private const int ErrorSamples = 20;

        private readonly List<string> _rows = new List<string>();
        private readonly List<string> _loads = new List<string>();
        private readonly List<string> _errors = new List<string>();

        // QB-13: the hitch log: the slowest frames of every sample window, and a summary line per window.
        private readonly List<string> _hitches = new List<string>();
        private readonly List<string> _hitchSummary = new List<string>();
        private readonly HashSet<string> _errorSet = new HashSet<string>();
        private readonly List<MemorySample> _samples = new List<MemorySample>();
        private int _errorCount;
        private string _path;
        private double? _soakMinutes;

        // QB-11: the soak's per-minute sampler, run from Update so it keeps counting through scene loads.
        private bool _soaking;
        private float _soakStart;
        private float _sampleStart;
        private int _frames;
        private double _nextSampleMinute;
        private string _header;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void StartIfAsked()
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, Flag);
            var soakIndex = Array.IndexOf(args, SoakFlag);
            var soakMinutes = PerfArguments.Number(args, SoakFlag);
            if (index < 0 && soakMinutes == null)
            {
                return;
            }

            string path = null;
            if (index >= 0 && index + 1 < args.Length && !args[index + 1].StartsWith("-"))
            {
                path = args[index + 1];
            }
            else if (soakMinutes != null && soakIndex + 2 < args.Length && !args[soakIndex + 2].StartsWith("-"))
            {
                path = args[soakIndex + 2];
            }

            path = path ?? Path.Combine(Crpg.Game.Saves.DataFolder.Persistent(Application.persistentDataPath), soakMinutes != null ? "perfsoak.md" : "perftest.md");
            var host = new GameObject("Perf Probe");
            DontDestroyOnLoad(host);
            var probe = host.AddComponent<PerfProbe>();
            probe._path = path;
            probe._soakMinutes = soakMinutes;
        }

        private IEnumerator Start()
        {
            // QB-11: inside the test folder when one is given, so a run never writes beside the player's own files.
            var testFolder = Crpg.Game.Saves.DataFolder.Override;
            SaveService.FolderOverride = Path.Combine(testFolder ?? Application.temporaryCachePath, "perftest-saves");
            Application.runInBackground = true; // AA-2: keep measuring when the window isn't in front
            Application.logMessageReceived += (message, stack, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                {
                    // QB-11: count every error but keep only a few distinct ones, so a repeating error can't grow the
                    // probe's own memory during a two-hour soak.
                    _errorCount++;
                    var line = $"{SceneManager.GetActiveScene().name}: {message}";
                    if (_errors.Count < ErrorSamples && _errorSet.Add(line))
                    {
                        _errors.Add(line);
                    }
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

            var qualities = PerfArguments.Qualities(Environment.GetCommandLineArgs(), QualityFlag, GraphicsQuality.Levels);
            if (_soakMinutes != null)
            {
                // QB-11: the current level unless one is asked for.
                var level = Environment.GetCommandLineArgs().Contains(QualityFlag) ? qualities[0] : GraphicsQuality.Current;
                yield return Soak(party, _soakMinutes.Value, level);
                GraphicsQuality.Apply(GraphicsQuality.High);
                var soakText = SoakText(false);
                WriteTable(soakText);
                Debug.Log("PERFSOAK DONE\n" + soakText);
                Application.Quit(0);
                yield break;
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
            var tourScenes = PerfScenes.Pick(Environment.GetCommandLineArgs(), ScenesFlag, Scenes);
            if (tourScenes.Count < Scenes.Length)
            {
                header.AppendLine("Scenes: " + string.Join(", ", tourScenes) + " (" + ScenesFlag + ")");
                header.AppendLine();
            }

            if (Environment.GetCommandLineArgs().Contains("-perfquick"))
            {
                SettleSeconds = 3f;
                SampleSeconds = 6f;
            }

            header.AppendLine("| Scene | Place | Hour | Quality | Average fps | 1% low fps | Worst frame fps | Draw calls (avg) |");
            header.AppendLine("|---|---|---|---|---|---|---|---|");
            // QB-13 round 2: time every step of the frame while the tour runs. Round 3: not while the profiler records
            // (-profiler-enable): its capture names every step itself, and the extra steps would only clutter it.
            if (UnityEngine.Profiling.Profiler.enabled)
            {
                Debug.Log("PERFTEST the profiler is recording: the frame clock stays out");
            }
            else
            {
                PerfFrameClock.Install();
            }

            foreach (var hour in hours)
            {
                party.Clock.Advance(Crpg.Game.Exploration.TimeOfDay.MinutesUntilHour(party.Clock.Minutes, hour));
                foreach (var scene in tourScenes)
                {
                    yield return TravelTimed(scene);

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

                        foreach (var level in qualities.Reverse())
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

            PerfFrameClock.Uninstall();
            GraphicsQuality.Apply(GraphicsQuality.High);
            var text = header + string.Join(Environment.NewLine, _rows) + Environment.NewLine + Environment.NewLine
                + HitchText() + Environment.NewLine
                + LoadTable() + Environment.NewLine
                + ErrorsText();
            WriteTable(text);
            Debug.Log("PERFTEST DONE\n" + text);
            Application.Quit(0);
        }

        /// <summary>
        /// QB-11: travels to a scene and records how long it took, from the request to the first frame drawn with the
        /// new scene active and the party in it (the loading card is up through all of that). How long until the card
        /// has faded is noted beside it.
        /// </summary>
        private IEnumerator TravelTimed(string scene)
        {
            var start = Time.realtimeSinceStartup;
            GameSession.Travel(scene, null);
            while ((SceneManager.GetActiveScene().name != scene || FindAnyObjectByType<PartyController>() == null) && Time.realtimeSinceStartup - start < LoadTimeoutSeconds)
            {
                yield return null;
            }

            var arrived = SceneManager.GetActiveScene().name == scene;
            // The frame the scene became active in has been drawn by the time the next one's Update runs.
            yield return null;
            var firstFrame = Time.realtimeSinceStartup - start;
            while (Crpg.Unity.Interface.HudLayout.LoadingCardShown && Time.realtimeSinceStartup - start < LoadTimeoutSeconds)
            {
                yield return null;
            }

            var cardGone = Time.realtimeSinceStartup - start;
            var name = LoadingTips.PlaceName(ContentSource.Registry, scene);
            var mark = arrived ? PerfSoak.LoadMark(firstFrame) : "SLOW (timed out)";
            var at = _soaking ? $"{(Time.realtimeSinceStartup - _soakStart) / 60f:0} | " : "";
            _loads.Add($"| {at}{(string.IsNullOrEmpty(name) ? scene : name)} | {firstFrame:0.0} | {cardGone:0.0} | {mark} |");
            Debug.Log("PERFTEST LOAD " + _loads[_loads.Count - 1]);
        }

        private string LoadTable()
        {
            var text = new StringBuilder();
            text.AppendLine($"## Load times (limit {PerfSoak.SlowLoadSeconds:0} s)");
            text.AppendLine();
            text.AppendLine("Seconds from the travel request to the first frame drawn in the new scene (the loading card is up all that time); the card then fades.");
            text.AppendLine();
            text.AppendLine(_soaking || _soakMinutes != null ? "| Minute | Scene | Seconds | Card gone (s) | |" : "| Scene | Seconds | Card gone (s) | |");
            text.AppendLine(_soaking || _soakMinutes != null ? "|---|---|---|---|---|" : "|---|---|---|---|");
            text.AppendLine(string.Join(Environment.NewLine, _loads));
            text.AppendLine();
            text.AppendLine($"Slow loads: {_loads.Count(l => l.Contains("SLOW"))} of {_loads.Count}");
            return text.ToString();
        }

        /// <summary>QB-13: the hitch log: each window's summary, then its slowest frames with what came with them.</summary>
        private string HitchText()
        {
            var text = new StringBuilder();
            text.AppendLine("## Slowest frames");
            text.AppendLine();
            text.AppendLine($"Each sample window's {FrameHitches.Count} slowest frames, with what the probe saw in that frame: garbage collections, managed bytes allocated, the change in the managed heap, and the profiler counters this build has ({string.Join(", ", PerfRecorders.Found())}; n/a where it has none). A frame over {FrameHitches.SlowFrameMs:0} ms is under 50 fps.");
            text.AppendLine();
            text.AppendLine("Where the time went: \"loop\" is the frame's costliest steps timed by stopwatch (Unity's player loop, over 1 ms; the time between frames counts to the step before it), \"markers\" the profiler markers this build has (over 1 ms: " + (PerfRecorders.PhasesFound().Count > 0 ? string.Join(", ", PerfRecorders.PhasesFound()) : "none") + ").");
            text.AppendLine();
            text.AppendLine(FrameHitches.SummaryHeader);
            text.AppendLine(FrameHitches.SummaryRule);
            text.AppendLine(string.Join(Environment.NewLine, _hitchSummary));
            text.AppendLine();
            text.AppendLine(FrameHitches.TableHeader);
            text.AppendLine(FrameHitches.TableRule);
            text.AppendLine(string.Join(Environment.NewLine, _hitches));
            return text.ToString();
        }

        private string ErrorsText() =>
            $"Errors logged during the tour: {_errorCount}" + Environment.NewLine
            + string.Concat(_errors.Select(e => "- " + e + Environment.NewLine));

        private void WriteTable(string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path)));
            File.WriteAllText(_path, text);
        }

        /// <summary>
        /// QB-11: tours the story scenes over and over at one Quality level for the given minutes, the camera circling
        /// the party as in the frame-rate tour; Update takes a memory row every minute and rewrites the table, so a
        /// crash still leaves the rows so far.
        /// </summary>
        private IEnumerator Soak(Crpg.Game.Party.PartyState party, double minutes, string level)
        {
            GraphicsQuality.Apply(level);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            var header = new StringBuilder();
            header.AppendLine($"# Memory soak: {GameLog.VersionLine}");
            header.AppendLine();
            header.AppendLine($"{minutes:0} minutes touring the story scenes ({SoakStaySeconds:0} s each) · Quality {GraphicsQuality.Label(GraphicsQuality.Current)} · {SystemInfo.graphicsDeviceName} · {SystemInfo.processorType} · {SystemInfo.systemMemorySize} MB · {Screen.width}×{Screen.height} · vsync off · {DateTime.Now:yyyy-MM-dd HH:mm}");
            header.AppendLine();
            header.AppendLine("Party: " + string.Join(", ", party.Members.Select(m => m.Name)) + (Environment.GetCommandLineArgs().Contains("-perfheroes") ? " (four generated heroes)" : ""));
            header.AppendLine();
            _header = header.ToString();

            _soakStart = Time.realtimeSinceStartup;
            _sampleStart = _soakStart;
            _frames = 0;
            _nextSampleMinute = 1.0;
            _soaking = true;
            var next = 0;
            while (SoakElapsedMinutes < minutes)
            {
                yield return TravelTimed(Scenes[next++ % Scenes.Length]);
                var rig = FindAnyObjectByType<IsometricCameraRig>();
                var leader = FindAnyObjectByType<PartyController>()?.Leader;
                var centre = leader != null ? leader.transform.position : Vector3.zero;
                var stay = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - stay < SoakStaySeconds && SoakElapsedMinutes < minutes)
                {
                    var angle = (Time.realtimeSinceStartup - stay) / SampleSeconds * Mathf.PI * 2f;
                    rig?.LookAt(centre + (new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 12f));
                    yield return null;
                }
            }

            _soaking = false;
            // The last row, unless one was taken in the last half minute.
            if (_samples.Count == 0 || SoakElapsedMinutes - _samples[_samples.Count - 1].Minutes > 0.5)
            {
                TakeSample();
            }
        }

        private double SoakElapsedMinutes => (Time.realtimeSinceStartup - _soakStart) / 60.0;

        private void Update()
        {
            if (!_soaking)
            {
                return;
            }

            _frames++;
            if (SoakElapsedMinutes >= _nextSampleMinute)
            {
                TakeSample();
                _nextSampleMinute += 1.0;
                WriteTable(SoakText(true));
            }
        }

        private void TakeSample()
        {
            var now = Time.realtimeSinceStartup;
            var fps = _frames / Math.Max(0.001, now - _sampleStart);
            _frames = 0;
            _sampleStart = now;
            long workingSet;
            using (var process = System.Diagnostics.Process.GetCurrentProcess())
            {
                workingSet = process.WorkingSet64;
            }

            var sample = new MemorySample(
                SoakElapsedMinutes,
                SceneManager.GetActiveScene().name,
                UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong(),
                UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong(),
                GC.GetTotalMemory(false),
                UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong(),
                workingSet,
                fps);
            _samples.Add(sample);
            Debug.Log($"PERFSOAK {sample.Minutes:0.0} min · {sample.Scene} · allocated {PerfSoak.Mbs(sample.Allocated)} MB · working set {PerfSoak.Mbs(sample.WorkingSet)} MB · {sample.Fps:0} fps");
        }

        private string SoakText(bool running)
        {
            var text = new StringBuilder(_header ?? "");
            text.AppendLine(running ? $"**Running** ({_samples.Count} minute(s) so far; the verdict is written at the end.)" : PerfSoak.Verdict(_samples).ToMarkdown());
            text.AppendLine();
            text.AppendLine("## Memory, every minute (MB)");
            text.AppendLine();
            text.AppendLine("| Minute | Scene | Unity allocated | Unity reserved | GC heap | Mono used | Working set | fps |");
            text.AppendLine("|---|---|---|---|---|---|---|---|");
            foreach (var s in _samples)
            {
                text.AppendLine($"| {s.Minutes:0.0} | {s.Scene} | {PerfSoak.Mbs(s.Allocated)} | {PerfSoak.Mbs(s.Reserved)} | {PerfSoak.Mbs(s.Managed)} | {PerfSoak.Mbs(s.MonoUsed)} | {PerfSoak.Mbs(s.WorkingSet)} | {s.Fps:0} |");
            }

            text.AppendLine();
            text.Append(LoadTable());
            text.AppendLine();
            text.Append(ErrorsText());
            return text.ToString();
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

        /// <summary>QB-13 round 2: where the last frame's time went, for the hitch table.</summary>
        private static string Note(PerfRecorders recorders)
        {
            var parts = new List<string>(2);
            var loop = PerfFrameClock.LastTop(3, 1.0);
            if (loop.Length > 0)
            {
                parts.Add("loop: " + loop);
            }

            var markers = recorders.PhaseNote(4, 1.0);
            if (markers.Length > 0)
            {
                parts.Add("markers: " + markers);
            }

            return parts.Count > 0 ? string.Join("; ", parts) : null;
        }

        private IEnumerator Measure(string scene, string level, string place, int hour)
        {
            var rig = FindAnyObjectByType<IsometricCameraRig>();
            var leader = FindAnyObjectByType<PartyController>()?.Leader;
            var centre = leader != null ? leader.transform.position : Vector3.zero;
            // QB-13: room for every frame up front, so the probe's own lists don't allocate inside the window it measures.
            var frames = new List<FrameSample>(8192);
            var drawCalls = new List<long>(8192);
            using (var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"))
            using (var recorders = new PerfRecorders())
            {
                var start = Time.realtimeSinceStartup;
                var collections = GC.CollectionCount(0);
                var allocated = GC.GetAllocatedBytesForCurrentThread();
                var heap = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
                var slowSoFar = new SlowestSoFar(FrameHitches.Count + 1);
                // Round 3: the window's frame numbers, for reading a profiler capture of the run (Crpg.Editor.ProfileDump).
                var firstFrame = Time.frameCount + 1;
                while (Time.realtimeSinceStartup - start < SampleSeconds)
                {
                    // A slow circle round the party, about 12 m out, so the wall fader and the crowd are all in play.
                    var angle = (Time.realtimeSinceStartup - start) / SampleSeconds * Mathf.PI * 2f;
                    rig?.LookAt(centre + (new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 12f));
                    yield return null;
                    var nowCollections = GC.CollectionCount(0);
                    var nowAllocated = GC.GetAllocatedBytesForCurrentThread();
                    var nowHeap = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
                    // The profiler's own count of the frame's allocations when the build has it (it covers every thread).
                    // Round 2: this player's Mono answers 0 for the thread's count, so without the counter it is "n/a" (the heap's growth stands in).
                    var allocatedInFrame = recorders.Has(PerfRecorders.GcAllocated) ? recorders.Value(PerfRecorders.GcAllocated)
                        : nowAllocated == 0 ? FrameHitches.Missing : nowAllocated - allocated;
                    // Round 2: the note (which allocates) only for a frame that may end up among the slowest.
                    var note = slowSoFar.Enters(Time.unscaledDeltaTime) ? Note(recorders) : null;
                    frames.Add(new FrameSample(
                        Time.unscaledDeltaTime,
                        Time.realtimeSinceStartup - start,
                        nowCollections - collections,
                        allocatedInFrame,
                        nowHeap - heap,
                        recorders.Ms(PerfRecorders.ShaderCompile),
                        recorders.Ms(PerfRecorders.ShaderParse),
                        recorders.Ms(PerfRecorders.GcCollect),
                        recorders.Ms(PerfRecorders.PresentWait),
                        recorders.Ms(PerfRecorders.MainThread),
                        draws.Valid ? draws.LastValue : FrameHitches.Missing,
                        note));
                    collections = nowCollections;
                    allocated = nowAllocated;
                    heap = nowHeap;
                    if (draws.Valid)
                    {
                        drawCalls.Add(draws.LastValue);
                    }
                }

                Debug.Log(ProfileWindows.Line(scene, level, firstFrame, Time.frameCount));
            }

            // The first frame after the settle can include leftovers of the load; skip it.
            if (frames.Count > 1)
            {
                frames.RemoveAt(0);
            }

            var times = frames.Select(f => (float)f.Seconds).ToList();
            var average = times.Count / times.Sum();
            var slowest = times.OrderByDescending(t => t).ToList();
            var onePercent = slowest.Take(Math.Max(1, slowest.Count / 100)).Average();
            var draw = drawCalls.Count > 0 ? drawCalls.Average().ToString("0") : "n/a";
            var name = LoadingTips.PlaceName(ContentSource.Registry, scene);
            _rows.Add($"| {(string.IsNullOrEmpty(name) ? scene : name)} | {place} | {hour:00}:00 | {GraphicsQuality.Label(level)} | {average:0} | {1f / onePercent:0} | {1f / slowest[0]:0} | {draw} |");
            Debug.Log("PERFTEST " + _rows[_rows.Count - 1]);
            // QB-13: the hitch log (and into the player log as it goes, so a crashed run still shows it).
            var label = string.IsNullOrEmpty(name) ? scene : name;
            var placeHour = $"{place} {hour:00}:00";
            _hitchSummary.Add(FrameHitches.SummaryRow(label, placeHour, GraphicsQuality.Label(level), frames));
            Debug.Log("PERFTEST HITCHES " + _hitchSummary[_hitchSummary.Count - 1]);
            foreach (var row in FrameHitches.Rows(label, placeHour, GraphicsQuality.Label(level), FrameHitches.Slowest(frames)))
            {
                _hitches.Add(row);
                Debug.Log("PERFTEST HITCH " + row);
            }
        }
    }
}
