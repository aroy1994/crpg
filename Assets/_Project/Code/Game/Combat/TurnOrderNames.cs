namespace Crpg.Game.Combat
{
    /// <summary>
    /// A-2: names short enough for a turn-order tile. When several of one creature fight, each gets a short numbered
    /// name ("Cutthroat 1", "Cutthroat 2") for its tile; the full name ("Hollow Banner Cutthroat 2") stays in the log and
    /// the tile's tooltip.
    /// </summary>
    public static class TurnOrderNames
    {
        /// <summary>Longest base name kept whole on a tile (the number and a space still fit after it).</summary>
        public const int FitsInTile = 10;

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
    }
}
