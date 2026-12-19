using System.Collections;
using System.Linq;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// FF-8: in a conversation the camera eases in toward the speaker without turning; passing lines show as bubbles
    /// that never overlap; standing figures get the small life (looking about, hunching in rain).
    /// </summary>
    public class PresentationSceneTests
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
            IsometricCameraRig.ConversationFocus = null;
            GameSession.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator AConversation_FramesTheSpeaker_AndHandsTheViewBackExactly()
        {
            TownLifeSceneTests.TownAt(12);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(0.5f);
            // PT-2 (item 8): an arrival eases the camera in from further out; measure the settled view, not the ease.
            yield return OpeningSceneTests.WaitFor(() => !Crpg.Unity.Session.SceneTransition.CameraEasing, "the arrival camera settles", 10f);
            var rig = Object.FindAnyObjectByType<IsometricCameraRig>();
            var camera = Camera.main;
            var rotation = camera.transform.rotation;
            var before = Vector3.Distance(camera.transform.position, rig.transform.position);
            Assert.That(rig.FrameBlend, Is.Zero);

            var talker = Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None)
                .Where(i => i.Kind == InteractableKind.Talk && !string.IsNullOrEmpty(i.YarnNode))
                .OrderBy(i => Vector3.Distance(i.transform.position, rig.transform.position))
                .First();
            var controller = Object.FindAnyObjectByType<DialogueController>();
            controller.StartConversation(talker.YarnNode, talker.DisplayName);
            IsometricCameraRig.ConversationFocus = talker.transform;
            yield return new WaitForSecondsRealtime(IsometricCameraRig.ConversationEaseSeconds + 0.8f);
            Assert.That(DialogueController.IsAnyOpen, Is.True, talker.YarnNode);
            Assert.That(rig.FrameBlend, Is.EqualTo(1f).Within(0.001f));
            Assert.That(rig.ViewDistance, Is.LessThan(rig.Distance + 0.001f), "eases in (or holds when already close)");
            // QB-7: the conversation shot swings a little toward a three-quarter view of the speaker and tips up to see faces,
            // within its limits; the player's fixed angle comes back exactly afterwards.
            var shot = IsometricCameraRig.ShotSettings;
            Assert.That(Quaternion.Angle(camera.transform.rotation, rotation), Is.LessThanOrEqualTo(shot.MaxSwing + shot.PitchDrop + 0.5f), "only a slight swing and tilt");
            Assert.That(Mathf.Abs(rig.ShotSwing), Is.LessThanOrEqualTo(shot.MaxSwing + 0.01f));
            Assert.That(Crpg.Unity.Dialogue.DialogueDepthOfField.Weight, Is.GreaterThan(0.99f), "the background softens");

            DialogueController.Active.Runner.Stop();
            yield return new WaitForSecondsRealtime(IsometricCameraRig.ConversationEaseSeconds + 0.5f);
            Assert.That(rig.FrameBlend, Is.Zero, "eases back after");
            Assert.That(Vector3.Distance(camera.transform.position, rig.transform.position), Is.EqualTo(before).Within(0.6f));
            Assert.That(Quaternion.Angle(camera.transform.rotation, rotation), Is.LessThan(0.01f), "the player's angle, exactly");
            Assert.That(Crpg.Unity.Dialogue.DialogueDepthOfField.Weight, Is.Zero, "and a sharp background again");
        }

        [UnityTest]
        public IEnumerator Bubbles_InACrowd_NeverOverlap()
        {
            TownLifeSceneTests.TownAt(12);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(0.5f);
            var leader = Object.FindAnyObjectByType<PartyController>().Members[0].transform;
            var speakers = Enumerable.Range(0, 3).Select(i =>
            {
                var go = new GameObject("Speaker " + i);
                go.transform.position = leader.position + new Vector3(0.4f * i, 0f, 0.3f * i);
                return go.transform;
            }).ToList();
            var barks = Object.FindAnyObjectByType<AmbientBarks>();
            barks.Say(speakers[0], "Mind the cart, it's heavier than it looks.");
            barks.Say(speakers[1], "Bread's gone up again, and the loaves smaller.");
            barks.Say(speakers[2], "Wind's turning. Rain by supper.");
            yield return null;
            yield return null;
            // Townsfolk nearby may be talking too: at least our three, and none overlapping.
            var count = AmbientBarks.Showing.Count;
            Assert.That(count, Is.GreaterThanOrEqualTo(3));
            var overlay = Crpg.UI.Party.PartyScreens.Barks;
            Assert.That(overlay, Is.Not.Null);
            var bubbles = overlay.Bubbles;
            Assert.That(bubbles.Count, Is.GreaterThanOrEqualTo(3));
            for (var i = 0; i < bubbles.Count; i++)
            {
                for (var j = i + 1; j < bubbles.Count; j++)
                {
                    Assert.That(bubbles[i].box.Overlaps(bubbles[j].box), Is.False, bubbles[i].text + " / " + bubbles[j].text);
                }
            }

            // A second line from the same speaker replaces theirs.
            barks.Say(speakers[0], "Told you.");
            Assert.That(AmbientBarks.Showing.Count(s => s.line == "Told you."), Is.EqualTo(1));
            Assert.That(AmbientBarks.Showing.Any(s => s.line.StartsWith("Mind the cart")), Is.False);
            foreach (var s in speakers)
            {
                Object.Destroy(s.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator StandingFigures_LookAbout_AndHunchInRain()
        {
            var party = TownLifeSceneTests.TownAt(12);
            party.WeatherOverride = Crpg.Game.World.WeatherKind.Rain;
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(3f);
            var life = IdleLifeDirector.Instance;
            Assert.That(life, Is.Not.Null, "the weather director brings the small life");
            var figure = life.Figures.FirstOrDefault();
            Assert.That(figure, Is.Not.Null, "the townsfolk are among the figures");

            yield return new WaitForSeconds(4f);
            Assert.That(life.State(figure).Value.rain, Is.GreaterThan(0.3f), "shoulders hunch in rain");
        }
    }
}
