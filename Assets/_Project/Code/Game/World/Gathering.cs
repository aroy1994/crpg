using System;
using System.Collections.Generic;
using System.Linq;

namespace Crpg.Game.World
{
    /// <summary>QB-7: one place in a gathering where one person can be: a seat (a use spot) or a patch of floor to stand on.</summary>
    public readonly struct GatherPoint
    {
        public GatherPoint(string key, double x, double z, bool seat)
        {
            Key = key;
            X = x;
            Z = z;
            Seat = seat;
        }

        /// <summary>The use spot's id for a seat; "stand-N" for floor.</summary>
        public string Key { get; }

        public double X { get; }

        public double Z { get; }

        public bool Seat { get; }

        public double DistanceTo(GatherPoint other) => Math.Sqrt(((X - other.X) * (X - other.X)) + ((Z - other.Z) * (Z - other.Z)));
    }

    /// <summary>
    /// QB-7: a place many people go at once (the Lucky Strike of an evening): it has so many seats and so much floor, and
    /// room for so many people. Each person who comes gets a point of their own (a seat if they want one and one is free,
    /// else somewhere to stand), never one somebody else has, and once it holds <see cref="Cap"/> people the rest are
    /// turned away (the caller sends them somewhere else). Playtest QB-0: forty people used to be sent to random points in
    /// one 2.5 m circle and stood in a clump through each other and the tables.
    /// </summary>
    public sealed class Gathering
    {
        private readonly List<GatherPoint> _points;
        private readonly Dictionary<string, int> _claims = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<int, string> _holders = new Dictionary<int, string>();

        public Gathering(string id, IEnumerable<GatherPoint> points, int cap)
        {
            Id = id;
            _points = (points ?? Enumerable.Empty<GatherPoint>()).ToList();
            Cap = Math.Max(0, Math.Min(cap, _points.Count));
        }

        public string Id { get; }

        public IReadOnlyList<GatherPoint> Points => _points;

        /// <summary>The most people it holds at once (never more than it has points for).</summary>
        public int Cap { get; }

        /// <summary>How many are there (or on their way) now.</summary>
        public int Count => _claims.Count;

        public bool Full => Count >= Cap;

        /// <summary>The point this person holds, or -1.</summary>
        public int PointOf(string who) => who != null && _claims.TryGetValue(who, out var index) ? index : -1;

        /// <summary>Who holds this point, or null.</summary>
        public string HolderOf(int point) => _holders.TryGetValue(point, out var who) ? who : null;

        /// <summary>
        /// A point for this person (the one they hold already, if any): a free seat first when they want to sit, else a
        /// free patch of floor (and a seat after all when the floor is full). -1 when the place is full or every point is
        /// taken.
        /// </summary>
        /// <param name="seed">Picks among the free points, so people spread through the room the same way each time.</param>
        /// <param name="takenElsewhere">A seat somebody outside this gathering is using (someone sat on the bench for their meal).</param>
        /// <param name="force">A story scene or a pinned step: over the cap if a point is still free.</param>
        public int Claim(string who, bool wantsSeat, int seed, Func<GatherPoint, bool> takenElsewhere = null, bool force = false)
        {
            if (string.IsNullOrEmpty(who))
            {
                return -1;
            }

            var held = PointOf(who);
            if (held >= 0)
            {
                return held;
            }

            if (Full && !force)
            {
                return -1;
            }

            var pick = Pick(wantsSeat, seed, takenElsewhere);
            if (pick < 0 && wantsSeat)
            {
                pick = Pick(false, seed, takenElsewhere);
            }
            else if (pick < 0)
            {
                pick = Pick(true, seed, takenElsewhere);
            }

            if (pick >= 0)
            {
                _claims[who] = pick;
                _holders[pick] = who;
            }

            return pick;
        }

        public void Release(string who)
        {
            if (who != null && _claims.TryGetValue(who, out var index))
            {
                _claims.Remove(who);
                _holders.Remove(index);
            }
        }

        public void Clear()
        {
            _claims.Clear();
            _holders.Clear();
        }

        private int Pick(bool seat, int seed, Func<GatherPoint, bool> takenElsewhere)
        {
            var free = new List<int>();
            for (var i = 0; i < _points.Count; i++)
            {
                if (_points[i].Seat == seat && !_holders.ContainsKey(i) && (takenElsewhere == null || !takenElsewhere(_points[i])))
                {
                    free.Add(i);
                }
            }

            return free.Count == 0 ? -1 : free[(seed & 0x7fffffff) % free.Count];
        }
    }

    /// <summary>QB-7: lays out the floor of a gathering: where people can stand without standing in each other or the furniture.</summary>
    public static class GatheringLayout
    {
        /// <summary>
        /// Standing points on a staggered grid inside a circle, each at least <paramref name="spacing"/> from the next and
        /// <paramref name="seatClearance"/> from any seat, and none where <paramref name="blocked"/> says there's a table, a
        /// wall or no floor. Nearest the middle first.
        /// </summary>
        public static List<GatherPoint> StandingPoints(double centreX, double centreZ, double radius, double spacing,
            IEnumerable<GatherPoint> seats, double seatClearance, Func<double, double, bool> blocked)
        {
            var points = new List<GatherPoint>();
            if (radius <= 0 || spacing <= 0)
            {
                return points;
            }

            var seatList = (seats ?? Enumerable.Empty<GatherPoint>()).ToList();
            var row = spacing * Math.Sqrt(3) / 2;
            var rows = (int)Math.Ceiling(radius / row);
            var candidates = new List<(double x, double z, double d)>();
            for (var r = -rows; r <= rows; r++)
            {
                var z = centreZ + (r * row);
                var shift = (r & 1) == 0 ? 0 : spacing / 2;
                var columns = (int)Math.Ceiling(radius / spacing) + 1;
                for (var c = -columns; c <= columns; c++)
                {
                    var x = centreX + (c * spacing) + shift;
                    var d = Math.Sqrt(((x - centreX) * (x - centreX)) + ((z - centreZ) * (z - centreZ)));
                    if (d <= radius)
                    {
                        candidates.Add((x, z, d));
                    }
                }
            }

            foreach (var (x, z, _) in candidates.OrderBy(c => c.d))
            {
                var here = new GatherPoint("stand-" + points.Count, x, z, false);
                if ((blocked != null && blocked(x, z)) || seatList.Any(s => s.DistanceTo(here) < seatClearance) || points.Any(p => p.DistanceTo(here) < spacing - 1e-6))
                {
                    continue;
                }

                points.Add(here);
            }

            return points;
        }

        /// <summary>The closest any two points come (for tests and the owner's checks); infinity for fewer than two.</summary>
        public static double MinGap(IReadOnlyList<GatherPoint> points)
        {
            var gap = double.PositiveInfinity;
            for (var i = 0; i < points.Count; i++)
            {
                for (var j = i + 1; j < points.Count; j++)
                {
                    gap = Math.Min(gap, points[i].DistanceTo(points[j]));
                }
            }

            return gap;
        }
    }
}
