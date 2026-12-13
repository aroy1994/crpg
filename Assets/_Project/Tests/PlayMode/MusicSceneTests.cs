using System.Collections;
using System.Linq;
using Crpg.Game.Audio;
using Crpg.Unity.Audio;
using Crpg.Unity.Combat;
using Crpg.Unity.Exploration;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// W-2: music plays and changes by situation in a quick run of the opening, Silverdell (by day, at dusk, in the Lucky
    /// Strike) and the mine (exploring, then in a fight), always through the mixer's Music group; and each of the five
    /// Options sliders moves its own mixer volume.
    /// </summary>
    public class MusicSceneTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            SaveFolderSetup.UseTestOptions();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameSession.Clear();
            SaveFolderSetup.UseTestOptions();
            yield return null;
        }

        /// <summary>The director has picked <paramref name="cue"/> and a clip of it is on the active music source, routed to Music.</summary>
        private static IEnumerator ExpectMusic(string cue, string where)
        {
            var start = Time.realtimeSinceStartup;
            while (AudioDirector.Instance?.CurrentMusic != cue && Time.realtimeSinceStartup - start < 6f)
            {
                yield return null;
            }

            var director = AudioDirector.Instance;
            Assert.AreEqual(cue, director.CurrentMusic, where);
            var source = director.ActiveMusicSource;
            Assert.IsNotNull(source.clip, $"{where}: a clip of {cue} is loaded");
            Assert.AreEqual(AudioDirector.MusicGroup, source.outputAudioMixerGroup?.name, $"{where}: through the mixer's Music group");
            if (!Application.isBatchMode)
            {
                Assert.IsTrue(source.isPlaying, $"{where}: and playing");
            }

            Debug.Log($"MUSIC {where}: {cue} = {source.clip.name}");
        }

        private static void WalkInto(string areaId)
        {
            var zone = Object.FindObjectsByType<AreaZone>(FindObjectsSortMode.None).First(z => z.AreaId == areaId);
            foreach (var member in Object.FindAnyObjectByType<PartyController>().Members)
            {
                member.Agent.Warp(zone.transform.position);
            }
        }

        [UnityTest]
        public IEnumerator Music_ChangesBySituation_ThroughTheMixer()
        {
            // The opening: the Deepdelve road.
            var party = MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Opening, SceneNames.NewGameSpawn);
            yield return ExpectMusic(AudioIds.MusicTownDay, "the opening");

            // Silverdell by day, then at dusk, then inside the Lucky Strike.
            party.Clock.Advance(Crpg.Game.Exploration.TimeOfDay.MinutesUntilHour(party.Clock.Minutes, 12));
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return ExpectMusic(AudioIds.MusicTownDay, "Silverdell at noon");
            party.Clock.Advance(Crpg.Game.Exploration.TimeOfDay.MinutesUntilHour(party.Clock.Minutes, 19));
            yield return ExpectMusic(AudioIds.MusicTownDusk, "Silverdell at dusk");
            WalkInto("area.lucky-strike");
            yield return ExpectMusic(AudioIds.MusicTavern, "the Lucky Strike");

            // The mine, then a fight there.
            party.Flags.Set("flag.m2-leads-done", true);
            yield return MainQuestTownSceneTests.Go(SceneNames.MineUpperWorkings, null);
            yield return ExpectMusic(AudioIds.MusicMine, "the Upper Workings");
            // The fight the smoke test uses: the vermin nest, whose creatures are about from the start.
            var marker = Object.FindObjectsByType<EncounterMarker>(FindObjectsSortMode.None).First(m => m.EncounterId == "encounter.mine-vermin-nest");
            var combat = Object.FindAnyObjectByType<CombatController>();
            combat.StartCombat("W-2 test", marker);
            yield return null;
            Assert.IsTrue(combat.InCombat, "the fight started");
            var threat = Crpg.Unity.Content.ContentSource.Registry.Get<Crpg.Data.EncounterData>(marker.EncounterId).Threat;
            var fight = threat == "severe" || threat == "extreme" ? AudioIds.MusicSevereCombat : AudioIds.MusicCombat;
            yield return ExpectMusic(fight, $"a fight in the mine ({threat})");
        }

        [Test]
        public void EachSlider_MovesItsOwnMixerVolume()
        {
            var mixer = AudioVolumes.Mixer;
            Assert.IsNotNull(mixer, "Resources/Audio/GameMixer");
            var audio = OptionsService.Current.Audio;
            var sliders = new System.Action<float>[] { v => audio.Master = v, v => audio.Music = v, v => audio.Effects = v, v => audio.Voice = v, v => audio.Ambient = v };
            for (var i = 0; i < sliders.Length; i++)
            {
                foreach (var s in sliders)
                {
                    s(1f);
                }

                sliders[i](0f);
                AudioVolumes.Apply(audio);
                for (var j = 0; j < AudioVolumes.Parameters.Length; j++)
                {
                    Assert.IsTrue(mixer.GetFloat(AudioVolumes.Parameters[j], out var db), AudioVolumes.Parameters[j] + " is exposed");
                    Assert.AreEqual(i == j ? -80f : 0f, db, 0.01f, $"slider {i} at 0: {AudioVolumes.Parameters[j]}");
                }
            }

            foreach (var s in sliders)
            {
                s(1f);
            }

            AudioVolumes.Apply(audio);
        }
    }
}
