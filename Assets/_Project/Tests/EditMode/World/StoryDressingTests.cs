using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Editor;
using Crpg.Editor.Dressing;
using NUnit.Framework;
using UnityEngine;

namespace Crpg.Tests.EditMode.World
{
    /// <summary>
    /// Batch 16 QB-4 (set dressing with a story): the tithe barn's new site, the market's varied stalls, the wear on
    /// buildings (mud on the faces the camera sees, moss on the north, one mend), the rock walls' variety, and the
    /// story vignettes' data.
    /// </summary>
    public class StoryDressingTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        // Old Dell's green (dell-valley.md), the main street west of the green, and the cottage south of the street.
        private static readonly Rect Green = new Rect(-42f, -16f, 20f, 12f);
        private static readonly Rect MainStreet = new Rect(-84f, -1.6f, 25f, 3.2f);
        private static readonly Rect GertaCottage = new Rect(-54.6f, -12.8f, 5.2f, 5.6f);

        [Test]
        public void TheTitheBarn_StandsBelowTheGreen_ClearOfTheGreenTheStreetTheRaceAndTheMill()
        {
            var barn = GreyboxBuilder.TitheBarnFootprint;
            Assert.IsFalse(barn.Overlaps(Green), "the barn no longer covers the green");
            Assert.IsFalse(barn.Overlaps(MainStreet), "the street runs past the barn's north end");
            Assert.IsFalse(barn.Overlaps(GertaCottage), "the cottage east of it stands free");
            Assert.Less(barn.xMax, Green.xMin, "west of (below) the green");

            // Clear of the race and its 1.2 m bank, but close: it stands where the race turns off.
            var corners = new[] { barn.min, barn.max, new Vector2(barn.xMin, barn.yMax), new Vector2(barn.xMax, barn.yMin) };
            var nearest = Mathf.Infinity;
            for (var x = barn.xMin; x <= barn.xMax; x += 0.5f)
            {
                nearest = Mathf.Min(nearest, GreyboxBuilder.DistanceToMillRace(new Vector2(x, barn.yMin)));
            }

            nearest = Mathf.Min(nearest, corners.Min(GreyboxBuilder.DistanceToMillRace));
            Assert.Greater(nearest, (GreyboxBuilder.MillRaceWidth / 2f) + 1.2f + 0.5f, "clear of the race's bank");
            Assert.Less(nearest, 6f, "by the race head, not out in the fields");

            Assert.Greater(barn.yMin, GreyboxBuilder.DellMillPosition.y + 4f + 1.5f, "north of the mill, with a lane between");
        }

        [Test]
        public void TheTitheBarn_HasItsDoorsOnTheWest_AndItsSpotOnTheApron()
        {
            var barn = GreyboxBuilder.TitheBarnFootprint;
            var doors = GreyboxBuilder.TitheBarnDoors;
            Assert.That(doors.x, Is.EqualTo(barn.xMin).Within(0.6f), "on the west gable");
            Assert.That(doors.y, Is.EqualTo(barn.center.y).Within(0.1f));

            var spot = new Vector2(GreyboxBuilder.TitheBarnSpot.x, GreyboxBuilder.TitheBarnSpot.z);
            Assert.IsFalse(barn.Contains(spot), "the routine spot is outside the walls");
            Assert.Less(Vector2.Distance(spot, doors), 4.5f, "in front of the doors");
            Assert.Greater(GreyboxBuilder.DistanceToMillRace(spot), (GreyboxBuilder.MillRaceWidth / 2f) + 1.5f, "not in the race");
        }

        [Test]
        public void TheTitheClaim_IsReadFromTheApron_NotFromInsideTheBarn()
        {
            // The reader stands 1.5 m behind a notice's forward (GreyboxSceneTests walks there).
            var forward = Quaternion.Euler(0f, GreyboxBuilder.NoticeFacingWestYaw, 0f) * Vector3.forward;
            var notice = GreyboxBuilder.TitheBarnDoors + new Vector2(-0.22f, 2.1f);
            var reader = notice - (new Vector2(forward.x, forward.z) * 1.5f);
            Assert.Less(reader.x, GreyboxBuilder.TitheBarnFootprint.xMin, "the reader stands west of the barn, on the apron");
            Assert.IsFalse(GreyboxBuilder.TitheBarnFootprint.Contains(reader));
        }

        [Test]
        public void TheMourningCloth_IsNamedAsHanging_SoTheGroundingCheckLetsItHang()
        {
            var name = BuildingWear.HangingName("The Coombs Home").ToLowerInvariant();
            StringAssert.Contains("hang", name, "GroundingCheck skips strict props whose name says they hang");
        }

        [Test]
        public void TheMarket_HasEightStalls_NoneACopyOfItsNeighbourOrTheStallAcross()
        {
            var stalls = GreyboxBuilder.MarketStalls();
            Assert.AreEqual(8, stalls.Count);
            var west = stalls.Take(4).ToList();
            var east = stalls.Skip(4).ToList();
            Assert.IsTrue(west.All(s => s.At.x < 0f) && east.All(s => s.At.x > 0f), "1-4 the west row, 5-8 the east row");
            for (var i = 0; i < 4; i++)
            {
                if (i > 0)
                {
                    Assert.AreNotEqual(west[i].Kit, west[i - 1].Kit, $"west {i}");
                    Assert.AreNotEqual(east[i].Kit, east[i - 1].Kit, $"east {i}");
                }

                Assert.AreNotEqual(west[i].Kit, east[i].Kit, $"across the lane {i}");
            }

            foreach (var stall in stalls)
            {
                Assert.GreaterOrEqual(Mathf.Abs(stall.At.x), GreyboxBuilder.MarketRowX - 0.001f, "no stall leans into the lane");
                Assert.LessOrEqual(Mathf.Abs(stall.At.x), GreyboxBuilder.MarketRowX + 0.15f);
                Assert.That(stall.Stretch.x, Is.InRange(0.95f, 1.05f));
                Assert.That(stall.Stretch.y, Is.InRange(0.95f, 1.05f));
                var off = Mathf.DeltaAngle(stall.Yaw, stall.At.x < 0f ? 270f : 90f);
                Assert.That(Mathf.Abs(off), Is.LessThanOrEqualTo(3.01f), "a few degrees off true, no more");
            }

            Assert.Greater(stalls.Select(s => Mathf.Round(s.Yaw * 10f)).Distinct().Count(), 4, "not all set square alike");
            CollectionAssert.AreEqual(stalls.Select(s => s.At), GreyboxBuilder.MarketStalls().Select(s => s.At), "the same every rebuild");
        }

        [Test]
        public void BuildingWear_SplashesOnlyTheFacesTheCameraSees_MossesTheNorth_AndMendsOnce()
        {
            foreach (var yaw in new[] { 0f, 37f, 90f, 180f, 251f })
            {
                var box = new BuildingWear.Box("House", new Vector2(10f * yaw, -4f), new Vector2(8f, 6f), yaw);
                var plan = BuildingWear.Plan(box);
                CollectionAssert.AreEqual(plan.Select(s => s.Foot), BuildingWear.Plan(box).Select(s => s.Foot), "the same every rebuild");
                foreach (var stroke in plan.Where(s => s.Kind == "splash"))
                {
                    Assert.Greater(Vector3.Dot(stroke.Normal, BuildingWear.TowardCamera), 0.15f, $"yaw {yaw}: splashes only where the camera sees");
                    Assert.LessOrEqual(stroke.Bottom, 0f, "mud is thrown up from the ground");
                }

                foreach (var stroke in plan.Where(s => s.Kind == "moss"))
                {
                    // On the north face, or round the west face's north corner.
                    var north = stroke.Normal.z > 0.7f;
                    var westNorthEnd = stroke.Normal.x < -0.7f && stroke.Foot.z > stroke.FaceMiddle.z;
                    Assert.IsTrue(north || westNorthEnd, $"yaw {yaw}: moss grows on the north side");
                }

                Assert.AreEqual(1, plan.Count(s => s.Kind == "patch"), $"yaw {yaw}: one mended patch");
                Assert.IsTrue(plan.Any(s => s.Kind == "splash"), $"yaw {yaw}: some face the camera sees is splashed");
                foreach (var stroke in plan)
                {
                    Assert.LessOrEqual(Mathf.Abs(stroke.Along) + (stroke.Width / 2f), (stroke.FaceWidth / 2f) + 0.01f, $"yaw {yaw}: {stroke.Kind} stays on its wall");
                }
            }
        }

        [TestCase("Cottage", true)]
        [TestCase("The Coombs Home", true)]
        [TestCase("Tithe Barn", true)]
        [TestCase("Tree (birch)", false)]
        [TestCase("Rock 12", false)]
        [TestCase("Market Stall 3", false)]
        [TestCase("Prospector's Tent", false)]
        [TestCase("BM Fence Garden north", false)]
        public void BuildingWear_KnowsABuildingByItsName(string name, bool building)
        {
            Assert.AreEqual(building, BuildingWear.IsBuildingName(name));
        }

        [Test]
        public void WearShapes_SplashRisesFromTheFoot_StreakRisesFromTheTop_PatchIsSquare()
        {
            Assert.Greater(WearShapes.Alpha("splash", 0.5f, 0.05f), 0.5f, "thick at the foot");
            Assert.Less(WearShapes.Alpha("splash", 0.5f, 0.98f), 0.1f, "gone by the top");
            Assert.Less(WearShapes.Alpha("splash", 0.01f, 0.5f), 0.2f, "soft at the sides");
            Assert.Greater(WearShapes.Alpha("streak", 0.5f, 0.1f), WearShapes.Alpha("streak", 0.5f, 0.95f) + 0.2f, "soot is darkest where it leaves the door or stack");
            Assert.Greater(WearShapes.Alpha("patch", 0.5f, 0.5f), 0.8f, "a solid mend");
            Assert.Less(WearShapes.Alpha("patch", 0.0f, 0.5f), 0.2f);
            foreach (var kind in WearShapes.Shaped)
            {
                for (var u = 0f; u <= 1f; u += 0.25f)
                {
                    for (var v = 0f; v <= 1f; v += 0.25f)
                    {
                        Assert.That(WearShapes.Alpha(kind, u, v), Is.InRange(0f, 1f), kind);
                        Assert.That(WearShapes.Shade(kind, u, v), Is.InRange(0f, 1.5f), kind);
                    }
                }
            }
        }

        [Test]
        public void EveryWearKind_HasAColour()
        {
            foreach (var kind in DressingSetData.WearKinds)
            {
                Assert.IsTrue(DressingPlacer.WearColorsByKind.ContainsKey(kind), kind);
            }
        }

        [Test]
        public void RockWalls_VaryCellByCell_ButTheSameEveryRebuild()
        {
            var looks = new List<RockVariety.Look>();
            for (var x = -20; x < 20; x++)
            {
                for (var z = -5; z < 5; z++)
                {
                    var cell = new Vector2(x * 2f, z * 2f);
                    var look = RockVariety.LookFor(cell);
                    Assert.AreEqual(look.Yaw, RockVariety.LookFor(cell).Yaw);
                    Assert.That(look.Up, Is.InRange(0.8f, 1.2f), "a wall stays wall-height");
                    Assert.That(Mathf.Abs(look.TiltX), Is.LessThanOrEqualTo(7.01f));
                    Assert.That(Mathf.Abs(look.TiltZ), Is.LessThanOrEqualTo(7.01f));
                    Assert.That(look.Tint, Is.InRange(0, RockVariety.Tints.Length - 1));
                    Assert.That(look.Swap, Is.InRange(-1, RockVariety.Swaps.Length - 1));
                    looks.Add(look);
                }
            }

            var swapped = looks.Count(l => l.Swap >= 0) / (float)looks.Count;
            Assert.That(swapped, Is.InRange(0.12f, 0.45f), "some lumps swapped for other shapes, most kept");
            Assert.Greater(looks.Select(l => l.Tint).Distinct().Count(), 2, "more than one tint");
            Assert.Greater(looks.Count(l => l.Mirror), looks.Count / 4, "mirrored now and then");
        }

        [Test]
        public void StoryVignettes_SayWhy_UseModelsThatExist_AndKeepOffTheClickSpots()
        {
            var sets = Registry.OfType<DressingSetData>().ToList();
            var story = sets.SelectMany(s => s.Vignettes.Where(v => v.Why != null && v.Why.StartsWith("QB-4")).Select(v => (s.Scene, v))).ToList();
            Assert.GreaterOrEqual(story.Count, 20, "QB-4's vignettes");
            Assert.IsTrue(new[] { "Silverdell", "Opening_Deepdelve", "Mine_UpperWorkings" }.All(scene => story.Any(s => s.Scene == scene)));

            var spots = Registry.OfType<ActivitySetData>().SelectMany(a => a.Spots.Select(s => (a.Scene, s.Id, at: new Vector2(s.X, s.Z))))
                .Concat(Registry.OfType<WorldObjectSetData>().SelectMany(w => w.Objects.Where(o => o.Offset != null && o.Offset.Count == 2)
                    .Select(o => (w.Scene, o.Id, at: new Vector2(o.Offset[0], o.Offset[1])))))
                .ToList();
            foreach (var (scene, v) in story)
            {
                Assert.Greater(v.Why.Length, 60, v.Id + " says who lives or works there");
                foreach (var piece in v.Pieces)
                {
                    Assert.IsTrue(File.Exists(DressingPlacer.ModelPath(piece.Model)), $"{v.Id}: {piece.Model}");
                }

                var at = new Vector2(v.At[0], v.At[1]);
                foreach (var spot in spots.Where(s => s.Scene == scene && s.Id != "act.silverdell.memorial"))
                {
                    Assert.Greater(Vector2.Distance(at, spot.at), 1.2f, $"{v.Id} is clear of {spot.Id}");
                }
            }
        }

        [Test]
        public void TheMovedActivitySpots_StandOnOpenGround()
        {
            var spots = Registry.OfType<ActivitySetData>().SelectMany(a => a.Spots).ToDictionary(s => s.Id);

            // The memorial: on the green where Old Dell meets the Diggings, not inside the counting-house (6, 26).
            var memorial = new Vector2(spots["act.silverdell.memorial"].X, spots["act.silverdell.memorial"].Z);
            var countingHouse = new Rect(1.4f, 20.6f, 9.2f, 9.2f);
            Assert.IsFalse(countingHouse.Contains(memorial), "the memorial is outside the counting-house's walls");
            Assert.Greater(memorial.x, -5.5f, "and clear of the Larch cottage");

            // The road verge: between the hedges, by the milestone, not in a hawthorn (the hedges run at x = +-4.6).
            var verge = spots["act.silverdell.road-verge"];
            Assert.Less(Mathf.Abs(Mathf.Abs(verge.X) - 4.6f), 1.2f, "on the verge");
            Assert.Greater(verge.Z, -50f, "north of the first hedge gap");

            Assert.AreNotEqual(-92f, spots["act.silverdell.stumps"].X, "moved out of the Dellwood's birch");
        }
    }
}
