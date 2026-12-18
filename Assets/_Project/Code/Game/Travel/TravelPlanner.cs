using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Rules.Exploration;

namespace Crpg.Game.Travel
{
    /// <summary>Where a destination stands for the party right now.</summary>
    public enum TravelState
    {
        /// <summary>The party is there.</summary>
        Here,

        /// <summary>Visited and open: the party can go.</summary>
        Open,

        /// <summary>Not visited yet.</summary>
        NotVisited,

        /// <summary>The story hasn't opened it yet (its open flag isn't set).</summary>
        NotOpen,

        /// <summary>Closed for good, or since its closed flag was set.</summary>
        Closed,
    }

    /// <summary>One destination on the travel map, as the party sees it now.</summary>
    public sealed class TravelOption
    {
        public AreaData Area { get; set; }

        public AtlasPlaceData Place { get; set; }

        public TravelState State { get; set; }

        /// <summary>Why it can't be picked (empty when it can).</summary>
        public string Reason { get; set; }

        /// <summary>Minutes on the road from where the party is (0 when here).</summary>
        public int Minutes { get; set; }

        public bool CanGo => State == TravelState.Open;
    }

    /// <summary>
    /// EE-1: free travel between visited areas. Which areas the travel map offers, which are locked and why, and how
    /// long the road takes: the distance between the areas' atlas places in miles (the Thornvale map is drawn in true
    /// miles) at the party's travel speed, plus the difference in depth (down the mine), never under
    /// <see cref="MinimumMinutes"/>, rounded up to <see cref="RoundTo"/> minutes. All of it comes from data.
    /// </summary>
    public sealed class TravelPlanner
    {
        public const int MinimumMinutes = 10;
        public const int RoundTo = 5;
        public const int DefaultSpeed = 25;

        public const string NotVisitedReason = "You haven't been there yet.";
        public const string HereReason = "You are here.";

        private readonly ContentRegistry _registry;
        private readonly AtlasData _atlas;
        private readonly Dictionary<string, AtlasPlaceData> _places;
        private readonly double _milesPerUnit;

        public TravelPlanner(ContentRegistry registry, AtlasData atlas = null)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _atlas = atlas ?? registry.OfType<AtlasData>().FirstOrDefault();
            _places = (_atlas?.Places ?? new List<AtlasPlaceData>()).Where(p => !string.IsNullOrEmpty(p.Id)).GroupBy(p => p.Id).ToDictionary(g => g.Key, g => g.First());

            // The first layer drawn in true miles sets the scale of world-map units.
            var miles = _atlas?.Layers?.FirstOrDefault(l => l.Miles > 0f && l.Width > 0f);
            _milesPerUnit = miles != null ? miles.Miles / miles.Width : 0.0;
        }

        public AtlasData Atlas => _atlas;

        /// <summary>Every area that takes part in travel (destinations and the rest).</summary>
        public IEnumerable<AreaData> TravelAreas => _registry.OfType<AreaData>().Where(a => a.Travel != null && !string.IsNullOrEmpty(a.Travel.Place));

        /// <summary>The areas the travel map can show as destinations, in a stable order.</summary>
        public IEnumerable<AreaData> Destinations => TravelAreas.Where(a => a.Travel.Destination).OrderBy(a => a.Travel.Place, StringComparer.Ordinal).ThenBy(a => a.Travel.DepthMinutes).ThenBy(a => a.Id, StringComparer.Ordinal);

        public AtlasPlaceData PlaceOf(AreaData area) =>
            area?.Travel != null && !string.IsNullOrEmpty(area.Travel.Place) && _places.TryGetValue(area.Travel.Place, out var place) ? place : null;

        /// <summary>Miles in a straight line between two areas' places (0 if either has none).</summary>
        public double Miles(AreaData from, AreaData to)
        {
            var a = PlaceOf(from);
            var b = PlaceOf(to);
            if (a == null || b == null || _milesPerUnit <= 0)
            {
                return 0;
            }

            var dx = (double)a.X - b.X;
            var dy = (double)a.Y - b.Y;
            return Math.Sqrt((dx * dx) + (dy * dy)) * _milesPerUnit;
        }

        /// <summary>Minutes on the road from one area to another at this Speed.</summary>
        public int Minutes(AreaData from, AreaData to, int speedFeet)
        {
            if (from != null && to != null && from.Id == to.Id)
            {
                return 0;
            }

            var walk = TravelSpeed.Minutes(Miles(from, to), speedFeet <= 0 ? DefaultSpeed : speedFeet);
            var samePlace = from?.Travel != null && to?.Travel != null && from.Travel.Place == to.Travel.Place;
            var depth = samePlace
                ? Math.Abs(from.Travel.DepthMinutes - to.Travel.DepthMinutes)
                : (from?.Travel?.DepthMinutes ?? 0) + (to?.Travel?.DepthMinutes ?? 0);
            var total = Math.Max(MinimumMinutes, walk + depth);
            return (total + RoundTo - 1) / RoundTo * RoundTo;
        }

        /// <summary>The party travels at its slowest member's Speed (25 feet if nobody is in it).</summary>
        public static int PartySpeed(PartyState party)
        {
            var speeds = party?.Members.Select(m => m.Character?.Speed ?? DefaultSpeed).Where(s => s > 0).ToList();
            return speeds == null || speeds.Count == 0 ? DefaultSpeed : speeds.Min();
        }

        /// <summary>The state of one destination for this party, standing in <paramref name="currentAreaId"/>.</summary>
        public TravelOption Option(AreaData area, PartyState party, string currentAreaId, bool unlockAll = false)
        {
            var here = _registry.TryGet<AreaData>(currentAreaId ?? string.Empty, out var current) ? current : null;
            var option = new TravelOption { Area = area, Place = PlaceOf(area), Reason = string.Empty };
            if (area.Id == currentAreaId)
            {
                option.State = TravelState.Here;
                option.Reason = HereReason;
                return option;
            }

            option.Minutes = Minutes(here, area, PartySpeed(party));
            option.State = StateOf(area, party, out var reason);
            option.Reason = reason;

            // Testing opens what the party hasn't reached; a place closed for good (the one-time prologue) stays closed.
            if (unlockAll && option.State != TravelState.Closed)
            {
                option.State = TravelState.Open;
                option.Reason = string.Empty;
            }
            return option;
        }

        /// <summary>Every destination for this party.</summary>
        public IReadOnlyList<TravelOption> Options(PartyState party, string currentAreaId, bool unlockAll = false) =>
            Destinations.Select(a => Option(a, party, currentAreaId, unlockAll)).ToList();

        private static TravelState StateOf(AreaData area, PartyState party, out string reason)
        {
            var travel = area.Travel;
            if (travel.Closed || IsSet(party, travel.ClosedFlag))
            {
                reason = travel.ClosedReason ?? string.Empty;
                return TravelState.Closed;
            }

            if (party == null || !party.VisitedAreas.Contains(area.Id))
            {
                reason = NotVisitedReason;
                return TravelState.NotVisited;
            }

            if (!string.IsNullOrEmpty(travel.OpenFlag) && !IsSet(party, travel.OpenFlag))
            {
                reason = travel.OpenReason ?? string.Empty;
                return TravelState.NotOpen;
            }

            reason = string.Empty;
            return TravelState.Open;
        }

        private static bool IsSet(PartyState party, string flag) =>
            party != null && !string.IsNullOrEmpty(flag) && party.Flags.IsDeclared(flag) && party.Flags.GetBool(flag);

        /// <summary>
        /// The save migration: a save from before visited areas were kept counts every area whose visited flags are
        /// set as visited.
        /// </summary>
        public static void MarkVisitedFromFlags(PartyState party, ContentRegistry registry)
        {
            if (party == null || registry == null)
            {
                return;
            }

            foreach (var area in registry.OfType<AreaData>().Where(a => a.Travel != null))
            {
                if (area.Travel.VisitedFlags.Any(f => IsSet(party, f)))
                {
                    party.VisitedAreas.Add(area.Id);
                }
            }
        }
    }
}
