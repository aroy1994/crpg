using System;
using System.Collections.Generic;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// QB-1: the shape of a level's ground, laid over a layout that was built flat (everything at y = 0).
    /// Two parts, so the shape never fights what stands on it:
    /// - <b>large</b>: slopes and rises (Gate Street's climb, the green's fall, the foot of the mine hill). Things follow it:
    ///   a building gets a level pad cut into it at the height under its middle, and the ground blends back out round it;
    /// - <b>detail</b>: swales, ditches, hollows and small bumps. Held back wherever something stands (a keep-clear
    ///   footprint), so no barrel ends up in a ditch.
    /// Plain arithmetic over rectangles: the scene pass (<see cref="GroundShaper"/>) feeds it footprints, the tests feed it
    /// numbers. Heights are offsets from the flat build (add them to y).
    /// </summary>
    public sealed class GroundShape
    {
        /// <summary>How far a pad's level ground runs on past its footprint before it starts to blend out (m).</summary>
        public const float PadShoulder = 0.4f;

        /// <summary>How far past the shoulder the ground takes to blend from the pad back to its own shape (m).</summary>
        public const float PadApron = 2.2f;

        /// <summary>How far round a keep-clear footprint the detail fades back in (m).</summary>
        public const float ClearFade = 1.2f;

        /// <summary>How much small props are sunk into the ground so they never show a gap on a gentle slope (m).</summary>
        public const float Bury = 0.03f;

        private const float CellSize = 8f;

        private readonly Func<float, float, float> _large;
        private readonly Func<float, float, float> _detail;
        private readonly List<Pad> _pads = new List<Pad>();
        private readonly List<Rect> _clear = new List<Rect>();
        private readonly Dictionary<Vector2Int, List<int>> _padCells = new Dictionary<Vector2Int, List<int>>();
        private readonly Dictionary<Vector2Int, List<int>> _clearCells = new Dictionary<Vector2Int, List<int>>();

        private struct Pad
        {
            public Rect Rect;
            public float Height;
        }

        public GroundShape(Func<float, float, float> large, Func<float, float, float> detail)
        {
            _large = large ?? ((x, z) => 0f);
            _detail = detail ?? ((x, z) => 0f);
        }

        public int PadCount => _pads.Count;

        public int ClearCount => _clear.Count;

        /// <summary>The slopes and rises alone, before any pad.</summary>
        public float Large(float x, float z) => _large(x, z);

        /// <summary>The swales, ditches and bumps alone, before anything holds them back.</summary>
        public float Detail(float x, float z) => _detail(x, z);

        /// <summary>A level pad under a building or a long wall: its footprint and the height it sits at.</summary>
        public void AddPad(Rect footprint, float height)
        {
            _pads.Add(new Pad { Rect = footprint, Height = height });
            Index(_padCells, footprint, PadShoulder + PadApron, _pads.Count - 1);
        }

        /// <summary>Where something stands: the detail (ditches, hollows, bumps) is held back there.</summary>
        public void AddKeepClear(Rect footprint)
        {
            _clear.Add(footprint);
            Index(_clearCells, footprint, ClearFade, _clear.Count - 1);
        }

        /// <summary>The offset to add to the flat build's ground at (x, z).</summary>
        public float Height(float x, float z)
        {
            var large = _large(x, z);
            var (padWeight, padHeight) = PadAt(x, z);
            if (padWeight > 0f)
            {
                large = Mathf.Lerp(large, padHeight, padWeight);
            }

            var detail = _detail(x, z);
            if (Mathf.Abs(detail) > 0.0001f)
            {
                detail *= 1f - Mathf.Max(ClearAt(x, z), padWeight);
            }

            return large + detail;
        }

        /// <summary>
        /// The offset a thing standing at (x, z) is moved by: the ground there, sunk by <see cref="Bury"/> when it is a
        /// small prop (so a gentle slope never shows a gap under one edge).
        /// </summary>
        public float Settle(float x, float z, bool sink) => Height(x, z) - (sink ? Bury : 0f);

        /// <summary>The steepest rise over a step of <paramref name="step"/> metres around (x, z), as rise over run.</summary>
        public float Slope(float x, float z, float step = 0.5f)
        {
            var dx = (Height(x + step, z) - Height(x - step, z)) / (2f * step);
            var dz = (Height(x, z + step) - Height(x, z - step)) / (2f * step);
            return Mathf.Sqrt((dx * dx) + (dz * dz));
        }

        /// <summary>How strongly a pad holds the ground at (x, z) (0..1) and the height it holds it at.</summary>
        private (float weight, float height) PadAt(float x, float z)
        {
            if (!_padCells.TryGetValue(Cell(x, z), out var list))
            {
                return (0f, 0f);
            }

            var best = 0f;
            var sum = 0f;
            var weighted = 0f;
            foreach (var i in list)
            {
                var pad = _pads[i];
                var d = Outside(pad.Rect, x, z) - PadShoulder;
                var w = d <= 0f ? 1f : 1f - Smooth(Mathf.Clamp01(d / PadApron));
                if (w <= 0f)
                {
                    continue;
                }

                best = Mathf.Max(best, w);
                // Where two pads meet, the nearer (stronger) one wins most.
                var w2 = w * w * w;
                sum += w2;
                weighted += w2 * pad.Height;
            }

            return best <= 0f ? (0f, 0f) : (best, weighted / sum);
        }

        private float ClearAt(float x, float z)
        {
            if (!_clearCells.TryGetValue(Cell(x, z), out var list))
            {
                return 0f;
            }

            var best = 0f;
            foreach (var i in list)
            {
                var d = Outside(_clear[i], x, z);
                best = Mathf.Max(best, d <= 0f ? 1f : 1f - Smooth(Mathf.Clamp01(d / ClearFade)));
                if (best >= 1f)
                {
                    break;
                }
            }

            return best;
        }

        private static void Index(Dictionary<Vector2Int, List<int>> cells, Rect rect, float reach, int index)
        {
            for (var cx = Mathf.FloorToInt((rect.xMin - reach) / CellSize); cx <= Mathf.FloorToInt((rect.xMax + reach) / CellSize); cx++)
            {
                for (var cz = Mathf.FloorToInt((rect.yMin - reach) / CellSize); cz <= Mathf.FloorToInt((rect.yMax + reach) / CellSize); cz++)
                {
                    var key = new Vector2Int(cx, cz);
                    if (!cells.TryGetValue(key, out var list))
                    {
                        list = new List<int>();
                        cells[key] = list;
                    }

                    list.Add(index);
                }
            }
        }

        private static Vector2Int Cell(float x, float z) => new Vector2Int(Mathf.FloorToInt(x / CellSize), Mathf.FloorToInt(z / CellSize));

        /// <summary>How far a point lies outside a rectangle (0 inside).</summary>
        public static float Outside(Rect rect, float x, float z)
        {
            var dx = Mathf.Max(rect.xMin - x, x - rect.xMax, 0f);
            var dz = Mathf.Max(rect.yMin - z, z - rect.yMax, 0f);
            return Mathf.Sqrt((dx * dx) + (dz * dz));
        }

        /// <summary>How far a point lies inside a rectangle (0 on or outside its edge).</summary>
        public static float Inside(Rect rect, float x, float z) =>
            Mathf.Max(0f, Mathf.Min(Mathf.Min(x - rect.xMin, rect.xMax - x), Mathf.Min(z - rect.yMin, rect.yMax - z)));

        /// <summary>1 inside a rectangle more than <paramref name="fade"/> from its edge, easing to 0 at the edge.</summary>
        public static float EdgeFade(Rect rect, float x, float z, float fade) => Smooth(Mathf.Clamp01(Inside(rect, x, z) / fade));

        public static float Smooth(float t) => t * t * (3f - (2f * t));

        /// <summary>Smoothstep from a to b (either way round).</summary>
        public static float Step(float a, float b, float value) => Smooth(Mathf.Clamp01((value - a) / (b - a)));

        /// <summary>Distance from a point to a polyline.</summary>
        public static float DistanceTo(Vector2[] line, float x, float z)
        {
            var p = new Vector2(x, z);
            var best = float.MaxValue;
            for (var i = 0; i < line.Length - 1; i++)
            {
                var a = line[i];
                var ab = line[i + 1] - a;
                var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + (ab * t)));
            }

            return best;
        }
    }
}
