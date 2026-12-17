using System.Linq;
using Crpg.Data;
using Crpg.Game.Audio;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>DD-11: every new action and place has a sound, and the right one.</summary>
    public class FoleyTests
    {
        [TestCase("barrel", AudioIds.OpenBarrel)]
        [TestCase("writing_desk", AudioIds.OpenDrawer)]
        [TestCase("sack_tied", AudioIds.OpenSack)]
        [TestCase("satchel", AudioIds.OpenSack)]
        [TestCase("chest_wood", AudioIds.Chest)]
        [TestCase("strongbox_iron", AudioIds.Chest)]
        public void Containers_SoundLikeWhatTheyAre(string model, string cue) => Assert.AreEqual(cue, Foley.OpenCue(model));

        [Test]
        public void Pickups_SoundLikeWhatTheyAre()
        {
            Assert.AreEqual(AudioIds.Coins, Foley.PickupCue(new string[0], 40));
            Assert.AreEqual(AudioIds.PickupGlass, Foley.PickupCue(new[] { "item.potion-minor-healing" }, 0));
            Assert.AreEqual(AudioIds.PickupPaper, Foley.PickupCue(new[] { "item.letter-home" }, 0));
            Assert.AreEqual(AudioIds.PickupMetal, Foley.PickupCue(new[] { "item.shift-strongbox-key" }, 0));
            Assert.AreEqual(AudioIds.Loot, Foley.PickupCue(new[] { "item.dried-herbs" }, 0));
        }

        [Test]
        public void EveryNewCue_HasClips_ExceptTheListedChickens()
        {
            var registry = TestContent.Loaded.Registry;
            foreach (var id in new[]
            {
                AudioIds.FootstepMud, AudioIds.FootstepStraw, AudioIds.FootstepCobble, AudioIds.FootstepMine, AudioIds.OpenBarrel, AudioIds.OpenDrawer,
                AudioIds.OpenSack, AudioIds.PickupGlass, AudioIds.PickupPaper, AudioIds.PickupMetal, AudioIds.SearchBody, AudioIds.PlaceDogs,
                AudioIds.PlaceBakery, AudioIds.PlaceWind, AudioIds.PlaceRain, AudioIds.PlaceRainCanvas, AudioIds.PlaceMineDrip,
            })
            {
                var cue = registry.Get<AudioCueData>(id);
                Assert.IsNotEmpty(cue.Clips, id);
                Assert.That(cue.Volume, Is.LessThanOrEqualTo(0.8), id + " sits under dialogue");
            }
        }
    }
}
