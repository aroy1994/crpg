using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

namespace Crpg.Editor
{
    /// <summary>
    /// QB-0: runs a quality-bar job once play mode has started. The job's steps are a coroutine stepped once a frame
    /// from a hook at the start of PostLateUpdate: after every Update and LateUpdate (so the camera rig has placed the
    /// camera and the ground cover has queued its grass for this frame), before the frame's own rendering. A shot
    /// rendered there sees what the player would see that frame. A watchdog ends a job that runs past its time.
    /// </summary>
    [InitializeOnLoad]
    internal static class QualityBarDriver
    {
        private static QualityBarJob _job;
        private static QualityBarLog _log;
        private static Routine _routine;
        private static DateTime? _armedAt;
        private static bool _finishing;

        /// <summary>Called once a frame before the routine steps (the recorder adds its frame grab here).</summary>
        public static Action PerFrame;

        /// <summary>What the job ends with (the routine sets it).</summary>
        public static int ExitCode { get; set; }

        static QualityBarDriver()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += Watch;
            if (EditorApplication.isPlaying)
            {
                EditorApplication.delayCall += TryBegin;
            }
        }

        /// <summary>The job has been written and Play pressed: if play mode never comes, the watchdog ends it.</summary>
        public static void Armed(QualityBarJob job)
        {
            _armedAt = DateTime.UtcNow;
            _job = null;
            _routine = null;
            _finishing = false;
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                TryBegin();
            }
            else if (change == PlayModeStateChange.ExitingPlayMode && _routine != null && !_finishing)
            {
                _log?.Line("Play mode was stopped before the job finished.");
                Finish(QualityBar.ExitError);
            }
        }

        private static void TryBegin()
        {
            if (_routine != null || !EditorApplication.isPlaying)
            {
                return;
            }

            var job = QualityBarJob.Pending();
            if (job == null)
            {
                return;
            }

            _armedAt = null;
            _job = job;
            _finishing = false;
            ExitCode = QualityBar.ExitOk;
            _log = new QualityBarLog(Path.Combine(job.outDir, $"qb-{job.task}-{job.SetTag}{job.kind}-{job.phase}.log"));
            _log.Line($"{job.kind}: task {job.task}, set {job.set ?? "slice"}, {job.phase}; times {string.Join(",", job.times ?? new string[0])}; {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}); batch mode {Application.isBatchMode}");
            try
            {
                QualityBarGame.SetUp(job, _log);
                var steps = job.kind == QualityBar.KindRun ? QualityBarRun.Run(job, _log) : QualityBarCapture.Run(job, _log);
                _routine = new Routine(steps);
                InstallHook();
            }
            catch (Exception e)
            {
                _log.Line("Couldn't start: " + e);
                Finish(QualityBar.ExitError);
            }
        }

        private static void Tick()
        {
            if (_routine == null || _finishing || !EditorApplication.isPlaying)
            {
                return;
            }

            try
            {
                PerFrame?.Invoke();
                if (!_routine.Step())
                {
                    Finish(ExitCode);
                }
            }
            catch (Exception e)
            {
                _log?.Line("Failed: " + e);
                Finish(QualityBar.ExitError);
            }
        }

        private static void Watch()
        {
            if (_finishing)
            {
                return;
            }

            if (_armedAt.HasValue && !EditorApplication.isPlayingOrWillChangePlaymode && (DateTime.UtcNow - _armedAt.Value).TotalMinutes > 5)
            {
                // Play mode never started (or stopped at once): don't leave a batch editor running for ever.
                Debug.LogError("[QB] Play mode didn't start.");
                _armedAt = null;
                QualityBarJob.Delete();
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(QualityBar.ExitError);
                }

                return;
            }

            if (_job != null && _routine != null && (DateTime.UtcNow - _job.Started).TotalMinutes > _job.timeoutMinutes)
            {
                _log?.Line($"Timed out after {_job.timeoutMinutes} minutes.");
                Finish(QualityBar.ExitTimedOut);
            }
        }

        private static void Finish(int code)
        {
            if (_finishing)
            {
                return;
            }

            _finishing = true;
            var job = _job;
            try
            {
                PerFrame = null;
                QualityBarRun.Abort();
                QualityBarGame.TearDown();
            }
            catch (Exception e)
            {
                _log?.Line("Tidying up failed: " + e.Message);
            }

            RemoveHook();
            QualityBarJob.Delete();
            _log?.Line($"Exit code {code} ({(code == QualityBar.ExitOk ? "all good" : code == QualityBar.ExitShotsFailed ? "shots failed or blank" : code == QualityBar.ExitTimedOut ? "timed out" : "error")}).");
            _log?.Close();
            _routine = null;
            _job = null;
            if (job != null && job.exitWhenDone)
            {
                EditorApplication.delayCall += () => EditorApplication.Exit(code);
            }
            else
            {
                EditorApplication.delayCall += () => EditorApplication.isPlaying = false;
            }
        }

        // ---- The PostLateUpdate hook ----

        private struct QualityBarTick
        {
        }

        private static void InstallHook()
        {
            var loop = PlayerLoop.GetCurrentPlayerLoop();
            for (var i = 0; i < loop.subSystemList.Length; i++)
            {
                if (loop.subSystemList[i].type != typeof(PostLateUpdate))
                {
                    continue;
                }

                var phase = loop.subSystemList[i];
                var systems = (phase.subSystemList ?? new PlayerLoopSystem[0]).Where(s => s.type != typeof(QualityBarTick)).ToList();
                systems.Insert(0, new PlayerLoopSystem { type = typeof(QualityBarTick), updateDelegate = Tick });
                phase.subSystemList = systems.ToArray();
                loop.subSystemList[i] = phase;
            }

            PlayerLoop.SetPlayerLoop(loop);
        }

        private static void RemoveHook()
        {
            var loop = PlayerLoop.GetCurrentPlayerLoop();
            for (var i = 0; i < loop.subSystemList.Length; i++)
            {
                var phase = loop.subSystemList[i];
                if (phase.subSystemList != null && phase.subSystemList.Any(s => s.type == typeof(QualityBarTick)))
                {
                    phase.subSystemList = phase.subSystemList.Where(s => s.type != typeof(QualityBarTick)).ToArray();
                    loop.subSystemList[i] = phase;
                }
            }

            PlayerLoop.SetPlayerLoop(loop);
        }
    }

    /// <summary>A coroutine stepped by hand: yield null for the next frame, a nested IEnumerator, or a wait.</summary>
    internal sealed class Routine
    {
        private readonly Stack<IEnumerator> _stack = new Stack<IEnumerator>();
        private float _untilReal = float.MinValue;
        private float _untilGame = float.MinValue;

        public Routine(IEnumerator root) => _stack.Push(root);

        /// <summary>Runs until the next yield; false once it's finished.</summary>
        public bool Step()
        {
            if (Time.realtimeSinceStartup < _untilReal || Time.time < _untilGame)
            {
                return true;
            }

            while (_stack.Count > 0)
            {
                var top = _stack.Peek();
                if (!top.MoveNext())
                {
                    _stack.Pop();
                    continue;
                }

                switch (top.Current)
                {
                    case IEnumerator nested:
                        _stack.Push(nested);
                        continue;
                    case WaitReal wait:
                        _untilReal = Time.realtimeSinceStartup + wait.Seconds;
                        return true;
                    case WaitGame wait:
                        _untilGame = Time.time + wait.Seconds;
                        return true;
                    default:
                        return true;
                }
            }

            return false;
        }
    }

    /// <summary>Wait this many real seconds.</summary>
    internal sealed class WaitReal
    {
        public WaitReal(float seconds) => Seconds = seconds;

        public float Seconds { get; }
    }

    /// <summary>Wait this many game seconds (the recorded walk runs on a fixed frame rate, so game time is film time).</summary>
    internal sealed class WaitGame
    {
        public WaitGame(float seconds) => Seconds = seconds;

        public float Seconds { get; }
    }

    /// <summary>The job's log: a line per step to the Unity log (prefixed [QB]) and to a file in the output folder.</summary>
    internal sealed class QualityBarLog
    {
        private readonly StreamWriter _file;

        public QualityBarLog(string path)
        {
            Path = path;
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            _file = new StreamWriter(path, false) { AutoFlush = true };
        }

        public string Path { get; }

        public void Line(string text)
        {
            var line = $"{DateTime.Now:HH:mm:ss} {text}";
            Debug.Log("[QB] " + text);
            _file?.WriteLine(line);
        }

        public void Close() => _file?.Dispose();
    }
}
