using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using Newtonsoft.Json.Linq;

namespace Crpg.Game.Saves
{
    /// <summary>One save on disk, for the slot lists.</summary>
    public sealed class SaveSlotInfo
    {
        public string Path { get; set; }

        /// <summary>The thumbnail next to the save (same name, .png), or null when there isn't one.</summary>
        public string ThumbnailPath { get; set; }

        public SaveHeader Header { get; set; }

        /// <summary>Why the save can't be read (newer game version, broken file), or null.</summary>
        public string Problem { get; set; }

        public SaveKind Kind => Header?.Kind ?? SaveKind.Manual;

        /// <summary>"Autosave", "Quicksave" or the player's name.</summary>
        public string Label => Kind == SaveKind.Auto ? "Autosave" : Kind == SaveKind.Quick ? "Quicksave" : Header?.Name ?? System.IO.Path.GetFileNameWithoutExtension(Path);
    }

    /// <summary>What happened when saving.</summary>
    public sealed class SaveResult
    {
        public bool Saved { get; set; }

        public string Path { get; set; }

        public string Message { get; set; }
    }

    /// <summary>
    /// The save folder (SV-2): unlimited named manual saves, one quicksave, and rotating autosaves that are skipped
    /// when the last one was very recent (SV-3). Nothing can be saved during combat (SV-4). Plain C#: the Unity side
    /// supplies the folder, the clock and the combat check.
    /// </summary>
    public sealed class SaveSlots
    {
        public const string QuicksaveFile = "quicksave";
        public const string AutosavePrefix = "autosave-";
        public const string ManualPrefix = "save-";
        public const string CombatMessage = "You can't save during combat.";

        private readonly SaveSettingsData _settings;
        private readonly Func<DateTime> _now;
        private DateTime? _lastAutosave;

        public SaveSlots(string folder, SaveSettingsData settings, Func<DateTime> utcNow = null)
        {
            Folder = folder ?? throw new ArgumentNullException(nameof(folder));
            _settings = settings ?? new SaveSettingsData();
            _now = utcNow ?? (() => DateTime.UtcNow);
        }

        /// <summary>The standard folder: Documents/CRPG/Saves (next to Portraits and Exports).</summary>
        public static string DefaultFolder => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "CRPG", "Saves");

        public string Folder { get; }

        /// <summary>True while a fight is on (saving is refused then).</summary>
        public Func<bool> InCombat { get; set; } = () => false;

        /// <summary>Every save in the folder, newest first. Unreadable ones are listed with their problem.</summary>
        public IReadOnlyList<SaveSlotInfo> List()
        {
            if (!Directory.Exists(Folder))
            {
                return new List<SaveSlotInfo>();
            }

            RecoverInterruptedWrites();
            // P-1: only the game's own save files; anything else in the folder (an options file, a note) isn't a save.
            return Directory.GetFiles(Folder, "*.json").Where(IsSaveFile).Select(Info)
                .OrderByDescending(s => s.Header?.SavedAtUtc ?? File.GetLastWriteTimeUtc(s.Path))
                .ToList();
        }

        public static bool IsSaveFile(string path)
        {
            var name = System.IO.Path.GetFileNameWithoutExtension(path);
            return name.StartsWith(ManualPrefix) || name.StartsWith(AutosavePrefix) || name == QuicksaveFile;
        }

        /// <summary>The newest save the game can read (the main menu's Continue), or null.</summary>
        public SaveSlotInfo Latest() => List().FirstOrDefault(s => s.Problem == null);

        public SaveSlotInfo Quicksave() => List().FirstOrDefault(s => s.Problem == null && s.Kind == SaveKind.Quick);

        /// <summary>A new named save, or an overwrite of <paramref name="overwrite"/> (its file keeps its name).</summary>
        public SaveResult SaveManual(JObject save, string name, byte[] thumbnail = null, SaveSlotInfo overwrite = null)
        {
            var file = overwrite != null ? System.IO.Path.GetFileNameWithoutExtension(overwrite.Path) : ManualPrefix + _now().ToString("yyyyMMdd-HHmmss-fff");
            var label = string.IsNullOrWhiteSpace(name) ? DefaultName(save) : name.Trim();
            return Write(save, file, SaveKind.Manual, label, thumbnail);
        }

        /// <summary>P-4 fix 27: an unnamed save is called by where and when it was made ("Silverdell, 2026-12-13 21:40").</summary>
        public string DefaultName(JObject save)
        {
            var location = (string)save?["header"]?["location"];
            var when = _now().ToLocalTime().ToString("yyyy-MM-dd HH:mm");
            return string.IsNullOrWhiteSpace(location) ? $"Save {when}" : $"{location}, {when}";
        }

        public SaveResult SaveQuick(JObject save, byte[] thumbnail = null) => Write(save, QuicksaveFile, SaveKind.Quick, "Quicksave", thumbnail);

        /// <summary>Writes over the oldest autosave (or an unused one). Skipped if the last autosave was too recent.</summary>
        /// <summary>Forgets when the last autosave was made, so the next one isn't skipped (tests start fresh).</summary>
        public void ResetAutosaveGap() => _lastAutosave = null;

        public SaveResult SaveAuto(JObject save, byte[] thumbnail = null)
        {
            var now = _now();
            if (_lastAutosave.HasValue && (now - _lastAutosave.Value).TotalSeconds < _settings.AutosaveMinSeconds)
            {
                return new SaveResult { Message = "Autosave skipped: one was made moments ago." };
            }

            // Z-1 (D6): each playthrough rotates through its own slots ("autosave-<playthrough>-1" and so on), so two
            // characters' games never write over each other. The shared "autosave-1..3" files from before stay where
            // they are, readable, until the player deletes them.
            var prefix = AutosavePrefixFor((string)save?["header"]?["playthrough"]);
            var existing = List().Where(s => IsAutosaveSlot(s.Path, prefix)).ToList();
            string file = null;
            for (var i = 1; i <= _settings.AutosaveSlots && file == null; i++)
            {
                if (existing.All(s => System.IO.Path.GetFileNameWithoutExtension(s.Path) != prefix + i))
                {
                    file = prefix + i;
                }
            }

            file = file ?? System.IO.Path.GetFileNameWithoutExtension(existing.OrderBy(s => s.Header?.SavedAtUtc ?? DateTime.MinValue).First().Path);
            var result = Write(save, file, SaveKind.Auto, "Autosave", thumbnail);
            if (result.Saved)
            {
                _lastAutosave = now;
            }

            return result;
        }

        /// <summary>Deletes a save and its thumbnail (the screens ask for confirmation first).</summary>
        public void Delete(SaveSlotInfo slot)
        {
            File.Delete(slot.Path);
            if (slot.ThumbnailPath != null)
            {
                File.Delete(slot.ThumbnailPath);
            }
        }

        public JObject Read(SaveSlotInfo slot) => SaveFormat.Parse(File.ReadAllText(slot.Path));

        /// <summary>"autosave-<playthrough>-" (or the old shared "autosave-" when the save names no playthrough).</summary>
        public static string AutosavePrefixFor(string playthrough)
        {
            var safe = new string((playthrough ?? string.Empty).Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray());
            return safe.Length == 0 ? AutosavePrefix : AutosavePrefix + safe + "-";
        }

        private bool IsAutosaveSlot(string path, string prefix)
        {
            var name = System.IO.Path.GetFileNameWithoutExtension(path);
            return name.StartsWith(prefix) && int.TryParse(name.Substring(prefix.Length), out var n) && n >= 1 && n <= _settings.AutosaveSlots;
        }

        private SaveResult Write(JObject save, string file, SaveKind kind, string name, byte[] thumbnail)
        {
            if (InCombat())
            {
                return new SaveResult { Message = CombatMessage };
            }

            var header = (JObject)(save["header"] ?? (save["header"] = new JObject()));
            header["kind"] = kind.ToString().ToLowerInvariant();
            header["name"] = name;
            header["savedAtUtc"] = _now().ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ");
            Directory.CreateDirectory(Folder);
            var path = System.IO.Path.Combine(Folder, file + ".json");

            WriteAtomically(path, System.Text.Encoding.UTF8.GetBytes(SaveFormat.Text(save)));
            var thumbnailPath = System.IO.Path.ChangeExtension(path, ".png");
            if (thumbnail != null)
            {
                WriteAtomically(thumbnailPath, thumbnail);
            }
            else if (File.Exists(thumbnailPath))
            {
                File.Delete(thumbnailPath);
            }

            return new SaveResult { Saved = true, Path = path, Message = kind == SaveKind.Manual ? $"Saved \"{name}\"." : $"Saved ({name.ToLowerInvariant()})." };
        }

        /// <summary>The suffix of a file being written; it only becomes the real file once it is complete.</summary>
        public const string TempSuffix = ".tmp";

        /// <summary>
        /// V-5: writes the whole file beside the old one (flushed to the disk), then swaps it in with one replace. If the
        /// game closes at any moment, either the old file or the new one is there whole: never half of one, never none.
        /// </summary>
        public static void WriteAtomically(string path, byte[] bytes)
        {
            var temp = path + TempSuffix;
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }

            if (File.Exists(path))
            {
                File.Replace(temp, path, null);
            }
            else
            {
                File.Move(temp, path);
            }
        }

        /// <summary>
        /// V-5: a write cut off before its swap leaves a ".tmp" behind. If the save it was for is there, the leftover is
        /// dropped; if not (a first save cut off at the very end), a complete leftover becomes the save.
        /// </summary>
        public void RecoverInterruptedWrites()
        {
            foreach (var temp in Directory.GetFiles(Folder, "*" + TempSuffix))
            {
                var target = temp.Substring(0, temp.Length - TempSuffix.Length);
                try
                {
                    if (!File.Exists(target) && target.EndsWith(".json"))
                    {
                        SaveFormat.Parse(File.ReadAllText(temp));
                        File.Move(temp, target);
                    }
                    else
                    {
                        File.Delete(temp);
                    }
                }
                catch (Exception e) when (e is Newtonsoft.Json.JsonException || e is IOException || e is InvalidOperationException)
                {
                    // Half-written: it was never the save, so it goes.
                    File.Delete(temp);
                }
            }
        }

        private static SaveSlotInfo Info(string path)
        {
            var info = new SaveSlotInfo { Path = path };
            var thumbnail = System.IO.Path.ChangeExtension(path, ".png");
            info.ThumbnailPath = File.Exists(thumbnail) ? thumbnail : null;
            try
            {
                info.Header = SaveReader.ReadHeader(SaveFormat.Parse(File.ReadAllText(path)));
            }
            catch (SaveTooNewException e)
            {
                info.Problem = e.Message;
            }
            catch (Exception e) when (e is Newtonsoft.Json.JsonException || e is InvalidOperationException || e is IOException)
            {
                info.Problem = "This save can't be read: " + e.Message;
            }

            return info;
        }
    }
}
