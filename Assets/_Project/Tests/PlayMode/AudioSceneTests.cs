using System.Collections;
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
            Assert.AreEqual("audio.ambience.town", director.CurrentAmbience);

            // An effect whose slot is empty (no pack yet) is silent, never an error.
            AudioDirector.Play(AudioIds.MarkWhisper, Vector3.zero);
            AudioDirector.Play("audio.sfx.no-such-cue", Vector3.zero);
            Assert.Contains(AudioIds.MarkWhisper, director.EffectsAsked);
        }
    }
}
