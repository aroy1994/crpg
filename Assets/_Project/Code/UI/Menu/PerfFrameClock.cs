using System.Collections.Generic;
using System.Diagnostics;
using Crpg.Game.Diagnostics;
using UnityEngine.LowLevel;

namespace Crpg.UI.Menu
{
    /// <summary>
    /// QB-13 round 2: times every step of Unity's frame (the player loop: scripts' Update, animators, particles,
    /// physics, audio, rendering...) with the stopwatch, for the frame-rate tour's hitch log. A release build has no
    /// profiler markers for most of these, so a tiny timing step goes in before each one; the time from one to the next
    /// is that step's. Installed only by the tour (<c>-perftest</c>), and taken out again when it ends. At the start
    /// of each frame the frame just finished is closed. Round 3: left out while the profiler records (its capture names
    /// every step, scripts included).
    /// </summary>
    internal static class PerfFrameClock
    {
        private static readonly List<string> Names = new List<string>();
        private static long[] _running = new long[0];
        private static long[] _last = new long[0];
        private static int _current;
        private static long _stamp;
        private static PlayerLoopSystem? _original;

        public static bool Installed => _original.HasValue;

        // Marks the timing steps in the loop (Unity only needs a type to tell systems apart in tools).
        private struct PerfFrameClockStep
        {
        }

        public static void Install()
        {
            if (Installed)
            {
                return;
            }

            var loop = PlayerLoop.GetCurrentPlayerLoop();
            _original = loop;
            Names.Clear();
            var phases = loop.subSystemList;
            if (phases == null)
            {
                return;
            }

            for (var p = 0; p < phases.Length; p++)
            {
                var phase = phases[p];
                var phaseName = phase.type != null ? phase.type.Name : "Phase" + p;
                var steps = phase.subSystemList ?? new PlayerLoopSystem[0];
                var wrapped = new List<PlayerLoopSystem>(steps.Length * 2 + 2);
                if (p == 0)
                {
                    // The very start of the frame: close the last one.
                    wrapped.Add(new PlayerLoopSystem { type = typeof(PerfFrameClockStep), updateDelegate = CloseFrame });
                }

                foreach (var step in steps)
                {
                    var name = phaseName + "." + (step.type != null ? step.type.Name : "?");
                    wrapped.Add(Stamp(Register(name)));
                    wrapped.Add(step);
                }

                // Whatever runs after the last step until the next phase (and, after the last phase, until the next frame).
                wrapped.Add(Stamp(Register(phaseName + ".(after)")));
                phase.subSystemList = wrapped.ToArray();
                phases[p] = phase;
            }

            loop.subSystemList = phases;
            _running = new long[Names.Count];
            _last = new long[Names.Count];
            _current = 0;
            _stamp = Stopwatch.GetTimestamp();
            PlayerLoop.SetPlayerLoop(loop);
        }

        public static void Uninstall()
        {
            if (!Installed)
            {
                return;
            }

            PlayerLoop.SetPlayerLoop(_original.Value);
            _original = null;
        }

        /// <summary>The last whole frame's <paramref name="count"/> costliest steps over <paramref name="minMs"/>, as "Phase.Step 3.2, ...".</summary>
        public static string LastTop(int count, double minMs) => FrameHitches.Top(Names, _last, _last.Length, count, minMs);

        private static int Register(string name)
        {
            Names.Add(name);
            return Names.Count - 1;
        }

        private static PlayerLoopSystem Stamp(int index) =>
            new PlayerLoopSystem { type = typeof(PerfFrameClockStep), updateDelegate = () => Mark(index) };

        private static void Mark(int index)
        {
            var now = Stopwatch.GetTimestamp();
            if (_current < _running.Length)
            {
                _running[_current] += now - _stamp;
            }

            _stamp = now;
            _current = index;
        }

        private static void CloseFrame()
        {
            // The time since the last step (the end of the frame before, and the wait for this one) goes to that step.
            Mark(_current);
            System.Array.Copy(_running, _last, _running.Length);
            System.Array.Clear(_running, 0, _running.Length);
        }
    }
}
