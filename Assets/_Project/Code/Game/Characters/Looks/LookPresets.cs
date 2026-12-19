using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Data;
using Newtonsoft.Json;

namespace Crpg.Game.Characters.Looks
{
    /// <summary>
    /// HH-12 generator: the player's saved looks, one small JSON file each in a folder the caller picks (the game
    /// passes a folder under persistent data). A preset is only data, so loading one for another ancestry is fitted
    /// to that ancestry by <see cref="LookGenerator.Fit"/>.
    /// </summary>
    public sealed class LookPresets
    {
        private const string Extension = ".look.json";
        private readonly string _folder;

        public LookPresets(string folder)
        {
            _folder = folder ?? throw new ArgumentNullException(nameof(folder));
        }

        public IReadOnlyList<string> Names()
        {
            if (!Directory.Exists(_folder))
            {
                return new string[0];
            }

            return Directory.GetFiles(_folder, "*" + Extension)
                .Select(f => Path.GetFileName(f))
                .Select(f => f.Substring(0, f.Length - Extension.Length))
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public void Save(string name, AppearanceLookData look)
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(PathOf(name), JsonConvert.SerializeObject(look, Formatting.Indented), Encoding.UTF8);
        }

        /// <summary>The saved look, or null when there is none or the file can't be read.</summary>
        public AppearanceLookData Load(string name)
        {
            var path = PathOf(name);
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                return JsonConvert.DeserializeObject<AppearanceLookData>(File.ReadAllText(path, Encoding.UTF8));
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>A file name made only of safe characters, so a preset name can't reach outside the folder.</summary>
        public static string SafeName(string name)
        {
            var safe = new string((name ?? string.Empty).Trim().Select(c => char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_' ? c : '_').ToArray());
            return string.IsNullOrWhiteSpace(safe) ? "look" : safe;
        }

        private string PathOf(string name) => Path.Combine(_folder, SafeName(name) + Extension);
    }
}
