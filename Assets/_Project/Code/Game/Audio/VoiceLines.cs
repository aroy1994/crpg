using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Crpg.Data;

namespace Crpg.Game.Audio
{
    /// <summary>
    /// BB-3, the voice test: finds the voice cue for a Yarn line. A cue names its line by the line's own ID (the
    /// <c>#line:</c> tag) when the Yarn file gives it one; the test's five lines have no tag, so they are found by
    /// speaker and exact words instead (a line ID Yarn makes up for an untagged line changes whenever the file is
    /// edited above it). Only lines that have a cue are ever voiced, and only while the player's option is on.
    ///
    /// The two naming rules (Tools/Voice/README.md): never voice a line that says the player character's name, and
    /// never one that says the Prisoner's true name. <see cref="BreaksNamingRule"/> catches the first in data.
    /// </summary>
    public sealed class VoiceLines
    {
        private readonly Dictionary<string, AudioCueData> _byLineId = new Dictionary<string, AudioCueData>(StringComparer.Ordinal);
        private readonly Dictionary<string, AudioCueData> _byWords = new Dictionary<string, AudioCueData>(StringComparer.Ordinal);

        public VoiceLines(IEnumerable<AudioCueData> cues)
        {
            foreach (var cue in cues ?? Enumerable.Empty<AudioCueData>())
            {
                if (cue == null || cue.Kind != AudioCueData.Voice || BreaksNamingRule(cue.Text))
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(cue.YarnLine))
                {
                    _byLineId[NormalizeId(cue.YarnLine)] = cue;
                }

                if (!string.IsNullOrWhiteSpace(cue.Text))
                {
                    _byWords[Key(cue.Speaker, cue.Text)] = cue;
                }
            }
        }

        public static VoiceLines From(ContentRegistry registry) =>
            new VoiceLines(registry?.OfType<AudioCueData>() ?? Enumerable.Empty<AudioCueData>());

        public int Count => _byLineId.Values.Concat(_byWords.Values).Distinct().Count();

        /// <summary>
        /// The voice cue for a line as it appears, or null: null always when the option is off, when the line has no
        /// cue, or when the words shown aren't the words recorded.
        /// </summary>
        /// <param name="enabled">The player's "Voiced lines (experimental)" option.</param>
        /// <param name="lineId">Yarn's ID for the line ("line:..."); may be one Yarn made up.</param>
        /// <param name="speaker">The speaker's name as Yarn gives it; null or empty for narration.</param>
        /// <param name="text">The line's words as shown, without the speaker's name.</param>
        public AudioCueData Find(bool enabled, string lineId, string speaker, string text)
        {
            if (!enabled)
            {
                return null;
            }

            if (!string.IsNullOrEmpty(lineId) && _byLineId.TryGetValue(NormalizeId(lineId), out var byId))
            {
                // A tagged line whose words have since been rewritten must not speak the old words.
                return string.IsNullOrWhiteSpace(byId.Text) || Words(byId.Text) == Words(text) ? byId : null;
            }

            return !string.IsNullOrWhiteSpace(text) && _byWords.TryGetValue(Key(speaker, text), out var byWords) ? byWords : null;
        }

        /// <summary>True for words that must never be voiced because they hold the player's name (a {player} slot or Yarn's {$player...}).</summary>
        public static bool BreaksNamingRule(string text) =>
            !string.IsNullOrEmpty(text) && (text.IndexOf("{player", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("{$player", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("$pc_name", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("pc_name(", StringComparison.OrdinalIgnoreCase) >= 0);

        private static string NormalizeId(string id)
        {
            id = id.Trim();
            return id.StartsWith("line:", StringComparison.Ordinal) ? id.Substring(5) : id;
        }

        private static string Key(string speaker, string text) => Words(speaker) + "|" + Words(text);

        /// <summary>Lower-case letters and digits with single spaces: so curly quotes, dashes and spacing can't hide a match.</summary>
        private static string Words(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(text.Length);
            var space = false;
            foreach (var c in text)
            {
                if (char.IsLetterOrDigit(c))
                {
                    if (space && builder.Length > 0)
                    {
                        builder.Append(' ');
                    }

                    builder.Append(char.ToLowerInvariant(c));
                    space = false;
                }
                else
                {
                    space = true;
                }
            }

            return builder.ToString();
        }
    }
}
