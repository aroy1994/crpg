using System.Linq;
using System.Reflection;
using Crpg.Data;
using Crpg.Game.Audio;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Audio;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>U-6: music by situation, the cue data, and the mixer's groups and exposed volumes.</summary>
    public class AudioTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static MusicSituation Town(int hour) => new MusicSituation
        {
            AreaMusic = AudioIds.MusicTownDay,
            AreaMusicDusk = AudioIds.MusicTownDusk,
            ClockMinutes = (24 * 60 * 3) + (hour * 60),
        };

        [TestCase(12, "audio.music.town-day")]
        [TestCase(5, "audio.music.town-dusk")]
        [TestCase(6, "audio.music.town-day")]
        [TestCase(18, "audio.music.town-dusk")]
        [TestCase(23, "audio.music.town-dusk")]
        public void TownMusic_FollowsTheClock(int hour, string expected)
        {
            Assert.AreEqual(expected, MusicChooser.Choose(Town(hour)));
        }

        [Test]
        public void TheOrder_OverrideThenDreamThenFightThenArea()
        {
            var s = Town(12);
            s.InCombat = true;
            s.Threat = "moderate";
            Assert.AreEqual(AudioIds.MusicCombat, MusicChooser.Choose(s));
            s.Threat = "severe";
            Assert.AreEqual(AudioIds.MusicSevereCombat, MusicChooser.Choose(s));
            s.Threat = "extreme";
            Assert.AreEqual(AudioIds.MusicSevereCombat, MusicChooser.Choose(s));
            s.InDream = true;
            Assert.AreEqual(AudioIds.MusicDream, MusicChooser.Choose(s));
            s.Override = AudioIds.MusicTitle;
            Assert.AreEqual(AudioIds.MusicTitle, MusicChooser.Choose(s));
        }

        [Test]
        public void AnAreaWithoutDuskMusic_KeepsItsDayMusic_AndNoMusicIsSilence()
        {
            var s = Town(22);
            s.AreaMusicDusk = null;
            Assert.AreEqual(AudioIds.MusicTownDay, MusicChooser.Choose(s));
            Assert.IsNull(MusicChooser.Choose(new MusicSituation()));
        }

        [Test]
        public void EveryAudioId_HasACue_OfTheRightKind()
        {
            var ids = typeof(AudioIds).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.IsLiteral && f.FieldType == typeof(string)).Select(f => (string)f.GetRawConstantValue())
                .Concat(AudioIds.SpellImpactTypes.Select(AudioIds.SpellImpact)).ToList();
            Assert.That(ids.Count, Is.GreaterThan(20));
            foreach (var id in ids)
            {
                Assert.IsTrue(Registry.TryGet<AudioCueData>(id, out var cue), id);
                var kind = id.Split('.')[1];
                Assert.AreEqual(kind == "sfx" ? "effect" : kind, cue.Kind, id);
            }

            Assert.AreEqual("audio.sfx.spell-force", AudioIds.SpellImpact("piercing"), "physical spells use force's sound");
        }

        [Test]
        public void TheStoryAreas_HaveMusicAndAmbience()
        {
            foreach (var area in Registry.OfType<AreaData>().Where(a => !a.Id.StartsWith("area.test-")))
            {
                // FF-9: the graveyard is silent by design (no music, only its ambience).
                if (area.Id != "area.dell-graveyard")
                {
                    Assert.IsFalse(string.IsNullOrEmpty(area.Music), area.Id);
                }

                Assert.IsFalse(string.IsNullOrEmpty(area.Ambience), area.Id);
            }

            Assert.AreEqual(AudioIds.MusicTownDusk, Registry.Get<AreaData>("area.silverdell-diggings").MusicDusk);
            Assert.AreEqual(AudioIds.MusicTavern, Registry.Get<AreaData>("area.lucky-strike").Music);
        }

        [Test]
        public void TheMixer_HasItsFiveGroups_AndExposedVolumes()
        {
            var mixer = Resources.Load<AudioMixer>("Audio/GameMixer");
            Assert.IsNotNull(mixer, "Assets/Resources/Audio/GameMixer.mixer");
            foreach (var group in new[] { "Master", "Music", "Effects", "Voice", "Ambient" })
            {
                Assert.IsTrue(mixer.FindMatchingGroups(group).Any(g => g.name == group), group);
            }

            foreach (var parameter in new[] { "MasterVolume", "MusicVolume", "EffectsVolume", "VoiceVolume", "AmbientVolume" })
            {
                Assert.IsTrue(mixer.GetFloat(parameter, out _), parameter);
            }
        }
    }
}
