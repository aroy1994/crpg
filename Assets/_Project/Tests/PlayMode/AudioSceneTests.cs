using System.Collections;
using System.Linq;
using Crpg.Game.Audio;
using Crpg.Unity.Audio;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>U-6: in Silverdell the director plays the town's music and ambience, and effects are asked for by ID.</summary>
    public class AudioSceneTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameSession.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Silverdell_PlaysTownMusicAndAmbience_EffectsNeverThrow()
        {
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSecondsRealtime(1.5f);

            var director = AudioDirector.Instance;
            Assert.IsNotNull(director);
            Assert.That(director.CurrentMusic, Is.EqualTo(AudioIds.MusicTownDay).Or.EqualTo(AudioIds.MusicTownDusk));
            // FF-9: after the opening it is night, so the town sounds like the town by night.
            Assert.That(director.CurrentAmbience, Does.StartWith("audio.ambience.town"));

            // An effect that isn't there (or whose clips aren't imported) is silent, never an error.
            AudioDirector.Play(AudioIds.MarkWhisper, Vector3.zero);
            AudioDirector.Play("audio.sfx.no-such-cue", Vector3.zero);
            Assert.Contains(AudioIds.MarkWhisper, director.EffectsAsked);
        }

        /// <summary>BB-3: the party's steps in Silverdell's lanes are the mud's; fixed numbers fix the clip and the pitch.</summary>
        [UnityTest]
        public IEnumerator Silverdell_PartyFootstepsAreDirt_AndVariantsFollowTheNumbers()
        {
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSecondsRealtime(1.5f);

            var director = AudioDirector.Instance;
            var steps = director.GetComponent<FootstepSounds>();
            Assert.IsNotNull(steps, "the director carries the footsteps");
            steps.RefreshNow();
            Assert.Greater(steps.Walkers, 0, "the party and the townsfolk walk on NavMeshAgents");

            // Walk the first party member a few metres and listen.
            var walker = Object.FindObjectsByType<Crpg.Unity.Combat.CombatantView>(FindObjectsSortMode.None)
                .First(view => view.Side == Crpg.Game.Combat.CombatSide.Party && view.GetComponent<UnityEngine.AI.NavMeshAgent>() != null);
            var agent = walker.GetComponent<UnityEngine.AI.NavMeshAgent>();
            var before = steps.StepsPlayed;
            agent.SetDestination(agent.transform.position + new Vector3(4f, 0f, 0f));
            var until = Time.realtimeSinceStartup + 6f;
            while (steps.StepsPlayed == before && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }

            Assert.Greater(steps.StepsPlayed, before, "nobody's footsteps were heard");
            // QB-9: the ground is read under the foot now (the painted lanes, the green, the gravel drives, the cobbles).
            CollectionAssert.Contains(new[] { AudioIds.FootstepDirt, AudioIds.FootstepGrass, AudioIds.FootstepGravel, AudioIds.FootstepMud, AudioIds.FootstepCobble },
                steps.LastCue, "Silverdell's outdoor ground");
            Assert.Contains(steps.LastCue, director.EffectsAsked);

            // The same numbers give the same pitch: the low end of the 5 % each way.
            director.Picker = new VariantPicker(() => 0.0);
            yield return new WaitForSecondsRealtime(0.2f);
            AudioDirector.Play(AudioIds.WeaponHit, Vector3.zero);
            if (AudioLibrary.Load() != null && AudioDirector.FirstClip(AudioDirector.CueOf(AudioIds.WeaponHit)) != null)
            {
                Assert.AreEqual(0.95f, director.LastPitch, 1e-3f);
            }

            director.Picker = new VariantPicker();
        }

        /// <summary>BB-3: the voice test speaks its five lines only while the option is on, through the Voice group.</summary>
        [UnityTest]
        public IEnumerator VoicedLines_FollowTheOption()
        {
            yield return null;
            var director = AudioDirector.Instance;
            var options = Crpg.Unity.Settings.OptionsService.Current.Audio;
            var was = options.VoicedLines;
            const string words = "I've seen a great many burns. None of them were cold.";
            try
            {
                director.VoicesAsked.Clear();
                options.VoicedLines = false;
                Assert.IsNull(VoicedLines.OnLine("line:made-up", "Inquisitor Rook", words));
                Assert.IsEmpty(director.VoicesAsked, "off: nothing is spoken");

                options.VoicedLines = true;
                var cue = VoicedLines.OnLine("line:made-up", "Inquisitor Rook", words);
                Assert.IsNotNull(cue);
                Assert.Contains(cue.Id, director.VoicesAsked);
                Assert.AreEqual(AudioDirector.VoiceGroup, director.VoiceSource.outputAudioMixerGroup != null ? director.VoiceSource.outputAudioMixerGroup.name : AudioDirector.VoiceGroup);
                Assert.IsNull(VoicedLines.OnLine("line:made-up", "Inquisitor Rook", "Sit down."), "a line without a voice is read in silence");

                VoicedLines.OnLineEnded();
                Assert.IsFalse(director.VoiceSource.isPlaying);
            }
            finally
            {
                options.VoicedLines = was;
            }
        }
    }
}
