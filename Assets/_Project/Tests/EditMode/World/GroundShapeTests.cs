using System.Linq;
using Crpg.Editor;
using Crpg.Editor.Dressing;
using NUnit.Framework;
using UnityEngine;

namespace Crpg.Tests.EditMode.World
{
    /// <summary>
    /// QB-1 (ground and terrain): the rules of the shaped ground, checked on the shape functions themselves (no scene
    /// is built): buildings stand level, ditches keep clear of things, nothing is left floating, the roads stay inside
    /// what the NavMesh agents can walk, the ground cover is thick at wall feet and thin on paths, the six ground
    /// layers add up, and the decal atlas cells don't bleed into each other.
    /// </summary>
    public class GroundShapeTests
    {
        // The NavMesh agent (ProjectSettings/NavMeshAreas): 45 degree slopes, 0.75 m steps. The roads keep far inside it.
        private const float AgentSlope = 45f;
        private const float AgentClimb = 0.75f;
        private const float RoadSlope = 20f;

        private static float Rise(float degrees) => Mathf.Tan(degrees * Mathf.Deg2Rad);

        // ---- The shape ----

        [Test]
        public void ABuildingStandsOnALevelPadOnASlope()
        {
            var shape = new GroundShape((x, z) => x * 0.1f, (x, z) => -0.3f);
            var footprint = new Rect(10f, 0f, 6f, 4f);
            shape.AddPad(footprint, shape.Large(13f, 2f));
            foreach (var (x, z) in new[] { (10f, 0f), (16f, 4f), (13f, 2f), (16.3f, 2f) })
            {
                Assert.AreEqual(1.3f, shape.Height(x, z), 0.0001f, $"level under the building at {x},{z}, no ditch either");
            }

            Assert.AreEqual(2.5f - 0.3f, shape.Height(25f, 2f), 0.0001f, "far off, the slope and the ditch come back");
        }

        [Test]
        public void TheGroundBlendsBackOutFromAPadWithoutACliff()
        {
            var shape = new GroundShape((x, z) => x * 0.2f, null);
            shape.AddPad(new Rect(0f, 0f, 4f, 4f), 0.4f);
            for (var x = 4f; x < 10f; x += 0.25f)
            {
                Assert.Less(Mathf.Abs(shape.Height(x + 0.25f, 2f) - shape.Height(x, 2f)) / 0.25f, Rise(35f), $"the apron at x = {x}");
            }
        }

        [Test]
        public void DitchesKeepClearOfWhatStandsOnTheGround()
        {
            var shape = new GroundShape(null, (x, z) => -0.3f);
            shape.AddKeepClear(new Rect(0f, 0f, 1f, 1f));
            Assert.AreEqual(0f, shape.Height(0.5f, 0.5f), 0.0001f, "under the barrel");
            Assert.AreEqual(-0.3f, shape.Height(5f, 5f), 0.0001f, "out in the open");
            Assert.Greater(shape.Height(1.6f, 0.5f), -0.3f, "fading back in beside it");
        }

        [Test]
        public void SmallPropsSinkAndPeopleStandOnTheGround()
        {
            var shape = new GroundShape((x, z) => 0.5f, null);
            Assert.AreEqual(0.5f - GroundShape.Bury, shape.Settle(3f, 3f, true), 0.0001f);
            Assert.AreEqual(0.5f, shape.Settle(3f, 3f, false), 0.0001f);
        }

        [Test]
        public void NothingSettledInSilverdellFloatsAboveTheGround()
        {
            // A one-metre prop every 3 m across the town: after settling, no corner of it is above the ground under it.
            var area = GreyboxBuilder.SilverdellArea;
            var worst = 0f;
            for (var z = area.yMin + 1f; z < area.yMax - 1f; z += 3f)
            {
                for (var x = area.xMin + 1f; x < area.xMax - 1f; x += 3f)
                {
                    var shape = GreyboxBuilder.SilverdellShape();
                    var foot = new Rect(x - 0.5f, z - 0.5f, 1f, 1f);
                    shape.AddKeepClear(GroundShaper.Grow(foot, 0.25f));
                    var bottom = GroundShaper.SettleOffset(shape, foot);
                    foreach (var (cx, cz) in new[] { (foot.xMin, foot.yMin), (foot.xMax, foot.yMin), (foot.xMin, foot.yMax), (foot.xMax, foot.yMax), (x, z) })
                    {
                        worst = Mathf.Max(worst, bottom - shape.Height(cx, cz));
                    }
                }
            }

            Assert.LessOrEqual(worst, 0.02f, "the worst gap under a prop's corner (the grounding check allows 0.06)");
        }

        [Test]
        public void SilverdellsRoadsStayEasyToWalk()
        {
            var shape = GreyboxBuilder.SilverdellShape();
            foreach (var road in GreyboxBuilder.SilverdellPathRects)
            {
                for (var z = road.yMin; z <= road.yMax; z += 0.5f)
                {
                    for (var x = road.xMin; x <= road.xMax; x += 0.5f)
                    {
                        Assert.Less(shape.Slope(x, z), Rise(RoadSlope), $"road slope at {x},{z}");
                    }
                }
            }
        }

        [Test]
        public void AllOfSilverdellStaysInsideTheAgentsLimits()
        {
            var shape = GreyboxBuilder.SilverdellShape();
            var area = GreyboxBuilder.SilverdellArea;
            var steepest = 0f;
            for (var z = area.yMin; z < area.yMax; z += 0.5f)
            {
                for (var x = area.xMin; x < area.xMax; x += 0.5f)
                {
                    steepest = Mathf.Max(steepest, shape.Slope(x, z));
                    Assert.Less(Mathf.Abs(shape.Height(x + 1f, z) - shape.Height(x, z)), AgentClimb);
                }
            }

            Assert.Less(steepest, Rise(AgentSlope * 0.7f), "the steepest bank in town (inside the mine hill's box, where nobody walks)");
        }

        [Test]
        public void TheShapeFadesOutAtTheTownEdge()
        {
            var area = GreyboxBuilder.SilverdellArea;
            Assert.AreEqual(0f, GreyboxBuilder.SilverdellShape().Height(area.xMin, 0f), 0.0001f, "west edge");
            Assert.AreEqual(0f, GreyboxBuilder.SilverdellShape().Height(0f, area.yMin), 0.0001f, "south edge");
            Assert.AreEqual(0f, GreyboxBuilder.SilverdellShape().Height(area.xMax, -20f), 0.0001f, "east edge, off the mine hill");
        }

        [Test]
        public void GateStreetClimbsTowardTheMine()
        {
            var shape = GreyboxBuilder.SilverdellShape();
            Assert.Greater(shape.Large(40f, 0f), shape.Large(-20f, 0f) + 0.8f);
        }

        [Test]
        public void TheOpeningYardAndTheMineFloorsAreGentle()
        {
            var yard = GreyboxBuilder.OpeningShape();
            for (var z = -14f; z < 14f; z += 0.5f)
            {
                for (var x = -44f; x < -10f; x += 0.5f)
                {
                    Assert.Less(yard.Slope(x, z), Rise(25f), $"yard at {x},{z}");
                }
            }

            var rooms = new[] { new Rect(0f, -6f, 14f, 12f), new Rect(14f, -2f, 20f, 4f) };
            var mine = GreyboxBuilder.MineShape(rooms);
            for (var x = 0.25f; x < 34f; x += 0.25f)
            {
                Assert.Less(mine.Slope(x, 0f), Rise(30f), $"mine floor at {x}");
                // Round 2: the rise at the walls (0.45 m) plus a rubble heap (0.18 m) at most; the hollows only go down.
                Assert.Less(mine.Height(x, 0f), 0.7f);
            }
        }

        // ---- The ground cover ----

        [Test]
        public void GroundCoverIsThickAtWallFeetAndThinOnPaths()
        {
            var meadow = 0f;
            var wall = 0f;
            var path = 0f;
            var n = 0;
            for (var x = 0f; x < 60f; x += 1.7f)
            {
                for (var z = 0f; z < 60f; z += 1.7f)
                {
                    meadow += GroundCoverDensity.Keep(x, z, 0.9f, false, false, false);
                    wall += GroundCoverDensity.Keep(x, z, 0.5f, false, true, false);
                    path += GroundCoverDensity.Keep(x, z, 0.3f, false, false, false);
                    n++;
                }
            }

            Assert.Greater(wall / n, meadow / n, "thicker at a wall's foot than in open meadow");
            Assert.Greater(meadow / n, path / n * 3f, "thin on a path's worn edge");
            Assert.AreEqual(0f, GroundCoverDensity.Keep(3f, 3f, 0.15f, false, false, false), "none on a bare path");
        }

        [Test]
        public void GroundCoverClumpsWithoutChangingTheBudgetMuch()
        {
            var sum = 0f;
            var low = float.MaxValue;
            var high = 0f;
            var n = 0;
            for (var x = 0f; x < 200f; x += 0.9f)
            {
                for (var z = 0f; z < 200f; z += 0.9f)
                {
                    var c = GroundCoverDensity.Clumping(x, z);
                    sum += c;
                    low = Mathf.Min(low, c);
                    high = Mathf.Max(high, c);
                    n++;
                }
            }

            var mean = sum / n * GroundCoverDensity.Meadow;
            Assert.That(mean, Is.InRange(0.7f, 1f), "EE-2 kept 0.9 of the meadow; the clumped average stays near it");
            Assert.Greater(high, low * 3f, "clumps and thin patches, not an even carpet");
        }

        // ---- The six ground layers ----

        [Test]
        public void SixLayersAlwaysAddUpToOne()
        {
            foreach (var (leaf, rock) in new[] { (0f, 0f), (0.3f, 0.2f), (0.8f, 0.6f), (1f, 0f), (0f, 1f) })
            {
                var mix = Blender2GroundMix.FromPaint(0.33f, 0.36f, 0.22f, 0.2f, null, leaf, rock);
                Assert.AreEqual(1f, mix.Grass + mix.Mud + mix.WetMud + mix.Gravel + mix.Leaf + mix.Stone, 0.0001f, $"leaf {leaf}, rock {rock}");
            }

            var leafy = Blender2GroundMix.FromPaint(0.33f, 0.36f, 0.22f, 0f, null, 0.5f, 0f);
            Assert.AreEqual(0.5f, leafy.Leaf, 0.0001f);
        }

        [Test]
        public void TheExtraLayersAreInTheLibraryOrHaveAStandIn()
        {
            var root = TestContent.DataRoot.Replace('\\', '/').Replace("/Assets/_Project/Data", string.Empty) + "/";
            var library = Blender2Library.Load(root);
            Assert.AreEqual(Blender2GroundMix.ExtraLayers.Length, Blender2GroundMix.ExtraFallbacks.Length);
            foreach (var layer in Blender2GroundMix.ExtraLayers.Concat(Blender2GroundMix.ExtraFallbacks))
            {
                Assert.IsTrue(library.Has(layer), layer);
            }

            Assert.AreEqual(6, Blender2GroundMix.AllLayers.Length);
            Assert.AreEqual(6, Blender2Shaders.LayerMap.Length, "the ground shader has six layer slots");
        }

        // ---- The decals ----

        [Test]
        public void EachDecalStaysInsideItsOwnAtlasCell()
        {
            var slots = System.Enum.GetValues(typeof(GroundDecalPlacer.Slot)).Cast<GroundDecalPlacer.Slot>().ToList();
            Assert.LessOrEqual(slots.Count, GroundDecalPlacer.AtlasGrid * GroundDecalPlacer.AtlasGrid);
            var rects = slots.Select(s => GroundDecalPlacer.SlotRect(s)).ToList();
            foreach (var r in rects)
            {
                Assert.That(r.xMin, Is.GreaterThan(0f));
                Assert.That(r.yMin, Is.GreaterThan(0f));
                Assert.That(r.xMax, Is.LessThan(1f));
                Assert.That(r.yMax, Is.LessThan(1f));
            }

            for (var i = 0; i < rects.Count; i++)
            {
                for (var j = i + 1; j < rects.Count; j++)
                {
                    Assert.IsFalse(rects[i].Overlaps(rects[j]), $"{slots[i]} and {slots[j]}");
                }
            }

            Assert.IsTrue(GroundDecalPlacer.IsWet(GroundDecalPlacer.Slot.Puddle));
            Assert.IsFalse(GroundDecalPlacer.IsWet(GroundDecalPlacer.Slot.Ash));
        }
    }
}
