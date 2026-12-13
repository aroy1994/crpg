using System;
using System.Collections.Generic;
using System.Linq;

namespace Crpg.Game.Text
{
    /// <summary>
    /// B-1: fits a long creature name ("Elite Hollow Banner Sergeant") into a narrow space such as a turn-order tile.
    /// The first word (often "Elite" or "Weak") and the last word (what the creature is) matter most, so the words
    /// between them become initials first, then the first word, and only then is the last word cut short.
    /// </summary>
    public static class ShortNames
    {
        public const string Ellipsis = "…";

        /// <summary>The longest form of <paramref name="name"/> whose width, by <paramref name="measure"/>, fits.</summary>
        public static string Fit(string name, Func<string, float> measure, float maxWidth)
        {
            if (string.IsNullOrEmpty(name) || measure(name) <= maxWidth)
            {
                return name;
            }

            foreach (var candidate in Candidates(name))
            {
                if (measure(candidate) <= maxWidth)
                {
                    return candidate;
                }
            }

            return Ellipsis;
        }

        /// <summary>Ever shorter forms of a name, in the order they're tried.</summary>
        public static IEnumerable<string> Candidates(string name)
        {
            var words = name.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).ToList();

            // P-2 fix 14: a number on the end ("Weak Tunnel Rat 1") belongs to the creature word, so "Rat 1" stays whole.
            if (words.Count > 1 && words[words.Count - 1].All(char.IsDigit))
            {
                words[words.Count - 2] += " " + words[words.Count - 1];
                words.RemoveAt(words.Count - 1);
            }

            return CandidatesOf(words.ToArray());
        }

        private static IEnumerable<string> CandidatesOf(string[] words)
        {
            if (words.Length > 1)
            {
                // The middle words become initials one at a time, from the right.
                for (var i = words.Length - 2; i >= 1; i--)
                {
                    words[i] = Initial(words[i]);
                    yield return string.Join(" ", words);
                }

                words[0] = Initial(words[0]);
                yield return string.Join(" ", words);
            }

            // Then the last word loses letters from its end.
            var last = words[words.Length - 1];
            var head = words.Length > 1 ? string.Join(" ", words.Take(words.Length - 1)) + " " : string.Empty;
            for (var keep = last.Length - 1; keep >= 1; keep--)
            {
                yield return head + last.Substring(0, keep) + Ellipsis;
            }
        }

        private static string Initial(string word) => word.Length <= 2 ? word : word.Substring(0, 1) + ".";
    }
}
