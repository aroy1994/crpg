using System.Linq;
using Crpg.Data;
using Crpg.Game.Maps;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// DD-2: the world atlas. The layers nest, each zoom target is the next layer, names fall on the levels they're
    /// written for, and the Thornvale's miles (the coordinates the travel and Holdings maps will share) turn into
    /// world-map positions and back. The content test checks the imported atlas against GD's own position files.
    /// </summary>
    public class AtlasTests
    {
        private static AtlasData Sample()
        {
            return new AtlasData
            {
                Id = "atlas.test",
                Here = "silverdell",
                Layers =
                {
                    new AtlasLayerData { Id = "world", Image = "w", X = 0, Y = 0, Width = 4096, Height = 2048, PixelWidth = 4096, PixelHeight = 2048 },
                    new AtlasLayerData { Id = "empire", Image = "e", X = 1550, Y = 410, Width = 184, Height = 120, PixelWidth = 4096, PixelHeight = 4096 },
                    new AtlasLayerData { Id = "thornvale", Image = "t", X = 1596.01f, Y = 466.7f, Width = 40f / 4.01f, Height = 28f / 6.08f, PixelWidth = 4096, PixelHeight = 2867, Miles = 40 },
                },
                Places =
                {
                    new AtlasPlaceData { Id = "silverdell", Name = "Silverdell", X = 1603.74f, Y = 469f, MinLevel = 1, MaxLevel = 2 },
                    new AtlasPlaceData { Id = "eruvia", Name = "Eruvia", X = 2400, Y = 250, MinLevel = 0, MaxLevel = 0 },
                },
            };
        }

        [Test]
        public void ASampleAtlas_ChecksOut()
        {
            CollectionAssert.IsEmpty(Sample().CheckFields().ToList());
        }

        [Test]
        public void ALayerOutsideTheOneBefore_IsReported()
        {
            var atlas = Sample();
            atlas.Layers[2].X = 100;
            Assert.IsTrue(atlas.CheckFields().Any(p => p.Contains("thornvale")));
        }

        [Test]
        public void ClickingTheMarkedArea_ZoomsToTheNextLevel_AndNowhereElse()
        {
            var atlas = new WorldAtlas(Sample());
            var (left, top, right, bottom) = atlas.ChildRect(0).Value;
            Assert.AreEqual(1, atlas.ZoomTargetAt(0, (left + right) / 2f, (top + bottom) / 2f));
            Assert.AreEqual(-1, atlas.ZoomTargetAt(0, 0.1f, 0.9f));
            Assert.IsNull(atlas.ChildRect(2), "the last level has nothing inside it");
            Assert.AreEqual(-1, atlas.ZoomTargetAt(2, 0.5f, 0.5f));
        }

        [Test]
        public void Names_ShowOnlyOnTheirLevels()
        {
            var atlas = new WorldAtlas(Sample());
            CollectionAssert.AreEqual(new[] { "eruvia" }, atlas.PlacesAt(0).Select(p => p.place.Id).ToArray());
            CollectionAssert.AreEqual(new[] { "silverdell" }, atlas.PlacesAt(1).Select(p => p.place.Id).ToArray());
            CollectionAssert.AreEqual(new[] { "silverdell" }, atlas.PlacesAt(2).Select(p => p.place.Id).ToArray());
        }

        [Test]
        public void ThornvaleMiles_TurnIntoWorldPositions_AndBack()
        {
            var thornvale = Sample().Layers[2];

            // GD's Silverdell: 31 mi from the west edge, 14 from the north; world pixel (1603.74, 469) in the layout.
            var (x, y) = WorldAtlas.FromMiles(thornvale, 31f, 14f);
            Assert.AreEqual(1603.74f, x, 0.02f);
            Assert.AreEqual(469f, y, 0.05f);
            var (east, south) = WorldAtlas.ToMiles(thornvale, x, y);
            Assert.AreEqual(31f, east, 0.001f);
            Assert.AreEqual(14f, south, 0.001f);
        }

        [Test]
        public void TheImportedAtlas_StacksFourLevels_WithSilverdellOnEveryOneItShouldBe()
        {
            var atlas = TestContent.Loaded.Registry.OfType<AtlasData>().Single();
            CollectionAssert.IsEmpty(atlas.CheckFields().ToList());
            var world = new WorldAtlas(atlas);
            CollectionAssert.AreEqual(new[] { "world", "west", "empire", "thornvale" }, atlas.Layers.Select(l => l.Id).ToArray());
            Assert.AreEqual("silverdell", world.Here.Id, "You are here: Silverdell");
            for (var level = 0; level < world.LevelCount; level++)
            {
                var (u, v) = world.ToLayer(level, world.Here.X, world.Here.Y);
                Assert.That(u, Is.InRange(0f, 1f), world.Layer(level).Id);
                Assert.That(v, Is.InRange(0f, 1f), world.Layer(level).Id);
            }

            var thornvale = world.Layer(3);
            var (east, south) = WorldAtlas.ToMiles(thornvale, world.Here.X, world.Here.Y);
            Assert.AreEqual(31f, east, 0.01f, "Silverdell's miles come from thornvale_places.json");
            Assert.AreEqual(14f, south, 0.01f);
            Assert.IsTrue(world.PlacesAt(3).Any(p => p.place.Name == "Burnt Mill"), "Thornvale places are on its layer");
            Assert.IsTrue(world.PlacesAt(2).Any(p => p.place.Name == "Kingsbridge"), "towns are on the Empire's layer");
            Assert.IsFalse(atlas.Places.Any(p => p.Name.Contains("Vaelthas")), "never the Prisoner's name");
        }
    }
}
