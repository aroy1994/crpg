namespace Crpg.Game.Sneaking
{
    /// <summary>
    /// GG-1: the party is sneaking out of a fight: everyone moves at half speed and counts as Avoiding Notice (Stealth
    /// against each watcher's Perception DC, and Stealth for initiative if a fight starts). Toggled by the player.
    /// </summary>
    public static class SneakMode
    {
        public static bool On { get; set; }
    }
}
