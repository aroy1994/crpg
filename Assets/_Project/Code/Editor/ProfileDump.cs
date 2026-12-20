using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Game.Diagnostics;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// QB-13 round 3: reads a profiler capture from a development player (<c>Crpg.exe ... -profiler-enable
    /// -profiler-log-file x.raw</c>) and writes the slowest frames' main-thread breakdown, naming each script's Update.
    /// Batch mode: <c>-executeMethod Crpg.Editor.ProfileDump.RunFromCommandLine -profileRaw x.raw -profileOut x.md
    /// [-profileLog player.log] [-profileFrames 1200-2400]</c>. With the player log, only the frame-rate tour's sample
    /// windows count (the probe logs them as "PERFTEST WINDOW"), so loads and the settle don't crowd the list.
    /// </summary>
    public static class ProfileDump
    {
        /// <summary>How many of the slowest frames are written.</summary>
        public const int SlowFrames = 20;

        /// <summary>Entries under this many ms are left out of a frame's tree.</summary>
        public const float MinMs = 0.3f;

        // The editor's profiler keeps this many frames of a loaded capture (its most); the newest are kept.
        private const int MaxHistory = 2000;

        public static void RunFromCommandLine()
        {
            try
            {
                var args = Environment.GetCommandLineArgs();
                var raw = Arg(args, "-profileRaw");
                var output = Arg(args, "-profileOut") ?? Path.ChangeExtension(raw ?? "profile", ".md");
                if (string.IsNullOrEmpty(raw))
                {
                    throw new ArgumentException("-profileRaw <capture.raw> is needed");
                }

                var windows = new List<(int First, int Last)>();
                var frames = Arg(args, "-profileFrames");
                if (!string.IsNullOrEmpty(frames) && ProfileWindows.TryParseRange(frames, out var range))
                {
                    windows.Add(range);
                }

                var log = Arg(args, "-profileLog");
                if (!string.IsNullOrEmpty(log) && File.Exists(log))
                {
                    windows.AddRange(ProfileWindows.FromLog(File.ReadAllLines(log)));
                }

                var text = Dump(raw, windows);
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
                File.WriteAllText(output, text);
                Debug.Log("PROFILE DUMP written to " + output);
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static string Dump(string raw, IReadOnlyList<(int First, int Last)> windows)
        {
            if (!File.Exists(raw) && File.Exists(raw + ".raw"))
            {
                raw += ".raw";
            }

            if (!File.Exists(raw))
            {
                throw new FileNotFoundException("No profiler capture", raw);
            }

            KeepMostFrames();
            ProfilerDriver.ClearAllFrames();
            if (!ProfilerDriver.LoadProfile(raw, false))
            {
                throw new InvalidOperationException("The profiler couldn't load " + raw);
            }

            var first = ProfilerDriver.firstFrameIndex;
            var last = ProfilerDriver.lastFrameIndex;
            var text = new StringBuilder();
            text.AppendLine($"# Profile: {Path.GetFileName(raw)}");
            text.AppendLine();
            text.AppendLine($"Frames loaded: {first}–{last} (the editor keeps the newest {MaxHistory} at most). Sample windows: {(windows.Count == 0 ? "none given, every loaded frame counts" : string.Join(", ", windows.Select(w => $"{w.First}–{w.Last}")))}.");
            text.AppendLine();
            if (first < 0 || last < first)
            {
                text.AppendLine("No frames in the capture.");
                return text.ToString();
            }

            // Every counted frame's length and its scripts' Update times (for the averages beside the slow frames).
            var lengths = new List<(int Frame, float Ms)>();
            var scriptTotals = new Dictionary<string, double>(StringComparer.Ordinal);
            var counted = 0;
            for (var frame = first; frame <= last; frame++)
            {
                if (!ProfileWindows.Inside(windows, frame))
                {
                    continue;
                }

                using (var view = ProfilerDriver.GetHierarchyFrameDataView(frame, 0, HierarchyFrameDataView.ViewModes.Default, HierarchyFrameDataView.columnTotalTime, false))
                {
                    if (view == null || !view.valid)
                    {
                        continue;
                    }

                    counted++;
                    lengths.Add((frame, view.frameTimeMs));
                    foreach (var (name, ms) in Scripts(view))
                    {
                        scriptTotals.TryGetValue(name, out var sum);
                        scriptTotals[name] = sum + ms;
                    }
                }
            }

            var slow = lengths.OrderByDescending(l => l.Ms).Take(SlowFrames).ToList();
            var slowTotals = new Dictionary<string, double>(StringComparer.Ordinal);
            var details = new StringBuilder();
            foreach (var (frame, ms) in slow)
            {
                using (var view = ProfilerDriver.GetHierarchyFrameDataView(frame, 0, HierarchyFrameDataView.ViewModes.Default, HierarchyFrameDataView.columnTotalTime, false))
                {
                    details.AppendLine($"### Frame {frame}: {ms:0.0} ms");
                    details.AppendLine();
                    details.AppendLine("```");
                    Tree(view, view.GetRootItemID(), 0, -1, details);
                    details.AppendLine("```");
                    details.AppendLine();
                    foreach (var (name, scriptMs) in Scripts(view))
                    {
                        slowTotals.TryGetValue(name, out var sum);
                        slowTotals[name] = sum + scriptMs;
                    }
                }
            }

            text.AppendLine($"Frames counted: {counted}. Median {Median(lengths.Select(l => l.Ms)):0.0} ms; the {slow.Count} slowest: {string.Join(", ", slow.Select(s => s.Ms.ToString("0.0", CultureInfo.InvariantCulture)))} ms.");
            text.AppendLine();
            text.AppendLine("## Scripts' Update in the slowest frames");
            text.AppendLine();
            text.AppendLine("Each script's Update (and LateUpdate, FixedUpdate) under the player loop's BehaviourUpdate steps: its average in the slow frames against its average in every counted frame. A script that is cheap on most frames and dear on the slow ones is the hitch.");
            text.AppendLine();
            text.AppendLine("| Script | Average in the slow frames (ms) | Average in all frames (ms) |");
            text.AppendLine("|---|---|---|");
            foreach (var pair in slowTotals.OrderByDescending(p => p.Value).Take(25))
            {
                scriptTotals.TryGetValue(pair.Key, out var all);
                text.AppendLine($"| {pair.Key} | {pair.Value / Math.Max(1, slow.Count):0.00} | {all / Math.Max(1, counted):0.00} |");
            }

            text.AppendLine();
            text.AppendLine($"## The slowest frames (main thread, entries over {MinMs} ms, four levels under each script)");
            text.AppendLine();
            text.Append(details);
            return text.ToString();
        }

        // Every item under a "...BehaviourUpdate" step (Update.ScriptRunBehaviourUpdate > BehaviourUpdate > Script.Update()).
        private static IEnumerable<(string Name, float Ms)> Scripts(HierarchyFrameDataView view)
        {
            var found = new List<(string, float)>();
            var children = new List<int>();
            void Walk(int id, int depth)
            {
                if (depth > 6)
                {
                    return;
                }

                view.GetItemChildren(id, children);
                foreach (var child in children.ToArray())
                {
                    var name = view.GetItemName(child);
                    if (name == "BehaviourUpdate" || name == "LateBehaviourUpdate" || name == "FixedBehaviourUpdate")
                    {
                        var scripts = new List<int>();
                        view.GetItemChildren(child, scripts);
                        foreach (var script in scripts)
                        {
                            found.Add((view.GetItemName(script), view.GetItemColumnDataAsFloat(script, HierarchyFrameDataView.columnTotalTime)));
                        }
                    }
                    else
                    {
                        Walk(child, depth + 1);
                    }
                }
            }

            Walk(view.GetRootItemID(), 0);
            return found;
        }

        // The player loop down to the scripts in full, then four levels into each script (scriptDepth -1: not in one yet).
        private static void Tree(HierarchyFrameDataView view, int id, int depth, int scriptDepth, StringBuilder text)
        {
            var children = new List<int>();
            view.GetItemChildren(id, children);
            foreach (var child in children)
            {
                var ms = view.GetItemColumnDataAsFloat(child, HierarchyFrameDataView.columnTotalTime);
                if (ms < MinMs)
                {
                    continue;
                }

                var name = view.GetItemName(child);
                var self = view.GetItemColumnDataAsFloat(child, HierarchyFrameDataView.columnSelfTime);
                var calls = view.GetItemColumnDataAsFloat(child, HierarchyFrameDataView.columnCalls);
                var gc = view.GetItemColumnDataAsFloat(child, HierarchyFrameDataView.columnGcMemory);
                text.Append(' ', depth * 2).Append($"{name}  {ms:0.00} ms (self {self:0.00}, calls {calls:0}{(gc > 0 ? $", GC {gc / 1024f:0.0} KB" : "")})").AppendLine();
                var next = name.EndsWith("BehaviourUpdate", StringComparison.Ordinal) && scriptDepth < 0 ? 0 : scriptDepth < 0 ? -1 : scriptDepth + 1;
                if (depth < 16 && next <= 4)
                {
                    Tree(view, child, depth + 1, next, text);
                }
            }
        }

        private static float Median(IEnumerable<float> values)
        {
            var sorted = values.OrderBy(v => v).ToList();
            return sorted.Count == 0 ? 0f : sorted[sorted.Count / 2];
        }

        // The profiler window's history length is an internal setting; set to its most when it is there to set.
        private static void KeepMostFrames()
        {
            var settings = typeof(ProfilerDriver).Assembly.GetType("UnityEditor.Profiling.ProfilerUserSettings");
            var frameCount = settings?.GetProperty("frameCount", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            if (frameCount != null && frameCount.CanWrite)
            {
                frameCount.SetValue(null, MaxHistory);
            }

            var setLength = typeof(ProfilerDriver).GetMethod("SetMaxFrameHistoryLength", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            if (setLength != null && setLength.GetParameters().Length == 1)
            {
                setLength.Invoke(null, new object[] { MaxHistory });
            }
        }

        private static string Arg(string[] args, string flag)
        {
            var at = Array.IndexOf(args, flag);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }
    }
}
