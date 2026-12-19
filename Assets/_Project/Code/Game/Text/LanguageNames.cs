using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Text
{
    /// <summary>
    /// DD-1: turns a language's data ID ("dwarven") into the name the player sees ("Holdspeech") from settings.languages.
    /// Everything the player reads goes through here; the data IDs stay as they are.
    /// </summary>
    public static class LanguageNames
    {
        public static string Of(ContentRegistry registry, string languageId)
        {
            var entry = Entry(registry, languageId);
            if (entry != null)
            {
                return entry.Name;
            }

            // A language with no entry yet still reads as a word, not an ID.
            return string.IsNullOrEmpty(languageId) ? string.Empty : CultureInfo.InvariantCulture.TextInfo.ToTitleCase(languageId.Replace('-', ' '));
        }

        /// <summary>Owner, 2026-12-19 (QA H-2): "Draft." closing a note is a writers' marker, never shown.</summary>
        public const string DraftMarker = ShownText.DraftMarker;

        /// <summary>The short note for a tooltip (without working markers), or null.</summary>
        public static string NoteOf(ContentRegistry registry, string languageId) => ShownText.Of(Entry(registry, languageId)?.Note);

        /// <summary>True when the language's note is still marked as a draft.</summary>
        public static bool IsDraft(ContentRegistry registry, string languageId) => ShownText.IsMarked(Entry(registry, languageId)?.Note);

        /// <summary>A note as the player reads it (see <see cref="ShownText.Of"/>).</summary>
        public static string Shown(string note) => ShownText.Of(note);

        public static string List(ContentRegistry registry, IEnumerable<string> languageIds) => string.Join(", ", languageIds.Select(id => Of(registry, id)));

        private static LanguageNameData Entry(ContentRegistry registry, string languageId)
        {
            if (registry == null || languageId == null)
            {
                return null;
            }

            return registry.OfType<SettingsData>().Where(s => s.Languages != null).SelectMany(s => s.Languages.Languages)
                .FirstOrDefault(l => l != null && string.Equals(l.Id, languageId, System.StringComparison.OrdinalIgnoreCase));
        }
    }
}
