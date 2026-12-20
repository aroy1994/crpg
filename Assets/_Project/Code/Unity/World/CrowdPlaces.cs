using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.World;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.World
{
    /// <summary>
    /// QB-7: the places many people go at once (the Lucky Strike of an evening), from the world-life settings
    /// (animation.gatherings). Playtest QB-0, the Lucky Strike at dusk: every drinker, every hungry wanderer and the rain's
    /// shelter-seekers were sent to their own random point in one 2.5 m circle, so about forty people stood in one clump
    /// through each other and the tables, and nobody sat (a free evening is "wander", which never looked for chairs). Now
    /// each comer is given a place of their own (<see cref="Gathering"/>): a free seat for those who sit, else a patch of
    /// floor clear of the furniture and at least a pace from the next person; when it holds its cap the rest go to its
    /// overflow place (the yard out front) or home.
    /// </summary>
    public static class CrowdPlaces
    {
        /// <summary>Where one comer goes.</summary>
        public readonly struct Place
        {
            public Place(Vector3 point, UseSpot seat, float? yaw, string spotId, bool home)
            {
                Point = point;
                Seat = seat;
                Yaw = yaw;
                SpotId = spotId;
                Home = home;
            }

            public Vector3 Point { get; }

            /// <summary>The seat to use (claim it), or null to stand.</summary>
            public UseSpot Seat { get; }

            /// <summary>Which way to face once there (toward the nearest neighbour or the room), for those standing.</summary>
            public float? Yaw { get; }

            /// <summary>The place they were let into (the overflow when the first was full).</summary>
            public string SpotId { get; }

            /// <summary>Every place was full: they go home for the evening instead.</summary>
            public bool Home { get; }
        }

        private sealed class Venue
        {
            public RoutineSpot Spot;
            public CrowdPlaceData Data;
            public Gathering Book;
            public readonly Dictionary<string, UseSpot> Seats = new Dictionary<string, UseSpot>();
            public float Floor;
        }

        private static readonly Dictionary<string, Venue> Venues = new Dictionary<string, Venue>();
        private static readonly Collider[] Overlaps = new Collider[16];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Venues.Clear();
            Keys.Clear();
        }

        private static AnimationLifeData Settings => NamedLife.AnimationSettings;

        /// <summary>True when this routine spot is a gathering place (it has numbers in the settings and is in the scene).</summary>
        public static bool IsCrowdPlace(string spotId) => Settings?.Gathering(spotId) != null && RoutineSpot.Find(spotId) != null;

        /// <summary>
        /// A place for <paramref name="who"/> at this spot (or its overflow), or null when the spot isn't a gathering
        /// place (the caller does as before). The same comer keeps the same place until they <see cref="Release"/> it.
        /// </summary>
        /// <param name="force">A pinned step (a story scene): in even when it's full, if any place is free.</param>
        public static Place? Claim(Component who, string spotId, int seed, bool wantsSeat, bool force = false)
        {
            var venue = VenueFor(spotId);
            if (venue == null || who == null)
            {
                return null;
            }

            var key = Key(who);
            for (var hop = 0; venue != null && hop < 3; hop++)
            {
                var index = venue.Book.Claim(key, wantsSeat, seed, p => p.Seat && venue.Seats.TryGetValue(p.Key, out var seat) && (seat == null || !seat.isActiveAndEnabled || !seat.FreeFor(who)), force);
                if (index >= 0)
                {
                    var point = venue.Book.Points[index];
                    venue.Seats.TryGetValue(point.Key, out var chair);
                    var at = chair != null ? chair.transform.position : new Vector3((float)point.X, venue.Floor, (float)point.Z);
                    return new Place(at, chair, chair != null ? (float?)null : FaceFrom(venue, index), venue.Spot.Id, false);
                }

                if (force)
                {
                    // Nowhere free at all: stand where the old way put them rather than not come.
                    return null;
                }

                venue = VenueFor(venue.Data.Overflow);
            }

            var home = VenueFor(spotId);
            return new Place(home.Spot.transform.position, null, null, null, true);
        }

        /// <summary>Gives up whatever place this comer holds (they've left, or are going somewhere else).</summary>
        public static void Release(Component who)
        {
            if (who == null || Venues.Count == 0)
            {
                return;
            }

            var key = Key(who);
            foreach (var venue in Venues.Values)
            {
                venue.Book.Release(key);
            }
        }

        /// <summary>For tests and the owner's checks: the gathering at a spot (its points, cap and who holds what), or null.</summary>
        public static Gathering BookOf(string spotId) => VenueFor(spotId)?.Book;

        /// <summary>For tests: where a point of a gathering is in the world.</summary>
        public static Vector3 WorldPoint(string spotId, int index)
        {
            var venue = VenueFor(spotId);
            var point = venue.Book.Points[index];
            return venue.Seats.TryGetValue(point.Key, out var seat) && seat != null ? seat.transform.position : new Vector3((float)point.X, venue.Floor, (float)point.Z);
        }

        private static readonly Dictionary<Component, string> Keys = new Dictionary<Component, string>();
        private static int _nextKey;

        private static string Key(Component who)
        {
            if (!Keys.TryGetValue(who, out var key))
            {
                key = "who-" + (++_nextKey).ToString(System.Globalization.CultureInfo.InvariantCulture);
                Keys[who] = key;
            }

            return key;
        }

        private static Venue VenueFor(string spotId)
        {
            if (string.IsNullOrEmpty(spotId))
            {
                return null;
            }

            var data = Settings?.Gathering(spotId);
            if (data == null)
            {
                return null;
            }

            var spot = RoutineSpot.Find(spotId);
            if (spot == null)
            {
                return null;
            }

            if (Venues.TryGetValue(spotId, out var venue) && venue.Spot == spot && venue.Data == data)
            {
                return venue;
            }

            // A new scene (or new settings): lay the place out afresh.
            venue = Build(spot, data);
            Venues[spotId] = venue;
            return venue;
        }

        private static Venue Build(RoutineSpot spot, CrowdPlaceData data)
        {
            var centre = spot.transform.position;
            var venue = new Venue { Spot = spot, Data = data, Floor = centre.y };
            var middlePoint = centre;
            if (NavMesh.SamplePosition(centre, out var middle, 3f, NavMesh.AllAreas))
            {
                venue.Floor = middle.position.y;
                middlePoint = middle.position;
            }

            var seats = new List<GatherPoint>();
            foreach (var use in UseSpot.All)
            {
                if (use == null || !data.SeatKinds.Contains(use.Kind) || use.User != UseSpotData.Anyone)
                {
                    continue;
                }

                var at = use.transform.position;
                var seat = use.SeatPoint;
                if (use.IsFurnitureSeat && !Crpg.Game.Animation.SeatPlacement.SeatInReach(at.x, at.z, seat.x, seat.z))
                {
                    continue; // QB-10: its furniture is too far off to sit on from there: nobody is seated on air
                }

                if (Flat(at - centre).magnitude <= data.Reach && Mathf.Abs(at.y - venue.Floor) < 1.5f && Reachable(middlePoint, at, data.Reach))
                {
                    seats.Add(new GatherPoint(use.Id, at.x, at.z, true));
                    venue.Seats[use.Id] = use;
                }
            }

            var fixedPeople = FixedPeople(centre, data.Reach + 1f);
            var standing = GatheringLayout.StandingPoints(centre.x, centre.z, data.Reach, data.Spacing, seats, data.Spacing * 0.8f,
                (x, z) => Blocked(new Vector3((float)x, venue.Floor, (float)z), middlePoint, data, fixedPeople));
            venue.Book = new Gathering(spot.Id, seats.Concat(standing), data.Cap);
            return venue;
        }

        /// <summary>
        /// No floor here (no navmesh right under it), furniture in the way (a table, a barrel), someone who stands there
        /// for their work (the keeper behind the bar), or only reached the long way round (outside the walls).
        /// </summary>
        private static bool Blocked(Vector3 at, Vector3 middle, CrowdPlaceData data, List<Vector3> fixedPeople)
        {
            if (!NavMesh.SamplePosition(at, out var hit, 1.2f, NavMesh.AllAreas) || Flat(hit.position - at).sqrMagnitude > 0.12f * 0.12f)
            {
                return true;
            }

            if (fixedPeople.Any(p => Flat(p - hit.position).sqrMagnitude < data.Spacing * data.Spacing))
            {
                return true;
            }

            var count = Physics.OverlapCapsuleNonAlloc(hit.position + (Vector3.up * 0.35f), hit.position + (Vector3.up * 1.5f), 0.28f, Overlaps, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var c = Overlaps[i];
                var person = c != null ? c.GetComponentInParent<Interactable>() : null;
                if (c != null && c.GetComponentInParent<NavMeshAgent>() == null && c.GetComponentInParent<Animator>() == null
                    && (person == null || person.Kind != InteractableKind.Talk) && c.GetComponentInParent<Movement.PartyMember>() == null)
                {
                    return true;
                }
            }

            return !Reachable(middle, hit.position, data.Reach);
        }

        /// <summary>Walkable from the middle without going far round (so not on the far side of a wall).</summary>
        private static bool Reachable(Vector3 from, Vector3 to, float reach)
        {
            if (!NavMesh.SamplePosition(to, out var end, 1.2f, NavMesh.AllAreas))
            {
                return false;
            }

            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(from, end.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
            {
                return false;
            }

            var length = 0f;
            for (var i = 1; i < path.corners.Length; i++)
            {
                length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            }

            return length <= (Flat(end.position - from).magnitude * 1.6f) + 1.5f;
        }

        /// <summary>Where people stand who don't move for their work, and townsfolk's posts (the keeper's place at the bar).</summary>
        private static List<Vector3> FixedPeople(Vector3 centre, float range)
        {
            var points = new List<Vector3>();
            foreach (var person in Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None))
            {
                if (person.Kind != InteractableKind.Talk)
                {
                    continue;
                }

                var life = person.GetComponent<NamedLife>();
                var at = life != null ? life.Post : person.transform.position;
                if (person.GetComponent<RoutineWalker>() == null && Flat(at - centre).sqrMagnitude <= range * range)
                {
                    points.Add(at);
                }
            }

            return points;
        }

        /// <summary>Standing people turn to the nearest other place in use (a word with a neighbour), else to the middle of the room.</summary>
        private static float? FaceFrom(Venue venue, int index)
        {
            var me = venue.Book.Points[index];
            GatherPoint? nearest = null;
            var best = 2.6;
            for (var i = 0; i < venue.Book.Points.Count; i++)
            {
                if (i == index || venue.Book.HolderOf(i) == null)
                {
                    continue;
                }

                var d = me.DistanceTo(venue.Book.Points[i]);
                if (d < best)
                {
                    best = d;
                    nearest = venue.Book.Points[i];
                }
            }

            var centre = venue.Spot.transform.position;
            var toX = nearest?.X ?? centre.x;
            var toZ = nearest?.Z ?? centre.z;
            var dx = toX - me.X;
            var dz = toZ - me.Z;
            return (dx * dx) + (dz * dz) < 0.01 ? (float?)null : Mathf.Atan2((float)dx, (float)dz) * Mathf.Rad2Deg;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
