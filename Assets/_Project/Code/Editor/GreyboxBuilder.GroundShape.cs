using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Unity.Session;
using UnityEngine;
using Scene = UnityEngine.SceneManagement.Scene;

namespace Crpg.Editor
{
    /// <summary>
    /// QB-1 (ground and terrain): the shape of the ground in Silverdell, the opening's camp and the mine, laid over the
    /// flat layout at the end of each build (<see cref="GroundShaper"/> moves everything onto it and makes the walkable
    /// collider the NavMesh is baked from). Heights are in metres; every slope stays far inside the agents' 45 degrees.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        /// <summary>The last shaping report per scene (written to the build log).</summary>
        public static readonly Dictionary<string, string> GroundShapeReports = new Dictionary<string, string>();

        /// <summary>How far each region's relief takes to fade to nothing at its edge (it meets the valley or the walls there).</summary>
        public const float ShapeEdgeFade = 14f;

        /// <summary>The template scene's own roots (camera, party, UI, lights): the shaping leaves them alone.</summary>
        private static HashSet<GameObject> TemplateRoots(Scene scene) => new HashSet<GameObject>(scene.GetRootGameObjects());

        /// <summary>
        /// The large shape (slopes and rises) of a scene's ground at (x, z), or 0 where it has none: what "level" means
        /// there, so the ground cover can tell a hillside from a gently climbing street.
        /// </summary>
        public static float ShapeLarge(string sceneName, float x, float z)
        {
            if (sceneName == SceneNames.Silverdell && SilverdellBounds.Contains(new Vector2(x, z)))
            {
                return SilverdellLarge(x, z);
            }

            if (sceneName == SceneNames.Opening && OpeningShapeRegion.Contains(new Vector2(x, z)))
            {
                return OpeningLarge(x, z);
            }

            return 0f;
        }

        // ---- Silverdell ----

        /// <summary>
        /// The town's shape. Large (things follow it): Gate Street climbs from Old Dell to the mine gate (the docs:
        /// "climbing from the chapel to the mine gate"), the ground steepens at the foot of the mine hill, the green
        /// falls away to the south-west (the barn and the mill lie "below the green"), and the open ground rolls gently.
        /// Detail (held back under things): the roads sit a hand low between raised verges, drainage swales run along
        /// the main street, the Diggings have hollows that hold water, and small bumps break up the grass.
        /// </summary>
        public static GroundShape SilverdellShape()
        {
            return new GroundShape(SilverdellLarge, SilverdellDetail);
        }

        /// <summary>The town's area (the shape's region) and its roads and yards, for the tests.</summary>
        public static Rect SilverdellArea => SilverdellBounds;

        public static IEnumerable<Rect> SilverdellPathRects => SilverdellPaths.Select(p => p.rect);

        /// <summary>
        /// How much of the town's shape shows at (x, z): it fades out toward the west, north and south edges (where the
        /// valley takes over) over 14 m, so the street's climb never makes a bank there; toward the east edge over 16 m;
        /// in front of the mine hill (inside its box, behind the gate) over the last 8 m, under the hill's own rise.
        /// </summary>
        public static float SilverdellEdge(float x, float z)
        {
            var sides = GroundShape.EdgeFade(new Rect(SilverdellBounds.xMin, SilverdellBounds.yMin, 400f, SilverdellBounds.height), x, z, ShapeEdgeFade);
            var hill = GroundShape.Step(-14f, -2f, z) * GroundShape.Step(46f, 34f, z);
            var east = Mathf.Lerp(GroundShape.Step(SilverdellBounds.xMax, SilverdellBounds.xMax - 16f, x), GroundShape.Step(SilverdellBounds.xMax, 52f, x), hill);
            return sides * east;
        }

        public static float SilverdellLarge(float x, float z)
        {
            var edge = SilverdellEdge(x, z);
            var climb = 1.5f * GroundShape.Step(-26f, 48f, x);
            var mineFoot = 0.8f * GroundShape.Step(45f, 54f, x) * GroundShape.Step(-6f, -1f, z) * GroundShape.Step(40f, 35f, z);
            var green = -0.9f * GroundShape.Step(-4f, -30f, z) * GroundShape.Step(-14f, -44f, x);
            var path = RoadBed(x, z);
            var roll = (Mathf.PerlinNoise((x * 0.045f) + 11f, (z * 0.045f) + 5f) - 0.5f) * 0.7f * (1f - (0.6f * path));
            return (climb + mineFoot + green + roll) * edge;
        }

        public static float SilverdellDetail(float x, float z)
        {
            var edge = SilverdellEdge(x, z);
            var path = RoadBed(x, z);
            // The road bed a little low, the verges a little proud where wheels and feet push the mud aside.
            var bed = (-0.1f * path) + (0.24f * path * (1f - path));

            // Swales either side of the main street, broken wherever a path or yard crosses them.
            var swale = -0.26f * Swale(x, z);

            // Hollows that hold rain: on the roads and in the Diggings, where the ground is worn bare.
            var hollow = -0.09f * PuddleHollow(x, z) * Mathf.Max(path, CleanCoverage(new Rect(-8f, -16f, 58f, 22f), x, z, 3f));
            var bumps = GroundRise(x, z, path);
            return (bed + swale + hollow + bumps) * edge;
        }

        /// <summary>
        /// Round 2: trodden earth and grit under and just round the chapel's cobbles, so where their ragged edge breaks
        /// up the ground showing between the last stones is worn earth, not bright turf.
        /// </summary>
        private static float ChapelForecourtEdge(float x, float z) =>
            CleanCoverage(new Rect(-28.5f, 14.5f, 10f, 5f), x, z, 1.4f) * (0.55f + (0.35f * Mathf.PerlinNoise(x * 0.7f, z * 0.7f)));

        /// <summary>The main street's drainage swales (0..1, 1 at their bottom).</summary>
        public static float Swale(float x, float z)
        {
            var side = Mathf.Abs(Mathf.Abs(z) - 3.9f);
            var swale = (1f - GroundShape.Step(0f, 1.6f, side)) * GroundShape.Step(-58f, -54f, x) * GroundShape.Step(50f, 46f, x);
            return swale * (1f - SideCrossing(x, z));
        }

        /// <summary>Where Silverdell's ground holds water (0..1): the swales' bottoms and the hollows on bare ground.</summary>
        public static float SilverdellWet(float x, float z) =>
            Mathf.Max(Swale(x, z), PuddleHollow(x, z) * Mathf.Max(RoadBed(x, z), CleanCoverage(new Rect(-8f, -16f, 58f, 22f), x, z, 3f)));

        /// <summary>
        /// How much a point is on a road or yard, for the ground's shape: 1 on it, easing to 0 across its verge. Unlike
        /// the paint's coverage this has no ragged noise (the paint is ragged; the road bed itself is smooth to walk).
        /// </summary>
        public static float RoadBed(float x, float z)
        {
            var most = 0f;
            foreach (var (rect, _, feather) in SilverdellPaths)
            {
                most = Mathf.Max(most, CleanCoverage(rect, x, z, feather));
            }

            return most;
        }

        private static float CleanCoverage(Rect rect, float x, float z, float feather) => 1f - GroundShape.Smooth(Mathf.Clamp01(GroundShape.Outside(rect, x, z) / feather));

        /// <summary>1 where a side path or yard crosses the main street's verge (the swale stops there).</summary>
        private static float SideCrossing(float x, float z)
        {
            var most = 0f;
            for (var i = 1; i < SilverdellPaths.Length; i++)
            {
                var (rect, _, feather) = SilverdellPaths[i];
                most = Mathf.Max(most, CleanCoverage(GroundShaper.Grow(rect, 1f), x, z, feather));
            }

            return most;
        }

        /// <summary>Where the ground dips into a hollow (0..1): low patches of noise, a few metres across.</summary>
        public static float PuddleHollow(float x, float z) =>
            Mathf.Clamp01((Mathf.PerlinNoise((x * 0.22f) + 7f, (z * 0.22f) + 3f) - 0.6f) * 5f);

        /// <summary>Things people gather at: the mud there is trodden bare.</summary>
        private static readonly Regex Trodden = new Regex(@"well|trough|pump|stall|cart|wagon|bench|door|exit|sign|notice|forge|anvil|fire|gate", RegexOptions.IgnoreCase);

        private static void ShapeSilverdell(Scene scene, HashSet<GameObject> template, GameObject env)
        {
            var shape = SilverdellShape();
            var ground = env.transform.Find("Ground");
            var options = new GroundShaper.Options
            {
                Region = SilverdellBounds,
                PaintedGrounds = new[] { "Ground-Silverdell" },
                WalkParent = env,
                WalkRects = new List<Rect> { SilverdellBounds },
                OldFloors = ground != null ? new List<GameObject> { ground.gameObject } : new List<GameObject>(),
                SkipRoots = template,
                Conform = new[] { ("Cobbles-", 0.015f) },
                Paint = (mesh, units) => PaintWear(mesh, units, SilverdellBounds, SilverdellWet,
                    (x, z) => Mathf.Max(RoadBed(x, z), ChapelForecourtEdge(x, z)), ChapelForecourtEdge),
            };
            var report = GroundShaper.Apply(scene, shape, options);
            LuckyStrikeFloor(env);
            GroundShapeReports[SceneNames.Silverdell] = report;
            Debug.Log("QB-1 Silverdell ground:\n" + report);
        }

        /// <summary>
        /// QB-1: the taproom's floor. The tavern prefab has walls, a bar and a roof but no floor, so the grass and the
        /// painted ground showed under the tables. Worn boards inside its walls (found from its own bounds), a little
        /// over the ground so they never flicker; named so the ground cover leaves the room bare.
        /// </summary>
        private static void LuckyStrikeFloor(GameObject env)
        {
            var tavern = env.transform.Find("Lucky Strike");
            if (tavern == null)
            {
                return;
            }

            var renderers = tavern.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToList();
            if (renderers.Count == 0)
            {
                return;
            }

            var bounds = renderers[0].bounds;
            foreach (var r in renderers)
            {
                bounds.Encapsulate(r.bounds);
            }

            // The room as the bar, kegs and tables mark it out, kept inside the walls.
            var room = Rect.MinMaxRect(
                Mathf.Max(12.3f, bounds.min.x + 0.4f), Mathf.Max(6.3f, bounds.min.z + 0.4f),
                Mathf.Min(21.7f, bounds.max.x - 0.4f), Mathf.Min(14.2f, bounds.max.z - 0.4f));
            if (room.width < 2f || room.height < 2f)
            {
                return;
            }

            var floor = Surface("Tavern Floorboards", new Color(0.36f, 0.27f, 0.19f));
            var height = tavern.position.y + 0.025f;
            var mesh = GroundShaper.GridMesh("Lucky Strike Floor", room, 2f, (x, z) => height, keep: null, uvFromRect: true);
            KitLibrary.EnsureFolder(GeneratedMeshes);
            var path = $"{GeneratedMeshes}/Lucky Strike Floor.asset";
            UnityEditor.AssetDatabase.DeleteAsset(path);
            UnityEditor.AssetDatabase.CreateAsset(mesh, path);
            var go = new GameObject("Indoor Floor (Lucky Strike)");
            go.transform.SetParent(env.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = floor;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ---- Paint that follows the shape ----

        /// <summary>
        /// QB-1: paint that only makes sense once the ground has a shape and things stand on it. On the textured ground
        /// (colours = mud, wet mud, gravel, 1 - leaf litter; UV1.w = 1 - rock):
        /// - hollows and swales hold water (wet mud);
        /// - the ground round wells, troughs, stalls, carts, benches, doors and fires is trodden to mud;
        /// - a dark rim of bare earth at the foot of every building (where rain drips off the eaves);
        /// - leaf litter under trees, in drifts.
        /// Weight only moves out of grass (and a little mud into wet), so the six layers still add up to one.
        /// </summary>
        private static void PaintWear(Mesh mesh, List<GroundShaper.Unit> units, Rect region, Func<float, float, float> wetness, Func<float, float, float> road,
            Func<float, float, float> worn = null)
        {
            var tints = new List<Vector4>();
            mesh.GetUVs(1, tints);
            var colours = mesh.colors;
            if (tints.Count != mesh.vertexCount || colours.Length != mesh.vertexCount)
            {
                // The flat fallback ground carries plain colours, not layer weights: nothing to move.
                return;
            }

            var trodden = units.Where(u => u.HasBounds && u.OnGround && Trodden.IsMatch(u.Name)).Select(u => u.Footprint).ToList();
            // Buildings only: fences and low walls keep their grass (the ground cover grows thick at their feet).
            var feet = units.Where(u => u.HasBounds && u.Pad && u.Bounds.size.y >= 2f && u.Footprint.width * u.Footprint.height >= GroundShaper.PadArea)
                .Select(u => u.Footprint).ToList();
            var trees = units.Where(u => GroundShaper.IsTree(u.Name)).Select(u => u.Centre).ToList();
            var vertices = mesh.vertices;
            for (var i = 0; i < vertices.Length; i++)
            {
                var x = vertices[i].x;
                var z = vertices[i].z;
                if (!region.Contains(new Vector2(x, z)))
                {
                    continue;
                }

                var c = colours[i];
                var t = tints[i];
                var grass = Mathf.Clamp01(1f - c.r - c.g - c.b - (1f - c.a) - (1f - t.w));
                var breakup = Mathf.PerlinNoise((x * 0.6f) + 3f, (z * 0.6f) + 8f);

                // Wet only in the bottoms of hollows and swales, and never more than about half (round 2: the whole
                // road bed went wet in round 1 and read as dark camouflage blotches).
                var wet = GroundShape.Step(0.35f, 1f, wetness(x, z)) * (0.25f + (0.25f * breakup));
                var fromMud = c.r * wet;
                var fromGrass = grass * wet * 0.6f;
                c.r -= fromMud;
                c.g += fromMud + fromGrass;
                grass -= fromGrass;

                // Round 2: roads and yards are not one brown. Patches of gravel worked into the bed (wheels and boots
                // bring it up), thicker toward the middle where the wheels run.
                var bed = road(x, z);
                if (bed > 0.01f)
                {
                    var stones = Mathf.Clamp01((Mathf.PerlinNoise((x * 0.17f) + 41f, (z * 0.17f) + 7f) - 0.35f) * 1.6f);
                    var toGravel = c.r * bed * stones * 0.55f;
                    c.r -= toGravel;
                    c.b += toGravel;
                }

                // Round 2: ragged edges where grass meets earth. A noise a couple of metres across pushes the line in
                // and out, so no verge or grass island runs straight.
                if (grass > 0.04f && c.r > 0.04f)
                {
                    var push = (Mathf.PerlinNoise((x * 0.45f) + 5f, (z * 0.45f) + 1f) - 0.5f) * 1.3f;
                    if (push > 0f)
                    {
                        var moved = grass * Mathf.Clamp01(push);
                        grass -= moved;
                        c.r += moved;
                    }
                    else
                    {
                        var moved = c.r * Mathf.Clamp01(-push);
                        c.r -= moved;
                        grass += moved;
                    }
                }

                // Trodden mud at the places people stand.
                var tread = 0f;
                foreach (var f in trodden)
                {
                    tread = Mathf.Max(tread, 1f - GroundShape.Step(0.2f, 2.4f, GroundShape.Outside(f, x, z)));
                }

                // A narrow rim at the foot of buildings and walls.
                var rim = 0f;
                foreach (var f in feet)
                {
                    var d = GroundShape.Outside(f, x, z);
                    if (d < 1f)
                    {
                        rim = Mathf.Max(rim, (1f - GroundShape.Step(0.1f, 0.9f, d)) * 0.45f);
                    }
                }

                var toMud = grass * Mathf.Clamp01(Mathf.Max(Mathf.Max(tread * (0.5f + (0.5f * breakup)), rim * breakup * 0.5f), worn?.Invoke(x, z) ?? 0f));
                c.r += toMud;
                grass -= toMud;

                // Leaf litter under the trees, drifted by the wind (noise), thickest just off the trunk.
                var leaf = 0f;
                foreach (var tree in trees)
                {
                    var d = Vector2.Distance(tree, new Vector2(x, z));
                    if (d < 3.8f)
                    {
                        leaf = Mathf.Max(leaf, 1f - GroundShape.Step(0.8f, 3.8f, d));
                    }
                }

                var drift = Mathf.PerlinNoise((x * 0.35f) + 21f, (z * 0.35f) + 2f);
                // QB-2 (run B): solid litter discs under a row of trees merged into dark flat pools that read as water;
                // now drifts (the noise cuts holes in them) and never all of the grass.
                var toLeaf = grass * Mathf.Clamp01(leaf * ((drift * 1.7f) - 0.35f)) * 0.55f;
                c.a -= toLeaf;
                colours[i] = c;

                // Round 2: large-scale colour drift (tens of metres): drier and greener stretches, warmer and greyer
                // earth, so a broad yard isn't one flat tone.
                var bright = 0.88f + (0.24f * Mathf.PerlinNoise((x * 0.022f) + 13f, (z * 0.022f) + 29f));
                var warm = (Mathf.PerlinNoise((x * 0.03f) + 61f, (z * 0.03f) + 3f) - 0.5f) * 0.16f;
                tints[i] = new Vector4(Mathf.Clamp(t.x * bright * (1f + warm), 0.55f, 1.45f), Mathf.Clamp(t.y * bright, 0.55f, 1.45f),
                    Mathf.Clamp(t.z * bright * (1f - warm), 0.55f, 1.45f), t.w);
            }

            mesh.colors = colours;
            mesh.SetUVs(1, tints);
        }

        // ---- The opening: the camp below the mine ----

        /// <summary>
        /// The camp's yard: the ground rises toward the mine mouth (east) and rolls gently elsewhere; the track and the
        /// camp's trodden middle stay level enough to walk and fight on.
        /// </summary>
        public static GroundShape OpeningShape()
        {
            return new GroundShape(OpeningLarge, OpeningDetail);
        }

        /// <summary>
        /// Where the yard's shape reaches: the yard and on east to the foot of the mine face (x = -3), where the cliff
        /// takes over; it fades out only on the west, north and south, so the rise meets the cliff instead of dipping.
        /// </summary>
        public static readonly Rect OpeningShapeRegion = new Rect(-44f, -14f, 41f, 28f);

        private static readonly Rect OpeningFadeRect = new Rect(-44f, -14f, 80f, 28f);

        public static float OpeningLarge(float x, float z)
        {
            var edge = GroundShape.EdgeFade(OpeningFadeRect, x, z, 5f);
            // Round 2: a firmer rise to the mine mouth and a broader roll, so the camp doesn't read as a flat floor.
            // Round 3: 1.2 m, not 1.4, keeps the corner where the rise meets the yard's south fade under 25 degrees.
            var rise = 1.2f * GroundShape.Step(-24f, -12f, x);
            var roll = (Mathf.PerlinNoise((x * 0.06f) + 2f, (z * 0.06f) + 13f) - 0.5f) * 0.7f;
            return (rise + roll) * edge;
        }

        public static float OpeningDetail(float x, float z)
        {
            var edge = GroundShape.EdgeFade(OpeningFadeRect, x, z, 5f);
            var track = CleanCoverage(new Rect(-44f, -3.5f, 33f, 5f), x, z, 1.5f);
            var bed = (-0.1f * track) + (0.2f * track * (1f - track));
            var hollow = -0.09f * PuddleHollow(x, z) * track;
            var bumps = Mathf.Clamp01((Mathf.PerlinNoise((x * 0.15f) + 4f, (z * 0.15f) + 9f) - 0.4f) * 1.6f) * 0.1f * (1f - track);
            return (bed + hollow + bumps) * edge;
        }

        /// <summary>The camp's worn ground for the paint: the track, and the trodden middle of the camp a little less.</summary>
        private static float OpeningTrack(float x, float z) =>
            Mathf.Max(CleanCoverage(new Rect(-44f, -3.5f, 33f, 5f), x, z, 1.5f), CleanCoverage(new Rect(-30f, -6f, 18f, 14f), x, z, 3f) * 0.8f);

        private static float OpeningWet(float x, float z) => PuddleHollow(x, z) * CleanCoverage(new Rect(-44f, -3.5f, 33f, 5f), x, z, 1.5f);

        private static void ShapeOpeningYard(Scene scene, HashSet<GameObject> template, GameObject env)
        {
            var shape = OpeningShape();
            var yard = env.transform.Find("Yard");
            var options = new GroundShaper.Options
            {
                Region = OpeningShapeRegion,
                PaintedGrounds = new[] { "Ground-Opening" },
                WalkParent = env,
                WalkName = "Ground Walk (yard)",
                WalkRects = new List<Rect> { OpeningYard },
                OldFloors = yard != null ? new List<GameObject> { yard.gameObject } : new List<GameObject>(),
                SkipRoots = template,
                Paint = (mesh, units) => PaintWear(mesh, units, OpeningShapeRegion, OpeningWet, OpeningTrack),
            };
            var report = GroundShaper.Apply(scene, shape, options);
            GroundShapeReports[SceneNames.Opening + " (yard)"] = report;
            Debug.Log("QB-1 opening yard:\n" + report);
        }

        // ---- The mine: rough rock floors ----

        /// <summary>
        /// A mine floor: the rock rises toward the walls (spoil and fallen stone pile at their feet), with shallow
        /// hollows where water stands and small lumps everywhere else. Never more than a hand or two: the tunnels
        /// stay easy to cross.
        /// </summary>
        /// <summary>How far from a mine wall its rise reaches (m).</summary>
        private const float WallReach = 2.4f;

        public static GroundShape MineShape(IList<Rect> rooms)
        {
            var list = rooms.ToList();
            bool Open(float x, float z)
            {
                // A plain loop: this runs millions of times while a mine is shaped.
                for (var i = 0; i < list.Count; i++)
                {
                    var r = list[i];
                    if (x >= r.xMin && x <= r.xMax && z >= r.yMin && z <= r.yMax)
                    {
                        return true;
                    }
                }

                return false;
            }

            float Wall(float x, float z)
            {
                // How far a point lies from the nearest wall (up to WallReach). Round 3: measured to the edge of all the
                // rooms together, by stepping out in 16 directions; round 2 took the deepest point inside any one room,
                // which raised a false ridge across every doorway where two rooms meet.
                if (!Open(x, z))
                {
                    return 0f;
                }

                var best = WallReach;
                for (var i = 0; i < 16; i++)
                {
                    var a = i * Mathf.PI / 8f;
                    var dx = Mathf.Cos(a);
                    var dz = Mathf.Sin(a);
                    for (var d = 0.25f; d < best; d += 0.25f)
                    {
                        if (Open(x + (dx * d), z + (dz * d)))
                        {
                            continue;
                        }

                        // Close in on the edge between the last open step and this one.
                        var lo = d - 0.25f;
                        var hi = d;
                        for (var k = 0; k < 5; k++)
                        {
                            var mid = (lo + hi) * 0.5f;
                            if (Open(x + (dx * mid), z + (dz * mid)))
                            {
                                lo = mid;
                            }
                            else
                            {
                                hi = mid;
                            }
                        }

                        best = Mathf.Min(best, (lo + hi) * 0.5f);
                        break;
                    }
                }

                return best;
            }

            // Round 2 (owner: relief not readable): the floor climbs higher toward the walls (large shape: props follow).
            float Large(float x, float z) => 0.45f * (1f - GroundShape.Step(0f, WallReach, Wall(x, z)));

            float Detail(float x, float z)
            {
                // Broken rock in heaps along the walls here and there (noise picks where). Round 3: in the detail, so the
                // heaps stay clear of props (a vignette's small pieces were buried when the heaps were in the large shape).
                var heaps = GroundShape.Step(0.5f, 0.72f, Mathf.PerlinNoise((x * 0.33f) + 17f, (z * 0.33f) + 4f));
                var heap = 0.18f * heaps * (1f - GroundShape.Step(0f, 1.6f, Wall(x, z)));

                // Hollows deep enough for the puddle decals' bowl test (3.5 cm), so lamp light catches wet floor.
                var hollow = -0.1f * PuddleHollow(x + 50f, z);
                var lumps = (Mathf.PerlinNoise((x * 0.5f) + 1f, (z * 0.5f) + 7f) - 0.5f) * 0.1f;
                return hollow + lumps + heap;
            }

            return new GroundShape(Large, Detail);
        }

        /// <summary>
        /// Shapes a set of mine rooms: one rough floor mesh (drawn with the floor's own material) and its collider in
        /// place of the flat floor boxes, and everything in the rooms moved onto it.
        /// </summary>
        private static void ShapeMine(Scene scene, HashSet<GameObject> template, GameObject env, IList<Rect> rooms, string floorPrefix, Material floor, string label)
        {
            var shape = MineShape(rooms);
            var floors = env.GetComponentsInChildren<Transform>(true).Where(t => Regex.IsMatch(t.name, "^" + Regex.Escape(floorPrefix) + @"\d+$")).Select(t => t.gameObject).ToList();
            var region = rooms[0];
            foreach (var r in rooms)
            {
                region = Rect.MinMaxRect(Mathf.Min(region.xMin, r.xMin), Mathf.Min(region.yMin, r.yMin), Mathf.Max(region.xMax, r.xMax), Mathf.Max(region.yMax, r.yMax));
            }

            var options = new GroundShaper.Options
            {
                Region = GroundShaper.Grow(region, 0.5f),
                WalkParent = env,
                WalkName = "Ground Walk (" + label + ")",
                WalkRects = rooms.ToList(),
                // Under the rock walls a little, so no seam shows at their feet.
                WalkTuck = 0.5f,
                WalkStep = 0.5f,
                WalkMaterial = floor,
                Pads = false,
                OldFloors = floors,
                SkipRoots = template,
            };
            var report = GroundShaper.Apply(scene, shape, options);
            GroundShapeReports[scene.name + " (" + label + ")"] = report;
            Debug.Log($"QB-1 {label} floor:\n" + report);
        }
    }
}
