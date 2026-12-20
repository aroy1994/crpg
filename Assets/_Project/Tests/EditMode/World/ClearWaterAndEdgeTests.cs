using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Editor;
using Crpg.Editor.Art;
using Crpg.Editor.Dressing;
using Crpg.Game.World;
using NUnit.Framework;
using UnityEngine;

namespace Crpg.Tests.EditMode.World
{
    /// <summary>
    /// Batch 16 QB-4 round 2: fish only in clear water; the Dellwood's edge muted and in shade; wear patches bent
    /// finely enough over the shaped ground that it never shows through them.
    /// </summary>
    public class ClearWaterAndEdgeTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        // ---- Fish ----

        [Test]
        public void FishWater_GreyIsDead_ClearLives_AndTheClearTongueHoldsItsOwnBank()
        {
            Assert.IsTrue(FishWater.Clear(FishWater.SiltAtEdge(0f, 0f, 0f, 0f)), "above the seep");
            Assert.IsFalse(FishWater.Clear(FishWater.SiltAtEdge(1f, 0f, 0f, 0f)), "below the seep");
            Assert.IsFalse(FishWater.Clear(FishWater.SiltAtEdge(1f, 0f, 0f, 1f)), "both banks below the seep");

            // Below the Clearspring's mouth its clean water holds the bank it comes in on, not the far one.
            Assert.IsTrue(FishWater.Clear(FishWater.SiltAtEdge(1f, 0.8f, 1f, 1f)), "the tongue's own bank");
            Assert.IsFalse(FishWater.Clear(FishWater.SiltAtEdge(1f, 0.8f, 1f, 0f)), "the far bank");
        }

        [Test]
        public void EveryFishGroup_RisesInClearWater()
        {
            var course = GreyboxBuilder.SilverrunCourse;
            var along = Along(course);
            var seep = Nearest(course, GreyboxBuilder.TailingsSeep);
            var mouth = Nearest(course, GreyboxBuilder.ClearspringMouth);
            var fish = Registry.OfType<AnimalSetData>().Where(s => s.Scene == "Silverdell").SelectMany(s => s.Groups).Where(g => g.Kind == "fish").ToList();
            Assert.IsNotEmpty(fish);
            foreach (var group in fish)
            {
                var at = new Vector2(group.At[0], group.At[1]);
                var i = Nearest(course, at);
                if (Vector2.Distance(course[i], at) > RiverProfile.Silverrun.HalfWidth + group.Radius + 2f)
                {
                    continue; // not on the Silverrun (the Clearspring, a pond)
                }

                var belowSeep = along[i] - along[seep];
                var belowMouth = along[i] - along[mouth];
                var inTongue = WaterLook.ClearTongue(belowMouth) >= 0.5f;
                Assert.IsTrue(belowSeep < 0f || inTongue, $"{group.Id} at {at} is in the grey water below the seep");
            }
        }

        private static List<float> Along(Vector2[] line)
        {
            var result = new List<float> { 0f };
            for (var i = 1; i < line.Length; i++)
            {
                result.Add(result[i - 1] + Vector2.Distance(line[i - 1], line[i]));
            }

            return result;
        }

        private static int Nearest(Vector2[] line, Vector2 at)
        {
            var best = 0;
            for (var i = 1; i < line.Length; i++)
            {
                if ((line[i] - at).sqrMagnitude < (line[best] - at).sqrMagnitude)
                {
                    best = i;
                }
            }

            return best;
        }

        // ---- The Dellwood's edge ----

        [Test]
        public void TurnedLeaves_AreMutedOchreAndRusset_NotBrightGoldAndOrange()
        {
            var green = new Color(0.35f, 0.5f, 0.2f, 1f);
            foreach (var colour in new[] { 1, 2 })
            {
                var leaf = NatureAssets.AutumnPixel(green, colour, false);
                Color.RGBToHSV(leaf, out _, out var saturation, out var value);
                Assert.Less(saturation, 0.65f, $"colour {colour}: muted, not candy (FF-1's gold was 0.69)");
                Assert.Less(value, 0.5f, $"colour {colour}: dark enough to sit back (FF-1's gold was 0.58)");
                Assert.Greater(leaf.r, leaf.b, "still autumn: warm");
                Assert.AreEqual(green.a, leaf.a, "the leaves' cut-out is kept");
            }
        }

        [Test]
        public void TheEdge_IsInShade_DarkerAndGreyer()
        {
            var green = new Color(0.35f, 0.5f, 0.2f, 1f);
            foreach (var colour in new[] { 0, 1, 2 })
            {
                var open = NatureAssets.AutumnPixel(green, colour, false);
                var shade = NatureAssets.AutumnPixel(green, colour, true);
                Color.RGBToHSV(open, out _, out var openSat, out var openValue);
                Color.RGBToHSV(shade, out _, out var shadeSat, out var shadeValue);
                Assert.Less(shadeValue, openValue * 0.8f, $"colour {colour}: darker in the shade");
                Assert.Less(shadeSat, openSat, $"colour {colour}: greyer in the shade");
            }

            Assert.IsTrue(NatureAssets.InEdgeShade("Silverdell", new Vector3(-104f, 0f, 12f)), "the map-edge camera spot's wood");
            Assert.IsFalse(NatureAssets.InEdgeShade("Silverdell", new Vector3(-30f, 0f, 0f)), "Old Dell's trees");
            Assert.IsFalse(NatureAssets.InEdgeShade("Road_BurntMill", new Vector3(-104f, 0f, 12f)));
            var tags = new[] { 0, 1, 2 }.SelectMany(c => new[] { NatureAssets.TagFor(c, false), NatureAssets.TagFor(c, true) }).Distinct().ToList();
            Assert.That(tags, Is.SubsetOf(NatureAssets.TurnedTags.Concat(new[] { "shade" })));
            CollectionAssert.DoesNotContain(tags, "gold", "never reuses FF-1's bright copies");
            CollectionAssert.DoesNotContain(tags, "rust");
        }

        // ---- Marks on the shaped ground ----

        [TestCase(0.5f, 4)]
        [TestCase(2.2f, 5)]
        [TestCase(14f, 28)]
        [TestCase(60f, 64)]
        public void WearPatches_AreBentOverTheGround_AboutEveryHalfMetre(float length, int cells)
        {
            Assert.AreEqual(cells, DressingPlacer.ConformCells(length));
            Assert.LessOrEqual(length / DressingPlacer.ConformCells(length), Mathf.Max(0.5f, 60f / 64f) + 0.001f);
        }

        [Test]
        public void TheDrawnGround_IsThePaintedMesh()
        {
            Assert.IsTrue(DrawnGround.IsPainted("Ground-Silverdell"));
            Assert.IsTrue(DrawnGround.IsPainted("Ground-Opening"));
            Assert.IsFalse(DrawnGround.IsPainted("Ground Walk (QB-1)"), "the walk collider already collides");
            Assert.IsFalse(DrawnGround.IsPainted("Ground Decals"));
        }
    }
}
