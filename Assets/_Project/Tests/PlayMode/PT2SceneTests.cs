using System.Collections;
using System.Linq;
using Crpg.Game.Movement;
using Crpg.Game.Travel;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// PT-2 (owner playtest 0.1.10-s4): item 7, Father Tobin (and everyone) turns smoothly to face the hero when spoken
    /// to; item 8, arriving walks in through the way used, and waking in the chapel opens on black and gets up.
    /// The opening's new order (item 9) is played through by <see cref="OpeningSceneTests"/>.
    /// </summary>
    public class PT2SceneTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            StoryDirector.BanterOn = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            StoryDirector.BanterOn = true;
            GameSession.Clear();
            yield return null;
        }

        private static PartyMember Leader => Object.FindAnyObjectByType<PartyController>().Leader;

        private static float Yaw(Transform body) => body.eulerAngles.y;

        private static bool Faces(Transform body, Transform other) =>
            Facing.IsFacing(new GroundPoint(body.position.x, body.position.z), Yaw(body), new GroundPoint(other.position.x, other.position.z));

        [UnityTest]
        public IEnumerator FatherTobin_TurnsSmoothlyToFaceTheHero_AndTheHeroToFaceHim()
        {
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Chapel, "chapel.door");
            yield return OpeningSceneTests.WaitFor(() => !Crpg.Unity.Interface.HudLayout.Loading, "the loading card");
            var tobin = Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude).Single(i => i.DisplayName == "Father Tobin").transform;

            // The hero beside him, both turned away from each other.
            OpeningSceneTests.Warp(tobin.position + new Vector3(0f, 0f, -2f));
            yield return new WaitForSeconds(0.6f);
            var hero = Leader.transform;
            tobin.rotation = Quaternion.LookRotation(Vector3.forward);
            hero.rotation = Quaternion.LookRotation(Vector3.back);
            Assert.IsFalse(Faces(tobin, hero), "Tobin starts turned away");

            var before = Yaw(tobin);
            Object.FindAnyObjectByType<DialogueController>().StartConversation("Chapel_FatherTobin", "Father Tobin");
            yield return null;
            yield return null;
            Assert.Less(Mathf.Abs(Facing.Delta(before, Yaw(tobin))), 30f, "a turn, not a snap");

            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(Faces(tobin, hero), $"Tobin faces the hero within {Facing.FacingTolerance} degrees");
            Assert.IsTrue(Faces(hero, tobin), "the hero faces Tobin");
            Object.FindAnyObjectByType<DialogueController>().Runner.Stop();
            yield return null;
        }

        [UnityTest]
        public IEnumerator EverySpeakingPerson_InTheChapel_EndsUpFacingTheHero()
        {
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Chapel, "chapel.door");
            yield return OpeningSceneTests.WaitFor(() => !Crpg.Unity.Interface.HudLayout.Loading, "the loading card");
            var people = Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude)
                .Where(i => i.Kind == InteractableKind.Talk && !string.IsNullOrEmpty(i.YarnNode) && Vector3.Dot(i.transform.up, Vector3.up) > 0.9f
                    && ConversationFacing.IsPerson(i.transform)).ToList();
            Assert.Greater(people.Count, 0);
            foreach (var person in people)
            {
                OpeningSceneTests.Warp(person.transform.position + new Vector3(1.5f, 0f, -1.5f));
                yield return new WaitForSeconds(0.4f);
                var body = ConversationFacing.BodyOf(person.transform);
                // Turned away from the hero (who stands to their south-east).
                body.rotation = Quaternion.LookRotation(new Vector3(-1f, 0f, 1f));
                var seated = ConversationFacing.KeepsPose(body);
                var yawBefore = Yaw(body);
                ConversationFacing.Began(person.DisplayName);
                ConversationFacing.Line(person.DisplayName);
                yield return new WaitForSeconds(1.5f);
                var looksAt = ConversationFacing.LookTarget(body);
                ConversationFacing.Ended();
                if (seated)
                {
                    // Playtest #3: someone seated or kneeling keeps their pose and looks round instead.
                    Assert.AreEqual(Leader.transform, looksAt, person.DisplayName + " (seated) looks at the hero");
                    Assert.Less(Mathf.Abs(Facing.Delta(yawBefore, Yaw(body))), 1f, person.DisplayName + " isn't spun on the seat");
                }
                else
                {
                    Assert.IsTrue(Faces(body, Leader.transform), person.DisplayName + " faces the hero");
                }
            }
        }

        [UnityTest]
        public IEnumerator Playtest3_ThePersonTalkedTo_IsHeldFacingTheHero_UntilTheConversationEnds()
        {
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Chapel, "chapel.door");
            yield return OpeningSceneTests.WaitFor(() => !Crpg.Unity.Interface.HudLayout.Loading, "the loading card");
            var tobin = ConversationFacing.BodyOf(Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude).Single(i => i.DisplayName == "Father Tobin").transform);
            OpeningSceneTests.Warp(tobin.position + new Vector3(0f, 0f, -2f));
            yield return new WaitForSeconds(0.6f);
            var hero = Leader.transform;

            ConversationFacing.Began("Father Tobin");
            ConversationFacing.Line("Father Tobin");
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(Faces(tobin, hero), "Tobin faces the hero");

            // Something else turns him away mid-conversation (a use spot settling, a fire, a schedule): he turns back.
            tobin.rotation = Quaternion.LookRotation(Vector3.forward);
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(Faces(tobin, hero), "held facing the hero while the conversation lasts");
            Assert.AreEqual(hero, ConversationFacing.LookTarget(tobin), "and looking at him");

            ConversationFacing.Ended();
            // A turn under way when it ends may finish (up to ConversationFacing.GiveUpSeconds); after that, nothing holds him.
            yield return new WaitForSeconds(ConversationFacing.GiveUpSeconds);
            tobin.rotation = Quaternion.LookRotation(Vector3.forward);
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(Faces(tobin, hero), "let go once it's over");
        }

        [UnityTest]
        public IEnumerator Playtest3_AKneelingPerson_LooksAtTheHero_WithoutSpinningOnTheSpot()
        {
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Chapel, "chapel.door");
            yield return OpeningSceneTests.WaitFor(() => !Crpg.Unity.Interface.HudLayout.Loading, "the loading card");
            var tobin = ConversationFacing.BodyOf(Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude).Single(i => i.DisplayName == "Father Tobin").transform);
            // Townsfolk are built without a FigureAnimator (NamedLife and the life clips drive them); in the game only
            // party members kneel through one. Kneel Tobin the way a story scene would, by giving his body the driver,
            // so this runs instead of always coming back Inconclusive.
            var body = tobin.GetComponentInChildren<Animator>();
            Assert.IsNotNull(body, "Tobin has a body to kneel");
            var figure = tobin.GetComponentInChildren<Crpg.Unity.Art.FigureAnimator>()
                ?? body.gameObject.AddComponent<Crpg.Unity.Art.FigureAnimator>();
            yield return null; // its Start reads the controller
            OpeningSceneTests.Warp(tobin.position + new Vector3(0f, 0f, -2f));
            yield return new WaitForSeconds(0.6f);
            var hero = Leader.transform;
            tobin.rotation = Quaternion.LookRotation(Vector3.forward);
            figure.SetPose(Crpg.Game.Animation.StoryPose.Kneeling);
            Assert.IsTrue(ConversationFacing.KeepsPose(tobin));
            var before = Yaw(tobin);

            ConversationFacing.Began("Father Tobin");
            ConversationFacing.Line("Father Tobin");
            yield return new WaitForSeconds(2.5f);
            Assert.Less(Mathf.Abs(Facing.Delta(before, Yaw(tobin))), 1f, "a kneeling man isn't spun round on his knees");
            Assert.AreEqual(hero, ConversationFacing.LookTarget(tobin), "he looks at the hero instead");
            var animator = tobin.GetComponentInChildren<Animator>();
            if (IdleLifeDirector.Instance != null && IdleLifeDirector.Instance.Figures.Contains(animator))
            {
                Assert.IsNotNull(IdleLifeDirector.Instance.TalkLook(animator), "the head and shoulders turn to the hero");
            }

            ConversationFacing.Ended();
            figure.SetPose(Crpg.Game.Animation.StoryPose.Standing);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ArrivingThroughADoor_WalksIn_AndTheNameShows()
        {
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Chapel, "chapel.door");
            var spawn = Object.FindObjectsByType<SpawnPoint>(FindObjectsInactive.Exclude).Single(s => s.Id == "chapel.door");
            Assert.AreEqual("chapel.door", SceneTransition.LastArrivalSpawn);
            Assert.AreEqual(PassageKind.Door, SceneTransition.LastArrival);
            // The chapel's door is in the wall right behind the spawn, so the walk may start at the door and carry on
            // past the spot: either way it's a few visible steps in.
            var first = Leader.transform.position;
            Assert.GreaterOrEqual(SceneTransition.LastWalkInMeters, 1.5f, "a visible walk in, not a pop-in");
            Assert.IsTrue(Leader.IsMoving, "walking in");
            yield return new WaitForSeconds(2.5f);
            Assert.Greater(Vector3.Distance(first, Leader.transform.position), 1.2f, "walked in");
            Assert.IsFalse(Leader.IsMoving, "and stopped");
            Assert.Less(Vector3.Distance(Leader.transform.position, spawn.transform.position), 2.5f, "near the spot");
            yield return OpeningSceneTests.WaitFor(() => SceneTransition.TitleAlpha > 0.5f, "the place's name", 10f);
            StringAssert.Contains("Chapel", SceneTransition.Title);
        }

        [UnityTest]
        public IEnumerator WakingInTheChapel_OpensOnBlack_ThenTheHeroGetsUp()
        {
            // A party that has already been woken once: no conversation does it, so the scene does it itself.
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Chapel, "chapel.cot");
            Assert.AreEqual(PassageKind.Wake, SceneTransition.LastArrival);
            Assert.Greater(Stage.FadeAmount, 0.99f, "opens on black");
            Assert.IsTrue(Leader.GetComponentInChildren<Crpg.Unity.Art.FigureAnimator>()?.StoryDown ?? true, "lying down");
            yield return OpeningSceneTests.WaitFor(() => Stage.FadeAmount < 0.05f, "the light coming", 20f);
            yield return new WaitForSeconds(2.5f);
            Assert.IsFalse(Leader.GetComponentInChildren<Crpg.Unity.Art.FigureAnimator>()?.StoryDown ?? false, "up on their feet");
        }
    }
}
