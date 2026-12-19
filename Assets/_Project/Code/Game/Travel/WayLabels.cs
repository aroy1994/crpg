namespace Crpg.Game.Travel
{
    /// <summary>
    /// PT-3 (playtest #8): what the pointer label says over a way in or out, so the player can tell a door from a road
    /// and knows a click goes through. Doors read "Enter: the place"; a way to another area adds how to travel.
    /// </summary>
    public static class WayLabels
    {
        public const string EnterPrefix = "Enter: ";

        /// <summary>The second line under a way to another area.</summary>
        public const string ExitLine = "Click to go. Shift-click: Travel";

        /// <summary>The button that opens the travel map, on the map screen and beside a way out.</summary>
        public const string TravelButton = "Travel";

        /// <summary>The inside door of a home or hall.</summary>
        public const string WayOut = "Way out";

        /// <summary>How near (meters) the party leader must be to a way out for its Travel button to show.</summary>
        public const float TravelButtonMeters = 7f;

        /// <summary>How near (meters) the party leader comes to a door or a way out before its first-time tip shows.</summary>
        public const float TipMeters = 12f;

        /// <summary>"Enter: Gerta Stone's House".</summary>
        public static string Enter(string place) => EnterPrefix + (string.IsNullOrWhiteSpace(place) ? "the building" : place.Trim());

        /// <summary>
        /// The label for a home or hall door: "Enter: name" on the street side, "Way out" on the inside.
        /// </summary>
        public static string Door(string name, bool leadsOut) => leadsOut ? WayOut : Enter(name);

        /// <summary>
        /// The label for a way to another scene. A doorway ("Chapel door") reads "Enter: the place beyond" (the scene's
        /// place name when known); a road, gate, shaft or crack keeps its own name with how to go and how to travel.
        /// </summary>
        public static string Exit(string name, string objectName, string placeBeyond)
        {
            if (IsDoorway(name, objectName))
            {
                // "Door to Old Dell" already says where it goes; "Chapel door" takes the scene's place name.
                var to = string.IsNullOrEmpty(name) ? -1 : name.LastIndexOf(" to ", System.StringComparison.OrdinalIgnoreCase);
                return Enter(to >= 0 ? name.Substring(to + 4) : string.IsNullOrWhiteSpace(placeBeyond) ? name : placeBeyond);
            }

            return (string.IsNullOrWhiteSpace(name) ? "Way out" : name) + "\n" + ExitLine;
        }

        /// <summary>True when a way between scenes is a door (opened and walked through) rather than a road or a shaft.</summary>
        public static bool IsDoorway(string name, string objectName) => Passages.Resolve(PassageKind.Auto, name, objectName) == PassageKind.Door;
    }
}
