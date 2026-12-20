using System;
using System.Collections.Generic;
using Crpg.Game.World;
using Crpg.Unity.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Crpg.Editor
{
    /// <summary>
    /// QB-2 (water): the Dell valley's water made to look like water.
    /// - The Silverrun's bed is cut below its banks (<see cref="RiverProfile"/>): a stony bed a metre deep in the middle,
    ///   a steep face of mud, stones or reeds by stretch, a soft verge. It runs on past the map's edge in gorges.
    /// - The water (Crpg/Water) shows its depth, flows downstream with foam at stones, riffles and the wheel, and reflects
    ///   the sky. It runs clear above the mine and grey below; where the Clearspring comes in, its clean water holds a
    ///   tongue along its own bank, so the line where they meet shows.
    /// - The mill race (grey, with a grey crust) turns off the stream through the MQ-10 sluice gate; the wheel turns in it.
    /// - The tailings ponds: flat, still grey water dug into a low terrace by the river; grey mud banks drying into cracks
    ///   with settling stains; dead reeds; the KEEP OUT board. No WaterSurface on them, so no birds, fish or frogs come and
    ///   they make no sound.
    /// - Stepping stones across the Clearspring and the washing stone at its edge.
    /// Called from <see cref="BuildDellValley"/>; the ground's shape and paint call <see cref="RiverCut"/>,
    /// <see cref="TailingsGround"/>, <see cref="BankPaint"/> and <see cref="TailingsPaint"/>.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        public const string WaterArtFolder = "Assets/_Project/Art/Water";
        public const string WaterShaderName = "Crpg/Water";
        public const string MudCracksShaderName = "Crpg/MudCracks";

        /// <summary>The KEEP OUT board's painted face (Tools/Art/build-keep-out-sign.mjs).</summary>
        public const string KeepOutTexture = WaterArtFolder + "/Textures/T_keep_out_sign.png";

        /// <summary>How far the Silverrun runs on past the map's edge, in its gorge at each end (m).</summary>
        public const float RiverRunOn = 70f;

        /// <summary>Where the tailings seep into the Silverrun (the grey starts there, from the south bank).</summary>
        public static readonly Vector2 TailingsSeep = new Vector2(68f, 53f);

        /// <summary>The Clearspring's mouth on the Silverrun.</summary>
        public static Vector2 ClearspringMouth => Clearspring[Clearspring.Length - 1];

        /// <summary>The MQ-10 sluice gate: in the race 2.6 m in from the river, its leaf raised so the mill runs.</summary>
        public static readonly Vector2 SluiceGateAt = new Vector2(-78.5f, -11.4f);

        /// <summary>The low terrace by the river the tailings ponds are dug into.</summary>
        public static readonly Rect TailingsYard = new Rect(57f, 41.5f, 30f, 12f);

        private static Vector2[] _silverrunCourse;

        /// <summary>The Silverrun's line run on past both ends of the map (straight on from its last stretch).</summary>
        public static Vector2[] SilverrunCourse => _silverrunCourse ??= RunOn(Silverrun, RiverRunOn);

        private static Vector2[] RunOn(Vector2[] line, float by)
        {
            var result = new Vector2[line.Length + 2];
            Array.Copy(line, 0, result, 1, line.Length);
            result[0] = line[0] + ((line[0] - line[1]).normalized * by);
            result[result.Length - 1] = line[line.Length - 1] + ((line[line.Length - 1] - line[line.Length - 2]).normalized * by);
            return result;
        }

        /// <summary>The Silverrun's water level at the row of its ribbon nearest a point (for the tests).</summary>
        public static float SilverrunWaterLevel(Vector2 at)
        {
            var rows = RiverRows(SilverrunCourse, -RiverProfile.Silverrun.WaterBelowBank);
            return rows[Nearest(rows, at)].Level;
        }

        // ---- The ground (called from ValleyHeight, LandHeight and ValleyPaint) ----

        /// <summary>
        /// QB-2: how far below the land the water's cut lies at (x, z): the Silverrun's bed and banks (on into its gorges
        /// past the map's edge, where the painted hills are held back from it), the mill race, the Clearspring.
        /// </summary>
        private static List<RibbonRow> _silverrunRows;

        /// <summary>
        /// The Silverrun's cut at a point whose uncut land is <paramref name="land"/>. Its water never climbs (it stands at
        /// the lowest bank upstream), so where the land rises downstream (toward the mine hill, the north bank) the whole
        /// channel is sunk by how far the land stands above that level's bank, keeping the bed under the water.
        /// </summary>
        private static float SilverrunCut(float x, float z, float land)
        {
            var profile = RiverProfile.Silverrun;
            var d = DistanceTo(SilverrunCourse, x, z);
            if (d >= profile.Reach)
            {
                return 0f;
            }

            _silverrunRows ??= RiverRows(SilverrunCourse, -profile.WaterBelowBank);
            var level = _silverrunRows[Nearest(_silverrunRows, new Vector2(x, z))].Level;
            var excess = Mathf.Max(0f, land - profile.WaterBelowBank - level);
            var wet = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(profile.HalfWidth + profile.FaceWidth, profile.Reach, d));
            return profile.Depth(d) + (excess * wet);
        }

        private static float RiverCut(float x, float z, float land)
        {
            var river = SilverrunCut(x, z, land);
            // The race keeps its own steep cut (deeper than the river so the wheel clears its bed).
            var race = MillRaceDepth * Channel(MillRace, MillRaceHalfWidth, x, z, MillRaceBank);
            var brook = RiverProfile.Brook.Depth(DistanceTo(Clearspring, x, z));
            return Mathf.Max(Mathf.Max(river, race), brook) + GorgeCut(x, z);
        }

        /// <summary>
        /// The painted ground's rise past the walkable edge (the same sum as <see cref="PaintedGround"/>'s), which the
        /// river's gorge is cut back out of.
        /// </summary>
        public static float PaintedRise(Rect play, float x, float z)
        {
            var outside = Mathf.Max(Mathf.Max(play.xMin - x, x - play.xMax), Mathf.Max(play.yMin - z, z - play.yMax), 0f);
            return outside > 0f ? Mathf.Pow(outside, 1.5f) * 0.12f * (0.6f + (0.8f * Mathf.PerlinNoise(x * 0.05f, z * 0.05f))) : 0f;
        }

        /// <summary>How much of the river's gorge a point is in (1 in its cut, 0 five metres past the cut's edge).</summary>
        public static float GorgeMask(float x, float z)
        {
            var reach = RiverProfile.Silverrun.Reach;
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(reach, reach + 5f, DistanceTo(SilverrunCourse, x, z)));
        }

        private static float GorgeCut(float x, float z) => PaintedRise(ValleyBounds, x, z) * GorgeMask(x, z);

        /// <summary>The terrace's height: it climbs gently east, toward the mine hill.</summary>
        private static float TailingsTerrace(float x) => 0.3f + (0.045f * Mathf.Clamp(x - TailingsYard.xMin, 0f, TailingsYard.width));

        /// <summary>A tailings pond's still surface: a little under the terrace at its low (west) side.</summary>
        public static float TailingsSurface(int pond) => TailingsTerrace(TailingsPonds[pond].xMin) - 0.15f;

        public static int TailingsPondCount => TailingsPonds.Length;

        /// <summary>A pond's shore: negative in the water (metres in from the shore), positive on the bank.</summary>
        public static float PondEdge(int pond, float x, float z)
        {
            const float round = 2.2f;
            var rect = TailingsPonds[pond];
            var inner = new Rect(rect.xMin + round, rect.yMin + round, rect.width - (2f * round), rect.height - (2f * round));
            // A rounded shore, pushed in and out a little so it isn't ruled.
            return Outside(inner, x, z) - round + ((Mathf.PerlinNoise((x * 0.35f) + 3f, (z * 0.35f) + 9f) - 0.5f) * 1.1f);
        }

        /// <summary>
        /// QB-2 (#5): the tailings yard: a low terrace by the river (the hill held back from it, so the ground the camera
        /// looks at is near the rig's height), the ponds dug into it a hand below with a grey mud margin, a low bund round
        /// each, the beds sloping to 60 cm deep. Called from LandHeight with the land's own height.
        /// </summary>
        private static float TailingsGround(float x, float z, float height)
        {
            var yard = 1f - Mathf.SmoothStep(0f, 1f, Outside(TailingsYard, x, z) / 7f);
            if (yard <= 0f)
            {
                return height;
            }

            var ground = Mathf.Lerp(height, TailingsTerrace(x), yard);
            var weightSum = 0f;
            var shaped = 0f;
            var most = 0f;
            for (var i = 0; i < TailingsPonds.Length; i++)
            {
                var edge = PondEdge(i, x, z);
                var surface = TailingsSurface(i);
                if (edge < 0f)
                {
                    // In the water: the bed.
                    return surface - 0.08f - (0.55f * Mathf.SmoothStep(0f, 1f, -edge / 1.6f));
                }

                // The margin rises from the waterline; a low bund stands round it; then the terrace again.
                var margin = surface - 0.08f + (0.3f * Mathf.SmoothStep(0f, 1f, edge / 3f));
                var bund = 0.32f * Mathf.Clamp01(1f - Mathf.Abs(edge - 2.8f));
                var reach = edge <= 3.8f ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (edge - 3.8f) / 2.5f);
                var weight = 1f / Mathf.Pow(edge + 0.5f, 4f);
                weightSum += weight;
                shaped += weight * (margin + bund);
                most = Mathf.Max(most, reach);
            }

            var result = weightSum > 0f ? Mathf.Lerp(ground, shaped / weightSum, most * yard) : ground;

            // Between two ponds the ground must still hold the higher one in: within 2 m of a pond's shore it never
            // drops below that pond's own lip (else the upper pond's water would stand over the dip toward the lower).
            for (var i = 0; i < TailingsPonds.Length; i++)
            {
                var edge = PondEdge(i, x, z);
                var lip = TailingsSurface(i) - 0.08f + (0.2f * Mathf.SmoothStep(0f, 1f, edge));
                var hold = (1f - Mathf.SmoothStep(0f, 1f, edge - 1.5f)) * yard;
                result = Mathf.Max(result, Mathf.Lerp(result, lip, hold));
            }

            return result;
        }

        /// <summary>QB-2: the Silverrun's and the Clearspring's banks: mud, stones or reeds by stretch, dark at the waterline.</summary>
        private static Color BankPaint(float x, float z, Color color)
        {
            var d = DistanceTo(SilverrunCourse, x, z);
            var bank = RiverProfile.Silverrun.Bank(d);
            if (bank > 0f)
            {
                var below = x < 62f || z < 50f; // below the mine the banks wear a grey film
                var stretch = Mathf.PerlinNoise((x * 0.06f) + 21f, (z * 0.06f) + 4f);
                var mud = below ? new Color(0.33f, 0.32f, 0.3f) : new Color(0.27f, 0.22f, 0.16f);
                var stony = below ? new Color(0.47f, 0.46f, 0.44f) : new Color(0.45f, 0.42f, 0.37f);
                var reedy = below ? new Color(0.33f, 0.33f, 0.27f) : new Color(0.26f, 0.28f, 0.17f);
                var face = Color.Lerp(stony, mud, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.34f, 0.46f, stretch)));
                face = Color.Lerp(face, reedy, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.58f, 0.68f, stretch)));
                var waterline = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(d - (RiverProfile.Silverrun.HalfWidth + 0.1f)) / 0.6f);
                face = Color.Lerp(face, face * 0.68f, waterline);
                color = Color.Lerp(color, face, bank);
            }

            // The bed, seen through the water: gold-brown gravel and stones above the mine, grey silt over them below.
            var bed = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RiverProfile.Silverrun.HalfWidth - 0.4f, RiverProfile.Silverrun.HalfWidth + 0.3f, d));
            if (bed > 0f)
            {
                var pebbles = Mathf.PerlinNoise(x * 0.9f, z * 0.9f);
                var gravel = Color.Lerp(new Color(0.42f, 0.36f, 0.26f), new Color(0.55f, 0.5f, 0.4f), pebbles);
                var silted = Color.Lerp(new Color(0.4f, 0.4f, 0.38f), new Color(0.5f, 0.5f, 0.48f), pebbles);
                color = Color.Lerp(color, (x < 62f || z < 50f) ? silted : gravel, bed);
            }

            var brook = RiverProfile.Brook.Bank(DistanceTo(Clearspring, x, z));
            return Color.Lerp(color, new Color(0.3f, 0.26f, 0.19f), brook * 0.85f);
        }

        /// <summary>QB-2: grey ground round the tailings ponds (the mud skin over it does the cracks and stains).</summary>
        private static Color TailingsPaint(float x, float z, Color color)
        {
            for (var i = 0; i < TailingsPonds.Length; i++)
            {
                color = Color.Lerp(new Color(0.46f, 0.46f, 0.44f), color, Mathf.Clamp01(PondEdge(i, x, z) / 5f));
            }

            return color;
        }

        // ---- The water ----

        /// <summary>One row of a water ribbon: its middle, its flow direction, how far along, its level.</summary>
        private struct RibbonRow
        {
            public Vector2 At;
            public Vector2 Dir;
            public float Along;
            public float Level;
            public float Drop; // how fast the level falls here (m per m)
        }

        /// <summary>What a row of water looks like (the vertex data Crpg/Water reads).</summary>
        private struct RibbonLook
        {
            public float Grey;
            public float Foam;
            public float Flow;
            public float Crust;
            public Vector2 Tongue;
            public Vector2 Outflow;
        }

        /// <summary>The valley's running water: the Silverrun, the Clearspring, the race. Replaces FF-0's flat ribbons.</summary>
        private static void ValleyWater(GameObject valley)
        {
            var river = RiverRows(SilverrunCourse, -RiverProfile.Silverrun.WaterBelowBank);
            var seep = Nearest(river, TailingsSeep);
            var mouth = Nearest(river, ClearspringMouth);
            var upBrook = Clearspring[Clearspring.Length - 2];
            var silverrun = WaterRibbon(valley, "Silverrun Water", river, RiverProfile.Silverrun.HalfWidth + 0.2f, WaterMaterialAsset("Water Silverrun", 0f, RiverProfile.Silverrun.MiddleDepth), row =>
            {
                var below = row.Along - river[seep].Along;
                var riffle = Mathf.Clamp01((row.Drop - 0.01f) * 12f);
                var grey = below > 0f ? 1f : 0f;
                var tongue = WaterLook.ClearTongue(row.Along - river[mouth].Along);
                var churn = 0.4f * Mathf.Clamp01(1f - (Mathf.Abs(row.Along - river[mouth].Along) / 5f));
                return new RibbonLook
                {
                    Grey = grey,
                    Foam = Mathf.Max(WaterLook.Foam(WaterLook.Flow(WaterKind.River, riffle), riffle * 0.7f, churn), 0f),
                    Flow = WaterLook.Flow(WaterKind.River, riffle),
                    Crust = WaterLook.Crust(WaterKind.River, grey),
                    Tongue = new Vector2(tongue, SideOf(row, upBrook)),
                    Outflow = new Vector2(Mathf.Clamp01(below / WaterLook.GreyMixLength) * 1.25f, SideOf(row, TailingsSeep)),
                };
            });
            silverrun.AddComponent<WaterStones>().Stones = RiverStones(silverrun.transform.parent.gameObject, river);

            var brookRows = RiverRows(Clearspring, -RiverProfile.Brook.WaterBelowBank);
            var brook = WaterRibbon(valley, "Clearspring Water", brookRows, RiverProfile.Brook.HalfWidth + 0.15f, WaterMaterialAsset("Water Clearspring", 0f, RiverProfile.Brook.MiddleDepth), row =>
            {
                var riffle = Mathf.Clamp01((row.Drop - 0.01f) * 12f);
                return new RibbonLook { Flow = WaterLook.Flow(WaterKind.Brook, riffle), Foam = riffle * 0.3f };
            });
            brook.AddComponent<WaterStones>().Stones = ClearspringStones(valley);

            // The race's water starts and ends at the river's edge (the river's own water covers the junctions).
            var raceRows = RiverRows(TrimNear(MillRace, Silverrun, RiverProfile.Silverrun.HalfWidth - 0.2f), MillRaceDrop);
            WaterRibbon(valley, "Mill Race Water", raceRows, MillRaceHalfWidth + 0.15f, WaterMaterialAsset("Water Mill Race", 0f, 0.6f), row =>
            {
                var wheel = Mathf.Clamp01(1f - (Vector2.Distance(row.At, MillWheelAt) / 3.2f));
                var gate = Mathf.Clamp01(1f - (Vector2.Distance(row.At, SluiceGateAt) / 2.2f));
                var churn = Mathf.Max(wheel * 0.95f, gate * 0.6f);
                return new RibbonLook
                {
                    Grey = 1f,
                    Flow = WaterLook.Flow(WaterKind.Race, Mathf.Max(wheel, gate)),
                    Foam = WaterLook.Foam(WaterLook.Flow(WaterKind.Race, wheel), 0f, churn),
                    Crust = WaterLook.Crust(WaterKind.Race, 1f) * (1f - churn),
                    Outflow = new Vector2(1.25f, 0f),
                };
            });

            SluiceGate(valley);
        }

        /// <summary>Points along a line every 2 m, with the water's level (never climbing downstream).</summary>
        private static List<RibbonRow> RiverRows(Vector2[] line, float drop)
        {
            var points = new List<Vector2>();
            for (var i = 0; i < line.Length - 1; i++)
            {
                var steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(line[i], line[i + 1]) / 2f));
                for (var s = 0; s < steps; s++)
                {
                    points.Add(Vector2.Lerp(line[i], line[i + 1], s / (float)steps));
                }
            }

            points.Add(line[line.Length - 1]);
            var rows = new List<RibbonRow>(points.Count);
            var along = 0f;
            for (var i = 0; i < points.Count; i++)
            {
                var ahead = points[Mathf.Min(i + 1, points.Count - 1)] - points[Mathf.Max(i - 1, 0)];
                var level = LandHeight(points[i].x, points[i].y) + drop;
                if (i > 0)
                {
                    along += Vector2.Distance(points[i], points[i - 1]);
                    level = Mathf.Min(level, rows[i - 1].Level);
                }

                rows.Add(new RibbonRow { At = points[i], Dir = ahead.normalized, Along = along, Level = level });
            }

            for (var i = 0; i < rows.Count; i++)
            {
                var a = rows[Mathf.Max(i - 2, 0)];
                var b = rows[Mathf.Min(i + 2, rows.Count - 1)];
                var row = rows[i];
                row.Drop = b.Along > a.Along ? (a.Level - b.Level) / (b.Along - a.Along) : 0f;
                rows[i] = row;
            }

            return rows;
        }

        private static int Nearest(List<RibbonRow> rows, Vector2 at)
        {
            var best = 0;
            for (var i = 1; i < rows.Count; i++)
            {
                if ((rows[i].At - at).sqrMagnitude < (rows[best].At - at).sqrMagnitude)
                {
                    best = i;
                }
            }

            return best;
        }

        /// <summary>0 when a point lies on the ribbon's first (uv x = 0) side of the row, 1 on the other.</summary>
        private static float SideOf(RibbonRow row, Vector2 point)
        {
            var side = new Vector2(-row.Dir.y, row.Dir.x);
            return Vector2.Dot(point - row.At, side) >= 0f ? 0f : 1f;
        }

        /// <summary>The part of a line further than <paramref name="distance"/> from another (the race clear of the river).</summary>
        private static Vector2[] TrimNear(Vector2[] line, Vector2[] other, float distance)
        {
            var dense = new List<Vector2>();
            for (var i = 0; i < line.Length - 1; i++)
            {
                var steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(line[i], line[i + 1]) / 0.25f));
                for (var s = 0; s < steps; s++)
                {
                    dense.Add(Vector2.Lerp(line[i], line[i + 1], s / (float)steps));
                }
            }

            dense.Add(line[line.Length - 1]);
            var first = dense.FindIndex(p => DistanceTo(other, p.x, p.y) >= distance);
            var last = dense.FindLastIndex(p => DistanceTo(other, p.x, p.y) >= distance);
            if (first < 0 || last <= first)
            {
                return line;
            }

            var kept = new List<Vector2> { dense[first] };
            foreach (var corner in line)
            {
                var index = dense.IndexOf(corner);
                if (index > first && index < last)
                {
                    kept.Add(corner);
                }
            }

            kept.Add(dense[last]);
            return kept.ToArray();
        }

        /// <summary>A water ribbon: two edges per row, each row coloured by <paramref name="look"/>. Keeps the WaterSurface (sound, life, mist).</summary>
        private static GameObject WaterRibbon(GameObject parent, string name, List<RibbonRow> rows, float halfWidth, Material material, Func<RibbonRow, RibbonLook> look)
        {
            var vertices = new Vector3[rows.Count * 2];
            var colors = new Color[vertices.Length];
            var uv0 = new Vector2[vertices.Length];
            var uv1 = new Vector2[vertices.Length];
            var uv2 = new Vector2[vertices.Length];
            var uv3 = new Vector2[vertices.Length];
            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var side = new Vector2(-row.Dir.y, row.Dir.x) * halfWidth;
                var data = look(row);
                var color = new Color(data.Grey, data.Foam, data.Flow, data.Crust);
                for (var k = 0; k < 2; k++)
                {
                    var at = k == 0 ? row.At + side : row.At - side;
                    var v = (i * 2) + k;
                    vertices[v] = new Vector3(at.x, row.Level, at.y);
                    colors[v] = color;
                    uv0[v] = new Vector2(k, row.Along);
                    uv1[v] = data.Tongue;
                    uv2[v] = row.Dir;
                    uv3[v] = data.Outflow;
                }
            }

            var triangles = new List<int>();
            for (var i = 0; i < rows.Count - 1; i++)
            {
                var a = i * 2;
                triangles.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
            }

            var mesh = MeshAsset(name);
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.SetUVs(0, uv0);
            mesh.SetUVs(1, uv1);
            mesh.SetUVs(2, uv2);
            mesh.SetUVs(3, uv3);
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);

            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            // FF-1: fish rise from it, frogs hop into it, the heron wades in it, mist lies on it; QB-9: its sound follows it.
            go.AddComponent<WaterSurface>();
            return go;
        }

        private static Mesh MeshAsset(string name)
        {
            KitLibrary.EnsureFolder(GeneratedMeshes);
            var path = $"{GeneratedMeshes}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }

            mesh.Clear();
            mesh.indexFormat = IndexFormat.UInt32;
            return mesh;
        }

        /// <summary>A Crpg/Water material in Art/Water (its name holds "Water", which the ground cover reads as water).</summary>
        private static Material WaterMaterialAsset(string name, float still, float bedDepth)
        {
            var material = ShaderMaterial(name, WaterShaderName);
            material.SetFloat("_Still", still);
            material.SetFloat("_BedDepth", bedDepth); // used when the camera's depth can't be read
            material.SetFloat("_Debug", 0f);

            // Set every time (the asset outlives a change of the shader's defaults): clear enough to see the bed in the
            // shallows, ripples strong enough to read from the game camera (run B's water read as flat and opaque).
            // Round 3: above the seep clear brown-green with the gravel bed showing in the shallows; below it a
            // grey-green silt, still not a mirror (run C's water read as a milky grey sheet of sky).
            material.SetColor("_ClearShallow", new Color(0.38f, 0.37f, 0.22f));
            material.SetColor("_ClearDeep", new Color(0.1f, 0.14f, 0.09f));
            material.SetFloat("_ClearAbsorb", 0.6f);
            material.SetColor("_GreyShallow", new Color(0.44f, 0.47f, 0.41f));
            material.SetColor("_GreyDeep", new Color(0.24f, 0.28f, 0.25f));
            material.SetFloat("_GreyAbsorb", 4.5f);
            material.SetFloat("_RippleStrength", 1.4f);
            material.SetFloat("_Reflection", WaterLook.FlowingReflection);
            if (still > 0.5f)
            {
                // The tailings: milky, flat, a grey sheen and nothing seen below.
                material.SetColor("_GreyShallow", new Color(0.55f, 0.55f, 0.52f));
                material.SetColor("_GreyDeep", new Color(0.36f, 0.37f, 0.35f));
                material.SetFloat("_GreyAbsorb", 10f);
                material.SetFloat("_Reflection", WaterLook.StillReflection);
            }

            return material;
        }

        private static Material ShaderMaterial(string name, string shaderName)
        {
            EnsureWaterFolders();
            var path = $"{WaterArtFolder}/Materials/{name}.mat";
            var shader = Shader.Find(shaderName);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader != null ? shader : Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }
            else if (shader != null && material.shader != shader)
            {
                material.shader = shader;
            }

            if (shader == null)
            {
                Debug.LogWarning($"QB-2: shader {shaderName} not found; {name} drawn plain.");
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static void EnsureWaterFolders()
        {
            KitLibrary.EnsureFolder(WaterArtFolder + "/Materials");
            KitLibrary.EnsureFolder(WaterArtFolder + "/Textures");
        }

        // ---- Stones ----

        /// <summary>Where stones break the Silverrun's surface: by the footbridge, along the north reach, up toward the mine.</summary>
        public static readonly Vector2[] RiverStoneAnchors =
        {
            new Vector2(-82f, 15f), new Vector2(-81.2f, 6.5f), new Vector2(-81.8f, -6.5f), new Vector2(-83.4f, -36f),
            new Vector2(-62f, 54.4f), new Vector2(-41f, 57.6f), new Vector2(-23.5f, 56.2f), new Vector2(-11f, 57f),
            new Vector2(9f, 57.8f), new Vector2(31f, 57.3f), new Vector2(52f, 58.7f), new Vector2(74f, 59.2f),
            new Vector2(88.5f, 60.8f), new Vector2(95f, 61.9f),
        };

        /// <summary>Stones standing in the river, their tops just out of the water; returns them for the foam.</summary>
        private static Vector4[] RiverStones(GameObject valley, List<RibbonRow> river)
        {
            var parent = new GameObject("Silverrun Stones");
            parent.transform.SetParent(valley.transform, false);
            var stones = new List<Vector4>();
            for (var i = 0; i < RiverStoneAnchors.Length; i++)
            {
                var row = river[Nearest(river, RiverStoneAnchors[i])];
                var across = (i % 2 == 0 ? 1f : -1f) * (0.25f + (0.35f * Hash(i, 3f))) * RiverProfile.Silverrun.HalfWidth;
                var at = row.At + (new Vector2(-row.Dir.y, row.Dir.x) * across);
                var below = row.At.x < 62f || row.At.y < 50f;
                var size = 0.55f + (0.3f * Hash(i, 7f));
                var stone = DecorAt(parent, below ? Pick(new System.Random(i), "rock_a", "rock_c") : Pick(new System.Random(i), "mossy-fieldstone-boulder", "rock_c"),
                    "River Stone", new Vector3(at.x, row.Level, at.y), Hash(i, 11f) * 360f, size);
                SinkTop(stone, row.Level + 0.12f + (0.18f * Hash(i, 13f)));
                stones.Add(new Vector4(at.x, at.y, 0.55f + (size * 0.5f), 0.85f));
            }

            return stones.ToArray();
        }

        /// <summary>
        /// Stepping stones across the Clearspring below the washing place, and the washing stone: a broad flat slab
        /// sloping into the water where the washing is done. (FF-0's stones ran along the brook, not across it.)
        /// </summary>
        private static Vector4[] ClearspringStones(GameObject valley)
        {
            var parent = new GameObject("Clearspring Stones");
            parent.transform.SetParent(valley.transform, false);
            var stones = new List<Vector4>();
            var crossing = new Vector2(-95.5f, 36.4f);
            var a = Clearspring[2];
            var b = Clearspring[3];
            var along = (b - a).normalized;
            var across = new Vector2(-along.y, along.x);
            var water = LandHeight(crossing.x, crossing.y) - RiverProfile.Brook.WaterBelowBank;
            for (var i = 0; i < 5; i++)
            {
                var at = crossing + (across * ((i - 2) * 0.72f)) + (along * ((Hash(i, 21f) - 0.5f) * 0.35f));
                var stone = DecorAt(parent, "mossy-fieldstone-boulder", "Stepping Stone", new Vector3(at.x, water, at.y), Hash(i, 23f) * 360f, new Vector3(0.5f, 0.32f, 0.46f));
                SinkTop(stone, Mathf.Max(water + 0.07f, GroundAt(at.x, at.y) + 0.04f));
                if (Mathf.Abs(i - 2) <= 1)
                {
                    stones.Add(new Vector4(at.x, at.y, 0.45f, 0.6f));
                }
            }

            // The washing stone at the brook's north edge, below the washing posts.
            var slabAt = new Vector2(-90f, 37.9f);
            var slab = DecorAt(parent, Available("ruin-flagstone-cracked-a") ? "ruin-flagstone-cracked-a" : "rock_c", "The Washing Stone",
                new Vector3(slabAt.x, GroundAt(slabAt.x, slabAt.y), slabAt.y), 8f, new Vector3(1.5f, 1f, 1.1f));
            slab.transform.rotation = Quaternion.Euler(-11f, 8f, 0f) * slab.transform.rotation; // tipped toward the water
            SinkTop(slab, LandHeight(slabAt.x, slabAt.y) - RiverProfile.Brook.WaterBelowBank + 0.1f);
            stones.Add(new Vector4(slabAt.x, slabAt.y - 0.9f, 0.6f, 0.4f));
            return stones.ToArray();
        }

        /// <summary>Moves a piece up or down so its highest point is at <paramref name="top"/>.</summary>
        private static void SinkTop(GameObject go, float top)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return;
            }

            var bounds = renderers[0].bounds;
            foreach (var r in renderers)
            {
                bounds.Encapsulate(r.bounds);
            }

            go.transform.position += Vector3.up * (top - bounds.max.y);
        }

        // ---- The race's head ----

        /// <summary>
        /// The MQ-10 sluice gate (r3: sluice_gate_frame and sluice_gate_leaf, same origin, the leaf opened by moving it
        /// straight up), standing on the race's bed where it leaves the stream, facing along the race, the leaf raised.
        /// </summary>
        private static void SluiceGate(GameObject valley)
        {
            if (!Available("sluice_gate_frame"))
            {
                MissingArt.Add("sluice_gate_frame");
                return;
            }

            var a = MillRace[0];
            var b = MillRace[1];
            var yaw = Mathf.Atan2(b.x - a.x, b.y - a.y) * Mathf.Rad2Deg;
            var bed = LandHeight(SluiceGateAt.x, SluiceGateAt.y) - MillRaceDepth;
            // The frame is 1.63 m across; the race is 2 m between its steep banks: a little bigger, the piers in the banks.
            const float scale = 1.25f;
            var frame = DecorAt(valley, "sluice_gate_frame", "Sluice Gate", new Vector3(SluiceGateAt.x, bed, SluiceGateAt.y), yaw, scale);
            if (Available("sluice_gate_leaf"))
            {
                var leaf = DecorAt(frame, "sluice_gate_leaf", "Sluice Gate Leaf (raised)", frame.transform.position + (Vector3.up * 0.9f * scale), yaw, scale);
                leaf.transform.SetParent(frame.transform, true);
            }
        }

        // ---- The tailings ponds ----

        /// <summary>
        /// QB-2 (#5): the ponds' still grey water, their cracked and stained mud margins, dead reeds in clumps at the
        /// shore, and the KEEP OUT board where the miners' path passes. Replaces FF-0's flat grey boxes.
        /// </summary>
        private static void TailingsPondsDressing(GameObject parent, System.Random random)
        {
            var water = WaterMaterialAsset("Water Tailings", 1f, 0.55f);
            var mud = ShaderMaterial("Tailings Mud Cracks", MudCracksShaderName);
            mud.SetFloat("_CellSize", 0.2f); // small plates (0.42 read as paving in run B)
            for (var i = 0; i < TailingsPonds.Length; i++)
            {
                PondWater(parent, i, water);
                PondMud(parent, i, mud);
                DeadReeds(parent, i, random);
            }

            KeepOutSign(parent, new Vector2(64.6f, 42.2f));
        }

        private static void PondWater(GameObject parent, int pond, Material material)
        {
            var rect = TailingsPonds[pond];
            var surface = TailingsSurface(pond);
            // The water runs on under the banks (to 1.6 m past the shore, where the ground stands over it), so the shore
            // the eye sees is where the shaped ground meets the still surface: rounded and uneven, never the mesh's grid
            // (run B's ponds stopped at 0.35 m, still over the water, in square notches).
            BuildPatch(parent, $"Tailings Pond Water {pond + 1}", new Rect(rect.xMin - 2.5f, rect.yMin - 2.5f, rect.width + 5f, rect.height + 5f), 0.5f,
                (x, z) => PondEdge(pond, x, z) < 1.6f && NearestPond(x, z) == pond,
                (x, z) => new Vector3(x, surface, z),
                (x, z) => new Color(1f, 0f, 0f, WaterLook.Crust(WaterKind.Pond, 1f)),
                (x, z) => new Vector2(0.5f + (0.5f * Mathf.Clamp01(1f + (PondEdge(pond, x, z) / 2.5f))), 0f),
                material, false);
        }

        private static void PondMud(GameObject parent, int pond, Material material)
        {
            var rect = TailingsPonds[pond];
            const float width = 4.2f;
            BuildPatch(parent, $"Tailings Ground Skin {pond + 1}", new Rect(rect.xMin - 5f, rect.yMin - 5f, rect.width + 10f, rect.height + 10f), 0.5f,
                (x, z) =>
                {
                    var edge = PondEdge(pond, x, z);
                    return edge > -0.4f && edge < width + 0.3f && NearestPond(x, z) == pond;
                },
                (x, z) => new Vector3(x, ValleyLift(x, z) + 0.02f, z),
                (x, z) =>
                {
                    var edge = PondEdge(pond, x, z);
                    return new Color(Mathf.Clamp01(edge / width), 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, (edge - (width * 0.6f)) / (width * 0.4f)));
                },
                null, material, true);
        }

        private static int NearestPond(float x, float z)
        {
            var best = 0;
            for (var i = 1; i < TailingsPonds.Length; i++)
            {
                if (PondEdge(i, x, z) < PondEdge(best, x, z))
                {
                    best = i;
                }
            }

            return best;
        }

        /// <summary>A grid patch over an area: cells whose four corners pass <paramref name="keep"/>, each vertex placed and coloured.</summary>
        private static GameObject BuildPatch(GameObject parent, string name, Rect area, float step, Func<float, float, bool> keep, Func<float, float, Vector3> place,
            Func<float, float, Color> color, Func<float, float, Vector2> uv, Material material, bool normals)
        {
            var xCount = Mathf.CeilToInt(area.width / step) + 1;
            var zCount = Mathf.CeilToInt(area.height / step) + 1;
            var index = new int[xCount * zCount];
            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var uvs = new List<Vector2>();
            for (var iz = 0; iz < zCount; iz++)
            {
                for (var ix = 0; ix < xCount; ix++)
                {
                    var x = area.xMin + (ix * step);
                    var z = area.yMin + (iz * step);
                    index[(iz * xCount) + ix] = -1;
                    if (!keep(x, z))
                    {
                        continue;
                    }

                    index[(iz * xCount) + ix] = vertices.Count;
                    vertices.Add(place(x, z));
                    colors.Add(color(x, z));
                    uvs.Add(uv?.Invoke(x, z) ?? new Vector2(x, z));
                }
            }

            var triangles = new List<int>();
            for (var iz = 0; iz < zCount - 1; iz++)
            {
                for (var ix = 0; ix < xCount - 1; ix++)
                {
                    var a = index[(iz * xCount) + ix];
                    var b = index[(iz * xCount) + ix + 1];
                    var c = index[((iz + 1) * xCount) + ix];
                    var d = index[((iz + 1) * xCount) + ix + 1];
                    if (a < 0 || b < 0 || c < 0 || d < 0)
                    {
                        continue;
                    }

                    triangles.AddRange(new[] { a, c, b, b, c, d });
                }
            }

            var mesh = MeshAsset(name);
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetUVs(2, new List<Vector2>(new Vector2[vertices.Count]));
            // Crpg/Water reads uv3 x as how far the grey has spread: a patch of water is grey all over.
            mesh.SetUVs(3, new List<Vector2>(System.Linq.Enumerable.Repeat(new Vector2(1.25f, 0f), vertices.Count)));
            mesh.SetTriangles(triangles, 0);
            if (normals)
            {
                mesh.RecalculateNormals();
            }
            else
            {
                mesh.SetNormals(new List<Vector3>(System.Linq.Enumerable.Repeat(Vector3.up, vertices.Count)));
            }

            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Dead reeds in clumps at a pond's shore (grey and broken, a few to a clump, gaps between the clumps).</summary>
        private static void DeadReeds(GameObject parent, int pond, System.Random random)
        {
            var rect = TailingsPonds[pond];
            var perimeter = 2f * (rect.width + rect.height);
            var clumps = 3 + random.Next(2);
            for (var c = 0; c < clumps; c++)
            {
                var start = (float)random.NextDouble() * perimeter;
                var count = 2 + random.Next(3);
                for (var r = 0; r < count; r++)
                {
                    var at = OnRectEdge(rect, start + (r * (0.7f + ((float)random.NextDouble() * 0.6f))));
                    // Out to the waterline from the rectangle's edge (the shore is rounded and pushed about).
                    var centre = rect.center;
                    for (var k = 0; k < 12 && PondEdge(pond, at.x, at.y) > 0.3f; k++)
                    {
                        at = Vector2.MoveTowards(at, centre, 0.25f);
                    }

                    var reed = DecorAt(parent, Pick(random, "reeds-cluster-02", "cattails-cluster-02"), "Dead Reeds",
                        new Vector3(at.x, ValleyLift(at.x, at.y) - 0.05f, at.y), (float)random.NextDouble() * 360f, 0.5f + ((float)random.NextDouble() * 0.25f));
                    reed.transform.rotation = Quaternion.Euler(((float)random.NextDouble() * 14f) - 7f, 0f, ((float)random.NextDouble() * 14f) - 7f) * reed.transform.rotation;
                    Dead(reed);
                }
            }
        }

        private static Vector2 OnRectEdge(Rect rect, float s)
        {
            var perimeter = 2f * (rect.width + rect.height);
            s = ((s % perimeter) + perimeter) % perimeter;
            if (s < rect.width) return new Vector2(rect.xMin + s, rect.yMin);
            s -= rect.width;
            if (s < rect.height) return new Vector2(rect.xMax, rect.yMin + s);
            s -= rect.height;
            if (s < rect.width) return new Vector2(rect.xMax - s, rect.yMax);
            s -= rect.width;
            return new Vector2(rect.xMin, rect.yMax - s);
        }

        /// <summary>Greys a piece's materials (copies kept in Art/Water, one per source material): dead, mineral-killed growth.</summary>
        private static void Dead(GameObject go)
        {
            foreach (var renderer in go.GetComponentsInChildren<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                for (var i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null)
                    {
                        continue;
                    }

                    EnsureWaterFolders();
                    var path = $"{WaterArtFolder}/Materials/{materials[i].name} (dead).mat";
                    var dead = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (dead == null)
                    {
                        dead = new Material(materials[i]);
                        foreach (var property in new[] { "_BaseColor", "_Color" })
                        {
                            if (dead.HasProperty(property))
                            {
                                var was = dead.GetColor(property);
                                var grey = was.grayscale;
                                dead.SetColor(property, new Color((grey * 0.9f) + 0.16f, (grey * 0.88f) + 0.15f, (grey * 0.8f) + 0.13f, was.a));
                            }
                        }

                        AssetDatabase.CreateAsset(dead, path);
                    }

                    materials[i] = dead;
                }

                renderer.sharedMaterials = materials;
            }
        }

        /// <summary>
        /// The KEEP OUT board: two rough posts and a plank board, its face painted with the warning (a crude daub, as the
        /// miners would paint it), turned to the miners' path and the game camera.
        /// </summary>
        private static void KeepOutSign(GameObject parent, Vector2 at)
        {
            var root = new GameObject("KEEP OUT. SOFT GROUND.");
            root.transform.SetParent(parent.transform, false);
            var ground = GroundAt(at.x, at.y);
            var timber = Mat("Timber", new Color(0.4f, 0.29f, 0.2f));
            // Yaw 45: the board's painted (-z) face looks south-west, down the path and at the camera.
            const float yaw = 45f;
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            foreach (var side in new[] { -0.5f, 0.5f })
            {
                var post = Box(root, "Sign Post", new Vector3(at.x, ground + 0.62f, at.y) + (rotation * new Vector3(side, 0f, 0.04f)), new Vector3(0.09f, 1.5f, 0.09f), timber, yaw);
                post.transform.rotation *= Quaternion.Euler(side * 3f, 0f, side * -2f);
            }

            var board = Box(root, "Sign Board", new Vector3(at.x, ground + 1.08f, at.y), new Vector3(1.2f, 0.6f, 0.05f), KeepOutMaterial(), yaw);
            board.transform.rotation *= Quaternion.Euler(0f, 0f, 3.5f); // knocked a little askew
        }

        private static Material KeepOutMaterial()
        {
            var material = ShaderMaterial("Keep Out Sign", "Universal Render Pipeline/Lit");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(KeepOutTexture);
            if (texture != null)
            {
                material.SetTexture("_BaseMap", texture);
            }

            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.12f);
            return material;
        }
    }
}
