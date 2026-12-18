using System.IO;
using Crpg.Game.World;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>EE-2: the ground cover bake's file format, and that every outdoor scene has a bake with cover in it.</summary>
    public class GroundCoverBakeTests
    {
        private static readonly string[] OutdoorScenes = { "Silverdell", "Road_BurntMill", "Opening_Deepdelve" };

        [Test]
        public void Bake_RoundTrips_PositionTurnSizeAndRank()
        {
            var bake = new GroundCoverBake();
            bake.Add("gc_grass_tuft", new GroundCoverBake.Clump { X = 12.5f, Y = 0.07f, Z = -30.25f, Yaw = 90f, Scale = 1.2f, Rank = 200 });
            bake.Add("gc_reeds", new GroundCoverBake.Clump { X = -1f, Y = 0f, Z = 2f, Yaw = 359f, Scale = 0.4f, Rank = 0 });

            var read = GroundCoverBake.Read(bake.Write());

            Assert.That(read.Count, Is.EqualTo(2));
            var tuft = read.Kinds["gc_grass_tuft"][0];
            Assert.That(tuft.X, Is.EqualTo(12.5f));
            Assert.That(tuft.Z, Is.EqualTo(-30.25f));
            Assert.That(tuft.Yaw, Is.EqualTo(90f).Within(1.5f), "turn kept to under 1.5°");
            Assert.That(tuft.Scale, Is.EqualTo(1.2f).Within(0.01f));
            Assert.That(tuft.Rank, Is.EqualTo(200));
            Assert.That(read.Kinds["gc_reeds"][0].Scale, Is.EqualTo(0.4f).Within(0.01f));
        }

        [Test]
        public void Read_RefusesAFileThatIsNotABake()
        {
            Assert.Throws<InvalidDataException>(() => GroundCoverBake.Read(System.Text.Encoding.ASCII.GetBytes("NOPE0000")));
        }

        [Test]
        public void EveryOutdoorScene_HasABakeWithCover()
        {
            foreach (var scene in OutdoorScenes)
            {
                var path = Path.Combine("Assets/_Project/Art/Generated/GroundCover/Bakes", scene + ".bytes");
                Assert.That(File.Exists(path), Is.True, scene + ": no bake");
                var bake = GroundCoverBake.Read(File.ReadAllBytes(path));
                Assert.That(bake.Count, Is.GreaterThan(2000), scene + ": too little cover");
                Assert.That(bake.Kinds.ContainsKey("gc_grass_tuft"), Is.True, scene + ": no grass");
            }

            var silverdell = GroundCoverBake.Read(File.ReadAllBytes("Assets/_Project/Art/Generated/GroundCover/Bakes/Silverdell.bytes"));
            // FF-0: Leaffall, so the fields are harvested: stubble strips and ploughland, not standing wheat.
            Assert.That(silverdell.Kinds.ContainsKey("gc_grass_dry"), Is.True, "Silverdell's fields have stubble");
            var mill = GroundCoverBake.Read(File.ReadAllBytes("Assets/_Project/Art/Generated/GroundCover/Bakes/Road_BurntMill.bytes"));
            Assert.That(mill.Kinds.ContainsKey("gc_reeds"), Is.True, "reeds along the mill stream");
        }
    }
}
