using System.IO;
using System.Linq;
using Crpg.Editor;
using Crpg.Game.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Crpg.Tests.EditMode.World
{
    /// <summary>
    /// QB-2 (water) and QB-3 (the edges of the world): the rules the river, the ponds, wet surfaces, the backdrop, the
    /// edge mist and the camera's view limits follow, checked on plain numbers and on the builders' layout (no scene).
    /// </summary>
    public class WaterAndEdgesTests
    {
        // ---- The river's shape ----

        [Test]
        public void TheRiversBed_IsDeepestInTheMiddle_AndMeetsTheLandAtItsReach()
        {
            var river = RiverProfile.Silverrun;
            Assert.That(river.Depth(0f), Is.EqualTo(river.WaterBelowBank + river.MiddleDepth).Within(0.001f), "a metre of water over the middle");
            var last = float.MaxValue;
            for (var d = 0f; d <= river.Reach + 1f; d += 0.1f)
            {
                Assert.That(river.Depth(d), Is.LessThanOrEqualTo(last + 0.0001f), $"the cut never deepens going out from the middle ({d:0.0} m)");
                last = river.Depth(d);
            }

            Assert.That(river.Depth(river.HalfWidth), Is.GreaterThan(river.WaterBelowBank), "the water still covers the bed at its edge");
            Assert.That(river.Depth(river.HalfWidth + river.FaceWidth), Is.LessThan(river.WaterBelowBank - 0.4f), "the bank face climbs well out of the water");
            Assert.AreEqual(0f, river.Depth(river.Reach + 0.01f), "past the verge the land is untouched");
        }

        [Test]
        public void TheBankFace_IsSteep_ButNotACliff()
        {
            Assert.That(RiverProfile.Silverrun.SteepestSlope(), Is.InRange(0.6f, 1.2f), "a bank you can see, not a wall");
            Assert.That(RiverProfile.Brook.SteepestSlope(), Is.LessThan(1.2f));
            Assert.AreEqual(1f, RiverProfile.Silverrun.Bank(RiverProfile.Silverrun.HalfWidth + 0.5f), "the face is all bank");
            Assert.AreEqual(0f, RiverProfile.Silverrun.Bank(0f), "the bed isn't");
        }

        [Test]
        public void TheSilverrun_IsCutBelowItsBanks_AlongItsWholeLength()
        {
            foreach (var at in GreyboxBuilder.RiverStoneAnchors)
            {
                var water = GreyboxBuilder.SilverrunWaterLevel(at);
                Assert.That(GreyboxBuilder.DellGroundHeight(at), Is.LessThan(water - 0.3f), $"the bed at {at} is under the water");
            }

            // Beside the footbridge, the banks stand well above the water.
            var bridge = GreyboxBuilder.DellFootbridgePosition;
            var bank = bridge + new Vector2(RiverProfile.Silverrun.Reach + 0.5f, 0f);
            Assert.That(GreyboxBuilder.DellGroundHeight(bank) - GreyboxBuilder.SilverrunWaterLevel(bridge), Is.InRange(0.8f, 1.6f), "a bank a metre above the water");
        }

        [Test]
        public void TheSilverrun_RunsLevel_WithNoTiltedSheetOfWater()
        {
            // Run B: the river climbed the mine hill and its surface stood up as a 10 m tilted sheet by the tailings.
            var course = GreyboxBuilder.SilverrunCourse;
            var last = float.NaN;
            for (var i = 1; i < course.Length - 2; i++)
            {
                for (var s = 0f; s < 1f; s += 0.1f)
                {
                    var at = Vector2.Lerp(course[i], course[i + 1], s);
                    var level = GreyboxBuilder.SilverrunWaterLevel(at);
                    if (!float.IsNaN(last))
                    {
                        Assert.That(last - level, Is.LessThan(0.35f), $"the water drops steeply at {at}");
                    }

                    last = level;
                }
            }
        }

        [Test]
        public void SpotsByTheRiver_StandOnTheBankTop_NotOnItsFace()
        {
            // Run B: the Deep Pool's fishing spot was left on the new bank's steep face, out of reach.
            var json = JObject.Parse(File.ReadAllText("Assets/_Project/Data/Activities/activities.silverdell.json"));
            foreach (var spot in json.Descendants().OfType<JObject>().Where(o => o["x"] != null && o["z"] != null && o["id"] != null))
            {
                var at = new Vector2((float)spot["x"], (float)spot["z"]);
                var d = GreyboxBuilder.DistanceToSilverrun(at);
                if (d < 8f)
                {
                    Assert.That(d, Is.GreaterThanOrEqualTo(RiverProfile.Silverrun.Reach), $"{spot["id"]} stands on the river's bank face or in the water");
                }
            }
        }

        // ---- What the water looks like ----

        [Test]
        public void TheSilverrun_RunsClearAboveTheMine_AndGreyBelow_WithALineWhileItMixes()
        {
            Assert.AreEqual(0f, WaterLook.Silt(-5f, 0f), "above the seep: clear");
            Assert.AreEqual(0f, WaterLook.Silt(-5f, 1f));
            Assert.AreEqual(1f, WaterLook.Silt(WaterLook.GreyMixLength + 1f, 0f), "a mix length below: grey bank to bank");
            Assert.AreEqual(1f, WaterLook.Silt(WaterLook.GreyMixLength + 1f, 1f));
            var halfway = WaterLook.GreyMixLength * 0.4f;
            Assert.AreEqual(1f, WaterLook.Silt(halfway, 0.05f), "while it mixes, grey on the seep's bank...");
            Assert.AreEqual(0f, WaterLook.Silt(halfway, 0.95f), "...and still clear on the far bank: a line down the river");
        }

        [Test]
        public void TheClearspring_HoldsAClearTongue_AlongItsOwnBank_ThenTheGreyTakesIt()
        {
            Assert.AreEqual(1f, WaterLook.ClearTongue(0f), "whole at the mouth");
            Assert.AreEqual(0f, WaterLook.ClearTongue(-1f), "none above the mouth");
            Assert.AreEqual(0f, WaterLook.ClearTongue(WaterLook.ClearTongueLength), "gone a tongue length on");
            Assert.Greater(WaterLook.ClearTongue(5f), WaterLook.ClearTongue(15f), "fading as it goes");
            Assert.Less(WaterLook.SiltWithTongue(1f, 1f, 0.1f), 0.3f, "clean water on the tongue's side of the line");
            Assert.AreEqual(1f, WaterLook.SiltWithTongue(1f, 1f, 0.9f), "grey beyond the line");

            // The mouth is downstream of the grey (the tongue shows against grey water).
            Assert.Less(GreyboxBuilder.ClearspringMouth.x, 62f, "the Clearspring comes in below the mine");
        }

        [Test]
        public void Flow_Foam_AndCrust_FollowTheKindOfWater()
        {
            Assert.Greater(WaterLook.Flow(WaterKind.Race, 0f), WaterLook.Flow(WaterKind.River, 0f), "the race runs quicker than the river");
            Assert.Greater(WaterLook.Flow(WaterKind.Brook, 0f), WaterLook.Flow(WaterKind.River, 0f), "the brook runs quicker than the river");
            Assert.Greater(WaterLook.Flow(WaterKind.River, 1f), WaterLook.Flow(WaterKind.River, 0f), "a riffle speeds it");
            Assert.AreEqual(0f, WaterLook.Flow(WaterKind.Pond, 1f), "ponds don't move");
            Assert.AreEqual(0f, WaterLook.Foam(0f, 1f, 1f), "still water never foams");
            Assert.Greater(WaterLook.Foam(0.8f, 1f, 0f), WaterLook.Foam(0.3f, 1f, 0f), "quicker water foams more at a stone");
            Assert.AreEqual(0f, WaterLook.Crust(WaterKind.River, 0f), "clean water carries no crust");
            Assert.Greater(WaterLook.Crust(WaterKind.Race, 1f), WaterLook.Crust(WaterKind.River, 1f), "the race's crust is thicker than the river's");
        }

        // ---- Wet surfaces ----

        [Test]
        public void Rain_WetsTopsMoreThanWalls_AndNothingIndoors()
        {
            Assert.AreEqual(0f, WetSurfaces.Shown(1f, true), "indoors nothing is wet");
            Assert.AreEqual(0.7f, WetSurfaces.Shown(0.7f, false), 0.0001f);
            Assert.Greater(WetSurfaces.Exposure(1f, 1f), WetSurfaces.Exposure(1f, 0f), "tops catch more than walls");
            Assert.AreEqual(0f, WetSurfaces.Exposure(1f, -1f), "undersides stay dry");
            Assert.AreEqual(0f, WetSurfaces.Exposure(0f, 1f), "dry weather, dry ground");
            Assert.AreEqual(1f - WetSurfaces.SoakDarken, WetSurfaces.Darken(1f, 1f), 0.0001f, "soaked mud darkens");
            Assert.Greater(WetSurfaces.Darken(1f, 0.2f), WetSurfaces.Darken(1f, 1f), "stone darkens less than mud");
            Assert.Greater(WetSurfaces.Smoothness(0.1f, 1f, 1f), 0.5f, "wet surfaces shine");
            Assert.AreEqual(0.1f, WetSurfaces.Smoothness(0.1f, 0f, 1f), 0.0001f, "dry ones don't");
            Assert.AreEqual(0f, WetSurfaces.Puddle(0f, 1f), "no puddles when dry");
            Assert.Greater(WetSurfaces.Puddle(1f, 1f), 0.9f, "full puddles in the hollows after rain");
        }

        // ---- The tailings ponds ----

        [Test]
        public void TheTailingsSpot_LooksAtGroundNearTheCamerasHeight()
        {
            // The rig keeps its point at y = 0: the ground the tailings spot looks at must be near it, or the camera is
            // effectively zoomed into (or under) the hill. QB-0's spot: (70, 49).
            var ground = GreyboxBuilder.DellGroundHeight(new Vector2(70f, 49f));
            Assert.That(ground, Is.InRange(-1f, 1.5f), "the tailings yard is a low terrace by the river");
            for (var i = 0; i < GreyboxBuilder.TailingsPondCount; i++)
            {
                Assert.That(GreyboxBuilder.TailingsSurface(i), Is.InRange(0f, 1.5f), $"pond {i + 1} lies low");
            }
        }

        [Test]
        public void TheTailingsPonds_AreDugIn_WithBanksAboveTheirWater()
        {
            for (var i = 0; i < GreyboxBuilder.TailingsPondCount; i++)
            {
                var pond = GreyboxBuilder.TailingsPondAreas[i];
                var surface = GreyboxBuilder.TailingsSurface(i);
                Assert.That(GreyboxBuilder.PondEdge(i, pond.center.x, pond.center.y), Is.LessThan(-1f), "the middle is water");
                Assert.That(GreyboxBuilder.DellGroundHeight(pond.center), Is.LessThan(surface - 0.4f), "the middle is deep enough to be grey, not see-through");

                // A metre and a half out from the shore all round (between the ponds too), the bank stands above the still water.
                foreach (var side in new[] { new Vector2(pond.xMin - 1.5f, pond.center.y), new Vector2(pond.xMax + 1.5f, pond.center.y), new Vector2(pond.center.x, pond.yMin - 1.5f), new Vector2(pond.center.x, pond.yMax + 1.5f) })
                {
                    Assert.That(GreyboxBuilder.DellGroundHeight(side), Is.GreaterThan(surface + 0.05f), $"pond {i + 1}'s bank at {side} is above its water");
                }
            }
        }

        [Test]
        public void NoBirdsOrBeasts_LiveAtTheTailingsPonds()
        {
            var json = JObject.Parse(File.ReadAllText("Assets/_Project/Data/Animals/animals.silverdell.json"));
            foreach (var group in (JArray)json["groups"])
            {
                var at = new Vector2((float)group["at"][0], (float)group["at"][1]);
                foreach (var pond in GreyboxBuilder.TailingsPondAreas)
                {
                    var dx = Mathf.Max(pond.xMin - at.x, at.x - pond.xMax, 0f);
                    var dz = Mathf.Max(pond.yMin - at.y, at.y - pond.yMax, 0f);
                    Assert.That(Mathf.Sqrt((dx * dx) + (dz * dz)), Is.GreaterThan(12f), $"{group["id"]} lives at the tailings ponds");
                }
            }
        }

        [Test]
        public void TheSluiceGate_StandsAtTheRacesHead()
        {
            var race = GreyboxBuilder.MillRaceLine;
            Assert.That(Vector2.Distance(GreyboxBuilder.SluiceGateAt, race[0]), Is.InRange(1.5f, 4f), "just off the stream");
            Assert.That(GreyboxBuilder.DistanceToMillRace(GreyboxBuilder.SluiceGateAt), Is.LessThan(0.3f), "across the race itself");
            Assert.That(GreyboxBuilder.DistanceToSilverrun(GreyboxBuilder.SluiceGateAt), Is.GreaterThan(RiverProfile.Silverrun.HalfWidth - 0.6f), "not out in the river");
        }

        // ---- The edges of the world ----

        [Test]
        public void EverySideOfSilverdell_RisesPastItsEdge()
        {
            var land = GreyboxBuilder.SilverdellEdgeLand();
            var play = land.Play;
            foreach (var (name, outward, at) in new[]
            {
                ("north", Vector2.up, new Vector2(play.center.x, play.yMax)),
                ("east", Vector2.right, new Vector2(play.xMax, play.center.y)),
                ("south", Vector2.down, new Vector2(play.center.x, play.yMin)),
                ("west", Vector2.left, new Vector2(play.xMin, play.center.y)),
            })
            {
                float Height(float o)
                {
                    var p = at + (outward * o);
                    return GreyboxBuilder.BackdropHeight(land, p.x, p.y, out _, out _);
                }

                Assert.Greater(Height(60f), Height(10f) + 8f, $"the {name} rises away from the edge");
                Assert.Greater(Height(150f), Height(60f), $"the {name} keeps rising, out to the backdrop's far side");
            }
        }

        [Test]
        public void TheWest_IsThickForestFromJustPastTheEdge_AndTheRiverLeavesByAGorge()
        {
            var land = GreyboxBuilder.SilverdellEdgeLand();
            var forested = 0;
            for (var z = -80f; z < 60f; z += 10f)
            {
                GreyboxBuilder.BackdropHeight(land, land.Play.xMin - 10f, z, out var forest, out _);
                forested += forest > 0.5f ? 1 : 0;
            }

            Assert.That(forested, Is.GreaterThanOrEqualTo(10), "the Wealdheart stands thick past the west edge (a clearing or two)");

            // The Silverrun runs on south past the map's edge in a gorge: low between high sides.
            var course = GreyboxBuilder.SilverrunCourse;
            var end = course[course.Length - 1];
            var before = course[course.Length - 2];
            var p = Vector2.Lerp(before, end, 0.5f);
            var across = Vector2.Perpendicular((end - before).normalized);
            Assert.That(GreyboxBuilder.GorgeMask(p.x, p.y), Is.EqualTo(1f).Within(0.01f), "the river's run-on is a gorge");
            var floor = GreyboxBuilder.BackdropHeight(land, p.x, p.y, out var gorgeForest, out _);
            var side = GreyboxBuilder.BackdropHeight(land, p.x + (across.x * 16f), p.y + (across.y * 16f), out _, out _);
            Assert.Greater(side - floor, 8f, "the gorge's sides stand high over the river");
            Assert.AreEqual(0f, gorgeForest, "no trees in the gorge's floor");
        }

        [Test]
        public void TheEdgeMist_ThickensTowardTheBorder()
        {
            Assert.AreEqual(0f, WorldEdge.MistDensity(-20f), "none over the playable ground");
            Assert.AreEqual(0f, WorldEdge.MistDensity(WorldEdge.MistStart));
            Assert.AreEqual(1f, WorldEdge.MistDensity(WorldEdge.MistFull + 10f), "thickest out in the backdrop");
            var last = 0f;
            for (var o = WorldEdge.MistStart; o < WorldEdge.MistFull; o += 2f)
            {
                Assert.That(WorldEdge.MistDensity(o), Is.GreaterThanOrEqualTo(last));
                last = WorldEdge.MistDensity(o);
            }
        }

        // ---- The camera ----

        [Test]
        public void TheViewFootprint_IsWiderAndFurtherAtTheTop_AndGrowsWithZoom()
        {
            var near = ViewFootprint.Of(50f, 0f, 20f, 40f, 16f / 9f, 200f);
            Assert.AreEqual(-near.MinX, near.MaxX, 0.01f, "looking north, the picture is even left and right");
            Assert.Greater(near.MaxZ, -near.MinZ, "the top of the picture reaches further than the bottom");
            var far = ViewFootprint.Of(50f, 0f, 70f, 40f, 16f / 9f, 200f);
            Assert.Greater(far.MaxZ, near.MaxZ);
            Assert.Greater(far.MaxX, near.MaxX);
        }

        [Test]
        public void TheViewLimits_KeepThePicture_InsideThem()
        {
            var view = ViewFootprint.Of(50f, 45f, 20f, 40f, 16f / 9f, 200f);
            Assert.AreEqual((0f, 0f), view.Keep(0f, 0f, -100f, 100f, -100f, 100f), "inside: the view stays put");
            var (x, z) = view.Keep(95f, 0f, -100f, 100f, -100f, 100f);
            Assert.That(x + view.MaxX, Is.LessThanOrEqualTo(100.001f), "at the edge: pulled back so the picture's side is inside");
            var (mx, _) = view.Keep(30f, 0f, -1f, 1f, -1f, 1f);
            Assert.AreEqual(((-1f - view.MinX) + (1f - view.MaxX)) / 2f, mx, 0.001f, "narrower than the picture: the view sits in the middle");
        }

        [Test]
        public void InSilverdell_TheBackdropReachesPastEveryPicture_FromAnywhereThePlayerCanPan()
        {
            // The game camera: 50 degrees down, yaw 45, 40 degrees high, 16:9, zoomed right out (70 m), far clip 200 m.
            var view = ViewFootprint.Of(50f, 45f, 70f, 40f, 16f / 9f, 200f);
            var land = GreyboxBuilder.SilverdellEdgeLand();
            var (xMin, xMax, zMin, zMax) = WorldEdge.ViewLimits(land.Play.xMin, land.Play.xMax, land.Play.yMin, land.Play.yMax, GreyboxBuilder.BackdropReach);
            foreach (var corner in new[] { new Vector2(land.Play.xMin, land.Play.yMin), new Vector2(land.Play.xMax, land.Play.yMax), new Vector2(land.Play.xMin, land.Play.yMax), new Vector2(land.Play.xMax, land.Play.yMin) })
            {
                var kept = view.Keep(corner.x, corner.y, xMin, xMax, zMin, zMax);
                Assert.AreEqual(corner.x, kept.x, 0.001f, $"at {corner} the limits never pull the view off the walkable edge");
                Assert.AreEqual(corner.y, kept.z, 0.001f);
            }

            Assert.That(xMax - land.Play.xMax, Is.LessThan(GreyboxBuilder.BackdropReach), "and the limits stop short of the backdrop's own far edge");
        }

        [Test]
        public void WaterFootprint_FollowsTheWaterTriangles_NotTheirBounds()
        {
            // An L-shaped strip of water: its bounds cover the empty corner, its triangles do not.
            var mesh = new Mesh();
            mesh.vertices = new[]
            {
                new Vector3(0f, 0f, 0f), new Vector3(10f, 0f, 0f), new Vector3(10f, 0f, 2f), new Vector3(0f, 0f, 2f),
                new Vector3(8f, 0f, 2f), new Vector3(10f, 0f, 10f), new Vector3(8f, 0f, 10f),
            };
            mesh.triangles = new[] { 0, 3, 2, 0, 2, 1, 4, 6, 5, 4, 5, 2 };
            var holder = new GameObject("water footprint test");
            try
            {
                var water = new WaterFootprint();
                water.Add(mesh, holder.transform);
                Assert.That(water.Near(5f, 1f, 0f), Is.True, "on the water");
                Assert.That(water.Near(9f, 6f, 0f), Is.True, "on the second arm");
                Assert.That(water.Near(3f, 6f, 0.3f), Is.False, "the dry corner inside the bounds");
                Assert.That(water.Near(5f, 2.2f, 0.3f), Is.True, "within the margin of the bank");
                Assert.That(water.Near(5f, 2.5f, 0.3f), Is.False, "past the margin");
            }
            finally
            {
                Object.DestroyImmediate(holder);
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void RunningWater_MirrorsOnlyASheenOfSky_FromTheGameCamera()
        {
            // The game camera looks 50 degrees down; at 30 (zoomed in, the top of the picture) it is a little more.
            var clear = WaterLook.Reflectance(WaterLook.FlowingReflection, 0f, 50f);
            Assert.That(clear, Is.InRange(0.1f, 0.2f), "clear river: about a tenth to a fifth sky, the rest its colour and bed");
            Assert.That(WaterLook.Reflectance(WaterLook.FlowingReflection, 1f, 50f), Is.LessThan(clear), "the silty river below the seep mirrors less");
            Assert.That(WaterLook.Reflectance(WaterLook.FlowingReflection, 0f, 30f), Is.LessThan(0.25f), "never a mirror, even looking flatter");
            Assert.That(WaterLook.Reflectance(WaterLook.StillReflection, 0f, 50f), Is.GreaterThan(clear), "the still ponds keep their milky sheen");
            Assert.That(WaterLook.Reflectance(WaterLook.FlowingReflection, 0f, 5f), Is.GreaterThan(0.5f), "and grazing water is a mirror (Fresnel)");
        }

        [Test]
        public void WhereTheBackdropRisesIntoCrowns_ItIsCanopy_NeverABareShelf()
        {
            // QB-13: the same land without any forest is the bare ground; whatever stands above that is crowns and must be
            // coloured and shaded as canopy (the colour's alpha is the shader's canopy share).
            var land = GreyboxBuilder.SilverdellEdgeLand();
            var bare = GreyboxBuilder.SilverdellEdgeLand();
            bare.NorthForest = bare.EastForest = bare.SouthForest = bare.WestForest = 0f;
            bare.SouthFarmed = false;
            var checkedPoints = 0;
            for (var z = land.Play.yMin; z <= land.Play.yMax; z += 2.5f)
            {
                for (var o = 0f; o <= 30f; o += 1.25f)
                {
                    var x = land.Play.xMin - o;
                    var h = GreyboxBuilder.BackdropHeight(land, x, z, out var forest, out var color);
                    var ground = GreyboxBuilder.BackdropHeight(bare, x, z, out _, out _);
                    Assert.AreEqual(GreyboxBuilder.CanopyShare(forest), color.a, 1e-4f, "the colour carries the canopy share");
                    if (h - ground > 1f)
                    {
                        checkedPoints++;
                        Assert.That(color.a, Is.GreaterThanOrEqualTo(0.12f), $"({x}, {z}): {h - ground:0.0} m of crowns, canopy {color.a:0.00}");
                    }
                }
            }

            Assert.That(checkedPoints, Is.GreaterThan(50), "the west edge has a wood to check");
        }

        [Test]
        public void TheBackdropGrid_IsFineWhereTheWoodFirstRises()
        {
            // QB-13: on a 2.5 m grid the wood's first rise was one flat face (the beige slab at the west edge).
            var play = GreyboxBuilder.SilverdellEdgeLand().Play;
            foreach (var (min, max) in new[] { (play.xMin, play.xMax), (play.yMin, play.yMax) })
            {
                var lines = GreyboxBuilder.BackdropLines(min, max);
                for (var i = 1; i < lines.Count; i++)
                {
                    Assert.That(lines[i], Is.GreaterThan(lines[i - 1]), "lines in order, none repeated");
                    var mid = (lines[i] + lines[i - 1]) / 2f;
                    var past = Mathf.Max(min - mid, mid - max);
                    if (past > -1f && past < GreyboxBuilder.BackdropFineBand)
                    {
                        Assert.That(lines[i] - lines[i - 1], Is.LessThanOrEqualTo(1.01f), $"1 m apart {past:0.0} m past the edge");
                    }
                    else
                    {
                        Assert.That(lines[i] - lines[i - 1], Is.LessThanOrEqualTo(8.01f));
                    }
                }

                Assert.That(lines[0], Is.LessThanOrEqualTo(min - GreyboxBuilder.BackdropReach + 0.01f), "still reaches out to the far edge");
                Assert.That(lines[lines.Count - 1], Is.GreaterThanOrEqualTo(max + GreyboxBuilder.BackdropReach - 8f));
            }
        }

        [Test]
        public void TheWoodPastTheWestEdge_RisesOnARaggedLine_NotAWall()
        {
            var land = GreyboxBuilder.SilverdellEdgeLand();
            var x0 = land.Play.xMin;
            var starts = new System.Collections.Generic.List<float>();
            for (var z = land.Play.yMin + 10f; z < land.Play.yMax - 10f; z += 3f)
            {
                var lastHeight = GreyboxBuilder.BackdropHeight(land, x0 - 0.5f, z, out _, out _);
                for (var o = 1f; o <= 16f; o += 0.5f)
                {
                    var h = GreyboxBuilder.BackdropHeight(land, x0 - o, z, out var forest, out _);
                    Assert.That(h - lastHeight, Is.LessThan(2.6f), $"z {z}: the crowns climb over metres, no wall at {o} m out");
                    lastHeight = h;
                    if (forest > 0.5f)
                    {
                        starts.Add(o);
                        break;
                    }
                }
            }

            Assert.That(starts.Max() - starts.Min(), Is.GreaterThan(1f), "where the wood starts wanders along the edge");
        }

        [Test]
        public void TheEdgeMist_StaysThinOverTheFirstTreesPastTheEdge()
        {
            Assert.That(WorldEdge.MistDensity(10f), Is.LessThan(0.1f), "10 m past the edge: a breath of mist, the trees show");
            Assert.That(WorldEdge.MistDensity(20f), Is.LessThan(0.35f));
        }

        [Test]
        public void TheOldDarkPlane_SinksWellBelowEveryGroundOfSilverdell()
        {
            // The P-4 plane at -0.35 m hid the river (about -1 m). Wherever it now goes must be under all of the map: the
            // land, its river bed (about 2 m under the land at most) and the backdrop past the edge.
            var land = GreyboxBuilder.SilverdellEdgeLand();
            var lowest = float.MaxValue;
            for (var x = land.Play.xMin - 150f; x <= land.Play.xMax + 150f; x += 2f)
            {
                for (var z = land.Play.yMin - 150f; z <= land.Play.yMax + 150f; z += 2f)
                {
                    var inside = land.Play.Contains(new Vector2(x, z));
                    var height = inside ? land.Lift(x, z) : GreyboxBuilder.BackdropHeight(land, x, z, out _, out _);
                    lowest = Mathf.Min(lowest, height);
                }
            }

            Assert.That(lowest - 2.5f, Is.GreaterThan(GreyboxBuilder.UnderMapY + 1f), $"lowest ground {lowest:0.00} m, river bed under it, all above the sunk plane");
            Assert.That(GreyboxBuilder.UnderMapY, Is.LessThan(-1.05f - 3f), "and the plane is well under the river's water");
        }
    }
}
