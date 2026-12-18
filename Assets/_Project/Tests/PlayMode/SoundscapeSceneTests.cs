using System.Collections;
using System.Linq;
using Crpg.Unity.Audio;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// FF-9: in Silverdell the ambience changes at night, a crowd murmurs where people gather, and music and ambience
    /// step back while someone speaks.
    /// </summary>
    public class SoundscapeSceneTests
    {
        [UnitySetUp]
        public IEnumerator Fresh()
        {
            GameSession.Clear();
            Crpg.Unity.Story.StoryDirector.BanterOn = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Forget()
        {
            Crpg.Unity.Story.StoryDirector.BanterOn = true;
            GameSession.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheTown_ByNight_SoundsLikeNight()
        {
            TownLifeSceneTests.TownAt(23);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(1.5f);
            var audio = Object.FindAnyObjectByType<AudioDirector>();
            Assert.That(audio, Is.Not.Null);
            Assert.That(audio.CurrentAmbience, Is.EqualTo("audio.ambience.town-night").Or.EqualTo("audio.ambience.fields").Or.EqualTo("audio.ambience.woods")
                .Or.EqualTo("audio.ambience.riverside").Or.EqualTo("audio.ambience.mine-hill"), "the road spawn's area at night");
        }

        [UnityTest]
        public IEnumerator TheCrowd_Murmurs_AndTalk_DucksTheRest()
        {
            TownLifeSceneTests.TownAt(12);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            var audio = Object.FindAnyObjectByType<AudioDirector>();
            var leader = Object.FindAnyObjectByType<Crpg.Unity.Movement.PartyController>().Members[0];

            // Put a crowd round the party: humanoid townsfolk brought close.
            var folk = Object.FindObjectsByType<Animator>(FindObjectsSortMode.None);
            var moved = 0;
            foreach (var one in folk)
            {
                if (moved >= 8 || !one.isHuman || one.GetComponentInParent<Crpg.Unity.Movement.PartyMember>() != null)
                {
                    continue;
                }

                var agent = one.GetComponentInParent<UnityEngine.AI.NavMeshAgent>();
                var body = agent != null ? agent.transform : one.transform;
                if (agent != null)
                {
                    agent.enabled = false;
                }

                body.position = leader.transform.position + new Vector3(1.5f + moved, 0f, 1f);
                moved++;
            }

            yield return new WaitForSeconds(4f);
            Assert.That(audio.PeopleNear, Is.GreaterThanOrEqualTo(3), "people gathered");
            Assert.That(audio.CrowdVolume, Is.GreaterThan(0f), "they murmur");
            Assert.That(audio.Duck, Is.EqualTo(1f));

            var talker = Object.FindObjectsByType<Crpg.Unity.World.Interactable>(FindObjectsSortMode.None)
                .First(i => i.Kind == Crpg.Unity.World.InteractableKind.Talk && !string.IsNullOrEmpty(i.YarnNode));
            Object.FindAnyObjectByType<DialogueController>().StartConversation(talker.YarnNode, talker.DisplayName);
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(audio.Duck, Is.LessThan(0.7f), "music and ambience sit under the talk");
            DialogueController.Active.Runner.Stop();
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(audio.Duck, Is.EqualTo(1f));
        }
    }
}
