using Crpg.Data;
using Crpg.Game.Audio;
using Crpg.Unity.Content;
using Crpg.Unity.Settings;

namespace Crpg.Unity.Audio
{
    /// <summary>
    /// BB-3, the voice test: when a dialogue line appears and the player has turned on "Voiced lines (experimental)",
    /// plays the line's voice cue if it has one (five lines do). Everything else is read in silence as before.
    /// <see cref="VoiceLines"/> does the finding; this only connects it to the options and the audio director.
    /// </summary>
    public static class VoicedLines
    {
        private static VoiceLines _lines;
        private static ContentRegistry _from;

        /// <summary>The player's option (off unless they turn it on).</summary>
        public static bool Enabled => OptionsService.Current.Audio.VoicedLines;

        /// <summary>Called by the dialogue panel as a line is shown. Returns the cue it spoke, or null.</summary>
        /// <param name="lineId">Yarn's line ID.</param>
        /// <param name="speaker">The speaker as Yarn names them; null for narration.</param>
        /// <param name="text">The words shown, without the speaker.</param>
        public static AudioCueData OnLine(string lineId, string speaker, string text)
        {
            // A new line always ends the one before, voiced or not.
            AudioDirector.StopVoice();
            var cue = Find(Enabled, lineId, speaker, text);
            if (cue != null)
            {
                AudioDirector.PlayVoice(cue);
            }

            return cue;
        }

        /// <summary>Called when the player moves on from a line.</summary>
        public static void OnLineEnded() => AudioDirector.StopVoice();

        public static AudioCueData Find(bool enabled, string lineId, string speaker, string text)
        {
            var registry = ContentSource.Registry;
            if (registry == null)
            {
                return null;
            }

            if (_lines == null || !ReferenceEquals(_from, registry))
            {
                _from = registry;
                _lines = VoiceLines.From(registry);
            }

            return _lines.Find(enabled, lineId, speaker, text);
        }
    }
}
