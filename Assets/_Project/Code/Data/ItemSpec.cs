namespace Crpg.Data
{
    /// <summary>
    /// How content names one copy of an item that holds a chosen spell (a scroll or wand): the item ID, "@", then the
    /// spell ID, e.g. "item.1st-rank-scroll@spell.heal". Plain item IDs have no "@".
    /// </summary>
    public static class ItemSpec
    {
        public const char SpellSeparator = '@';

        public static string ItemId(string spec)
        {
            var at = spec?.IndexOf(SpellSeparator) ?? -1;
            return at < 0 ? spec : spec.Substring(0, at);
        }

        /// <summary>The spell the copy holds, or null.</summary>
        public static string SpellId(string spec)
        {
            var at = spec?.IndexOf(SpellSeparator) ?? -1;
            return at < 0 ? null : spec.Substring(at + 1);
        }

        public static string Format(string itemId, string spellId) => spellId == null ? itemId : itemId + SpellSeparator + spellId;
    }
}
