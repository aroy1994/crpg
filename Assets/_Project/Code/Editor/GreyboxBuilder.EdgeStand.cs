using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// QB-13: a small, ragged stand of the Dellwood's own trees just past Silverdell's west edge, so a camera at that edge
    /// looks at real oaks, birches and holly, not at the backdrop's first rise of painted crowns (which read close up as a
    /// flat face with straight edges, however it was coloured). Built with the Dellwood (GreyboxBuilder.DellValley.cs).
    /// </summary>
    public static partial class GreyboxBuilder
    {
        /// <summary>The stand's area: from just past the edge (the edge brush stands at -114) out over the backdrop's first rise.</summary>
        public static readonly Rect WestEdgeStandArea = new Rect(-121.5f, -32f, 6.1f, 80f);

        /// <summary>The holloway leaves the map here (z about 0): the stand leaves the lane open.</summary>
        public const float WestEdgeLaneHalfWidth = 4.5f;

        /// <summary>One piece of the stand: what, where, turned and scaled how, and whether it blocks.</summary>
        public struct StandPiece
        {
            public string Kit;
            public string Name;
            public Vector2 At;
            public float Yaw;
            public float Scale;
            public bool Solid;
            public bool IsTree;
        }

        // The band is only 6 m deep, so two trunks already on one x (or one z, to 20 cm) keep a third off it: no rows.
        private static bool OnALine(List<Vector2> trees, Vector2 at) =>
            trees.Count(t => Mathf.Round(t.x * 5f) == Mathf.Round(at.x * 5f)) >= 2 || trees.Count(t => Mathf.Round(t.y * 5f) == Mathf.Round(at.y * 5f)) >= 2;

        /// <summary>
        /// The stand's layout, seeded: trees thrown at random (no rows) at least 2.6 m apart and in clumps (Perlin noise
        /// thins them into gaps), undergrowth between. <paramref name="has"/> says which kit pieces this computer has (the
        /// Dellwood oaks and birches where present, else the old models); <paramref name="clear"/> keeps it off paths,
        /// water and use spots.
        /// </summary>
        public static List<StandPiece> WestEdgeStandLayout(Func<string, bool> has, Func<Vector2, float, bool> clear)
        {
            var random = new System.Random(1913);
            float Next() => (float)random.NextDouble();
            var area = WestEdgeStandArea;
            var pieces = new List<StandPiece>();
            var trees = new List<Vector2>();
            var oaks = DellwoodOaks(has);
            var birches = DellwoodBirches(has);
            bool Open(Vector2 at, float radius) => Mathf.Abs(at.y) > WestEdgeLaneHalfWidth + radius && clear(at, radius);

            for (var attempt = 0; attempt < 900 && trees.Count < 46; attempt++)
            {
                var at = new Vector2(area.xMin + (Next() * area.width), area.yMin + (Next() * area.height));
                var clump = Mathf.PerlinNoise((at.x * 0.11f) + 4.3f, (at.y * 0.11f) + 9.1f);
                if (Next() > Mathf.InverseLerp(0.22f, 0.62f, clump) || !Open(at, 2f) || trees.Exists(t => (t - at).sqrMagnitude < 2.6f * 2.6f)
                    || OnALine(trees, at))
                {
                    continue;
                }

                trees.Add(at);
                var roll = Next();
                var yaw = Next() * 360f;
                if (roll < 0.58f)
                {
                    pieces.Add(new StandPiece { Kit = oaks[random.Next(Math.Min(3, oaks.Length))], Name = "Edge Tree (oak)", At = at, Yaw = yaw, Scale = 0.85f + (Next() * 0.5f), Solid = true, IsTree = true });
                }
                else if (roll < 0.84f)
                {
                    pieces.Add(new StandPiece { Kit = birches[random.Next(birches.Length)], Name = "Edge Tree (birch)", At = at, Yaw = yaw, Scale = 0.85f + (Next() * 0.35f), Solid = true, IsTree = true });
                }
                else
                {
                    pieces.Add(new StandPiece { Kit = random.Next(2) == 0 ? "scrub-bush" : "scrub-bush-gnarled", Name = "Edge Holly", At = at, Yaw = yaw, Scale = 1.1f + (Next() * 0.5f), Solid = true });
                }
            }

            // Undergrowth: bracken and brush among the trunks, never on one.
            var under = new List<Vector2>();
            for (var attempt = 0; attempt < 500 && under.Count < 70; attempt++)
            {
                var at = new Vector2(area.xMin + (Next() * area.width), area.yMin + (Next() * area.height));
                if (!Open(at, 0.6f) || trees.Exists(t => (t - at).sqrMagnitude < 1.3f * 1.3f) || under.Exists(u => (u - at).sqrMagnitude < 1.1f * 1.1f))
                {
                    continue;
                }

                under.Add(at);
                var roll = Next();
                var yaw = Next() * 360f;
                if (roll < 0.55f)
                {
                    var fern = new[] { "forest-fern-cluster", "bracken-cluster-01", "bracken-cluster-02" };
                    pieces.Add(new StandPiece { Kit = fern[random.Next(fern.Length)], Name = "Edge Bracken", At = at, Yaw = yaw, Scale = 0.9f + (Next() * 0.4f) });
                }
                else
                {
                    var brush = new[] { "bush_b", "bush_a", "scrub-bush" };
                    pieces.Add(new StandPiece { Kit = brush[random.Next(brush.Length)], Name = "Edge Brush", At = at, Yaw = yaw, Scale = 1f + (Next() * 0.5f), Solid = true });
                }
            }

            return pieces;
        }

        /// <summary>Places the stand under the Dellwood's section (GroundShaper seats it on the painted ground afterwards).</summary>
        private static void WestEdgeStand(GameObject parent)
        {
            var spots = UseSpotPoints("Silverdell");
            bool Clear(Vector2 at, float radius) =>
                ValleyPathCoverage(at.x, at.y) < 0.05f && !InWater(at.x, at.y) && DistanceTo(Clearspring, at.x, at.y) > 2.5f + radius
                && spots.TrueForAll(s => Vector2.Distance(s, at) > 2.5f + radius);

            var stand = new GameObject("West Edge Stand (QB-13)");
            stand.transform.SetParent(parent.transform, false);
            foreach (var piece in WestEdgeStandLayout(KitLibrary.Has, Clear))
            {
                Put(stand, piece.Kit, piece.Name, piece.At, piece.Yaw, piece.Scale, piece.Solid);
            }
        }

        [Serializable]
        private sealed class UseSpotFile
        {
            public UseSpotEntry[] spots;
        }

        [Serializable]
        private sealed class UseSpotEntry
        {
            public float[] at;
        }

        /// <summary>The use spots (x, z) of a scene, from its data file (none if it isn't there yet).</summary>
        public static List<Vector2> UseSpotPoints(string scene)
        {
            var result = new List<Vector2>();
            var path = Path.Combine("Assets", "_Project", "Data", "UseSpots", $"usespots.{scene.ToLowerInvariant()}.json");
            if (!File.Exists(path))
            {
                return result;
            }

            var file = JsonUtility.FromJson<UseSpotFile>(File.ReadAllText(path));
            foreach (var spot in file?.spots ?? new UseSpotEntry[0])
            {
                if (spot.at != null && spot.at.Length >= 3)
                {
                    result.Add(new Vector2(spot.at[0], spot.at[2]));
                }
            }

            return result;
        }
    }
}
