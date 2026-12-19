using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Editor;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Art
{
    /// <summary>
    /// CC-0b and CC-1.3 (Batch 11): the plain logic of the Blender 2 import. No model or texture is needed: a fresh
    /// clone has only the committed build scripts and library.json, and that is all these read.
    /// </summary>
    public class Blender2Tests
    {
        private static readonly string Root = TestContent.DataRoot.Replace('\\', '/').Replace("/Assets/_Project/Data", string.Empty) + "/";

        private static Blender2Library Library()
        {
            var library = Blender2Library.Load(Root);
            Assert.Greater(library.Count, 0, "Tools/Blender/Blender2/materials/library.json is committed");
            return library;
        }

        // ---- The library table ----

        [Test]
        public void TheLibraryHasItsTwentySevenMaterialsAndTwoTrimSheets()
        {
            var library = Library();
            Assert.AreEqual(29, library.Count, "QB-1 added leaf_litter");
            Assert.AreEqual(2, library.Entries.Count(e => e.IsTrim));
            foreach (var slot in new[] { "cobbles", "mud_packed", "mud_wet", "grass", "gravel", "mine_rock", "mine_rock_wet", "plaster_clean", "oak_weathered", "slate_roof", "trim_timber", "trim_stone" })
            {
                Assert.IsTrue(library.Has(slot), slot);
            }
        }

        [TestCase("cobbles", 4f, 0.25f)]
        [TestCase("plaster_whitewash", 4f, 0.25f)]
        [TestCase("elder_stone", 4f, 0.25f)]
        [TestCase("trim_timber", 4f, 0.25f)]
        [TestCase("oak_weathered", 2f, 0.5f)]
        [TestCase("iron_worn", 1f, 1f)]
        [TestCase("wool", 1f, 1f)]
        public void TilingIsOneOverTheTileSize(string slot, float metres, float tiling)
        {
            var entry = Library().Get(slot);
            Assert.AreEqual(metres, entry.TileMetres, 0.0001f);
            Assert.AreEqual(tiling, entry.Tiling, 0.0001f);
        }

        [Test]
        public void ImportSizesFitALaptop()
        {
            var library = Library();
            Assert.AreEqual(1024, library.Get("cobbles").ImportSize, "a 4 m tile at 256 px a metre");
            Assert.AreEqual(512, library.Get("oak_new").ImportSize);
            Assert.AreEqual(512, library.Get("brass").ImportSize);
            Assert.AreEqual(2048, library.Get("trim_timber").ImportSize, "a trim sheet is an atlas of bands: it keeps its pixels");
            Assert.IsTrue(library.Entries.All(e => e.ImportSize <= 2048));
        }

        [Test]
        public void ParsingReadsTileSizeKindAndMeanColour()
        {
            var library = Blender2Library.Parse(
                "{ \"moss\": { \"tile_m\": 2.0, \"kind\": \"ground\", \"base_mean\": [0.2, 0.4, 0.1] } }",
                "{ \"trim_bone\": { \"tile_m\": 4, \"kind\": \"trim\" } }");
            Assert.AreEqual(2, library.Count);
            Assert.AreEqual(0.5f, library.TilingOf("moss"), 0.0001f);
            Assert.AreEqual("ground", library.Get("moss").Kind);
            Assert.AreEqual(0.4f, library.Get("moss").MeanGreen, 0.0001f);
            Assert.IsTrue(library.Get("trim_bone").IsTrim);
            Assert.IsFalse(library.Has("oak"));
            Assert.AreEqual(1f, library.TilingOf("oak"), "an unknown slot is not stretched");
        }

        [Test]
        public void AnEntryWithoutATileSizeIsAnError()
        {
            Assert.Throws<FormatException>(() => Blender2Library.Parse("{ \"moss\": { \"kind\": \"ground\" } }", null));
        }

        [Test]
        public void WithoutTheTableTheLibraryIsEmpty()
        {
            Assert.AreEqual(0, Blender2Library.Load(Root + "no-such-folder/").Count);
        }

        // ---- Names and the fallback ----

        [Test]
        public void ANewPieceIsUsedOnlyWhenItsFilesAreHere()
        {
            var here = new HashSet<string>
            {
                Blender2Names.ModelPath("Town", "cottage_a"), Blender2Names.PrefabPath("Town", "cottage_a"),
                Blender2Names.ModelPath("Elder", "elder_arch"), // copied, but the importer hasn't run: no prefab yet
            };
            Assert.AreEqual("Town", Blender2Names.SetOf("cottage_a", here.Contains));
            Assert.AreEqual(Blender2Names.PrefabPath("Town", "cottage_a"), Blender2Names.FindPrefab("cottage_a", here.Contains));
            Assert.IsNull(Blender2Names.FindPrefab("elder_arch", here.Contains), "a model without its prefab falls back to the old piece");
            Assert.IsNull(Blender2Names.FindPrefab("chapel", here.Contains));
            Assert.IsNull(Blender2Names.FindModel("chapel", here.Contains));
        }

        [Test]
        public void OnAFreshCloneEveryPieceFallsBackToTheOldKit()
        {
            foreach (var piece in new[] { "cottage_a", "stall_cloth", "elder_arch", "oak_tree", "barrel", "strongbox", "signpost_fingerpost", "ore_cart" })
            {
                Assert.IsNull(Blender2Names.FindPrefab(piece, _ => false), piece);
                Assert.IsNull(Blender2Names.FindModel(piece, _ => false), piece);
            }
        }

        [Test]
        public void TheStorySetsMarketStallsBecomeTheMarketsStalls()
        {
            Assert.AreEqual("stall_cloth", Blender2Names.NewName("market_stall_cloth"));
            Assert.AreEqual("stall_produce", Blender2Names.NewName("market_stall_produce"));
            Assert.AreEqual("stall_tools", Blender2Names.NewName("market_stall_tools"));
            Assert.AreEqual("barrel", Blender2Names.NewName("barrel"));

            var here = new HashSet<string> { Blender2Names.ModelPath("Market", "stall_tools"), Blender2Names.PrefabPath("Market", "stall_tools") };
            Assert.AreEqual(Blender2Names.PrefabPath("Market", "stall_tools"), Blender2Names.FindPrefab("market_stall_tools", here.Contains));
            Assert.IsNull(Blender2Names.FindPrefab("market_stall_cloth", here.Contains));
        }

        [Test]
        public void NewFilesNeverLandOnTheOldTrackedPieces()
        {
            foreach (var set in Blender2Names.Sets)
            {
                StringAssert.StartsWith("Assets/_Project/Art/Generated/Blender/b2-", Blender2Names.ModelFolder(set));
                StringAssert.StartsWith("Assets/_Project/Art/Generated/Prefabs/Blender2/", Blender2Names.PrefabPath(set, "x"));
                Assert.AreNotEqual($"Assets/_Project/Art/Generated/{set}/x.fbx", Blender2Names.ModelPath(set, "x"));
            }

            // A Y-1 test holds every material under Art/Generated/Blender to the old painted shader: ours live elsewhere.
            StringAssert.DoesNotStartWith(Blender2Names.AssetRoot + "/", Blender2Names.MaterialFolder("Town"));
            StringAssert.DoesNotStartWith(Blender2Names.AssetRoot + "/", Blender2Names.LibraryMaterialFolder);
            StringAssert.DoesNotStartWith(Blender2Names.AssetRoot + "/", Blender2Names.GroundMaterialFolder);
        }

        [Test]
        public void StatesOfOldPiecesBlockAsThosePiecesDo()
        {
            Assert.AreEqual("ward_stone_hero", Blender2Names.CollidesLike["ward_stone_hero_mended"]);
            Assert.AreEqual("strongbox", Blender2Names.CollidesLike["evidence_chest_open"]);
        }

        // ---- Material slots ----

        private static readonly Dictionary<string, string> Maps = new Dictionary<string, string>
        {
            ["town_detail"] = "Town", ["elder_detail"] = "Elder", ["nature_foliage"] = "Nature", ["oak_tree_bark"] = "Nature",
            ["cart"] = "Dressing", ["torch_dropped_lit"] = "Props", ["lantern_hanging"] = "Mine", ["touched_miner"] = "Figures",
            ["boulder"] = "Nature",
        };

        private static readonly HashSet<string> EmissionMaps = new HashSet<string> { "town_detail", "elder_detail", "torch_dropped_lit", "lantern_hanging", "touched_miner" };

        private static readonly string[] AllSlots =
        {
            "plaster_clean", "trim_timber", "town_detail", "town_glow", "elder_stone", "elder_detail", "elder_glow", "elder_frost", "nature_foliage",
            "oak_tree_bark", "M_cart", "M_torch_dropped_lit", "lantern_hanging", "lantern_hanging_glow", "touched_miner", "touched_miner_glow", "touched_miner_frost", "boulder",
        };

        private static Blender2Slot Resolve(string slot, string set, bool colours)
        {
            return Blender2Slots.Resolve(slot, set, Library(), b => Maps.TryGetValue(b, out var s) ? s : null, EmissionMaps.Contains, AllSlots, colours);
        }

        [Test]
        public void ALibrarySlotIsSharedTiledAndWornWhereTheMeshCarriesWear()
        {
            var plaster = Resolve("plaster_clean", "Town", true);
            Assert.AreEqual(Blender2SlotKind.Library, plaster.Kind);
            Assert.AreEqual("materials", plaster.TextureSet);
            Assert.AreEqual(0.25f, plaster.Tiling, 0.0001f);
            Assert.AreEqual(Blender2ColourLayer.Wear, plaster.Colours);
            Assert.IsFalse(plaster.Emission);

            // A mesh with no colour layer reads as white in the shader: fully worn. So no wear without the layer.
            Assert.AreEqual(Blender2ColourLayer.None, Resolve("plaster_clean", "Story", false).Colours);
        }

        [Test]
        public void GlowAndFrostSitOnTheirAtlasAndAreTheOnlyAtlasPartsThatEmit()
        {
            var detail = Resolve("town_detail", "Town", true);
            Assert.AreEqual(Blender2SlotKind.Atlas, detail.Kind);
            Assert.IsFalse(detail.Emission, "the atlas has an Emission map, but only the glow part may use it");

            var windows = Resolve("town_glow", "Town", true);
            Assert.AreEqual("town_detail", windows.TextureBase);
            Assert.IsTrue(windows.Emission);
            Assert.AreEqual(Blender2Slots.WindowGlow, windows.EmissionStrength);

            var ward = Resolve("elder_glow", "Elder", true);
            Assert.AreEqual("elder_detail", ward.TextureBase);
            Assert.AreEqual(Blender2Slots.WardGlow, ward.EmissionStrength);
            Assert.AreEqual(Blender2Slots.FrostGlow, Resolve("elder_frost", "Elder", true).EmissionStrength);
            Assert.AreEqual("elder_glow", ward.MaterialName, "its own material, so the stone beside it stays dark");
        }

        [Test]
        public void ABakedPropHasOneMaterialOfItsOwn()
        {
            var cart = Resolve("M_cart", "Dressing", false);
            Assert.AreEqual(Blender2SlotKind.Piece, cart.Kind);
            Assert.AreEqual("cart", cart.MaterialName);
            Assert.AreEqual("Dressing", cart.TextureSet);
            Assert.AreEqual(1f, cart.Tiling);
            Assert.IsFalse(cart.Emission);
            Assert.AreEqual(Blender2ColourLayer.None, cart.Colours);
        }

        [Test]
        public void AFlameBakedIntoAPropEmits_ButALanternsBodyLeavesItToItsGlowPart()
        {
            var torch = Resolve("M_torch_dropped_lit", "Props", false);
            Assert.IsTrue(torch.Emission);
            Assert.AreEqual(Blender2Slots.FlameGlow, torch.EmissionStrength);

            Assert.IsFalse(Resolve("lantern_hanging", "Mine", false).Emission);
            var flame = Resolve("lantern_hanging_glow", "Mine", false);
            Assert.IsTrue(flame.Emission);
            Assert.AreEqual("lantern_hanging", flame.TextureBase);
            Assert.AreEqual(Blender2Slots.WindowGlow, flame.EmissionStrength, "a lamp, not ward-light");

            Assert.AreEqual(Blender2Slots.WardGlow, Resolve("touched_miner_glow", "Figures", false).EmissionStrength);
            Assert.AreEqual(Blender2Slots.FrostGlow, Resolve("touched_miner_frost", "Figures", false).EmissionStrength);
        }

        [Test]
        public void FoliageIsCutOutTwoSidedAndSways_RocksWear()
        {
            var leaves = Resolve("nature_foliage", "Nature", true);
            Assert.IsTrue(leaves.AlphaClip);
            Assert.IsTrue(leaves.DoubleSided);
            Assert.AreEqual(Blender2ColourLayer.Sway, leaves.Colours);
            Assert.AreEqual(Blender2ColourLayer.Sway, Resolve("oak_tree_bark", "Nature", true).Colours);
            var boulder = Resolve("boulder", "Nature", true);
            Assert.AreEqual(Blender2ColourLayer.Wear, boulder.Colours);
            Assert.IsFalse(boulder.AlphaClip);
        }

        [Test]
        public void ASlotWithNoMapsIsUnknown()
        {
            Assert.AreEqual(Blender2SlotKind.Unknown, Resolve("M_mystery", "Props", false).Kind);
        }

        // ---- Ground ----

        private static float[][] Means()
        {
            var library = Library();
            return Blender2GroundMix.Layers.Select(library.Get).Select(e => new[] { e.MeanRed, e.MeanGreen, e.MeanBlue }).ToArray();
        }

        [Test]
        public void TheGroundLayersAndEverySurfaceAreInTheLibrary()
        {
            var library = Library();
            foreach (var layer in Blender2GroundMix.Layers)
            {
                Assert.IsTrue(library.Has(layer), layer);
            }

            foreach (var surface in Blender2Surfaces.All)
            {
                Assert.IsTrue(library.Has(surface.Base), surface.Name + ": " + surface.Base);
                Assert.IsTrue(surface.Patch == null || library.Has(surface.Patch), surface.Name + ": " + surface.Patch);
                Assert.IsTrue(surface.Patch == null || (surface.PatchAmount > 0f && surface.PatchAmount < 1f), surface.Name);
                // One world-space tile size for a surface's layers, so nothing swims against its neighbour. QB-1: the
                // Lucky Strike's boards are timber (2 m planks) on a floor that meets no other ground, so they keep timber's tile.
                Assert.AreEqual(surface.Name == "Tavern Floorboards" ? 0.5f : 0.25f, library.TilingOf(surface.Base), 0.0001f, surface.Name);
            }

            Assert.AreEqual(Blender2Surfaces.All.Length, Blender2Surfaces.All.Select(s => s.Name).Distinct().Count());
            Assert.IsNotNull(Blender2Surfaces.Find("Mine Floor"));
            Assert.IsNull(Blender2Surfaces.Find("Kit Paint"));
        }

        // The scene builders' own ground colours (GreyboxBuilder.Silverdell.cs and BurntMill.cs).
        [TestCase(0.30f, 0.37f, 0.22f, "Grass")]   // village green
        [TestCase(0.34f, 0.40f, 0.24f, "Grass")]   // lighter turf
        [TestCase(0.40f, 0.33f, 0.24f, "Mud")]     // trodden earth at the Lucky Strike's front
        [TestCase(0.36f, 0.29f, 0.21f, "Mud")]     // the Diggings' packed mud
        [TestCase(0.20f, 0.16f, 0.12f, "WetMud")]  // a puddle's dark rim
        [TestCase(0.50f, 0.46f, 0.40f, "Gravel")]  // the manor drive
        [TestCase(0.36f, 0.34f, 0.31f, "Gravel")]  // bare hillside rock
        public void APaintedColourPicksItsLayer(float red, float green, float blue, string expected)
        {
            var mix = Blender2GroundMix.FromPaint(red, green, blue);
            var weights = new Dictionary<string, float> { ["Grass"] = mix.Grass, ["Mud"] = mix.Mud, ["WetMud"] = mix.WetMud, ["Gravel"] = mix.Gravel };
            Assert.AreEqual(expected, weights.OrderByDescending(w => w.Value).First().Key, string.Join(", ", weights.Select(w => $"{w.Key} {w.Value:0.00}")));
            Assert.AreEqual(1f, weights.Values.Sum(), 0.001f);
            Assert.IsTrue(weights.Values.All(w => w >= 0f && w <= 1f));
        }

        [Test]
        public void AHillsideTurnsToStoneAsItClimbs()
        {
            var foot = Blender2GroundMix.FromPaint(0.30f, 0.37f, 0.22f, 0f);
            var half = Blender2GroundMix.FromPaint(0.30f, 0.37f, 0.22f, 0.5f);
            var top = Blender2GroundMix.FromPaint(0.30f, 0.37f, 0.22f, 1f);
            Assert.Less(foot.Gravel, half.Gravel);
            Assert.AreEqual(1f, top.Gravel, 0.001f);
            Assert.AreEqual(0f, top.Grass, 0.001f);
        }

        [Test]
        public void TheTintLeansTowardThePaintedColourAndStaysInRange()
        {
            var means = Means();
            var plain = Blender2GroundMix.FromPaint(0.30f, 0.37f, 0.22f);
            Assert.AreEqual(1f, plain.TintRed);
            Assert.AreEqual(1f, plain.TintGreen);

            var dark = Blender2GroundMix.FromPaint(0.15f, 0.2f, 0.1f, 0f, means);
            var bright = Blender2GroundMix.FromPaint(0.45f, 0.55f, 0.3f, 0f, means);
            Assert.Less(dark.TintGreen, bright.TintGreen);
            foreach (var mix in new[] { dark, bright, Blender2GroundMix.FromPaint(0f, 0f, 0f, 0f, means), Blender2GroundMix.FromPaint(1f, 1f, 1f, 0f, means) })
            {
                foreach (var tint in new[] { mix.TintRed, mix.TintGreen, mix.TintBlue })
                {
                    Assert.GreaterOrEqual(tint, 0.55f);
                    Assert.LessOrEqual(tint, 1.45f);
                }
            }
        }

        // ---- The copy step ----

        [Test]
        public void TheCopyScriptIsCommittedAndWritesOnlyToItsOwnFolders()
        {
            var script = File.ReadAllText(Root + "Tools/Blender/import_blender2.js");
            StringAssert.Contains("Tools/Blender/Blender2", script);
            StringAssert.Contains("b2-", script);
            Assert.IsTrue(File.Exists(Root + "Tools/Blender/import_blender2.sh"));
            Assert.IsTrue(File.Exists(Root + Blender2Names.LibraryJson));
            Assert.IsTrue(File.Exists(Root + Blender2Names.TrimsJson));
        }
    }
}
