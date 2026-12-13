using System;
using System.IO;
using System.Linq;

namespace Crpg.Game.Diagnostics
{
    /// <summary>
    /// V-5: the game's log file, one per run, in the data folder's Logs folder (on Windows,
    /// AppData/LocalLow/Roy Games/CRPG/Logs), so the owner or a player can send it after a problem. It starts with the
    /// game's version and machine, keeps the newest few runs, and stops writing ordinary lines past a size cap (warnings
    /// and errors still go in).
    /// </summary>
    public sealed class LogWriter : IDisposable
    {
        public const string FolderName = "Logs";
        public const string Prefix = "crpg-";
        public const int KeepRuns = 10;
        public const long OrdinaryLinesCapBytes = 4 * 1024 * 1024;

        private readonly object _lock = new object();
        private StreamWriter _writer;
        private long _written;
        private bool _capNoted;

        public LogWriter(string dataFolder, string header, DateTime now)
        {
            Folder = Path.Combine(dataFolder, FolderName);
            Directory.CreateDirectory(Folder);
            Prune(Folder, KeepRuns - 1);
            FilePath = Path.Combine(Folder, $"{Prefix}{now:yyyyMMdd-HHmmss}.log");
            _writer = new StreamWriter(new FileStream(FilePath, FileMode.Create, FileAccess.Write, FileShare.Read)) { AutoFlush = true };
            Line(header);
            Line($"Started {now:yyyy-MM-dd HH:mm:ss}");
        }

        public string Folder { get; }

        public string FilePath { get; }

        /// <summary>Writes one message. <paramref name="severe"/> marks a warning, error or exception (with its stack).</summary>
        public void Write(string kind, string message, string stack, bool severe, DateTime now)
        {
            lock (_lock)
            {
                if (_writer == null)
                {
                    return;
                }

                if (!severe && _written > OrdinaryLinesCapBytes)
                {
                    if (!_capNoted)
                    {
                        _capNoted = true;
                        Line("(log is large: from here on only warnings and errors are kept)");
                    }

                    return;
                }

                Line($"[{now:HH:mm:ss}] {kind}: {message}");
                if (severe && !string.IsNullOrWhiteSpace(stack))
                {
                    Line(stack.TrimEnd());
                }
            }
        }

        public void Dispose()
        {
            lock (_lock)
            {
                _writer?.Dispose();
                _writer = null;
            }
        }

        private void Line(string text)
        {
            _writer.WriteLine(text);
            _written += text.Length + 2;
        }

        /// <summary>Deletes the oldest run logs so at most <paramref name="keep"/> remain.</summary>
        public static void Prune(string folder, int keep)
        {
            var old = Directory.GetFiles(folder, Prefix + "*.log").OrderByDescending(f => f, StringComparer.Ordinal).Skip(Math.Max(0, keep));
            foreach (var file in old)
            {
                try
                {
                    File.Delete(file);
                }
                catch (IOException)
                {
                    // Another copy of the game has it open; it goes next time.
                }
            }
        }
    }
}
