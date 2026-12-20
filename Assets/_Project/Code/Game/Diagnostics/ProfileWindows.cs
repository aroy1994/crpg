using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Crpg.Game.Diagnostics
{
    /// <summary>
    /// QB-13 round 3: the frame-rate tour's sample windows as frame numbers, so a profiler capture of the tour can be
    /// read for those frames only. The tour writes one log line per window ("PERFTEST WINDOW ... frames 1200-2330");
    /// the editor's profile dump reads them back.
    /// </summary>
    public static class ProfileWindows
    {
        public const string Tag = "PERFTEST WINDOW";

        /// <summary>The log line for one window.</summary>
        public static string Line(string scene, string quality, int firstFrame, int lastFrame) =>
            $"{Tag} {scene} {quality} frames {firstFrame}-{lastFrame}";

        /// <summary>"1200-2330" as a range; false for anything else (or a backwards one).</summary>
        public static bool TryParseRange(string text, out (int First, int Last) range)
        {
            range = (0, 0);
            var parts = (text ?? string.Empty).Trim().Split('-');
            if (parts.Length != 2
                || !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var first)
                || !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var last)
                || first < 0 || last < first)
            {
                return false;
            }

            range = (first, last);
            return true;
        }

        /// <summary>Every window logged in a player log, in order.</summary>
        public static IReadOnlyList<(int First, int Last)> FromLog(IEnumerable<string> lines)
        {
            var found = new List<(int, int)>();
            foreach (var line in lines ?? Enumerable.Empty<string>())
            {
                var at = line.IndexOf(Tag, StringComparison.Ordinal);
                var frames = at < 0 ? -1 : line.LastIndexOf(" frames ", StringComparison.Ordinal);
                if (frames > at && TryParseRange(line.Substring(frames + " frames ".Length), out var range))
                {
                    found.Add(range);
                }
            }

            return found;
        }

        /// <summary>True when the frame is in one of the windows, or when there are none (everything counts).</summary>
        public static bool Inside(IReadOnlyList<(int First, int Last)> windows, int frame) =>
            windows == null || windows.Count == 0 || windows.Any(w => frame >= w.First && frame <= w.Last);
    }
}
