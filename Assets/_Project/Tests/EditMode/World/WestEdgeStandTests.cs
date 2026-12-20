using System.Linq;
using Crpg.Editor;
using NUnit.Framework;
using UnityEngine;

namespace Crpg.Tests.EditMode.World
{
    /// <summary>QB-13: the stand of real trees past Silverdell's west edge, in front of the backdrop's first rise.</summary>
    public class WestEdgeStandTests
    {
        private static bool All(string kit) => true;

        private static bool None(string kit) => false;

        private static bool Anywhere(Vector2 at, float radius) => true;

        [Test]
        public void TheStand_StandsAtTheWestEdge_OutOfTheWalkableValley()
        {
            var pieces = GreyboxBuilder.WestEdgeStandLayout(All, Anywhere);
            var edge = GreyboxBuilder.ValleyBounds.xMin;
            Assert.That(pieces.Count(p => p.IsTree), Is.GreaterThanOrEqualTo(25), "a stand, not a tree or two");
            foreach (var p in pieces)
            {
                Assert.That(p.At.x, Is.InRange(edge - 7f, edge - 0.3f), $"{p.Name} at {p.At}: just past the edge (the edge brush and the walkable valley stay clear)");
                Assert.That(p.At.y, Is.InRange(-32f, 48f), "along the stretch the west edge's cameras see, a little north and south of it");
                Assert.That(Mathf.Abs(p.At.y), Is.GreaterThan(GreyboxBuilder.WestEdgeLaneHalfWidth), "the holloway's way out stays open");
            }
        }

        [Test]
        public void TheStand_IsIrregular_NoRows()
        {
            var trees = GreyboxBuilder.WestEdgeStandLayout(All, Anywhere).Where(p => p.IsTree).ToList();
            for (var i = 0; i < trees.Count; i++)
            {
                for (var j = i + 1; j < trees.Count; j++)
                {
                    Assert.That(Vector2.Distance(trees[i].At, trees[j].At), Is.GreaterThanOrEqualTo(2.6f), "trunks apart");
                }
            }

            // No rows: the x positions spread over the band, and no three trees share one x (or one z) within 20 cm.
            var xs = trees.Select(t => t.At.x).ToList();
            var mean = xs.Average();
            Assert.That(Mathf.Sqrt(xs.Select(x => (x - mean) * (x - mean)).Average()), Is.GreaterThan(1.2f), "spread across the band");
            Assert.That(trees.GroupBy(t => Mathf.Round(t.At.x * 5f)).Max(g => g.Count()), Is.LessThan(3));
            Assert.That(trees.GroupBy(t => Mathf.Round(t.At.y * 5f)).Max(g => g.Count()), Is.LessThan(3));
            Assert.That(trees.Select(t => Mathf.Round(t.Yaw / 15f)).Distinct().Count(), Is.GreaterThan(8), "turned every way");
            Assert.That(trees.Select(t => Mathf.Round(t.Scale * 20f)).Distinct().Count(), Is.GreaterThan(4), "of different sizes");
        }

        [Test]
        public void TheStand_UsesTheDellwoodTrees_WhenThisComputerHasThem()
        {
            var dell = GreyboxBuilder.WestEdgeStandLayout(All, Anywhere).Where(p => p.IsTree).Select(p => p.Kit).Distinct().ToList();
            Assert.That(dell, Has.Some.StartsWith("tree_dell_oak_"));
            Assert.That(dell, Has.Some.StartsWith("tree_dell_birch_"));
            Assert.That(dell.All(k => k.StartsWith("tree_dell_")), Is.True, string.Join(", ", dell));

            var old = GreyboxBuilder.WestEdgeStandLayout(None, Anywhere).Where(p => p.IsTree).Select(p => p.Kit).Distinct().ToList();
            Assert.That(old.Any(k => k.StartsWith("tree_dell_")), Is.False, "without them: the old models");
            Assert.That(old, Has.Some.StartsWith("tree-oak-"));
        }

        [Test]
        public void TheStand_KeepsOffWhatItIsTold()
        {
            // The builder's own test: paths, water, use spots. Here a blocked strip must stay empty.
            bool NotInStrip(Vector2 at, float radius) => at.y < 10f || at.y > 20f;
            var pieces = GreyboxBuilder.WestEdgeStandLayout(All, NotInStrip);
            Assert.That(pieces.Where(p => p.At.y >= 10f && p.At.y <= 20f), Is.Empty);
            Assert.That(pieces.Count(p => p.IsTree), Is.GreaterThan(15));
        }
    }
}
