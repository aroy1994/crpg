using System;
using System.Linq;

namespace Crpg.Game.Audio
{
    /// <summary>
    /// QB-13: which sound a Yarn <c>&lt;&lt;sfx name&gt;&gt;</c> line means. The four sounds <see cref="SoundSynth"/>
    /// makes from numbers stay generated; every other name is a recorded cue, so a new story sound is a data file and
    /// a Yarn line, with no code.
    /// </summary>
    public static class StorySounds
    {
        /// <summary>Story cues are named audio.sfx.story-bell and so on; Yarn uses the short name (bell).</summary>
        public const string CuePrefix = "audio.sfx.story-";

        /// <summary>A name that starts like this is already a whole cue id (audio.sfx.door-stone).</summary>
        private const string AnyCuePrefix = "audio.";

        /// <summary>The cue a story sound name plays, or null when the name is a generated sound (or empty).</summary>
        public static string CueFor(string name)
        {
            if (string.IsNullOrEmpty(name) || SoundSynth.All.Contains(name))
            {
                return null;
            }

            return name.StartsWith(AnyCuePrefix, StringComparison.Ordinal) ? name : CuePrefix + name;
        }
    }
}
