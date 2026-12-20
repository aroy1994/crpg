using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Crpg.Game.Diagnostics
{
    /// <summary>One memory row of the soak (taken every minute by the perf probe).</summary>
    public readonly struct MemorySample
    {
        public MemorySample(double minutes, string scene, long allocated, long reserved, long managed, long monoUsed, long workingSet, double fps)
        {
            Minutes = minutes;
            Scene = scene;
            Allocated = allocated;
            Reserved = reserved;
            Managed = managed;
            MonoUsed = monoUsed;
            WorkingSet = workingSet;
            Fps = fps;
        }

        public double Minutes { get; }
        public string Scene { get; }

        /// <summary>Unity's allocated memory (Profiler.GetTotalAllocatedMemoryLong), bytes.</summary>
        public long Allocated { get; }

        /// <summary>Unity's reserved memory (Profiler.GetTotalReservedMemoryLong), bytes.</summary>
        public long Reserved { get; }

        /// <summary>GC.GetTotalMemory(false), bytes.</summary>
        public long Managed { get; }

        /// <summary>Profiler.GetMonoUsedSizeLong, bytes.</summary>
        public long MonoUsed { get; }

        /// <summary>The process working set, bytes.</summary>
        public long WorkingSet { get; }

        /// <summary>Frames per second over the minute before the row.</summary>
        public double Fps { get; }
    }

    /// <summary>
    /// QB-11: the plain arithmetic behind the perftest's load table and the soak's verdict, kept out of the probe so
    /// it can be tested. The spec: no area takes over 10 s to load, and a two-hour soak shows no memory climb.
    /// </summary>
    public static class PerfSoak
    {
        /// <summary>QB-11: "no area may take over 10 s to load on the laptop".</summary>
        public const double SlowLoadSeconds = 10.0;

        /// <summary>The first minutes are warm-up (shaders, pools, first loads); the climb is measured from here.</summary>
        public const double WarmupMinutes = 10.0;

        /// <summary>Working-set growth under this (MB per hour) counts as no climb: noise from the OS paging.</summary>
        public const double WorkingSetClimbMbPerHour = 20.0;

        /// <summary>Unity-allocated growth under this (MB per hour) counts as no climb.</summary>
        public const double AllocatedClimbMbPerHour = 10.0;

        private const double Mb = 1024.0 * 1024.0;

        public static bool IsSlowLoad(double seconds) => seconds > SlowLoadSeconds;

        /// <summary>"SLOW" for a load over the limit, empty otherwise (the table's last column).</summary>
        public static string LoadMark(double seconds) => IsSlowLoad(seconds) ? "SLOW" : "";

        /// <summary>
        /// The slope of a least-squares line through (minutes, value), as value per hour. Zero with fewer than two
        /// points or when all the points share one minute.
        /// </summary>
        public static double SlopePerHour(IReadOnlyList<double> minutes, IReadOnlyList<double> values)
        {
            if (minutes == null || values == null || minutes.Count != values.Count || minutes.Count < 2)
            {
                return 0.0;
            }

            var meanX = minutes.Average();
            var meanY = values.Average();
            double top = 0.0, bottom = 0.0;
            for (var i = 0; i < minutes.Count; i++)
            {
                var dx = minutes[i] - meanX;
                top += dx * (values[i] - meanY);
                bottom += dx * dx;
            }

            return bottom <= 0.0 ? 0.0 : top / bottom * 60.0;
        }

        /// <summary>
        /// The samples the verdict is fitted over: minute 10 onward, or all of them when the run was too short to have
        /// two samples past the warm-up (a short trial run still gets a verdict, marked as such by <see cref="SoakVerdict.WarmupSkipped"/>).
        /// </summary>
        public static IReadOnlyList<MemorySample> AfterWarmup(IReadOnlyList<MemorySample> samples)
        {
            var after = samples.Where(s => s.Minutes >= WarmupMinutes - 1e-6).ToList();
            return after.Count >= 2 ? after : samples.ToList();
        }

        public static SoakVerdict Verdict(IReadOnlyList<MemorySample> samples)
        {
            samples = samples ?? Array.Empty<MemorySample>();
            var fitted = AfterWarmup(samples);
            var measures = new List<MeasureTrend>
            {
                Trend("Unity allocated", fitted, s => s.Allocated),
                Trend("Unity reserved", fitted, s => s.Reserved),
                Trend("GC heap", fitted, s => s.Managed),
                Trend("Mono used", fitted, s => s.MonoUsed),
                Trend("Working set", fitted, s => s.WorkingSet),
            };

            var workingSet = measures[4].SlopeMbPerHour;
            var allocated = measures[0].SlopeMbPerHour;
            var enough = fitted.Count >= 2;
            var climbs = enough && (workingSet >= WorkingSetClimbMbPerHour || allocated >= AllocatedClimbMbPerHour);
            return new SoakVerdict(measures, enough, climbs, fitted.Count > 0 && fitted[0].Minutes < WarmupMinutes - 1e-6);
        }

        private static MeasureTrend Trend(string name, IReadOnlyList<MemorySample> fitted, Func<MemorySample, long> read)
        {
            if (fitted.Count == 0)
            {
                return new MeasureTrend(name, 0, 0, 0);
            }

            var minutes = fitted.Select(s => s.Minutes).ToList();
            var values = fitted.Select(s => read(s) / Mb).ToList();
            return new MeasureTrend(name, values[0], values[values.Count - 1], SlopePerHour(minutes, values));
        }

        public static string Mbs(long bytes) => (bytes / Mb).ToString("0", CultureInfo.InvariantCulture);
    }

    /// <summary>One memory measure over the soak: MB at the start of the fit (minute 10), at the end, and the slope.</summary>
    public readonly struct MeasureTrend
    {
        public MeasureTrend(string name, double startMb, double endMb, double slopeMbPerHour)
        {
            Name = name;
            StartMb = startMb;
            EndMb = endMb;
            SlopeMbPerHour = slopeMbPerHour;
        }

        public string Name { get; }
        public double StartMb { get; }
        public double EndMb { get; }
        public double SlopeMbPerHour { get; }
    }

    public sealed class SoakVerdict
    {
        public SoakVerdict(IReadOnlyList<MeasureTrend> measures, bool enoughSamples, bool climbs, bool warmupSkipped)
        {
            Measures = measures;
            EnoughSamples = enoughSamples;
            Climbs = climbs;
            WarmupSkipped = warmupSkipped;
        }

        public IReadOnlyList<MeasureTrend> Measures { get; }
        public bool EnoughSamples { get; }
        public bool Climbs { get; }

        /// <summary>True when the run was too short to start the fit at minute 10.</summary>
        public bool WarmupSkipped { get; }

        /// <summary>"no climb", "CLIMBS" or "not enough samples".</summary>
        public string Word => !EnoughSamples ? "not enough samples" : Climbs ? "CLIMBS" : "no climb";

        /// <summary>The verdict as a short markdown block (headline, then one line per measure).</summary>
        public string ToMarkdown()
        {
            var text = new StringBuilder();
            text.AppendLine($"**Verdict: {Word}** (no climb = working set under {PerfSoak.WorkingSetClimbMbPerHour:0} MB/hour and Unity allocated under {PerfSoak.AllocatedClimbMbPerHour:0} MB/hour, fitted from minute {PerfSoak.WarmupMinutes:0} to the end{(WarmupSkipped ? "; the run was shorter than the warm-up, so from the start" : "")})");
            text.AppendLine();
            text.AppendLine("| Measure | MB at minute 10 | MB at the end | Slope MB/hour |");
            text.AppendLine("|---|---|---|---|");
            foreach (var m in Measures)
            {
                text.AppendLine(string.Format(CultureInfo.InvariantCulture, "| {0} | {1:0} | {2:0} | {3:+0.0;-0.0;0.0} |", m.Name, m.StartMb, m.EndMb, m.SlopeMbPerHour));
            }

            return text.ToString();
        }
    }

    /// <summary>QB-11: launch arguments of the perf probe that need no engine.</summary>
    public static class PerfArguments
    {
        /// <summary>The number after <paramref name="flag"/> (invariant culture), or null when the flag or the number is missing.</summary>
        public static double? Number(string[] args, string flag)
        {
            var at = args == null ? -1 : Array.IndexOf(args, flag);
            if (at < 0 || at + 1 >= args.Length)
            {
                return null;
            }

            return double.TryParse(args[at + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out var n) && n > 0 ? n : (double?)null;
        }

        /// <summary>
        /// The quality levels named after <paramref name="flag"/> (comma-separated, any case, e.g. "Medium,high"), in
        /// <paramref name="known"/>'s order; all of <paramref name="known"/> when the flag is missing or names none of them.
        /// </summary>
        public static IReadOnlyList<string> Qualities(string[] args, string flag, IReadOnlyList<string> known)
        {
            var at = args == null ? -1 : Array.IndexOf(args, flag);
            if (at < 0 || at + 1 >= args.Length)
            {
                return known.ToList();
            }

            var asked = args[at + 1].Split(',').Select(a => a.Trim()).ToList();
            var picked = known.Where(k => asked.Any(a => string.Equals(a, k, StringComparison.OrdinalIgnoreCase))).ToList();
            return picked.Count > 0 ? picked : known.ToList();
        }
    }
}
