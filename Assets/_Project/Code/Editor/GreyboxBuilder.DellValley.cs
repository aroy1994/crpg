using System;
using System.Collections.Generic;
using Crpg.Unity.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Crpg.Editor
{
    /// <summary>
    /// FF-0: Silverdell opened out into the Dell valley, from <c>docs/world/dell-valley.md</c> section 1, scaled down for
    /// play. The town stays where it was (and flat, as everything in it was placed on flat ground); around it, on real
    /// height: the Silverrun along the north and down the west side, the Dellwood beyond it with the Hoar Stone, the
    /// charcoal hearth and Reed's Hollow, the strips, orchard and farms of Old Dell to the south-west, the road south
    /// past two farmsteads, the milestone and St. Gerard's shrine, the graveyard behind the chapel, and the mine hill to
    /// the north-east with the spoil heaps, the lamp room, the tailings ponds and the old lead workings.
    /// Each part is a <see cref="ValleySection"/>, drawn only near the camera (<see cref="ValleyStreamer"/>).
    /// </summary>
    public static partial class GreyboxBuilder
    {
        /// <summary>The walkable valley (x, z). The town's own rectangle (<see cref="SilverdellBounds"/>) sits inside it.</summary>
        public static readonly Rect ValleyBounds = new Rect(-115f, -95f, 210f, 165f);

        public const string SilverdellBurntMillSpawn = "silverdell.burnt-mill-road";

        /// <summary>The Silverrun, from the Ironbacks (north-east) round the north of town and down the west side.</summary>
        private static readonly Vector2[] Silverrun =
        {
            new Vector2(100f, 63f), new Vector2(84f, 60f), new Vector2(66f, 58f), new Vector2(46f, 59f), new Vector2(24f, 56f),
            new Vector2(2f, 58f), new Vector2(-20f, 56f), new Vector2(-42f, 58f), new Vector2(-62f, 54f), new Vector2(-75f, 46f),
            new Vector2(-81f, 30f), new Vector2(-82f, 10f), new Vector2(-81f, -10f), new Vector2(-84f, -32f), new Vector2(-83f, -56f),
            new Vector2(-87f, -78f), new Vector2(-86f, -100f),
        };

        /// <summary>The Clearspring: a little clean brook out of the Dellwood into the Silverrun.</summary>
        private static readonly Vector2[] Clearspring =
        {
            new Vector2(-118f, 30f), new Vector2(-108f, 33f), new Vector2(-98f, 36f), new Vector2(-90f, 37f), new Vector2(-81.5f, 38f),
        };

        /// <summary>
        /// PT-3 #4: the mill race, in the way the water runs. It turns off the Silverrun 11 m below the Dell footbridge,
        /// runs straight past the wheel on the mill's west side (x -71.6, see GreyboxBuilder.DellMill.cs) and goes back
        /// into the river further down. (FF-0 had it running from the town's mill out to the river right beside the
        /// footbridge, with a flat strip of water on the town's floor for the rest.)
        /// </summary>
        private static readonly Vector2[] MillRace =
        {
            new Vector2(-81.1f, -11f), new Vector2(-77.4f, -11.6f), new Vector2(-73.6f, -12.4f), new Vector2(-71.6f, -13.6f),
            new Vector2(-71.6f, -20.6f), new Vector2(-72.6f, -23f), new Vector2(-77f, -25f), new Vector2(-83.2f, -26f),
        };

        private const float RiverHalfWidth = 2.6f;
        private const float RiverDepth = 1.4f;

        /// <summary>The race's bed is 2 m across with steep banks; it is cut a little deeper than the river so the wheel clears it.</summary>
        private const float MillRaceHalfWidth = 1f;
        private const float MillRaceBank = 1.2f;
        private const float MillRaceDepth = 1.55f;

        /// <summary>
        /// The race's water stands at the river's own level (both ends meet the river), a centimetre under it so the two
        /// surfaces don't fight where they overlap.
        /// </summary>
        private const float MillRaceDrop = -RiverDepth + 0.35f - 0.01f;

        /// <summary>Where paths and tracks cross the river: (centre, direction across).</summary>
        private static readonly (Vector2 at, float yaw, string name)[] Bridges =
        {
            (new Vector2(-81.6f, 0f), 90f, "Dell footbridge"),
            (new Vector2(-83.6f, -44f), 90f, "Wood bridge"),
            (new Vector2(-30f, 56.8f), 0f, "North footbridge"),
        };

        /// <summary>The spoil heaps: long ridges of grey waste rock across the mine hill, west to east.</summary>
        private static readonly Vector2[][] SpoilHeaps =
        {
            new[] { new Vector2(67f, 4f), new Vector2(78f, 5.5f), new Vector2(90f, 4f) },
            new[] { new Vector2(68f, 12.5f), new Vector2(80f, 11.5f), new Vector2(89f, 13f) },
            new[] { new Vector2(70f, 23f), new Vector2(79f, 24f), new Vector2(86f, 22.5f) },
        };

        private static float SpoilRidge(float x, float z)
        {
            var most = 0f;
            foreach (var ridge in SpoilHeaps)
            {
                most = Mathf.Max(most, 1f - Mathf.SmoothStep(0f, 1f, DistanceTo(ridge, x, z) / 3.6f));
            }

            return most;
        }

        /// <summary>The tailings ponds below the mine: flat grey terraces.</summary>
        private static readonly Rect[] TailingsPonds = { new Rect(62f, 44f, 9f, 7f), new Rect(74f, 45f, 8f, 6f) };

        /// <summary>Paths, tracks and bare ground in the valley outside the town, painted and kept clear of dressing.</summary>
        private static readonly (Rect rect, Color color, float feather)[] ValleyPaths =
        {
            (new Rect(-3f, -96f, 6f, 57f), new Color(0.42f, 0.35f, 0.26f), 1.6f),       // the Ravensmoor road on south
            (new Rect(3f, -91f, 9f, 3f), new Color(0.4f, 0.33f, 0.25f), 1.2f),          // the Burnt Mill road's start
            (new Rect(-84f, -1.6f, 25f, 3.2f), new Color(0.42f, 0.35f, 0.26f), 1.2f),    // main street west to the footbridge
            (new Rect(-114f, -1.4f, 31f, 2.8f), new Color(0.36f, 0.29f, 0.2f), 1.4f),    // the holloway into the Dellwood
            (new Rect(-101.5f, -80f, 2.4f, 79f), new Color(0.36f, 0.29f, 0.2f), 1.4f),   // the holloway south to Reed's Hollow
            (new Rect(-101.5f, 1f, 2.4f, 16f), new Color(0.36f, 0.29f, 0.2f), 1.2f),     // to the Hoar Stone
            (new Rect(-13.8f, 31f, 2.2f, 7.5f), new Color(0.4f, 0.36f, 0.25f), 1f),     // round the chapel to the lychgate
            (new Rect(-31f, 50f, 2.2f, 5f), new Color(0.4f, 0.36f, 0.25f), 0.9f),       // graveyard to the north footbridge
            (new Rect(48f, 39f, 30f, 2.4f), new Color(0.38f, 0.33f, 0.27f), 1.2f),      // the miners' path up the hill
            (new Rect(-40f, -60f, 34f, 2.4f), new Color(0.4f, 0.33f, 0.24f), 1.2f),     // farm track west from the road
            (new Rect(-64f, -91f, 2.4f, 33f), new Color(0.4f, 0.33f, 0.24f), 1.2f),     // the orchard lane
            (new Rect(-79f, -41f, 71f, 1.8f), new Color(0.38f, 0.4f, 0.24f), 1f),       // the headland along the strips
        };

        /// <summary>The strips of Old Dell: west to east, stubble or ploughed.</summary>
        public static readonly Rect FieldStrips = new Rect(-79f, -58f, 72f, 17f);

        public enum StripKind
        {
            None,
            Baulk,
            Stubble,
            Ploughed,
        }

        /// <summary>What part of Old Dell's strips a point is on (the painted ground and the ground cover agree on it).</summary>
        public static StripKind StripAt(float x, float z)
        {
            if (!FieldStrips.Contains(new Vector2(x, z)))
            {
                return StripKind.None;
            }

            var across = (x - FieldStrips.xMin) / 6f;
            var strip = Mathf.FloorToInt(across);
            if (Mathf.Abs(across - strip - 0.5f) > 0.42f)
            {
                return StripKind.Baulk;
            }

            return (strip * 5) % 3 != 1 ? StripKind.Stubble : StripKind.Ploughed;
        }

        private static readonly Rect Orchard = new Rect(-60f, -90f, 24f, 22f);
        private static readonly Rect GraveyardWalls = new Rect(-28f, 38f, 15f, 11f);
        private static readonly Vector2 HoarStone = new Vector2(-100.5f, 21f);
        private static readonly Vector2 CharcoalHearth = new Vector2(-96f, -30f);
        private static readonly Vector2 ReedsHollow = new Vector2(-104f, -84f);

        /// <summary>Elsa Reed's hiding place (S5), at the Dellwood's south-western edge.</summary>
        public static readonly Vector3 ElsaHideout = new Vector3(-101f, 0f, -82.5f);

        // ---- Height ----

        /// <summary>How far a point lies outside a rectangle (0 inside).</summary>
        private static float Outside(Rect rect, float x, float z)
        {
            var dx = Mathf.Max(rect.xMin - x, x - rect.xMax, 0f);
            var dz = Mathf.Max(rect.yMin - z, z - rect.yMax, 0f);
            return Mathf.Sqrt((dx * dx) + (dz * dz));
        }

        /// <summary>Distance from a point to a polyline.</summary>
        private static float DistanceTo(Vector2[] line, float x, float z)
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

        private static float ValleyPathCoverage(float x, float z)
        {
            var most = 0f;
            foreach (var (rect, _, feather) in ValleyPaths)
            {
                most = Mathf.Max(most, Coverage(rect, x, z, feather));
            }

            return most;
        }

        /// <summary>The land before the water cuts into it: the Dellwood's rolling floor, the mine hill, the north bank.</summary>
        private static float LandHeight(float x, float z)
        {
            var noise = Mathf.PerlinNoise((x * 0.035f) + 7f, (z * 0.035f) + 3f);
            var wood = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-87f, -100f, x)) * (0.8f + (2.4f * noise));
            var fields = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-42f, -55f, z)) * 0.7f * noise;
            var northBank = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(60f, 72f, z)) * 2.5f;
            var hill = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(56f, 88f, x)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-18f, -4f, z))
                * (9f + (2.5f * noise))
                // QB-2: past the old workings the mine hill falls away to the river, which runs level along the valley's
                // foot (it climbed the hill in a 10 m tilted sheet before; the tailings terrace is cut into the hill's toe).
                * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(45f, 53f, z)));
            var height = Mathf.Max(wood + fields + northBank, hill, MineHillLift(x, z)) + (SpoilRidge(x, z) * (3.2f + Mathf.PerlinNoise(x * 0.3f, z * 0.3f)));
            // QB-2 (#5): the ponds are dug into a low terrace by the river (GreyboxBuilder.Water.cs).
            height = TailingsGround(x, z, height);

            // Roads and tracks are levelled a little.
            return height * (1f - (0.5f * ValleyPathCoverage(x, z)));
        }

        /// <summary>How much of the river's (or a brook's) channel a point is in: 1 in the water, 0 on the bank top.</summary>
        private static float Channel(Vector2[] line, float halfWidth, float x, float z, float bank = 2.2f)
        {
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(halfWidth, halfWidth + bank, DistanceTo(line, x, z)));
        }

        /// <summary>The valley's ground height outside the town (the town itself is flat, at 0).</summary>
        private static float ValleyHeight(float x, float z)
        {
            var height = LandHeight(x, z);
            // QB-2: the river's bed and banks, the race and the brook (the deepest cut wins where they meet; GreyboxBuilder.Water.cs).
            height -= RiverCut(x, z, height);
            return height;
        }

        /// <summary>The painted ground's height everywhere: the town's own lift inside it, blended out into the valley.</summary>
        private static float ValleyLift(float x, float z)
        {
            // QB-1: the town's small rises are part of its ground shape now (SilverdellDetail), added with the rest.
            var town = MineHillLift(x, z);
            var out_ = Outside(SilverdellBounds, x, z);
            return out_ <= 0f ? town : Mathf.Lerp(town, ValleyHeight(x, z), Mathf.SmoothStep(0f, 1f, out_ / 6f));
        }

        /// <summary>The ground height things stand on: the flat town floor inside the town, the valley outside.</summary>
        private static float GroundAt(float x, float z) => Outside(SilverdellBounds, x, z) <= 0f ? 0f : ValleyLift(x, z);

        // ---- Paint ----

        private static Color ValleyPaint(float x, float z)
        {
            var lush = Color.Lerp(new Color(0.22f, 0.29f, 0.16f), new Color(0.35f, 0.4f, 0.22f), Mathf.PerlinNoise(x * 0.08f, z * 0.08f));
            var color = Color.Lerp(lush, new Color(0.45f, 0.42f, 0.27f), Mathf.Clamp01((Mathf.PerlinNoise((x * 0.03f) + 40f, z * 0.03f) - 0.55f) * 3f));
            if (Outside(SilverdellBounds, x, z) <= 0f)
            {
                return SilverdellGround(x, z);
            }

            // The Dellwood's floor: leaf litter and moss.
            var wood = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-86f, -94f, x));
            color = Color.Lerp(color, Color.Lerp(new Color(0.3f, 0.23f, 0.14f), new Color(0.24f, 0.3f, 0.15f), Mathf.PerlinNoise(x * 0.15f, z * 0.15f)), wood * 0.85f);

            // The strips: stubble and fresh ploughing, with grass baulks between.
            var kind = StripAt(x, z);
            if (kind == StripKind.Stubble || kind == StripKind.Ploughed)
            {
                color = kind == StripKind.Stubble ? new Color(0.56f, 0.48f, 0.29f) : new Color(0.33f, 0.25f, 0.17f);
            }

            // The mine hill: thin turf over grey rock, and the spoil heaps' grey waste.
            var hill = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(60f, 80f, x)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-14f, -4f, z));
            color = Color.Lerp(color, Color.Lerp(new Color(0.37f, 0.36f, 0.3f), new Color(0.47f, 0.46f, 0.43f), Mathf.PerlinNoise(x * 0.1f, z * 0.1f)), hill * 0.7f);
            color = TailingsPaint(x, z, color);

            color = Color.Lerp(color, Color.Lerp(new Color(0.48f, 0.48f, 0.46f), new Color(0.38f, 0.38f, 0.37f), Mathf.PerlinNoise(x * 0.4f, z * 0.4f)), SpoilRidge(x, z));

            // Banks: wet mud at the water, a grey film below the mine (downstream of the ponds, west of x = 62).
            // QB-2: mud, stones or reeds by stretch, dark at the waterline (GreyboxBuilder.Water.cs).
            color = BankPaint(x, z, color);
            // The race is below the mine too: grey silt on its banks ("the race runs grey").
            color = Color.Lerp(color, new Color(0.36f, 0.35f, 0.32f), Channel(MillRace, MillRaceHalfWidth + 0.5f, x, z, MillRaceBank));

            // The charcoal hearth's burnt clearing.
            var burnt = 1f - Mathf.Clamp01((Vector2.Distance(new Vector2(x, z), CharcoalHearth) - 3f) / 3f);
            color = Color.Lerp(color, new Color(0.13f, 0.11f, 0.09f), burnt);

            foreach (var (rect, pathColor, feather) in ValleyPaths)
            {
                color = Color.Lerp(color, pathColor, Coverage(rect, x, z, feather));
            }

            return color;
        }

        // ---- Building ----

        /// <summary>The valley around the town. Called from <see cref="BuildSilverdell"/> before the NavMesh is baked.</summary>
        private static void BuildDellValley(GameObject env, GameObject dressing, GameObject labels, GameObject spawns, GameObject areas)
        {
            Physics.SyncTransforms();
            ValleyGround(env, dressing);
            var valley = Root("Valley");
            valley.AddComponent<ValleyStreamer>();

            var river = Section(valley, "Silverrun", new Rect(-95f, 40f, 200f, 32f));
            // The water is one long ribbon each, always drawn (a single draw call apiece). QB-2: GreyboxBuilder.Water.cs.
            ValleyWater(valley);
            RiverBlocks(env);
            MillRaceBlocks(env, areas); // PT-3 #4 (GreyboxBuilder.DellMill.cs)
            RiverBanks(river, Section(valley, "Silverrun West Banks", new Rect(-95f, -100f, 26f, 145f)));
            foreach (var (at, yaw, name) in Bridges)
            {
                Footbridge(env, river, name, at, yaw);
            }

            PlaceLabel(labels, "The Silverrun", new Vector3(10f, 4f, 57f));
            PlaceLabel(labels, "Dell footbridge", new Vector3(-81.6f, 4f, 0f));
            WashingPlace(river);

            Graveyard(env, Section(valley, "Graveyard", new Rect(-34f, 30f, 28f, 26f)), labels);
            MineHill(env, Section(valley, "Mine Hill", new Rect(50f, -18f, 50f, 90f)), labels);
            Dellwood(env, Section(valley, "Dellwood", new Rect(-120f, -100f, 36f, 180f)), labels);
            Fields(env, Section(valley, "Fields", new Rect(-84f, -100f, 76f, 62f)), labels);
            RoadSouth(env, Section(valley, "Road South", new Rect(-8f, -100f, 40f, 62f)), labels, spawns);

            Area(areas, "area.dell-graveyard", new Vector3(-20.5f, 5f, 44f), new Vector3(20f, 30f, 16f));
            Area(areas, "area.silverrun", new Vector3(-20f, 5f, 63f), new Vector3(170f, 30f, 14f));
            Area(areas, "area.dellwood", new Vector3(-100f, 5f, -12.5f), new Vector3(32f, 40f, 165f));
            Area(areas, "area.mine-hill", new Vector3(78f, 10f, 25f), new Vector3(34f, 40f, 90f));
            Area(areas, "area.dell-fields", new Vector3(-44f, 5f, -67.5f), new Vector3(72f, 30f, 55f));

            ValleyEdges(env);
            OffTheMap(env);
            SilverdellWorldEdges(env); // QB-3 (GreyboxBuilder.Edges.cs)
            System.IO.Directory.CreateDirectory("Logs");
            System.IO.File.WriteAllText(System.IO.Path.Combine("Logs", "dell-valley.txt"),
                $"FF-0 Dell valley built {DateTime.Now:yyyy-MM-dd HH:mm}\nModels stood in for by old kit pieces: {(MissingArt.Count == 0 ? "none" : string.Join(", ", MissingArt))}\n");
        }

        private static ValleySection Section(GameObject valley, string name, Rect bounds)
        {
            var go = new GameObject(name);
            go.transform.SetParent(valley.transform, false);
            var section = go.AddComponent<ValleySection>();
            section.Id = "valley." + name.ToLowerInvariant().Replace(' ', '-');
            section.Bounds = bounds;
            return section;
        }

        /// <summary>
        /// The walkable ground outside the town: the same heights as the painted ground, as a collider under the town
        /// (inside it the flat floor carries everyone, as before).
        /// </summary>
        private static void ValleyGround(GameObject env, GameObject dressing)
        {
            var area = new Rect(ValleyBounds.xMin - 4f, ValleyBounds.yMin - 4f, ValleyBounds.width + 8f, ValleyBounds.height + 8f);
            const float step = 1f;
            var xCount = Mathf.CeilToInt(area.width / step) + 1;
            var zCount = Mathf.CeilToInt(area.height / step) + 1;
            var vertices = new Vector3[xCount * zCount];
            for (var iz = 0; iz < zCount; iz++)
            {
                for (var ix = 0; ix < xCount; ix++)
                {
                    var x = area.xMin + (ix * step);
                    var z = area.yMin + (iz * step);
                    // QB-1: inside the town the shaped walk collider takes over (its edge is at 0, where this meets it).
                    var inTown = Outside(SilverdellBounds, x, z) <= 0f;
                    vertices[(iz * xCount) + ix] = new Vector3(x, inTown ? 0f : ValleyLift(x, z), z);
                }
            }

            var triangles = new List<int>((xCount - 1) * (zCount - 1) * 6);
            for (var iz = 0; iz < zCount - 1; iz++)
            {
                for (var ix = 0; ix < xCount - 1; ix++)
                {
                    // QB-1: a hole where the town is, or this would poke through the town's ditches and hollows.
                    if (SilverdellBounds.Contains(new Vector2(area.xMin + ((ix + 0.5f) * step), area.yMin + ((iz + 0.5f) * step))))
                    {
                        continue;
                    }

                    var a = (iz * xCount) + ix;
                    triangles.Add(a);
                    triangles.Add(a + xCount);
                    triangles.Add(a + 1);
                    triangles.Add(a + 1);
                    triangles.Add(a + xCount);
                    triangles.Add(a + xCount + 1);
                }
            }

            KitLibrary.EnsureFolder(GeneratedMeshes);
            var path = $"{GeneratedMeshes}/Valley-Collider.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }

            mesh.Clear();
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);

            var go = new GameObject("Valley Ground");
            go.transform.SetParent(env.transform, false);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private static Material WaterMaterial()
        {
            var water = Mat("Silverrun Water", new Color(0.16f, 0.22f, 0.24f), 0.92f);
            return water;
        }

        /// <summary>A water ribbon along a line, its surface following the land a little below the banks.</summary>
        private static void RiverWater(GameObject parent, string name, Vector2[] line, float halfWidth, Material material, float drop)
        {
            var points = new List<Vector2>();
            for (var i = 0; i < line.Length - 1; i++)
            {
                var length = Vector2.Distance(line[i], line[i + 1]);
                var steps = Mathf.Max(1, Mathf.CeilToInt(length / 2f));
                for (var s = 0; s < steps; s++)
                {
                    points.Add(Vector2.Lerp(line[i], line[i + 1], s / (float)steps));
                }
            }

            points.Add(line[line.Length - 1]);
            var vertices = new Vector3[points.Count * 2];
            var uvs = new Vector2[vertices.Length];
            var run = 0f;
            for (var i = 0; i < points.Count; i++)
            {
                var ahead = points[Mathf.Min(i + 1, points.Count - 1)] - points[Mathf.Max(i - 1, 0)];
                var side = new Vector2(-ahead.y, ahead.x).normalized * (halfWidth + 0.6f);
                // The surface sits below the land the water cuts through, smoothed so it never climbs.
                var level = LandHeight(points[i].x, points[i].y) + drop;
                if (i > 0)
                {
                    level = Mathf.Min(level, vertices[(i - 1) * 2].y);
                    run += Vector2.Distance(points[i], points[i - 1]);
                }

                vertices[i * 2] = new Vector3(points[i].x + side.x, level, points[i].y + side.y);
                vertices[(i * 2) + 1] = new Vector3(points[i].x - side.x, level, points[i].y - side.y);
                uvs[i * 2] = new Vector2(0f, run * 0.2f);
                uvs[(i * 2) + 1] = new Vector2(1f, run * 0.2f);
            }

            var triangles = new List<int>();
            for (var i = 0; i < points.Count - 1; i++)
            {
                var a = i * 2;
                triangles.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
            }

            var path = $"{GeneratedMeshes}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.uv = uvs;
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
            // FF-1: fish rise from it, frogs hop into it, the heron wades in it, mist lies on it.
            go.AddComponent<Crpg.Unity.World.WaterSurface>();
        }

        /// <summary>The river can't be waded: not walkable along its length, except under the bridges' decks.</summary>
        private static void RiverBlocks(GameObject env)
        {
            var blocks = new GameObject("River (not walkable)");
            blocks.transform.SetParent(env.transform, false);
            for (var i = 0; i < Silverrun.Length - 1; i++)
            {
                var a = Silverrun[i];
                var b = Silverrun[i + 1];
                var length = Vector2.Distance(a, b);
                var pieces = Mathf.CeilToInt(length / 3f);
                for (var p = 0; p < pieces; p++)
                {
                    var from = Vector2.Lerp(a, b, p / (float)pieces);
                    var to = Vector2.Lerp(a, b, (p + 1) / (float)pieces);
                    var mid = (from + to) / 2f;
                    var bridged = false;
                    foreach (var bridge in Bridges)
                    {
                        bridged |= Vector2.Distance(mid, bridge.at) < 2.6f;
                    }

                    if (bridged)
                    {
                        continue;
                    }

                    var go = new GameObject("River Block");
                    go.transform.SetParent(blocks.transform, false);
                    go.transform.SetPositionAndRotation(new Vector3(mid.x, LandHeight(mid.x, mid.y) - 1f, mid.y),
                        Quaternion.Euler(0f, Mathf.Atan2(to.x - from.x, to.y - from.y) * Mathf.Rad2Deg, 0f));
                    var volume = go.AddComponent<NavMeshModifierVolume>();
                    volume.size = new Vector3((RiverHalfWidth + 0.9f) * 2f, 6f, Vector2.Distance(from, to) + 0.6f);
                    volume.area = 1; // Not Walkable
                }
            }

            foreach (var pond in TailingsPonds)
            {
                var go = new GameObject("Tailings Pond (not walkable)");
                go.transform.SetParent(blocks.transform, false);
                go.transform.position = new Vector3(pond.center.x, LandHeight(pond.center.x, pond.center.y), pond.center.y);
                var volume = go.AddComponent<NavMeshModifierVolume>();
                volume.size = new Vector3(pond.width + 0.6f, 6f, pond.height + 0.6f);
                volume.area = 1;
            }
        }

        /// <summary>A footbridge: an invisible level deck to walk on, the timber bridge model over it.</summary>
        private static void Footbridge(GameObject env, ValleySection section, string name, Vector2 at, float yaw)
        {
            var span = (RiverHalfWidth * 2f) + 5f;
            var bankA = at + ((Vector2)(Quaternion.Euler(0f, 0f, -yaw) * Vector2.up) * (span / 2f));
            var bankB = at - ((Vector2)(Quaternion.Euler(0f, 0f, -yaw) * Vector2.up) * (span / 2f));
            var top = Mathf.Max(GroundAt(bankA.x, bankA.y), GroundAt(bankB.x, bankB.y)) + 0.12f;
            var deck = Box(env, name + " Deck", new Vector3(at.x, top - 0.15f, at.y), new Vector3(2.4f, 0.3f, span), Mat("Timber", new Color(0.4f, 0.29f, 0.2f)), yaw);
            HideRenderer(deck);
            if (KitLibrary.Has("road-wooden-footbridge") || ModelFile("road-wooden-footbridge") != null)
            {
                var art = DecorAt(section.gameObject, "road-wooden-footbridge", name, new Vector3(at.x, top - 0.12f, at.y), yaw);
                FitLength(art, span, yaw);
            }
            else
            {
                DecorAt(section.gameObject, "bridge_log", name, new Vector3(at.x, top - 0.1f, at.y), yaw);
            }
        }

        /// <summary>Stretches a model along its own forward axis to a length (bridges come in their own size).</summary>
        private static void FitLength(GameObject go, float length, float yaw)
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

            // Models are made along whichever axis: scale the whole bridge so its long side spans the water.
            var longest = Mathf.Max(bounds.size.x, bounds.size.z);
            go.transform.localScale *= Mathf.Clamp(length / Mathf.Max(0.5f, longest), 0.5f, 3f);
        }

        /// <summary>Reeds, cattails, willows and stones along the banks; none on a path or a bridge.</summary>
        private static void RiverBanks(ValleySection north, ValleySection west)
        {
            var random = new System.Random(812);
            for (var i = 0; i < Silverrun.Length - 1; i++)
            {
                var a = Silverrun[i];
                var b = Silverrun[i + 1];
                var length = Vector2.Distance(a, b);
                var dir = (b - a).normalized;
                var side = new Vector2(-dir.y, dir.x);
                for (var s = 0f; s < length; s += 2.2f)
                {
                    foreach (var sign in new[] { -1f, 1f })
                    {
                        var at = a + (dir * s) + (side * sign * (RiverHalfWidth + 1.2f + ((float)random.NextDouble() * 1.2f)));
                        if (ValleyPathCoverage(at.x, at.y) > 0.1f || NearBridge(at, 5f) || Outside(SilverdellBounds, at.x, at.y) <= 0f
                            || DistanceTo(MillRace, at.x, at.y) < MillRaceHalfWidth + MillRaceBank)
                        {
                            continue;
                        }

                        var river = at.y > 45f ? north : west;
                        var roll = random.NextDouble();
                        var y = GroundAt(at.x, at.y);
                        var yaw = (float)random.NextDouble() * 360f;
                        var downstream = at.x < 62f || at.y < 50f;
                        if (roll < 0.06f)
                        {
                            Put(river.gameObject, Pick(random, RiverWillows(KitLibrary.Has)), "Tree (willow)", at, yaw, 0.9f + ((float)random.NextDouble() * 0.3f), true);
                        }
                        else if (roll < 0.42f && !downstream)
                        {
                            DecorAt(river.gameObject, Pick(random, "reeds-cluster-01", "reeds-cluster-02", "cattails-cluster-01", "cattails-cluster-02"), "Reeds", new Vector3(at.x, y, at.y), yaw);
                        }
                        else if (roll < 0.3f)
                        {
                            // Below the mine, the reeds are dead and grey: sparse, and only the hardiest.
                            DecorAt(river.gameObject, Pick(random, "reeds-cluster-02", "cattails-cluster-02"), "Dead Reeds", new Vector3(at.x, y, at.y), yaw, 0.7f);
                        }
                        else if (roll < 0.5f)
                        {
                            DecorAt(river.gameObject, Pick(random, "mossy-fieldstone-boulder", "rock_a", "rock_c"), "Bank Stone", new Vector3(at.x, y - 0.15f, at.y), yaw, 0.6f);
                        }
                    }
                }
            }
        }

        private static bool NearBridge(Vector2 at, float distance)
        {
            foreach (var bridge in Bridges)
            {
                if (Vector2.Distance(at, bridge.at) < distance)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Flat stones where the Clearspring runs clean, lines and posts for the washing.</summary>
        private static void WashingPlace(ValleySection river)
        {
            var at = new Vector2(-90f, 39.5f);
            var parent = river.gameObject;
            for (var i = 0; i < 4; i++)
            {
                var stone = at + new Vector2((i - 1.5f) * 1.3f, (i % 2) * 0.5f);
                DecorAt(parent, Pick(new System.Random(i), "ruin-flagstone-mossy", "ruin-flagstone-cracked-a"), "Washing Stone", new Vector3(stone.x, GroundAt(stone.x, stone.y) + 0.02f, stone.y), i * 37f, 0.8f);
            }

            Put(parent, "washing_posts", "Washing Posts", at + new Vector2(0f, 4f), 0f, 1f, false);
            Put(parent, "washing_sheet", "Washing", at + new Vector2(0f, 4f), 0f, 1f, false);
            Put(parent, "bucket", "Bucket", at + new Vector2(2.4f, 1.8f), 20f, 1f, false);
            Put(parent, "basket_open", "Basket", at + new Vector2(-2.2f, 2f), 0f, 1f, false);
            // QB-2: the stepping stones across the brook and the washing stone are placed with the water (ClearspringStones).
        }

        private static void Graveyard(GameObject env, ValleySection section, GameObject labels)
        {
            var parent = section.gameObject;
            var walls = GraveyardWalls;
            var stone = Mat("Town Stone", new Color(0.5f, 0.48f, 0.45f));
            // Dry-stone walls round three sides and the south with a gap for the lychgate (east end, from the chapel side).
            DryWall(env, parent, new Vector2(walls.xMin, walls.yMax), new Vector2(walls.xMax, walls.yMax), stone);
            DryWall(env, parent, new Vector2(walls.xMin, walls.yMin), new Vector2(walls.xMin, walls.yMax), stone);
            DryWall(env, parent, new Vector2(walls.xMax, walls.yMin + 3f), new Vector2(walls.xMax, walls.yMax), stone);
            DryWall(env, parent, new Vector2(walls.xMin, walls.yMin), new Vector2(walls.xMax, walls.yMin), stone);

            // The lychgate, in the east wall's south end: two posts, a roof beam, St. Corvin's niche with its lamp.
            var gate = new Vector2(walls.xMax, walls.yMin + 1.5f);
            if (KitLibrary.Has("lychgate"))
            {
                // FF-18: the r3 lychgate (path through it along its z, so turned to cross the east wall); the lamp in its panes.
                var lychgate = Put(parent, "lychgate", "lychgate", gate, 90f, 1f, false);
                SmallLight(parent, "St. Corvin's Lamp", lychgate.transform.TransformPoint(R3Placer.LychgatePanes), new Color(1f, 0.74f, 0.45f), 4f);
            }
            else
            {
                Put(parent, "fence_gate_post", "Lychgate Post", gate + new Vector2(0f, -1.2f), 90f, 1.3f, true);
                Put(parent, "fence_gate_post", "Lychgate Post", gate + new Vector2(0f, 1.2f), 90f, 1.3f, true);
                Put(parent, "house_roof_ridge", "Lychgate Roof", gate, 90f, 0.6f, false, 2.2f);
                SmallLight(parent, "St. Corvin's Lamp", new Vector3(gate.x + 0.2f, 1.9f, gate.y + 1.2f), new Color(1f, 0.74f, 0.45f), 4f);
            }
            PlaceLabel(labels, "Dell graveyard", new Vector3(-20.5f, 5f, 44f), 1.1f);

            // Old stones, leaning (F6: the chapel yard's three old stones among them), and a yew.
            var random = new System.Random(604);
            var olds = new[] { new Vector2(-26f, 47f), new Vector2(-24f, 46.5f), new Vector2(-22f, 47.2f), new Vector2(-26.2f, 44f), new Vector2(-24.1f, 43.6f), new Vector2(-17f, 47f), new Vector2(-15.2f, 46.4f) };
            foreach (var at in olds)
            {
                var go = Put(parent, Pick(random, "skarn_wayside_stone_a", "skarn_wayside_stone_b", "stone-tomb-slab"), "Old Gravestone", at, 170f + ((float)random.NextDouble() * 20f), 0.55f, true);
                go.transform.rotation *= Quaternion.Euler(((float)random.NextDouble() * 10f) - 5f, 0f, ((float)random.NextDouble() * 12f) - 6f);
            }

            Put(parent, Pick(random, "tree-pine-02", "tree-pine-01"), "Tree (yew)", new Vector2(-26f, 40.5f), 30f, 0.8f, true);

            // The new row: six mounds of fresh earth with painted wooden markers, and Brannoc Stone's cairn in the
            // Compact's corner (seven buried; two still under the hill).
            var earth = Mat("Fresh Earth", new Color(0.24f, 0.18f, 0.13f));
            for (var i = 0; i < 6; i++)
            {
                var at = new Vector2(-25f + (i * 1.7f), 40.6f);
                var mound = Box(parent, "Fresh Grave", new Vector3(at.x, 0.12f, at.y), new Vector3(0.9f, 0.32f, 1.9f), earth);
                UnityEngine.Object.DestroyImmediate(mound.GetComponent<Collider>());
                Put(parent, "fence_post", "Grave Marker", at + new Vector2(0f, 1.15f), 0f, 0.7f, false);
            }

            Put(parent, "road-cairn-stacked", "Brannoc Stone's Cairn", new Vector2(-15.5f, 40.6f), 20f, 0.9f, true);
        }

        private static void DryWall(GameObject env, GameObject parent, Vector2 from, Vector2 to, Material stone)
        {
            var length = Vector2.Distance(from, to);
            var mid = (from + to) / 2f;
            var yaw = Mathf.Atan2(to.x - from.x, to.y - from.y) * Mathf.Rad2Deg;
            HideRenderer(Box(env, "Graveyard Wall", new Vector3(mid.x, 0.6f, mid.y), new Vector3(0.6f, 1.2f, length), stone, yaw));
            var pieces = Mathf.Max(1, Mathf.CeilToInt(length / 3f));
            for (var i = 0; i < pieces; i++)
            {
                var at = Vector2.Lerp(from, to, (i + 0.5f) / pieces);
                DecorAt(parent, "moor-drystone-wall", "Dry-stone Wall", new Vector3(at.x, GroundAt(at.x, at.y), at.y), yaw + 90f,
                    new Vector3(length / pieces / 3f, 0.8f, 1f));
            }
        }

        private static void MineHill(GameObject env, ValleySection section, GameObject labels)
        {
            var parent = section.gameObject;
            var random = new System.Random(772);

            // The spoil heaps are shaped into the ground (SpoilRidge); loose waste rock spills off their sides.
            foreach (var ridge in SpoilHeaps)
            {
                for (var i = 0; i < 10; i++)
                {
                    var along = Vector2.Lerp(ridge[0], ridge[ridge.Length - 1], (float)random.NextDouble());
                    var at = along + new Vector2(0f, (random.NextDouble() < 0.5 ? -1f : 1f) * (3.4f + ((float)random.NextDouble() * 1.2f)));
                    Put(parent, Pick(random, "stone-rubble-pile", "ruin-rubble-scatter-small", "rock_c", "rock_a"), "Spoil", at, (float)random.NextDouble() * 360f, 0.8f + ((float)random.NextDouble() * 0.5f), false);
                }
            }

            PlaceLabel(labels, "Spoil heaps", new Vector3(76f, 14f, 12f));

            // The lamp room by the gate: the lamps of the dead still on their hooks.
            Put(parent, "house_small_a", "Lamp Room", new Vector2(54f, 33.5f), 270f, 0.8f, true);
            PlaceLabel(labels, "Lamp room", new Vector3(54f, 7f, 33.5f), 1f, lockedDoor: true);

            // The tailings ponds, still and grey in their cracked mud, with their warning board (QB-2, GreyboxBuilder.Water.cs).
            TailingsPondsDressing(parent, random);
            PlaceLabel(labels, "Tailings ponds", new Vector3(72f, 10f, 48f));

            // The old lead workings, higher up: two boarded adits and one fallen in.
            var adits = new[] { (new Vector2(90f, 16f), "boarded"), (new Vector2(92f, 30f), "boarded"), (new Vector2(89f, 44f), "fallen") };
            foreach (var (at, state) in adits)
            {
                Put(parent, Pick(random, "cliff-outcrop-01", "cliff-outcrop-02"), "Hillside Rock", at + new Vector2(3f, 0f), 270f, 1.4f, true);
                Put(parent, "mine_timber_post", "Adit Post", at + new Vector2(0.4f, -1.3f), 0f, 1f, true);
                Put(parent, "mine_timber_post", "Adit Post", at + new Vector2(0.4f, 1.3f), 0f, 1f, true);
                if (state == "boarded")
                {
                    Put(parent, Available("fence_rail_panel") ? "fence_rail_panel" : "fence_section", "Adit Boards", at + new Vector2(0.5f, 0f), 90f, 1f, true);
                }
                else
                {
                    Put(parent, "stone-rubble-pile", "Fallen Adit", at, 0f, 1.1f, true);
                }
            }

            PlaceLabel(labels, "Old lead workings", new Vector3(90f, 16f, 30f));

            // The miners' path: rough steps and rope posts up from the north of the Diggings.
            for (var x = 50f; x < 77f; x += 3f)
            {
                Put(parent, "fence_post_round", "Rope Post", new Vector2(x, 37.6f), 0f, 0.9f, false);
            }

            PlaceLabel(labels, "Miners' path", new Vector3(62f, 8f, 40f));
            ValleyScatter(parent, section.Bounds, 6f, 0.25f, new[] { "rock_a", "rock_b", "rock_c", "bush_b" }, (x, z) => Outside(SilverdellBounds, x, z) > 2f && ValleyPathCoverage(x, z) < 0.1f && !InWater(x, z), 2f);
        }

        private static bool InWater(float x, float z)
        {
            if (DistanceTo(Silverrun, x, z) < RiverHalfWidth + 1.6f || DistanceTo(MillRace, x, z) < MillRaceHalfWidth + 0.8f || DistanceTo(Clearspring, x, z) < 1.2f)
            {
                return true;
            }

            foreach (var pond in TailingsPonds)
            {
                if (Outside(pond, x, z) < 1f)
                {
                    return true;
                }
            }

            return false;
        }

        private static void Dellwood(GameObject env, ValleySection section, GameObject labels)
        {
            var parent = section.gameObject;
            var random = new System.Random(604);
            bool Clear(Vector2 at, float radius) =>
                Vector2.Distance(at, HoarStone) > 7f + radius && Vector2.Distance(at, CharcoalHearth) > 6.5f + radius && Vector2.Distance(at, ReedsHollow) > 9f + radius
                && ValleyPathCoverage(at.x, at.y) < 0.05f && !InWater(at.x, at.y) && ValleyBounds.Contains(at);

            // Old oak, beech and holly, thicker towards the west; birch at the edges.
            for (var z = -93f; z < 68f; z += 4.2f)
            {
                for (var x = -113f; x < -86f; x += 4.2f)
                {
                    var at = new Vector2(x + (((float)random.NextDouble() - 0.5f) * 3f), z + (((float)random.NextDouble() - 0.5f) * 3f));
                    var deep = Mathf.InverseLerp(-86f, -112f, at.x);
                    if (!Clear(at, 2f) || random.NextDouble() > 0.35f + (deep * 0.45f))
                    {
                        continue;
                    }

                    var yaw = (float)random.NextDouble() * 360f;
                    var roll = random.NextDouble();
                    if (roll < 0.62f)
                    {
                        Put(parent, Pick(random, DellwoodOaks(KitLibrary.Has)), "Tree (oak)", at, yaw, 0.85f + ((float)random.NextDouble() * 0.45f), true);
                    }
                    else if (roll < 0.78f)
                    {
                        Put(parent, Pick(random, DellwoodBirches(KitLibrary.Has)), "Tree (birch)", at, yaw, 0.9f + ((float)random.NextDouble() * 0.3f), true);
                    }
                    else
                    {
                        Put(parent, Pick(random, "scrub-bush", "scrub-bush-gnarled", "bush_a"), "Holly", at, yaw, 1.1f + ((float)random.NextDouble() * 0.5f), true);
                    }
                }
            }

            // The woodland floor: ferns, fallen logs, mushrooms, stumps.
            for (var i = 0; i < 140; i++)
            {
                var at = new Vector2(-113f + ((float)random.NextDouble() * 27f), -93f + ((float)random.NextDouble() * 160f));
                if (!Clear(at, 0.5f))
                {
                    continue;
                }

                var roll = random.NextDouble();
                var yaw = (float)random.NextDouble() * 360f;
                if (roll < 0.45f)
                {
                    Put(parent, Pick(random, "forest-fern-cluster", "bracken-cluster-01", "bracken-cluster-02"), "Bracken", at, yaw, 1f, false);
                }
                else if (roll < 0.62f)
                {
                    Put(parent, Pick(random, "fallen-log-01", "fallen-log-02", "fallen-mossy-log", "fallen-log-hollow"), "Fallen Log", at, yaw, 1f, true);
                }
                else if (roll < 0.8f)
                {
                    Put(parent, Pick(random, "mushroom-cluster-forest", "tree-stump-with-mushrooms"), "Mushrooms", at, yaw, 1f, false);
                }
                else
                {
                    Put(parent, Pick(random, "tree-stump-01", "tree-stump-02", "tree-stump-rotted", "boulder-mossy-sm"), "Stump", at, yaw, 1f, true);
                }
            }

            WestEdgeStand(parent); // QB-13: real trees in front of the backdrop at the west edge (GreyboxBuilder.EdgeStand.cs)
            PlaceLabel(labels, "The Dellwood", new Vector3(-100f, 10f, 40f), 1.3f);

            // The Hoar Stone: one grey standing stone, leaning, waist-high to a tall man; offerings at its foot.
            var stone = Put(parent, Available("skarn-prop-standing-stone") ? "skarn-prop-standing-stone" : "boulder", "The Hoar Stone", HoarStone, 20f, 0.75f, true);
            stone.transform.rotation *= Quaternion.Euler(0f, 0f, 9f);
            Put(parent, "apples_three", "Offering", HoarStone + new Vector2(0.9f, -0.6f), 0f, 1f, false);
            Put(parent, "candle_dish_clay", "Offering", HoarStone + new Vector2(-0.8f, -0.7f), 0f, 1f, false);
            Put(parent, "bowl_clay", "Offering", HoarStone + new Vector2(0.1f, -1.1f), 0f, 1f, false);
            PlaceLabel(labels, "The Hoar Stone", new Vector3(HoarStone.x, 5f, HoarStone.y));

            // The charcoal hearth: cut wood, a turf-covered stack, the burnt clearing.
            Put(parent, "firewood-stack", "Cut Wood", CharcoalHearth + new Vector2(-3.2f, 1.5f), 30f, 1.2f, true);
            Put(parent, "split-firewood-log", "Cut Wood", CharcoalHearth + new Vector2(-2.6f, -1.8f), 80f, 1f, false);
            Put(parent, "coal_heap", "Charcoal Stack", CharcoalHearth, 0f, 2.2f, true);
            Put(parent, "axe_felling", "Felling Axe", CharcoalHearth + new Vector2(2.4f, -1.2f), 50f, 1f, false);
            PlaceLabel(labels, "Charcoal hearth", new Vector3(CharcoalHearth.x, 5f, CharcoalHearth.y));

            // Reed's Hollow: a holly screen round a hedge-witch's hut and a spring.
            for (var a = 0; a < 360; a += 28)
            {
                if (a > 30 && a < 80)
                {
                    continue; // the way in, from the holloway
                }

                var at = ReedsHollow + (new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)) * 7.5f);
                Put(parent, Pick(random, "scrub-bush", "scrub-bush-gnarled"), "Holly Screen", at, a, 1.4f, true);
            }

            Put(parent, "lean_to", "Elsa's Hut", ReedsHollow + new Vector2(-1.5f, -2.5f), 10f, 1f, true);
            Put(parent, "sack_pile", "Herb Sacks", ReedsHollow + new Vector2(2.4f, -1.6f), 60f, 1f, true);
            Put(parent, "basin_stone", "The Spring", ReedsHollow + new Vector2(-3.4f, 2.4f), 0f, 1.2f, true);
            PlaceLabel(labels, "Reed's Hollow", new Vector3(ReedsHollow.x, 6f, ReedsHollow.y), 1f);
        }

        private static void Fields(GameObject env, ValleySection section, GameObject labels)
        {
            var parent = section.gameObject;
            var random = new System.Random(812);

            // Haystacks along the headland, a hay barn, and the pound for strayed beasts.
            for (var i = 0; i < 7; i++)
            {
                var at = new Vector2(-74f + (i * 10.3f) + ((float)random.NextDouble() * 2f), -38.5f - ((float)random.NextDouble() * 1.4f));
                if (ValleyPathCoverage(at.x, at.y) < 0.2f && Outside(SilverdellBounds, at.x, at.y) > 1.5f)
                {
                    Put(parent, Pick(random, "hay-bale-stacked", "hay-bale-round", "hay_bale"), "Haystack", at, (float)random.NextDouble() * 360f, 1.2f, true);
                }
            }

            for (var i = 0; i < 6; i++)
            {
                var at = new Vector2(FieldStrips.xMin + 4f + ((float)random.NextDouble() * (FieldStrips.width - 8f)), FieldStrips.yMin + 3f + ((float)random.NextDouble() * (FieldStrips.height - 6f)));
                Put(parent, Pick(random, "hay-bale-round", "hay_bale"), "Haystack", at, (float)random.NextDouble() * 360f, 1f, true);
            }

            Put(parent, "house_long", "Hay Barn", new Vector2(-70f, -66f), 90f, 1f, true);
            PlaceLabel(labels, "Hay barn", new Vector3(-70f, 8f, -66f), lockedDoor: true);
            var pound = new Vector2(-22f, -68f);
            for (var i = 0; i < 4; i++)
            {
                Put(parent, "fence_section", "Pound Fence", pound + new Vector2(-3f + (i * 2f), -3f), 0f, 1f, true);
                Put(parent, "fence_section", "Pound Fence", pound + new Vector2(-3f + (i * 2f), 3f), 0f, 1f, true);
                Put(parent, "fence_section", "Pound Fence", pound + new Vector2(-4f, -2f + (i * 1.6f)), 90f, 1f, true);
            }

            PlaceLabel(labels, "The pound", new Vector3(pound.x, 4f, pound.y));
            PlaceLabel(labels, "Old Dell's strips", new Vector3(-44f, 6f, -50f), 1.1f);

            // The orchard: old apple and pear trees on the slope, windfalls in the grass, the cider press.
            for (var x = Orchard.xMin + 2.5f; x < Orchard.xMax; x += 5f)
            {
                for (var z = Orchard.yMin + 2.5f; z < Orchard.yMax; z += 5f)
                {
                    var at = new Vector2(x + (((float)random.NextDouble() - 0.5f) * 1.6f), z + (((float)random.NextDouble() - 0.5f) * 1.6f));
                    if (ValleyPathCoverage(at.x, at.y) > 0.1f)
                    {
                        continue;
                    }

                    Put(parent, Pick(random, OrchardTrees(KitLibrary.Has)), "Tree (apple)", at, (float)random.NextDouble() * 360f, 0.5f + ((float)random.NextDouble() * 0.12f), true);
                    if (random.NextDouble() < 0.6f)
                    {
                        Put(parent, "apples_three", "Windfalls", at + new Vector2(1.4f, 0.6f), (float)random.NextDouble() * 360f, 1f, false);
                    }
                }
            }

            Put(parent, "camp-lean-to-shelter", "Cider Press Shelter", new Vector2(-58f, -66f), 180f, 1.2f, true);
            Put(parent, "barrel-half-tub", "Press Tub", new Vector2(-57.4f, -65.4f), 0f, 1f, true);
            Put(parent, "basket_open", "Apple Basket", new Vector2(-59.6f, -67.2f), 0f, 1f, false);
            PlaceLabel(labels, "The orchard", new Vector3(-48f, 8f, -79f), 1f);

            // The farms of Old Dell.
            Put(parent, Available("moor-longhouse") ? "moor-longhouse" : "house_long", "Thatcher's Farm", new Vector2(-30f, -82f), 0f, 1f, true);
            PlaceLabel(labels, "Thatcher's farm", new Vector3(-30f, 8f, -82f), lockedDoor: true);
            Put(parent, "house_small_b", "Hayward's", new Vector2(-66f, -84f), 90f, 0.85f, true);
            PlaceLabel(labels, "Hayward's", new Vector3(-66f, 7f, -84f), lockedDoor: true);
            Put(parent, "house_small_a", "Ashworth Cottage", new Vector2(-40f, -66f), 0f, 0.85f, true);
            PlaceLabel(labels, "Ashworth cottage", new Vector3(-40f, 7f, -66f), lockedDoor: true);
            ValleyScatter(parent, section.Bounds, 7f, 0.2f, new[] { "bush_a", "bush_b", "rock_a" }, (x, z) => !FieldStrips.Contains(new Vector2(x, z)) && !Orchard.Contains(new Vector2(x, z))
                && Outside(SilverdellBounds, x, z) > 2f && ValleyPathCoverage(x, z) < 0.1f && !InWater(x, z) && x > -84f && x < -6f, 2.5f);
        }

        private static void RoadSouth(GameObject env, ValleySection section, GameObject labels, GameObject spawns)
        {
            var parent = section.gameObject;
            var random = new System.Random(25);

            // Hawthorn hedges along the road, red with haws, broken by gates and the farm track.
            for (var z = -43f; z > -90f; z -= 2.6f)
            {
                foreach (var x in new[] { -4.6f, 4.6f })
                {
                    var at = new Vector2(x + (((float)random.NextDouble() - 0.5f) * 0.6f), z);
                    var farmTrack = x < 0f && z < -56f && z > -63f;
                    var burntMillRoad = x > 0f && z < -86f;
                    if (ValleyPathCoverage(at.x, at.y) > 0.35f || farmTrack || burntMillRoad)
                    {
                        continue;
                    }

                    Put(parent, Pick(random, "tree-moor-thorn-01", "tree-moor-thorn-02", "scrub-bush"), "Hawthorn", at, (float)random.NextDouble() * 360f, 0.7f + ((float)random.NextDouble() * 0.2f), true);
                }
            }

            // The milestone: SILVERDELL I · MERROW XXV, with the hacked-off stag below the crowned one.
            Put(parent, Available("road-milestone-tall") ? "road-milestone-tall" : "road-milestone", "Milestone", new Vector2(3.6f, -50f), 270f, 1f, true);
            PlaceLabel(labels, "Milestone", new Vector3(3.6f, 4f, -50f));

            // St. Gerard's wayside shrine: a little roofed post with a ledge for pennies and a cup.
            Put(parent, "hitching-post", "St. Gerard's Shrine", new Vector2(-3.8f, -70f), 90f, 1f, true);
            Put(parent, "house_roof_ridge", "Shrine Roof", new Vector2(-3.8f, -70f), 0f, 0.25f, false, 1.6f);
            Put(parent, "tankard_wood", "The Poor Traveller's Cup", new Vector2(-3.6f, -69.6f), 0f, 1f, false, 1.05f);
            PlaceLabel(labels, "St. Gerard's shrine", new Vector3(-3.8f, 4f, -70f));

            // Brindle's farmstead and the Yeadons' rented croft.
            Put(parent, Available("moor-farmstead-assembled") ? "moor-farmstead-assembled" : "house_long", "Brindle's Farmstead", new Vector2(18f, -62f), 270f, 1f, true);
            PlaceLabel(labels, "Brindle's farmstead", new Vector3(18f, 8f, -62f), lockedDoor: true);
            Put(parent, "house_small_b", "Yeadon Croft", new Vector2(19f, -82f), 270f, 0.8f, true);
            PlaceLabel(labels, "Yeadons' croft", new Vector3(19f, 7f, -82f), lockedDoor: true);
            Put(parent, "cart", "Farm Cart", new Vector2(11f, -66f), 20f, 1f, true);

            Spawn(spawns, SilverdellBurntMillSpawn, new Vector3(0f, GroundAt(0f, -86f), -86f), 0f);
            Label(labels, "ROAD SOUTH", new Vector3(0f, 10f, -70f), 1.6f, new Color(0.85f, 0.8f, 0.6f));
        }

        /// <summary>The valley's edge: fence and hedge along the open south, brush and rock round the rest; open for the road.</summary>
        private static void ValleyEdges(GameObject env)
        {
            Physics.SyncTransforms();
            var edges = new GameObject("Valley Edges");
            edges.transform.SetParent(env.transform, false);
            bool Taken(Vector3 at) => Physics.CheckBox(at + new Vector3(0f, 0.9f, 0f), new Vector3(1.2f, 0.5f, 1.2f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            var brush = new[] { "bush_b", "bush_a", "bush_b", "rock_b", "bush_b", "boulder" };
            void Edge(float x, float z, bool fence)
            {
                var at = new Vector3(x, GroundAt(x, z), z);
                if (InWater(x, z) || Taken(at))
                {
                    return;
                }

                if (fence)
                {
                    Kit(edges, "fence_section", "Edge Fence", at, Hash(x, z) * 6f - 3f);
                }
                else
                {
                    var piece = brush[(int)(Hash(x, z) * brush.Length) % brush.Length];
                    Kit(edges, piece, "Edge Brush", at, Hash(z, x) * 360f, piece == "boulder" ? 0.8f : 1.2f + (Hash(x * 3f, z) * 0.5f));
                }
            }

            for (var x = ValleyBounds.xMin + 2f; x < ValleyBounds.xMax - 1f; x += 2.4f)
            {
                var road = x > -5f && x < 12.5f;
                if (!road)
                {
                    Edge(x, ValleyBounds.yMin + 1f, x > -84f);
                }

                Edge(x, ValleyBounds.yMax - 1f, false);
            }

            for (var z = ValleyBounds.yMin + 2f; z < ValleyBounds.yMax - 1f; z += 2.2f)
            {
                Edge(ValleyBounds.xMin + 1f, z, false);
                Edge(ValleyBounds.xMax - 1f, z, false);
            }
        }

        /// <summary>The painted hills past the valley's edge are scenery: nobody walks there.</summary>
        private static void OffTheMap(GameObject env)
        {
            var root = new GameObject("Off the map (not walkable)");
            root.transform.SetParent(env.transform, false);
            var b = ValleyBounds;
            const float band = 40f;
            void Block(Vector3 center, Vector3 size)
            {
                var go = new GameObject("Off the map");
                go.transform.SetParent(root.transform, false);
                go.transform.position = center;
                var volume = go.AddComponent<NavMeshModifierVolume>();
                volume.size = size;
                volume.area = 1;
            }

            Block(new Vector3(b.center.x, 5f, b.yMax + (band / 2f)), new Vector3(b.width + (band * 2f), 60f, band));
            Block(new Vector3(b.center.x, 5f, b.yMin - (band / 2f)), new Vector3(b.width + (band * 2f), 60f, band));
            Block(new Vector3(b.xMin - (band / 2f), 5f, b.center.y), new Vector3(band, 60f, b.height));
            Block(new Vector3(b.xMax + (band / 2f), 5f, b.center.y), new Vector3(band, 60f, b.height));
        }

        /// <summary>
        /// Places a piece on the valley's ground at (x, z): with its collider (<paramref name="solid"/>) or as decoration.
        /// The piece is an old kit prefab, or a model straight from its file (the Blender and bot kits under
        /// Art/Generated, laptop-only); a missing one is stood in for by the old kit's nearest piece.
        /// </summary>
        private static GameObject Put(GameObject parent, string kitName, string name, Vector2 at, float yaw, float scale, bool solid, float lift = 0f)
        {
            return PutAt(parent, kitName, name, new Vector3(at.x, GroundAt(at.x, at.y) + lift, at.y), yaw, Vector3.one * scale, solid);
        }

        private static GameObject DecorAt(GameObject parent, string kitName, string name, Vector3 position, float yaw, float scale = 1f)
        {
            return PutAt(parent, kitName, name, position, yaw, Vector3.one * scale, false);
        }

        private static GameObject DecorAt(GameObject parent, string kitName, string name, Vector3 position, float yaw, Vector3 scale)
        {
            return PutAt(parent, kitName, name, position, yaw, scale, false);
        }

        private static GameObject PutAt(GameObject parent, string kitName, string name, Vector3 position, float yaw, Vector3 scale, bool solid)
        {
            if (KitLibrary.Has(kitName))
            {
                return solid ? Kit(parent, kitName, name, position, yaw, scale) : Decor(parent, kitName, name, position, yaw, scale);
            }

            var model = ModelFile(kitName);
            if (model == null)
            {
                var stand = Fallback(kitName);
                return solid ? Kit(parent, stand, name, position, yaw, scale) : Decor(parent, stand, name, position, yaw, scale);
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(model, parent.transform);
            go.name = name;
            // Keep the FBX root's own import rotation and scale (Blender's axis fix), and turn it about the vertical.
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f) * model.transform.localRotation);
            go.transform.localScale = Vector3.Scale(model.transform.localScale, scale);
            if (solid)
            {
                var bounds = new Bounds(position, Vector3.zero);
                foreach (var renderer in go.GetComponentsInChildren<Renderer>())
                {
                    bounds.Encapsulate(renderer.bounds);
                }

                // A trunk, not the crown: a tree's collider is its lower middle, so the party walks under the leaves.
                if (name.StartsWith("Tree", StringComparison.Ordinal))
                {
                    bounds = new Bounds(new Vector3(position.x, position.y + 1f, position.z), new Vector3(0.7f, 2f, 0.7f) * Mathf.Max(0.6f, scale.x));
                }

                var box = go.AddComponent<BoxCollider>();
                box.center = go.transform.InverseTransformPoint(bounds.center);
                var size = go.transform.InverseTransformVector(bounds.size);
                box.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            }

            return go;
        }

        private static Dictionary<string, string> _modelFiles;

        /// <summary>A model by name from the generated Blender and bot kits (their Models folders), or null.</summary>
        private static GameObject ModelFile(string name)
        {
            if (_modelFiles == null)
            {
                _modelFiles = new Dictionary<string, string>();
                if (System.IO.Directory.Exists(KitLibrary.GeneratedFolder))
                {
                    foreach (var file in System.IO.Directory.GetFiles(KitLibrary.GeneratedFolder, "*.fbx", System.IO.SearchOption.AllDirectories))
                    {
                        var path = file.Replace('\\', '/');
                        if (path.Contains("/Models/") && !_modelFiles.ContainsKey(System.IO.Path.GetFileNameWithoutExtension(path)))
                        {
                            _modelFiles[System.IO.Path.GetFileNameWithoutExtension(path)] = path;
                        }
                    }
                }
            }

            return _modelFiles.TryGetValue(name, out var found) ? AssetDatabase.LoadAssetAtPath<GameObject>(found) : null;
        }

        /// <summary>The model if this computer has it, else the old kit's nearest piece.</summary>
        private static bool Available(string kitName) => KitLibrary.Has(kitName) || ModelFile(kitName) != null;

        /// <summary>Models the valley wanted that this computer doesn't have (each stood in for by an old kit piece).</summary>
        private static readonly SortedSet<string> MissingArt = new SortedSet<string>();

        private static string Fallback(string kitName)
        {
            MissingArt.Add(kitName);
            string[] candidates;
            if (kitName.StartsWith("tree", StringComparison.Ordinal))
            {
                candidates = TreeStandIns(kitName, KitLibrary.Has);
            }
            else if (kitName.Contains("bush") || kitName.Contains("fern") || kitName.Contains("bracken") || kitName.Contains("reeds") || kitName.Contains("cattails"))
            {
                candidates = new[] { "bush_a", "bush_b" };
            }
            else if (kitName.Contains("log") || kitName.Contains("stump") || kitName.Contains("firewood"))
            {
                candidates = new[] { "log", "stump", "firewood_stack" };
            }
            else if (kitName.Contains("hay"))
            {
                candidates = new[] { "sack_pile", "sacks" };
            }
            else if (kitName.Contains("fence") || kitName.Contains("post"))
            {
                candidates = new[] { "fence_section" };
            }
            else if (kitName.Contains("house") || kitName.Contains("farm") || kitName.Contains("longhouse"))
            {
                candidates = new[] { "house_long", "house_small_a" };
            }
            else
            {
                candidates = new string[0];
            }

            foreach (var candidate in candidates)
            {
                if (KitLibrary.Has(candidate))
                {
                    return candidate;
                }
            }

            return "rock_a";
        }

        private static string Pick(System.Random random, params string[] names) => names[random.Next(names.Length)];

        /// <summary>
        /// QB-13: the Dellwood's oak picks: the r3 Dellwood oaks and broadleaves where this computer has them, else the
        /// bot kit's oaks and the old tree_a and tree_b (same count, so the wood's random layout doesn't move).
        /// </summary>
        public static string[] DellwoodOaks(Func<string, bool> has) =>
            R3Trees.PreferAll(has, "tree-oak-01", "tree-oak-02", "tree-oak-03", "tree_a", "tree_b");

        /// <summary>
        /// QB-13 round 2: the riverbank's willows (and the odd conifer among them), the Dellwood willows and pine where this
        /// computer has them. Same count as before, so the banks' random layout doesn't move.
        /// </summary>
        public static string[] RiverWillows(Func<string, bool> has) =>
            R3Trees.PreferAll(has, "tree-willow-01", "tree-willow-02", "tree-willow-03", "tree_c");

        /// <summary>QB-13 round 2: the orchard's apple trees (small oaks, scaled down), the Dellwood oak and broadleaf where here.</summary>
        public static string[] OrchardTrees(Func<string, bool> has) => R3Trees.PreferAll(has, "tree-oak-02", "tree-oak-03", "tree_b");

        /// <summary>QB-13 round 3: the Dellwood's birches, the r3 birches where this computer has them (same count, so the layout stays).</summary>
        public static string[] DellwoodBirches(Func<string, bool> has) => R3Trees.PreferAll(has, "tree-birch-01", "tree-birch-02", "tree-birch-03");

        /// <summary>
        /// QB-13: the kit trees that stand in for a missing tree model, the Dellwood broadleaves first where they're here.
        /// A willow keeps the old ones: a willow model is only missing where the Dellwood willows are too (RiverWillows
        /// prefers those), and a broadleaf crown reads more like a willow from afar than a missing tree does.
        /// </summary>
        public static string[] TreeStandIns(string kitName, Func<string, bool> has) =>
            kitName.Contains("willow") ? new[] { "tree_b", "tree_a" } : R3Trees.PreferAll(has, "tree_b", "tree_a");

        /// <summary>A plain point light (no lantern post, no light zone): a niche lamp, a window.</summary>
        private static Light SmallLight(GameObject parent, string name, Vector3 at, Color color, float range)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent.transform, false);
            light.transform.position = at;
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = 1.6f;
            light.shadows = LightShadows.None;
            light.gameObject.AddComponent<LightFlicker>();
            return light;
        }

        /// <summary>Like <see cref="Scatter"/>, on the valley's height: a spot is used only if nothing solid stands near it.</summary>
        private static void ValleyScatter(GameObject parent, Rect area, float spacing, float chance, string[] kitNames, Func<float, float, bool> allowed, float clearance)
        {
            Physics.SyncTransforms();
            var count = 0;
            for (var x = area.xMin; x < area.xMax; x += spacing)
            {
                for (var z = area.yMin; z < area.yMax; z += spacing)
                {
                    var jx = x + ((Hash(x, z) - 0.5f) * spacing);
                    var jz = z + ((Hash(z, x) - 0.5f) * spacing);
                    if (Hash(jx * 1.7f, jz * 0.3f) > chance || !allowed(jx, jz))
                    {
                        continue;
                    }

                    var ground = GroundAt(jx, jz);
                    var blocked = Physics.OverlapBox(new Vector3(jx, ground + 1.2f, jz), new Vector3(clearance, 0.8f, clearance), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Length > 0;
                    if (blocked)
                    {
                        continue;
                    }

                    var kitName = kitNames[(int)(Hash(jz, jx * 2.3f) * kitNames.Length) % kitNames.Length];
                    var scale = Mathf.Lerp(0.8f, 1.3f, Hash(jx * 0.7f, jz * 3.1f));
                    DecorAt(parent, kitName, $"{kitName} {count++}", new Vector3(jx, ground, jz), Hash(jx, jz * 5f) * 360f, scale);
                }
            }
        }
    }
}
