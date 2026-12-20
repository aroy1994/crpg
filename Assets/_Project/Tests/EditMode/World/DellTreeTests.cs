using System.Linq;
using Crpg.Editor;
using Crpg.Editor.Art;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.World
{
    /// <summary>
    /// Batch 16 QB-13: the r3 Dellwood trees replace the old round-crowned trees in the Dellwood and the wood by the
    /// green where this computer has them, and the old trees stay where it doesn't. Plain logic with a fake
    /// "has", so it runs the same with or without the model files.
    /// </summary>
    public class DellTreeTests
    {
        private static bool All(string name) => true;

        private static bool None(string name) => false;

        [Test]
        public void TheDellwoodOaks_PreferTheNewTrees_WhenPresent()
        {
            var picks = GreyboxBuilder.DellwoodOaks(All);
            CollectionAssert.AreEqual(new[] { R3Trees.DellOak1, R3Trees.DellOak2, R3Trees.DellOak3, R3Trees.DellA, R3Trees.DellB }, picks);
        }

        [Test]
        public void TheDellwoodOaks_FallBackToTheOldTrees_WhenAbsent()
        {
            var picks = GreyboxBuilder.DellwoodOaks(None);
            CollectionAssert.AreEqual(new[] { "tree-oak-01", "tree-oak-02", "tree-oak-03", "tree_a", "tree_b" }, picks);
        }

        [Test]
        public void TheRiverbankWillows_PreferTheNewWillows_WhenPresent()
        {
            CollectionAssert.AreEqual(new[] { R3Trees.DellWillow1, R3Trees.DellWillow2, R3Trees.DellWillow3, R3Trees.DellPine }, GreyboxBuilder.RiverWillows(All));
            CollectionAssert.AreEqual(new[] { "tree-willow-01", "tree-willow-02", "tree-willow-03", "tree_c" }, GreyboxBuilder.RiverWillows(None));
        }

        [Test]
        public void TheOrchard_PreferTheNewOaks_WhenPresent()
        {
            CollectionAssert.AreEqual(new[] { R3Trees.DellOak2, R3Trees.DellOak3, R3Trees.DellB }, GreyboxBuilder.OrchardTrees(All));
            CollectionAssert.AreEqual(new[] { "tree-oak-02", "tree-oak-03", "tree_b" }, GreyboxBuilder.OrchardTrees(None));
        }

        [Test]
        public void EachOldOakAndWillow_IsReplacedByItsNumber()
        {
            for (var i = 1; i <= 3; i++)
            {
                Assert.AreEqual($"tree_dell_oak_{i}", R3Trees.Prefer($"tree-oak-0{i}", All));
                Assert.AreEqual($"tree_dell_willow_{i}", R3Trees.Prefer($"tree-willow-0{i}", All));
                Assert.AreEqual($"tree-oak-0{i}", R3Trees.Prefer($"tree-oak-0{i}", None), "the old model when the new one is missing");
                Assert.AreEqual($"tree-oak-0{i}", R3Trees.OldFor($"tree_dell_oak_{i}"));
                Assert.AreEqual($"tree-willow-0{i}", R3Trees.OldFor($"tree_dell_willow_{i}"));
            }

            // Only the missing one keeps its old model.
            Assert.AreEqual("tree-oak-02", R3Trees.Prefer("tree-oak-02", n => n != R3Trees.DellOak2));
            Assert.AreEqual(R3Trees.DellOak1, R3Trees.Prefer("tree-oak-01", n => n != R3Trees.DellOak2));
            CollectionAssert.AreEquivalent(R3Trees.Names, R3Trees.Names.Distinct(), "twelve different trees");
            Assert.AreEqual(12, R3Trees.Names.Length);
        }

        [Test]
        public void EachFamily_TakesItsOwnLeaves()
        {
            Assert.AreEqual(("tree_dell_oak_2_foliage", "T_tree_dell_oak_leaves.png"), R3Trees.LeavesFor(R3Trees.DellOak2));
            Assert.AreEqual(("tree_dell_willow_3_foliage", "T_tree_dell_willow_leaves.png"), R3Trees.LeavesFor(R3Trees.DellWillow3));
            Assert.AreEqual(("tree_dell_a_foliage", "T_tree_dell_leaves.png"), R3Trees.LeavesFor(R3Trees.DellA));
            Assert.AreEqual(("tree_dell_pine_needles", "T_tree_dell_pine_needles.png"), R3Trees.LeavesFor(R3Trees.DellPine));
            foreach (var name in R3Trees.Names)
            {
                Assert.IsTrue(R3Trees.IsLeafMap(R3Trees.LeavesFor(name).Map), name);
                Assert.IsTrue(R3Trees.IsSourceFile(R3Trees.LeavesFor(name).Map), name);
            }
        }

        [Test]
        public void TheWoodByTheGreen_PreferTheNewTrees_WhenPresent()
        {
            CollectionAssert.AreEqual(new[] { R3Trees.DellA, R3Trees.DellB, R3Trees.DellPine, R3Trees.DellPine }, GreyboxBuilder.SilverdellWoodTrees(All));
            CollectionAssert.AreEqual(new[] { "tree_a", "tree_b", "tree_c", "tree_c" }, GreyboxBuilder.SilverdellWoodTrees(None));
        }

        [Test]
        public void OnlyTheTreesThatAreHere_AreSwapped()
        {
            // A computer with only the smaller broadleaf: it replaces tree_a, the others stay.
            CollectionAssert.AreEqual(new[] { R3Trees.DellA, "tree_b", "tree_c", "tree_c" }, GreyboxBuilder.SilverdellWoodTrees(n => n == R3Trees.DellA));
        }

        [Test]
        public void StandIns_ForAMissingModel_PreferTheNewBroadleaves_ButNotForWillows()
        {
            CollectionAssert.AreEqual(new[] { R3Trees.DellB, R3Trees.DellA }, GreyboxBuilder.TreeStandIns("tree-oak-01", All));
            CollectionAssert.AreEqual(new[] { "tree_b", "tree_a" }, GreyboxBuilder.TreeStandIns("tree-oak-01", None));
            CollectionAssert.AreEqual(new[] { "tree_b", "tree_a" }, GreyboxBuilder.TreeStandIns("tree-willow-01", All));
        }

        [Test]
        public void Prefer_LeavesOtherPiecesAlone()
        {
            foreach (var name in new[] { "tree-dead-01", "tree-pine-02", "tree-oak-04", "bush_a", "rock_a", R3Trees.DellA, R3Trees.DellWillow1 })
            {
                Assert.AreEqual(name, R3Trees.Prefer(name, All), name);
            }
        }

        [Test]
        public void EachNewTree_StandsInForOneOldTree()
        {
            Assert.AreEqual("tree_a", R3Trees.OldFor(R3Trees.DellA));
            Assert.AreEqual("tree_b", R3Trees.OldFor(R3Trees.DellB));
            Assert.AreEqual("tree_c", R3Trees.OldFor(R3Trees.DellPine));
            Assert.IsNull(R3Trees.OldFor("tree_a"));
        }

        [Test]
        public void ANewTree_WithoutItsModel_IsNotThere()
        {
            Assert.IsFalse(R3Trees.ModelPresent(R3Trees.DellA, path => false));
            Assert.IsTrue(R3Trees.ModelPresent(R3Trees.DellA, path => path == R3Trees.ModelPath(R3Trees.DellA)));
            Assert.IsTrue(R3Trees.ModelPresent("tree_a", path => false), "the old kit's prefabs are tracked with their models");
        }

        [Test]
        public void TheNewTrees_BlockOnlyAtTheTrunk()
        {
            foreach (var name in R3Trees.Names.Concat(new[] { "tree_a", "tree_b", "tree_c" }))
            {
                Assert.IsTrue(KitLibrary.BlocksAtTrunkOnly(name), name);
            }

            Assert.IsFalse(KitLibrary.BlocksAtTrunkOnly("house_long"));
        }

        [Test]
        public void TheCopy_TakesModelsAndMaps_NotThePreviews()
        {
            Assert.IsTrue(R3Trees.IsSourceFile("tree_dell_a.fbx"));
            Assert.IsTrue(R3Trees.IsSourceFile("T_tree_dell_leaves.png"));
            Assert.IsFalse(R3Trees.IsSourceFile("_preview_T_tree_dell_leaves_10.png"));
            Assert.IsFalse(R3Trees.IsSourceFile("NOTES.md"));
            Assert.IsTrue(R3Trees.IsLeafMap("T_tree_dell_leaves.png"));
            Assert.IsTrue(R3Trees.IsLeafMap("T_tree_dell_pine_needles.png"));
            Assert.IsFalse(R3Trees.IsLeafMap("T_tree_dell_a_bark.png"));
        }

        [Test]
        public void TheLodSiblings_AreReadFromTheirNames()
        {
            Assert.AreEqual(0, R3Trees.LodIndex("tree_dell_a_LOD0"));
            Assert.AreEqual(2, R3Trees.LodIndex("tree_dell_pine_LOD2"));
            Assert.AreEqual(-1, R3Trees.LodIndex("tree_dell_a"));
            Assert.AreEqual(-1, R3Trees.LodIndex("Model"));
        }

        [Test]
        public void TheBroadleaves_TurnInAutumn_ThePineStaysEvergreen()
        {
            Assert.IsTrue(NatureAssets.IsBroadleafName(R3Trees.DellA));
            Assert.IsTrue(NatureAssets.IsBroadleafName(R3Trees.DellB));
            Assert.IsFalse(NatureAssets.IsBroadleafName(R3Trees.DellPine));
            Assert.IsTrue(NatureAssets.TurnsWithTheSeason("tree_dell_a_foliage"));
            Assert.IsTrue(NatureAssets.TurnsWithTheSeason("tree_dell_b_foliage"));
            Assert.IsFalse(NatureAssets.TurnsWithTheSeason("tree_dell_a_bark"));
            Assert.IsFalse(NatureAssets.TurnsWithTheSeason("tree_dell_pine_needles"));
            Assert.IsFalse(NatureAssets.TurnsWithTheSeason("tree_dell_a_foliage_russet"), "a turned copy is never turned again");

            // At the wood's edge the pine (named "Tree" in Silverdell, so it is looked at) takes no shade copy either.
            Assert.IsFalse(NatureAssets.IsLeafyName("tree_dell_pine_needles"));
            Assert.IsFalse(NatureAssets.IsLeafyName("tree_dell_pine_bark"));
        }

        [Test]
        public void TheOaksAndWillows_TurnInAutumn_AndTakeTheEdgeShade()
        {
            foreach (var name in new[] { R3Trees.DellOak1, R3Trees.DellOak2, R3Trees.DellOak3, R3Trees.DellWillow1, R3Trees.DellWillow2, R3Trees.DellWillow3 })
            {
                Assert.IsTrue(NatureAssets.IsBroadleafName(name), name);
                Assert.IsTrue(NatureAssets.TurnsWithTheSeason(R3Trees.LeavesFor(name).Material), name);
                Assert.IsFalse(NatureAssets.TurnsWithTheSeason($"{name}_bark"), name);
                Assert.IsTrue(NatureAssets.IsLeafyName(R3Trees.LeavesFor(name).Material), name);
                Assert.IsFalse(NatureAssets.IsLeafyName($"{name}_bark"), name);
            }
        }

        [Test]
        public void TheDellwoodBirches_PreferTheNewBirches_WhenPresent()
        {
            CollectionAssert.AreEqual(new[] { R3Trees.DellBirch1, R3Trees.DellBirch2, R3Trees.DellBirch3 }, Crpg.Editor.GreyboxBuilder.DellwoodBirches(_ => true));
            CollectionAssert.AreEqual(new[] { "tree-birch-01", "tree-birch-02", "tree-birch-03" }, Crpg.Editor.GreyboxBuilder.DellwoodBirches(_ => false), "the old birches where the new ones are missing");
            Assert.AreEqual(("tree_dell_birch_2_foliage", "T_tree_dell_birch_leaves.png"), R3Trees.LeavesFor(R3Trees.DellBirch2));
            Assert.IsTrue(KitLibrary.BlocksAtTrunkOnly(R3Trees.DellBirch3));
        }
    }
}
