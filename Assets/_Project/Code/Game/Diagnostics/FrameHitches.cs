using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Crpg.Game.Diagnostics
{
    /// <summary>
    /// QB-13: one frame of the frame-rate tour's sample window and what the probe saw with it: how long it took, when,
    /// whether the garbage collector ran, how much was allocated, and the profiler counters a slow frame is usually
    /// down to (shader compiles, GC, waiting on the GPU). A counter the build doesn't offer is <see cref="FrameHitches.Missing"/>.
    /// </summary>
    public readonly struct FrameSample
    {
        public FrameSample(double seconds, double at, int collections, long allocatedBytes, long heapChangeBytes,
            double shaderCompileMs, double shaderParseMs, double gcCollectMs, double presentWaitMs, double mainThreadMs, long drawCalls,
            string notes = null)
        {
            Notes = notes;
            Seconds = seconds;
            At = at;
            Collections = collections;
            AllocatedBytes = allocatedBytes;
            HeapChangeBytes = heapChangeBytes;
            ShaderCompileMs = shaderCompileMs;
            ShaderParseMs = shaderParseMs;
            GcCollectMs = gcCollectMs;
            PresentWaitMs = presentWaitMs;
            MainThreadMs = mainThreadMs;
            DrawCalls = drawCalls;
        }

        /// <summary>The frame's length (unscaled delta time), seconds.</summary>
        public double Seconds { get; }

        /// <summary>Seconds into the sample window.</summary>
        public double At { get; }

        /// <summary>Garbage collections (generation 0 count) since the frame before.</summary>
        public int Collections { get; }

        /// <summary>Managed bytes allocated since the frame before (main thread), or <see cref="FrameHitches.Missing"/>.</summary>
        public long AllocatedBytes { get; }

        /// <summary>The change in the managed heap's used size since the frame before (a drop means a collection freed it).</summary>
        public long HeapChangeBytes { get; }

        public double ShaderCompileMs { get; }
        public double ShaderParseMs { get; }
        public double GcCollectMs { get; }
        public double PresentWaitMs { get; }
        public double MainThreadMs { get; }
        public long DrawCalls { get; }

        /// <summary>Round 2: where the frame's time went (the costliest steps of the frame and profiler markers), or null.</summary>
        public string Notes { get; }

        public double Ms => Seconds * 1000.0;
    }

    /// <summary>
    /// QB-13: the frame-rate tour's hitch log: the slowest frames of each sample window with what came with them, and a
    /// line per window (garbage, shader compiles, frames under the 50 fps line), written under "## Slowest frames".
    /// </summary>
    public static class FrameHitches
    {
        /// <summary>How many of the slowest frames each sample window lists.</summary>
        public const int Count = 5;

        /// <summary>A counter the build doesn't have.</summary>
        public const long Missing = -1;

        /// <summary>The frame-time line the target is set by: a frame over this is under 50 fps.</summary>
        public const double SlowFrameMs = 20.0;

        public const string TableHeader =
            "| Scene | Place | Quality | # | ms | At (s) | GC runs | Allocated (KB) | Heap change (KB) | Shader compile (ms) | Shader parse (ms) | GC.Collect (ms) | Wait for present (ms) | Main thread (ms) | Draw calls | Where the time went (ms) |";

        public const string TableRule = "|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|";

        public const string SummaryHeader =
            "| Scene | Place | Quality | Frames | Median ms | Frames over 20 ms | GC runs | Allocated (KB/s) | Heap growth (KB/s) | Shader compile total (ms) | GC.Collect total (ms) |";

        public const string SummaryRule = "|---|---|---|---|---|---|---|---|---|---|---|";

        /// <summary>
        /// The <paramref name="count"/> slowest frames, slowest first; frames of equal length keep their order in the
        /// window. Fewer when the window had fewer frames.
        /// </summary>
        public static IReadOnlyList<FrameSample> Slowest(IReadOnlyList<FrameSample> frames, int count = Count)
        {
            if (frames == null || count <= 0)
            {
                return Array.Empty<FrameSample>();
            }

            return frames.Select((frame, index) => (frame, index))
                .OrderByDescending(p => p.frame.Seconds)
                .ThenBy(p => p.index)
                .Take(count)
                .Select(p => p.frame)
                .ToList();
        }

        /// <summary>The table rows for one window's slowest frames (ranked from 1).</summary>
        public static IEnumerable<string> Rows(string scene, string place, string quality, IReadOnlyList<FrameSample> slowest)
        {
            for (var i = 0; i < slowest.Count; i++)
            {
                var f = slowest[i];
                yield return $"| {scene} | {place} | {quality} | {i + 1} | {Number(f.Ms)} | {Number(f.At)} | {f.Collections} | {Kb(f.AllocatedBytes)} | {SignedKb(f.HeapChangeBytes)} | {Ms(f.ShaderCompileMs)} | {Ms(f.ShaderParseMs)} | {Ms(f.GcCollectMs)} | {Ms(f.PresentWaitMs)} | {Ms(f.MainThreadMs)} | {(f.DrawCalls < 0 ? "n/a" : f.DrawCalls.ToString(CultureInfo.InvariantCulture))} | {Cell(f.Notes)} |";
            }
        }

        /// <summary>One window's summary line: its median frame, how many frames missed 50 fps, and the garbage and compiles over it.</summary>
        public static string SummaryRow(string scene, string place, string quality, IReadOnlyList<FrameSample> frames)
        {
            if (frames == null || frames.Count == 0)
            {
                return $"| {scene} | {place} | {quality} | 0 | n/a | 0 | 0 | n/a | n/a | n/a | n/a |";
            }

            var sorted = frames.Select(f => f.Ms).OrderBy(ms => ms).ToList();
            var median = sorted.Count % 2 == 1 ? sorted[sorted.Count / 2] : (sorted[(sorted.Count / 2) - 1] + sorted[sorted.Count / 2]) / 2.0;
            var over = frames.Count(f => f.Ms > SlowFrameMs);
            var collections = frames.Sum(f => f.Collections);
            var seconds = frames.Sum(f => f.Seconds);
            var allocated = frames.Any(f => f.AllocatedBytes < 0) || seconds <= 0 ? "n/a"
                : Number(frames.Sum(f => f.AllocatedBytes) / 1024.0 / seconds);
            // The heap's growth between collections: what was allocated, whether or not the build can count it directly.
            var growth = seconds <= 0 ? "n/a" : Number(frames.Where(f => f.HeapChangeBytes > 0).Sum(f => f.HeapChangeBytes) / 1024.0 / seconds);
            return $"| {scene} | {place} | {quality} | {frames.Count} | {Number(median)} | {over} | {collections} | {allocated} | {growth} | {Total(frames, f => f.ShaderCompileMs)} | {Total(frames, f => f.GcCollectMs)} |";
        }

        public static double TicksToMs(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;

        /// <summary>
        /// Round 2: the costliest entries of a table of stopwatch ticks, costliest first (the first of equals), as
        /// "Name 3.2, Other 1.0"; empty when none is over <paramref name="minMs"/>. For the slow frames' notes.
        /// </summary>
        public static string Top(IReadOnlyList<string> names, IReadOnlyList<long> ticks, int length, int count, double minMs)
        {
            var picked = Enumerable.Range(0, length)
                .Where(i => names[i] != null && TicksToMs(ticks[i]) >= minMs)
                .OrderByDescending(i => ticks[i])
                .ThenBy(i => i)
                .Take(count);
            var text = new StringBuilder();
            foreach (var i in picked)
            {
                if (text.Length > 0)
                {
                    text.Append(", ");
                }

                text.Append(names[i]).Append(' ').Append(Number(TicksToMs(ticks[i])));
            }

            return text.ToString();
        }

        private static string Total(IReadOnlyList<FrameSample> frames, Func<FrameSample, double> value) =>
            frames.Any(f => value(f) < 0) ? "n/a" : Number(frames.Sum(value));

        // A note in a table cell: no column breaks, nothing at all shown as a dash.
        private static string Cell(string note) => string.IsNullOrEmpty(note) ? "-" : note.Replace("|", "/");

        private static string Number(double value) => value.ToString("0.0", CultureInfo.InvariantCulture);

        private static string Ms(double ms) => ms < 0 ? "n/a" : Number(ms);

        private static string Kb(long bytes) => bytes < 0 ? "n/a" : Number(bytes / 1024.0);

        private static string SignedKb(long bytes) => (bytes > 0 ? "+" : "") + Number(bytes / 1024.0);
    }

    /// <summary>
    /// QB-13 round 2: keeps the lengths of the slowest frames seen so far in a sample window, so the tour builds its
    /// "where the time went" note (which allocates) only for a frame that may end up among them.
    /// </summary>
    public sealed class SlowestSoFar
    {
        private readonly double[] _slowest;
        private int _filled;

        public SlowestSoFar(int count)
        {
            _slowest = new double[Math.Max(1, count)];
        }

        /// <summary>True (and remembered) when the frame is among the slowest so far; always true until the list is full.</summary>
        public bool Enters(double seconds)
        {
            if (_filled < _slowest.Length)
            {
                _slowest[_filled++] = seconds;
                return true;
            }

            var least = 0;
            for (var i = 1; i < _slowest.Length; i++)
            {
                if (_slowest[i] < _slowest[least])
                {
                    least = i;
                }
            }

            if (seconds <= _slowest[least])
            {
                return false;
            }

            _slowest[least] = seconds;
            return true;
        }
    }

    /// <summary>QB-13: <c>-perfscenes Chapel,BurntMill</c>: which story scenes the frame-rate tour visits.</summary>
    public static class PerfScenes
    {
        /// <summary>
        /// The scenes of <paramref name="known"/> named after <paramref name="flag"/> (comma-separated, any case), in
        /// <paramref name="known"/>'s order. A name matches a scene's full name or any part of it between underscores
        /// ("Chapel" is Chapel_StWendel, "BurntMill" is Road_BurntMill). All of <paramref name="known"/> when the flag is
        /// missing or names none of them, so a typo still measures everything rather than nothing.
        /// </summary>
        public static IReadOnlyList<string> Pick(string[] args, string flag, IReadOnlyList<string> known)
        {
            var at = args == null ? -1 : Array.IndexOf(args, flag);
            if (at < 0 || at + 1 >= args.Length || args[at + 1].StartsWith("-", StringComparison.Ordinal))
            {
                return known.ToList();
            }

            var asked = args[at + 1].Split(',').Select(a => a.Trim()).Where(a => a.Length > 0).ToList();
            var picked = known.Where(scene => asked.Any(a => Matches(scene, a))).ToList();
            return picked.Count > 0 ? picked : known.ToList();
        }

        private static bool Matches(string scene, string asked) =>
            string.Equals(scene, asked, StringComparison.OrdinalIgnoreCase)
            || scene.Split('_').Any(part => string.Equals(part, asked, StringComparison.OrdinalIgnoreCase));
    }
}
