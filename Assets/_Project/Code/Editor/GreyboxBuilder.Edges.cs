using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.World;
using Crpg.Unity.Movement;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Crpg.Editor
{
    /// <summary>
    /// QB-3 (the edges of the world): past the walkable ground every side of Silverdell and the Opening rises into
    /// something you plainly can't cross and that plainly goes on: thick forest (the Wealdheart, west), the Ironbacks'
    /// forested foothills (north) and crags (east), the vale's hedged fields and copses (south), and the gorges the
    /// Silverrun comes in and leaves by. One low-detail backdrop mesh per level (Crpg/Backdrop: per-vertex colour, sun
    /// and sky light, hazing into the area look's fog colour with distance), carrying on from the painted ground's rising
    /// rim; an edge mist (Crpg/EdgeMist) that thickens toward the border; and the camera's view limits, so the picture
    /// never runs past the backdrop at any zoom.
    /// Cost: Silverdell's backdrop is one draw (about 22k vertices, plus its depth pass), the mist one transparent draw.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        public const string EdgeArtFolder = "Assets/_Project/Art/Edges";
        public const string BackdropShaderName = "Crpg/Backdrop";
        public const string EdgeMistShaderName = "Crpg/EdgeMist";

        /// <summary>How far the backdrop reaches past the walkable edge (m). The camera's far clip is 200 m.</summary>
        public const float BackdropReach = 190f;

        /// <summary>
        /// Where the old P-4 dark plane goes in a scene with a QB-3 backdrop: well under the lowest ground (the river bed
        /// is about 2 m down). At its old -0.35 m it was an opaque sheet over the whole valley that hid everything below
        /// it, the Silverrun and the race at about -1 m included, so they showed as flat dark ground.
        /// </summary>
        public const float UnderMapY = -8f;

        /// <summary>Where the forest's first crowns stand past the walkable edge (m): just beyond the edge brush.</summary>
        public const float ForestStarts = 3.5f;

        /// <summary>What a level's land does on each side past its edge (heights in m, forest 0..1).</summary>
        public sealed class EdgeLand
        {
            public string Name;
            public Rect Play;

            /// <summary>The painted ground's margin (how far its own rising rim runs past the edge).</summary>
            public float Margin;

            /// <summary>The land's height without any gorge (what the painted ground is lifted by).</summary>
            public Func<float, float, float> Lift;

            /// <summary>How much of a river gorge a point is in (the hills are held back from it).</summary>
            public Func<float, float, float> Gorge = (x, z) => 0f;

            /// <summary>Lanes kept clear of trees (a track leaving the map).</summary>
            public Func<float, float, bool> Lane = (x, z) => false;

            public float MaxX = float.MaxValue;

            public float NorthHills, EastHills, SouthHills, WestHills;
            public float NorthForest, EastForest, SouthForest, WestForest;

            /// <summary>The south is farmed: hedges and copses instead of a forest blanket.</summary>
            public bool SouthFarmed;

            /// <summary>The east climbs in crags (stepped cliffs).</summary>
            public bool EastCrags;
        }

        /// <summary>Silverdell's sides, from docs/world/dell-valley.md: the Ironbacks north and east, the Wealdheart west, the vale south.</summary>
        public static EdgeLand SilverdellEdgeLand() => new EdgeLand
        {
            Name = "Silverdell",
            Play = ValleyBounds,
            Margin = 30f,
            Lift = (x, z) => ValleyLift(x, z) + GorgeCut(x, z),
            Gorge = GorgeMask,
            NorthHills = 48f, EastHills = 85f, SouthHills = 10f, WestHills = 26f,
            NorthForest = 0.85f, EastForest = 0.3f, SouthForest = 0.5f, WestForest = 1f,
            SouthFarmed = true,
            EastCrags = true,
        };

        /// <summary>The Opening's camp under the Ironbacks: forest west (the track leaves through it), foothills north and south.</summary>
        public static EdgeLand OpeningEdgeLand() => new EdgeLand
        {
            Name = "Opening",
            Play = new Rect(-44f, -14f, 34f, 28f),
            Margin = 26f,
            Lift = (x, z) => Mathf.Max(0f, MineFaceLiftForEdges(x, z)),
            Lane = (x, z) => x < -44f && Mathf.Abs(z) < 3.5f,
            MaxX = -3.5f, // east of it the painted ground dives away above the mine's tunnels
            NorthHills = 50f, EastHills = 70f, SouthHills = 28f, WestHills = 20f,
            NorthForest = 0.75f, EastForest = 0.3f, SouthForest = 0.7f, WestForest = 1f,
            EastCrags = true,
        };

        private static float MineFaceLiftForEdges(float x, float z) => MineFaceLift(Mathf.Min(x, -3.5f), z);

        /// <summary>QB-3 for Silverdell: the backdrop, the edge mist and the camera's view limits. Called from BuildDellValley.</summary>
        private static void SilverdellWorldEdges(GameObject env)
        {
            var land = SilverdellEdgeLand();
            var root = new GameObject("Backdrop (QB-3)");
            root.transform.SetParent(env.transform, false);
            Backdrop(root, land);
            EdgeMist(root, land);
            SinkOldBackdrop(env.scene);

            var rig = UnityEngine.Object.FindAnyObjectByType<IsometricCameraRig>();
            if (rig != null)
            {
                var (xMin, xMax, zMin, zMax) = WorldEdge.ViewLimits(land.Play.xMin, land.Play.xMax, land.Play.yMin, land.Play.yMax, BackdropReach);
                var data = new SerializedObject(rig);
                data.FindProperty("viewLimits").rectValue = Rect.MinMaxRect(xMin, zMin, xMax, zMax);
                data.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>QB-3 for the Opening: the backdrop and the edge mist round the camp. Called from BuildOpening.</summary>
        private static void OpeningWorldEdges(GameObject env)
        {
            var land = OpeningEdgeLand();
            var root = new GameObject("Backdrop (QB-3)");
            root.transform.SetParent(env.transform, false);
            Backdrop(root, land);
            EdgeMist(root, land);
        }

        /// <summary>
        /// Moves the P-4 dark plane (made by SetLighting before the level) down to <see cref="UnderMapY"/>: the QB-3
        /// backdrop now covers the void past the edge, and the plane must never sit over any part of the map.
        /// </summary>
        private static void SinkOldBackdrop(UnityEngine.SceneManagement.Scene scene)
        {
            foreach (var plane in scene.GetRootGameObjects().Where(g => g.name == "Backdrop"))
            {
                var at = plane.transform.position;
                plane.transform.position = new Vector3(at.x, Mathf.Min(at.y, UnderMapY), at.z);
            }
        }

        // ---- The land past the edge ----

        /// <summary>How far past the walkable edge a point lies (the painted ground's own measure: the larger axis).</summary>
        public static float PastEdge(Rect play, float x, float z) => Mathf.Max(Mathf.Max(play.xMin - x, x - play.xMax), Mathf.Max(play.yMin - z, z - play.yMax), 0f);

        /// <summary>
        /// The backdrop's height at (x, z) and what grows there. Under the painted ground's rim (inside its margin) the
        /// bare land sits a little under it and only the forest's crowns come through; past the rim the rise carries on,
        /// flattening, and each side's hills, crags or fields climb out of it.
        /// </summary>
        public static float BackdropHeight(EdgeLand land, float x, float z, out float forest, out Color color)
        {
            var o = PastEdge(land.Play, x, z);
            var noise = Mathf.PerlinNoise(x * 0.05f, z * 0.05f);
            var swell = 0.6f + (0.8f * noise);
            // Past the rim the painted ground's swell fades out (it only has to match at the seam), and the rise carries
            // on at the rim's own slope, easing off over 60 m or so.
            var farSwell = Mathf.Lerp(swell, 1f, Mathf.SmoothStep(0f, 1f, (o - land.Margin) / 60f));
            var rimSlope = 1.5f * Mathf.Sqrt(land.Margin) * 0.12f * farSwell;
            var band = o <= land.Margin
                ? Mathf.Pow(o, 1.5f) * 0.12f * swell
                : (Mathf.Pow(land.Margin, 1.5f) * 0.12f * farSwell) + (rimSlope * 60f * (1f - Mathf.Exp(-(o - land.Margin) / 60f)));

            // Which sides a point is past (corners share).
            var w = Mathf.Max(land.Play.xMin - x, 0f);
            var e = Mathf.Max(x - land.Play.xMax, 0f);
            var s = Mathf.Max(land.Play.yMin - z, 0f);
            var n = Mathf.Max(z - land.Play.yMax, 0f);
            var sum = Mathf.Max(w + e + s + n, 0.0001f);
            w /= sum;
            e /= sum;
            s /= sum;
            n /= sum;

            // The far land: ridged hills climbing away from the rim.
            var far = Mathf.SmoothStep(0f, 1f, (o - (land.Margin * 0.6f)) / 150f);
            var ridge = Ridged(x, z);
            var hills = ((n * land.NorthHills) + (e * land.EastHills) + (s * land.SouthHills) + (w * land.WestHills)) * ridge * far;
            if (land.EastCrags && e > 0.01f)
            {
                // Crags: the rise broken into steps, so it reads as cliff bands from the camera.
                var stepped = Mathf.Floor(hills / 7f) * 7f;
                hills = Mathf.Lerp(hills, (hills * 0.35f) + (stepped * 0.65f), e);
            }

            var gorge = land.Gorge(x, z);

            // The forest: a blanket of crowns from just past the edge, thinning up the slopes, never in a gorge or a lane.
            var clearing = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.22f, 0.36f, Mathf.PerlinNoise((x * 0.021f) + 40f, (z * 0.021f) + 7f)));
            forest = ((n * land.NorthForest) + (e * land.EastForest) + (w * land.WestForest) + (land.SouthFarmed ? 0f : s * land.SouthForest)) * clearing;
            if (land.SouthFarmed && s > 0.01f)
            {
                // The vale: hedgerows round the fields and copses here and there.
                var hedge = Mathf.Max(Line(x, 37f, 0.9f), Line(z + (6f * Mathf.PerlinNoise(x * 0.02f, 3f)), 29f, 0.9f));
                var copse = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 0.68f, Mathf.PerlinNoise((x * 0.04f) + 9f, (z * 0.04f) + 2f)));
                forest = Mathf.Lerp(forest, Mathf.Max(hedge * 0.75f, copse) * land.SouthForest * 1.6f, s);
            }

            // Round 3: the wood starts on a ragged line and its crowns climb over a few metres (run C's started on a
            // straight line in a 9 m wall, which read as a flat slab seen from the camera beside it).
            var starts = ForestStarts - 1f + (3f * Mathf.PerlinNoise((z * 0.08f) + 3f, (x * 0.08f) + 11f));
            forest *= Mathf.SmoothStep(0f, 1f, (o - starts) / 6f);
            forest *= 1f - Mathf.SmoothStep(0f, 1f, (hills - 28f) / 18f); // the treeline
            forest *= 1f - gorge;
            if (land.Lane(x, z))
            {
                forest = 0f;
            }

            forest = Mathf.Clamp01(forest);
            // QB-13: the crowns' height and their colour come from the same share, so wherever the land rises into
            // crowns it is painted and shaded as canopy. Round 3 raised the crowns from forest 0.15 while the colour
            // waited for 0.25 to 0.55: a bare, heath-coloured shelf 2 to 5 m high stood along the west edge, which the
            // camera there saw close up as a flat pale slab.
            var canopy = CanopyShare(forest);
            var crowns = canopy > 0f ? (4.2f + (3f * Mathf.PerlinNoise(x * 0.23f, z * 0.23f))) * canopy : 0f;

            // Under the painted rim, the bare land keeps below the painted ground.
            var under = o <= land.Margin ? -0.3f : -0.3f * (1f - Mathf.Clamp01((o - land.Margin) / 4f));
            var height = land.Lift(x, z) + ((band + hills) * (1f - gorge)) + crowns + under;

            color = BackdropColor(x, z, o, hills, gorge, forest, s * (land.SouthFarmed ? 1f : 0f), w);
            return height;
        }

        private static float Ridged(float x, float z)
        {
            var total = 0f;
            var amplitude = 0.6f;
            var frequency = 0.012f;
            for (var i = 0; i < 3; i++)
            {
                var v = 1f - Mathf.Abs((2f * Mathf.PerlinNoise((x * frequency) + (i * 17f), (z * frequency) + (i * 31f))) - 1f);
                total += v * v * amplitude;
                amplitude *= 0.45f;
                frequency *= 2.3f;
            }

            return total;
        }

        /// <summary>1 on lines every <paramref name="every"/> metres, fading over <paramref name="width"/> (hedgerows).</summary>
        private static float Line(float v, float every, float width)
        {
            var d = Mathf.Abs((((v / every) % 1f) + 1f) % 1f - 0.5f) * every;
            return 1f - Mathf.SmoothStep(0f, 1f, d / width);
        }

        /// <summary>The backdrop's colours: muted autumn crowns, heath and scrub, grey rock up high, fields and hedges in the vale.</summary>
        private static Color BackdropColor(float x, float z, float o, float hills, float gorge, float forest, float vale, float west)
        {
            var n1 = Mathf.PerlinNoise((x * 0.07f) + 5f, (z * 0.07f) + 2f);
            var n2 = Mathf.PerlinNoise((x * 0.19f) + 13f, (z * 0.19f) + 8f);
            var heath = Color.Lerp(new Color(0.29f, 0.3f, 0.19f), new Color(0.36f, 0.3f, 0.21f), n1);
            var rock = Color.Lerp(new Color(0.38f, 0.37f, 0.35f), new Color(0.48f, 0.48f, 0.49f), n2);
            var ground = Color.Lerp(heath, rock, Mathf.SmoothStep(0f, 1f, (hills - 18f) / 25f));
            // QB-13: under the painted rim (the first 30 m) the bare land matches the painted grass's darker tone, so at the
            // wood's foot it never shows as a pale band.
            ground = Color.Lerp(new Color(0.2f, 0.22f, 0.12f), ground, Mathf.SmoothStep(0f, 1f, (o - 20f) / 15f));

            // Fields in the vale: stubble, pasture and ploughland in a patchwork.
            if (vale > 0.01f)
            {
                var patch = Mathf.PerlinNoise(Mathf.Floor(x / 37f) * 3.1f, Mathf.Floor(z / 29f) * 2.7f);
                var field = patch < 0.4f ? new Color(0.5f, 0.45f, 0.28f) : patch < 0.7f ? new Color(0.34f, 0.37f, 0.21f) : new Color(0.34f, 0.27f, 0.19f);
                ground = Color.Lerp(ground, field, vale * Mathf.SmoothStep(0f, 1f, (o - 8f) / 6f));
            }

            ground = Color.Lerp(ground, new Color(0.24f, 0.24f, 0.23f), gorge); // the gorge's wet rock

            // Crowns: the Wealdheart darker and older; elsewhere oak, beech and birch turning, muted.
            var evergreen = new Color(0.13f, 0.17f, 0.12f);
            var olive = new Color(0.27f, 0.29f, 0.15f);
            var bronze = new Color(0.4f, 0.31f, 0.15f);
            var rust = new Color(0.43f, 0.22f, 0.12f);
            var turn = Mathf.PerlinNoise((x * 0.09f) + 31f, (z * 0.09f) + 17f);
            var crown = turn < 0.4f ? Color.Lerp(olive, bronze, turn / 0.4f) : Color.Lerp(bronze, rust, (turn - 0.4f) / 0.6f);
            crown = Color.Lerp(crown, evergreen, Mathf.Clamp01((0.35f * west) + (n2 < 0.35f ? 0.45f : 0f)));
            var canopy = CanopyShare(forest);
            var color = Color.Lerp(ground, crown, canopy);
            color.a = canopy; // the shader's crown breakup and bulge follow the same share
            return color;
        }

        /// <summary>How much of the backdrop at a point is canopy (0..1) for its forest share: crowns' height, colour and shading.</summary>
        public static float CanopyShare(float forest) => Mathf.SmoothStep(0f, 1f, (forest - 0.15f) / 0.6f);

        /// <summary>How far past the edge the backdrop's grid is fine (1 m), where the wood first rises.</summary>
        public const float BackdropFineBand = 20f;

        /// <summary>
        /// The grid's lines along one axis: 1 m apart from just inside each edge to <see cref="BackdropFineBand"/> past it,
        /// 2.5 m apart out to 80 m, 8 m apart beyond. QB-13: on the 2.5 m grid the wood's first rise (from under the
        /// painted ground to 8 m of crowns) was one flat face between two lines, and its lower part took the bare
        /// land's pale colour: the camera at the west edge saw a flat beige slab with a straight edge.
        /// </summary>
        public static List<float> BackdropLines(float min, float max)
        {
            var lines = new List<float>();
            for (var v = min - BackdropReach; v < min - 80f; v += 8f)
            {
                lines.Add(v);
            }

            for (var v = min - 80f; v < min - BackdropFineBand - 0.01f; v += 2.5f)
            {
                lines.Add(v);
            }

            for (var v = min - BackdropFineBand; v < min + 2f; v += 1f)
            {
                lines.Add(v);
            }

            for (var v = min + 2f; v < max - 2f; v += 2.5f)
            {
                lines.Add(v);
            }

            for (var v = max - 2f; v < max + BackdropFineBand; v += 1f)
            {
                lines.Add(v);
            }

            for (var v = max + BackdropFineBand; v < max + 80f; v += 2.5f)
            {
                lines.Add(v);
            }

            for (var v = max + 80f; v <= max + BackdropReach + 0.01f; v += 8f)
            {
                lines.Add(v);
            }

            return lines;
        }

        /// <summary>The backdrop mesh: a grid round the level from just past the edge out to <see cref="BackdropReach"/>.</summary>
        private static GameObject Backdrop(GameObject parent, EdgeLand land)
        {
            var xs = BackdropLines(land.Play.xMin, land.Play.xMax);
            var zs = BackdropLines(land.Play.yMin, land.Play.yMax);
            var index = new int[xs.Count * zs.Count];
            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            for (var iz = 0; iz < zs.Count; iz++)
            {
                for (var ix = 0; ix < xs.Count; ix++)
                {
                    var x = xs[ix];
                    var z = zs[iz];
                    index[(iz * xs.Count) + ix] = -1;
                    if (x > land.MaxX + 2.5f || PastEdge(land.Play, x, z) < ForestStarts - 3f)
                    {
                        continue;
                    }

                    index[(iz * xs.Count) + ix] = vertices.Count;
                    vertices.Add(new Vector3(x, BackdropHeight(land, x, z, out _, out var color), z));
                    colors.Add(color);
                }
            }

            var triangles = new List<int>();
            for (var iz = 0; iz < zs.Count - 1; iz++)
            {
                for (var ix = 0; ix < xs.Count - 1; ix++)
                {
                    var a = index[(iz * xs.Count) + ix];
                    var b = index[(iz * xs.Count) + ix + 1];
                    var c = index[((iz + 1) * xs.Count) + ix];
                    var d = index[((iz + 1) * xs.Count) + ix + 1];
                    if (a < 0 || b < 0 || c < 0 || d < 0)
                    {
                        continue;
                    }

                    triangles.AddRange(new[] { a, c, b, b, c, d });
                }
            }

            var mesh = MeshAsset("Backdrop-" + land.Name);
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);

            var go = new GameObject("Backdrop-" + land.Name);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = EdgeMaterial("Backdrop", BackdropShaderName);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        /// <summary>
        /// The edge mist: two sheets draped over the land round the edge (1.6 m and 5 m up), as thick as
        /// <see cref="WorldEdge.MistDensity"/> says: none over the playable ground, thickest out over the backdrop.
        /// One mesh, one transparent draw.
        /// </summary>
        private static GameObject EdgeMist(GameObject parent, EdgeLand land)
        {
            const float step = 4f;
            const float reach = 110f;
            var area = new Rect(land.Play.xMin - reach, land.Play.yMin - reach, land.Play.width + (2f * reach), land.Play.height + (2f * reach));
            var xCount = Mathf.CeilToInt(area.width / step) + 1;
            var zCount = Mathf.CeilToInt(area.height / step) + 1;
            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            foreach (var (lift, share) in new[] { (1.6f, 1f), (5f, 0.55f) })
            {
                var index = new int[xCount * zCount];
                for (var iz = 0; iz < zCount; iz++)
                {
                    for (var ix = 0; ix < xCount; ix++)
                    {
                        var x = area.xMin + (ix * step);
                        var z = area.yMin + (iz * step);
                        var o = PastEdge(land.Play, x, z);
                        var inside = Mathf.Min(Mathf.Min(x - land.Play.xMin, land.Play.xMax - x), Mathf.Min(z - land.Play.yMin, land.Play.yMax - z));
                        var signed = o > 0f ? o : -inside;
                        index[(iz * xCount) + ix] = -1;
                        if (signed < WorldEdge.MistStart - step || x > land.MaxX + step)
                        {
                            continue;
                        }

                        var ground = signed > 0f ? BackdropHeight(land, x, z, out _, out _) : land.Lift(x, z);
                        index[(iz * xCount) + ix] = vertices.Count;
                        vertices.Add(new Vector3(x, ground + lift, z));
                        colors.Add(new Color(1f, 1f, 1f, WorldEdge.MistDensity(signed) * share));
                    }
                }

                for (var iz = 0; iz < zCount - 1; iz++)
                {
                    for (var ix = 0; ix < xCount - 1; ix++)
                    {
                        var a = index[(iz * xCount) + ix];
                        var b = index[(iz * xCount) + ix + 1];
                        var c = index[((iz + 1) * xCount) + ix];
                        var d = index[((iz + 1) * xCount) + ix + 1];
                        if (a >= 0 && b >= 0 && c >= 0 && d >= 0)
                        {
                            triangles.AddRange(new[] { a, c, b, b, c, d });
                        }
                    }
                }
            }

            var mesh = MeshAsset("Backdrop Mist-" + land.Name);
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.SetNormals(new List<Vector3>(System.Linq.Enumerable.Repeat(Vector3.up, vertices.Count)));
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);

            var go = new GameObject("Backdrop Mist-" + land.Name);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = EdgeMaterial("Edge Mist", EdgeMistShaderName);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        private static Material EdgeMaterial(string name, string shaderName)
        {
            KitLibrary.EnsureFolder(EdgeArtFolder);
            var path = $"{EdgeArtFolder}/{name}.mat";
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
                Debug.LogWarning($"QB-3: shader {shaderName} not found; {name} drawn plain.");
            }

            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
