using System.Text.RegularExpressions;
using Crpg.Data;

namespace Crpg.Game.Text
{
    /// <summary>
    /// Owner, 2026-12-19 (QA H-2): writers' working markers never reach the screen. Data text can open with a task tag
    /// ("GG-4 (draft): ...") or close with a standalone "Draft."; both stay in the data for the writers, and every view
    /// that shows such text passes it through here first.
    /// </summary>
    public static class ShownText
    {
        /// <summary>The closing marker on world text still waiting for approval.</summary>
        public const string DraftMarker = "Draft.";

        /// <summary>A leading task tag: an optional task ID ("GG-4", "FF-A") and "(draft)", then a colon.</summary>
        private static readonly Regex DraftTag = new Regex(@"^\s*(?:[A-Za-z0-9]+(?:-[A-Za-z0-9]+)*\s*)?\(draft\)\s*:\s*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>
        /// The text as the player reads it: a leading task tag and a closing "Draft." are taken off, and the first
        /// letter is made a capital where the tag left it lower case. Null when nothing is left.
        /// </summary>
        public static string Of(string text)
        {
            if (text == null)
            {
                return null;
            }

            var shown = text.Trim();
            var tag = DraftTag.Match(shown);
            if (tag.Success)
            {
                shown = shown.Substring(tag.Length);
                if (shown.Length > 0 && char.IsLower(shown[0]))
                {
                    shown = char.ToUpperInvariant(shown[0]) + shown.Substring(1);
                }
            }

            if (EndsWithMarker(shown))
            {
                shown = shown.Substring(0, shown.Length - DraftMarker.Length).TrimEnd();
            }

            return shown.Length == 0 ? null : shown;
        }

        /// <summary>
        /// An item's description for its tooltip. A tagged item description is the player's text behind the tag
        /// (item.fletch-tally: "GG-4 (draft): a folded tally..."), so only the markers come off.
        /// </summary>
        public static string ItemDescription(ContentItem item) => Of(item?.Description);

        /// <summary>
        /// A companion's, faction's or person's description for the Standing screen. There a tagged description is a
        /// writers' note (the FF-A ownership notes on individual.gerta-stone, .hester-coombs and .old-hamm say whose
        /// house and things are whose, for the theft rules), so nothing is shown in its place: null.
        /// </summary>
        public static string StandingDescription(ContentItem item) => item == null || HasDraftTag(item.Description) ? null : Of(item.Description);

        /// <summary>True when the text opens with a task tag ("FF-A (draft): ...").</summary>
        public static bool HasDraftTag(string text) => text != null && DraftTag.IsMatch(text);

        /// <summary>True when the text carries either working marker.</summary>
        public static bool IsMarked(string text) => HasDraftTag(text) || EndsWithMarker(text);

        /// <summary>The closing marker as a word of its own ("place. Draft."), not the end of a longer word.</summary>
        public static bool EndsWithMarker(string text)
        {
            var trimmed = text?.TrimEnd();
            if (trimmed == null || !trimmed.EndsWith(DraftMarker, System.StringComparison.Ordinal))
            {
                return false;
            }

            var before = trimmed.Length - DraftMarker.Length - 1;
            return before < 0 || char.IsWhiteSpace(trimmed[before]);
        }
    }
}
