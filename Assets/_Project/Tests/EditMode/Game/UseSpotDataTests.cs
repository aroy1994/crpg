using System.Linq;
using Crpg.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// FF-A: every kind of use spot has its enter, idle and exit clips; every clip in the life list has an Animator
    /// state or a stand-in; every scene's use spots are well formed with unique ids; Silverdell has the smith's anvil
    /// and enough places to sit and lean for its people.
    /// </summary>
    public class UseSpotDataTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static AnimationLifeData Animation => Registry.OfType<SettingsData>().Select(s => s.WorldLife?.Animation).First(a => a != null);

        [Test]
        public void EveryKind_HasItsClips_AndEveryClipPlaysSomething()
        {
            Assert.That(Animation.Check(), Is.Empty);
            foreach (var kind in UseKinds.All)
            {
                var pose = Animation.Pose(kind);
                Assert.That(pose, Is.Not.Null, kind);
                Assert.That(pose.Doing, Is.Not.Empty, kind);
            }

            Assert.That(Animation.Clips.Count, Is.GreaterThanOrEqualTo(80), "the spec's clip list");
            Assert.That(Animation.Clips.Select(c => c.Group).Distinct(), Is.SupersetOf(new[] { "sit", "sleep", "lean", "work", "carry", "social", "small", "party", "children" }));
            foreach (var clip in Animation.Clips)
            {
                Assert.That(string.IsNullOrEmpty(clip.State) ? clip.StandIn : clip.State, Is.Not.Empty, clip.Id);
                Assert.That(clip.Mixamo, Is.Not.Empty, clip.Id + " needs its Mixamo search words");
                if (string.IsNullOrEmpty(clip.State))
                {
                    Assert.That(new[] { "kneel", "pray", "talk", "idle", "strike" }, Does.Contain(clip.StandIn), clip.Id);
                }
            }
        }

        [Test]
        public void EverySceneSpotSet_IsWellFormed()
        {
            var sets = Registry.OfType<UseSpotSetData>().ToList();
            Assert.That(sets.Select(s => s.Scene), Is.SupersetOf(new[] { "Silverdell", "Road_BurntMill", "Chapel_StWendel" }));
            foreach (var set in sets)
            {
                Assert.That(set.CheckFields(), Is.Empty, set.Id);
            }

            var ids = sets.SelectMany(s => s.Spots).Select(s => s.Id).ToList();
            Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Count), "use spot ids are unique");
        }

        [Test]
        public void Silverdell_HasTheSmithsAnvil_AndRoomToSitAndLean()
        {
            var spots = Registry.OfType<UseSpotSetData>().Where(s => s.Scene == "Silverdell").SelectMany(s => s.Spots).ToList();
            var anvil = spots.Single(s => s.Kind == UseKinds.Anvil);
            Assert.That(anvil.User, Is.EqualTo("person.durgan-ironvein"));
            Assert.That(spots.Count(s => UseKinds.Seats.Contains(s.Kind)), Is.GreaterThanOrEqualTo(30));
            Assert.That(spots.Count(s => s.Kind == UseKinds.Rail || s.Kind == UseKinds.Well), Is.GreaterThanOrEqualTo(5));
            Assert.That(spots.Any(s => s.Kind == UseKinds.Grave), Is.True);
            Assert.That(spots.Any(s => s.Kind == UseKinds.WashingStone), Is.True);
        }
    }
}
