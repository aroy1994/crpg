using System;

namespace Crpg.Game.Dialogue
{
    /// <summary>
    /// PT-2 (item 7): matching the speaker's name on a Yarn line to the person standing in the scene, since lines
    /// shorten names ("Foreman Coombs" for "Foreman Jory Coombs", "Dace" for "Dace Hollin").
    /// </summary>
    public static class SpeakerNames
    {
        /// <summary>How well a name fits: 0 the same name, 1 the same first and last words, 2 the first name alone; -1 no fit.</summary>
        public static int Match(string spoken, string candidate)
        {
            if (string.IsNullOrWhiteSpace(spoken) || string.IsNullOrWhiteSpace(candidate))
            {
                return -1;
            }

            if (string.Equals(spoken.Trim(), candidate.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            var words = spoken.Trim().Split(' ');
            var parts = candidate.Trim().Split(' ');
            if (words.Length > 1 && parts.Length > 1
                && string.Equals(parts[0], words[0], StringComparison.OrdinalIgnoreCase)
                && string.Equals(parts[parts.Length - 1], words[words.Length - 1], StringComparison.OrdinalIgnoreCase))
            {
                return 1;
            }

            return words.Length == 1 && string.Equals(parts[0], words[0], StringComparison.OrdinalIgnoreCase) ? 2 : -1;
        }
    }
}
