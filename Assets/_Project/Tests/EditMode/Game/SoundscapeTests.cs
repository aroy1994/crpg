using System.Linq;
using Crpg.Data;
using Crpg.Game.Audio;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// FF-9: every outdoor area has its own soundscape by day and the town ones by night; the graveyard is silent on
    /// purpose; night music is quieter; the crowd murmur follows how many people are near.
    /// </summary>
    public class SoundscapeTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static SoundscapeSettingsData Settings => Registry.OfType<SettingsData>().Select(s => s.Soundscape).Single(s => s != null);

        [Test]
        public void TheSettings_Load_AndCheckClean()
        {
            Assert.That(Settings.Check(), Is.Empty);
            Assert.That(Registry.TryGet<AudioCueData>(Settings.CrowdCue, out var crowd), Is.True);
            Assert.That(crowd.Clips, Is.Not.Empty);
            Assert.That(Settings.DialogueDuck, Is.LessThan(1), "music sits under talk");
            Assert.That(Settings.NightMusicVolume, Is.LessThan(1), "quieter at night");
        }

        [TestCase(20, false)]
        [TestCase(21, true)]
        [TestCase(0, true)]
        [TestCase(4, true)]
        [TestCase(5, false)]
        [TestCase(12, false)]
        public void Night_WrapsPastMidnight(int hour, bool night)
        {
            Assert.That(Settings.IsNight(hour), Is.EqualTo(night));
        }

        [Test]
        public void TheCrowd_SwellsWithThePeopleNear()
        {
            var s = Settings;
            Assert.That(s.CrowdShare(0), Is.Zero);
            Assert.That(s.CrowdShare(s.CrowdFrom - 1), Is.Zero, "two people aren't a crowd");
            Assert.That(s.CrowdShare(s.CrowdFrom), Is.GreaterThan(0));
            Assert.That(s.CrowdShare(s.CrowdFull - 1), Is.GreaterThan(s.CrowdShare(s.CrowdFrom)));
            Assert.That(s.CrowdShare(s.CrowdFull), Is.EqualTo(1));
            Assert.That(s.CrowdShare(s.CrowdFull * 3), Is.EqualTo(1));
        }

        [Test]
        public void EveryOutdoorArea_SoundsLikeItself()
        {
            string Ambience(string area) => Registry.Get<AreaData>(area).Ambience;
            Assert.That(Ambience("area.dell-fields"), Is.EqualTo("audio.ambience.fields"));
            Assert.That(Ambience("area.dellwood"), Is.EqualTo("audio.ambience.woods"));
            Assert.That(Ambience("area.silverrun"), Is.EqualTo("audio.ambience.riverside"));
            Assert.That(Ambience("area.mine-hill"), Is.EqualTo("audio.ambience.mine-hill"));
            foreach (var town in new[] { "area.silverdell-diggings", "area.silverdell-old-dell", "area.silverdell-outskirts", "area.dell-graveyard" })
            {
                var area = Registry.Get<AreaData>(town);
                Assert.That(area.Ambience, Is.EqualTo("audio.ambience.town"), town);
                Assert.That(area.AmbienceNight, Is.EqualTo("audio.ambience.town-night"), town + " by night");
            }

            // Every area of a scene the party walks has an ambience; every cue it names exists with a clip.
            foreach (var area in Registry.OfType<AreaData>().Where(a => !a.Scene.StartsWith("Test_")))
            {
                Assert.That(area.Ambience, Is.Not.Null.And.Not.Empty, area.Id);
                foreach (var cue in new[] { area.Ambience, area.AmbienceNight, area.Music, area.MusicDusk, area.MusicNight }.Where(c => !string.IsNullOrEmpty(c)))
                {
                    Assert.That(Registry.Get<AudioCueData>(cue).Clips, Is.Not.Empty, area.Id + ": " + cue);
                }
            }
        }

        [Test]
        public void TheGraveyard_IsSilent_OnPurpose()
        {
            var graveyard = Registry.Get<AreaData>("area.dell-graveyard");
            var situation = new MusicSituation { AreaMusic = graveyard.Music, AreaMusicDusk = graveyard.MusicDusk, ClockMinutes = 12 * 60 };
            Assert.That(MusicChooser.Choose(situation), Is.Null, "no music among the graves");
            situation.InCombat = true;
            Assert.That(MusicChooser.Choose(situation), Is.EqualTo(AudioIds.MusicCombat), "a fight still has its music");
        }

        [Test]
        public void NightMusic_TakesOver_AtNight()
        {
            var situation = new MusicSituation { AreaMusic = "day", AreaMusicDusk = "dusk", AreaMusicNight = "night", ClockMinutes = 22 * 60, Night = true };
            Assert.That(MusicChooser.Choose(situation), Is.EqualTo("night"));
            situation.Night = false;
            Assert.That(MusicChooser.Choose(situation), Is.EqualTo("dusk"));
            situation.AreaMusicNight = null;
            situation.Night = true;
            Assert.That(MusicChooser.Choose(situation), Is.EqualTo("dusk"), "no night music: dusk's carries on");
        }
    }
}
