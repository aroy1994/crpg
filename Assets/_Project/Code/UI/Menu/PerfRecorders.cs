using System;
using System.Collections.Generic;
using Crpg.Game.Diagnostics;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;

namespace Crpg.UI.Menu
{
    /// <summary>
    /// QB-13: the profiler counters the frame-rate tour reads every frame of a sample window, for its hitch log. Each is
    /// looked up by name among the counters this build offers (a release build has fewer than the editor, and Unity
    /// renames markers between versions), so a missing one reads as <see cref="FrameHitches.Missing"/> instead of failing.
    /// </summary>
    internal sealed class PerfRecorders : IDisposable
    {
        public const int ShaderCompile = 0;
        public const int ShaderParse = 1;
        public const int GcCollect = 2;
        public const int PresentWait = 3;
        public const int MainThread = 4;
        public const int GcAllocated = 5;

        // The names each counter goes by, the first the build has wins.
        private static readonly string[][] Wanted =
        {
            new[] { "Shader.CreateGPUProgram", "CreateGPUProgram" },
            new[] { "Shader.Parse" },
            new[] { "GC.Collect" },
            new[] { "Gfx.WaitForPresentOnGfxThread", "Gfx.WaitForPresent" },
            new[] { "Main Thread" },
            new[] { "GC Allocated In Frame" },
        };

        /// <summary>
        /// Round 2: the big steps of the main thread's frame, read as a note on the slow frames when the build has them
        /// (a release build has few profiler markers; the stopwatch clock, PerfFrameClock, covers the rest).
        /// </summary>
        private static readonly string[] Phases =
        {
            "PlayerLoop", "Update.ScriptRunBehaviourUpdate", "PreLateUpdate.ScriptRunBehaviourLateUpdate",
            "Update.ScriptRunDelayedDynamicFrameRate", "PostLateUpdate.FinishFrameRendering", "RenderPipelineManager.DoRenderLoop_Internal",
            "Inl_UniversalRenderPipeline.RenderSingleCameraInternal", "Camera.Render", "CullScriptable", "Culling",
            "Shadows.RenderShadowMap", "MainLightShadow", "AdditionalLightsShadow", "ParticleSystem.Update", "ParticleSystem.EndUpdateAll",
            "ParticleSystem.ScheduleGeometryJobs", "Physics.Simulate", "Physics.SyncColliderTransform", "Animators.Update", "Director.ProcessFrame",
            "PreLateUpdate.DirectorUpdateAnimationBegin", "PostLateUpdate.UpdateAudio", "AudioManager.Update", "Audio.Update",
            "Gfx.WaitForRenderThread", "Gfx.WaitForGfxCommandsFromMainThread", "Gfx.ProcessCommands", "ReflectionProbes.RenderProbe",
            "Loading.ReadObject", "Loading.AwakeFromLoad", "NavMeshManager", "UIElementsUpdatePanels", "UIR.Update",
        };

        private static Dictionary<string, ProfilerRecorderHandle> _available;
        private readonly List<(string Name, ProfilerRecorder Recorder)> _phases = new List<(string, ProfilerRecorder)>();

        private readonly ProfilerRecorder[] _recorders = new ProfilerRecorder[Wanted.Length];
        private readonly bool[] _valid = new bool[Wanted.Length];

        public PerfRecorders()
        {
            var available = Available();
            for (var i = 0; i < Wanted.Length; i++)
            {
                foreach (var name in Wanted[i])
                {
                    if (available.TryGetValue(name, out var handle))
                    {
                        _recorders[i] = new ProfilerRecorder(handle, 1, ProfilerRecorderOptions.Default);
                        _recorders[i].Start();
                        _valid[i] = true;
                        break;
                    }
                }
            }

            foreach (var name in Phases)
            {
                if (available.TryGetValue(name, out var handle) && ProfilerRecorderHandle.GetDescription(handle).UnitType == ProfilerMarkerDataUnit.TimeNanoseconds)
                {
                    var recorder = new ProfilerRecorder(handle, 1, ProfilerRecorderOptions.Default);
                    recorder.Start();
                    _phases.Add((name, recorder));
                }
            }
        }

        /// <summary>Round 2: the phase markers this build has.</summary>
        public static IReadOnlyList<string> PhasesFound()
        {
            var available = Available();
            var found = new List<string>();
            foreach (var name in Phases)
            {
                if (available.ContainsKey(name))
                {
                    found.Add(name);
                }
            }

            return found;
        }

        /// <summary>Round 2: the last frame's phase markers over <paramref name="minMs"/>, costliest first, as "Name 3.2, ..." (allocates: slow frames only).</summary>
        public string PhaseNote(int count, double minMs)
        {
            var names = new string[_phases.Count];
            var ticks = new long[_phases.Count];
            var perMs = System.Diagnostics.Stopwatch.Frequency / 1000.0;
            for (var i = 0; i < _phases.Count; i++)
            {
                names[i] = _phases[i].Name;
                // Nanoseconds to stopwatch ticks, so the one formatter serves both.
                ticks[i] = _phases[i].Recorder.Valid ? (long)(_phases[i].Recorder.LastValue / 1e6 * perMs) : 0;
            }

            return FrameHitches.Top(names, ticks, names.Length, count, minMs);
        }

        /// <summary>The counters found in this build, by the name used (for the table's note).</summary>
        public static IReadOnlyList<string> Found()
        {
            var available = Available();
            var found = new List<string>();
            foreach (var names in Wanted)
            {
                foreach (var name in names)
                {
                    if (available.ContainsKey(name))
                    {
                        found.Add(name);
                        break;
                    }
                }
            }

            return found;
        }

        /// <summary>The last frame's value of a timing counter in milliseconds, or <see cref="FrameHitches.Missing"/>.</summary>
        public double Ms(int which) => Has(which) ? _recorders[which].LastValue / 1e6 : FrameHitches.Missing;

        /// <summary>The last frame's raw value of a counter (bytes, counts), or <see cref="FrameHitches.Missing"/>.</summary>
        public long Value(int which) => Has(which) ? _recorders[which].LastValue : FrameHitches.Missing;

        public bool Has(int which) => _valid[which] && _recorders[which].Valid;

        public void Dispose()
        {
            for (var i = 0; i < _recorders.Length; i++)
            {
                if (_valid[i])
                {
                    _recorders[i].Dispose();
                    _valid[i] = false;
                }
            }

            foreach (var (_, recorder) in _phases)
            {
                recorder.Dispose();
            }

            _phases.Clear();
        }

        // Looked up once: the list holds every marker and counter the build has, a few thousand.
        private static Dictionary<string, ProfilerRecorderHandle> Available()
        {
            if (_available != null)
            {
                return _available;
            }

            _available = new Dictionary<string, ProfilerRecorderHandle>(StringComparer.Ordinal);
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            foreach (var handle in handles)
            {
                var name = ProfilerRecorderHandle.GetDescription(handle).Name;
                if (!string.IsNullOrEmpty(name) && !_available.ContainsKey(name))
                {
                    _available[name] = handle;
                }
            }

            return _available;
        }
    }
}
