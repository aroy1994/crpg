namespace Crpg.Data
{
    /// <summary>
    /// Which release the running game is. Content with <c>playerSelectableFrom</c> at or below this is offered to
    /// players; DLC packs raise it. Kept as one constant so nothing else hard-codes a release.
    /// </summary>
    public static class GameRelease
    {
        public const int Current = 1;

        public static bool IsSelectable(int? playerSelectableFrom) => playerSelectableFrom.HasValue && playerSelectableFrom.Value <= Current;
    }
}
