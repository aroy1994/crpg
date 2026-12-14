namespace Crpg.Game.Combat
{
    /// <summary>
    /// Z-2 (R5-12): the one short name a creature goes by in a fight, the same on its turn-order tile, in the log and in
    /// tooltips. A name that fits a tile is kept whole ("Tunnel Rat", "Rubble Crawler"); a longer one goes by its last
    /// word ("Hollow Banner Cutthroat" becomes "Cutthroat"). When several of one creature fight, each gets a number
    /// ("Tunnel Rat 1"). A weak or elite adjustment is never part of the name: it's a tag (<see cref="Combatant.AdjustmentTag"/>).
    /// </summary>
    public static class TurnOrderNames
    {
        /// <summary>Longest base name kept whole (a tile's name line holds about this many letters; a number wraps under it).</summary>
        public const int FitsInTile = 14;

        /// <summary>Names such as "the brood-mother" keep their article in sentences; it doesn't count toward the length.</summary>
        private const string Article = "the ";

        /// <summary>The name itself if it's short, else its last word ("Blackwood Man-at-Arms" becomes "Man-at-Arms").</summary>
        public static string ShortBase(string name)
        {
            var trimmed = (name ?? string.Empty).Trim();
            if (trimmed.Length <= FitsInTile)
            {
                return trimmed;
            }

            var space = trimmed.LastIndexOf(' ');
            return space < 0 ? trimmed : trimmed.Substring(space + 1);
        }

        public static string Numbered(string name, int number) => $"{ShortBase(name)} {number}";

        /// <summary>
        /// The display name for a creature: its short base, numbered when <paramref name="number"/> is above 0. A leading
        /// lower-case "the" stays, so log lines still read "hits the brood-mother".
        /// </summary>
        public static string Display(string name, int number = 0)
        {
            var trimmed = (name ?? string.Empty).Trim();
            var article = trimmed.StartsWith(Article, System.StringComparison.Ordinal) && trimmed.Length > Article.Length ? Article : string.Empty;
            var shortName = article + ShortBase(trimmed.Substring(article.Length));
            return number > 0 ? $"{shortName} {number}" : shortName;
        }
    }
}
