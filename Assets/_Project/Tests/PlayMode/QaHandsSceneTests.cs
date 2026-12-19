using System.Collections;
using System.Linq;
using Crpg.Game.Movement;
using Crpg.UI.Party;
using Crpg.Unity.Art;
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
    /// QA 0.1.10 hands-on findings (docs/qa-0.1.10.md, section 6): H-7, the blast catches Coombs too; H-11, Dace lies
    /// in the camera's view and the hero faces him, and the hero faces Father Tobin on waking; H-13, the hero wakes on
    /// the pallet, not the bare floor beside it; H-14, no light a person carries can make their clothes glow.
    /// </summary>
    public class QaHandsSceneTests
    {
        /// <summary>The chapel's wake-up pallet (GreyboxBuilder.ChapelWakePalletName).</summary>
        private const string PalletName = "Pallet (wool blanket)";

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
            Time.timeScale = 1f;
            StoryDirector.BanterOn = true;
            GameSession.Clear();
            yield return null;
        }

        private static PartyMember Leader => Object.FindAnyObjectByType<PartyController>().Leader;

        private static bool Faces(Transform body, Transform other) =>
            Facing.IsFacing(new GroundPoint(body.position.x, body.position.z), body.eulerAngles.y, new GroundPoint(other.position.x, other.position.z));

        private static Transform Person(string name) =>
            ConversationFacing.BodyOf(Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude).Single(i => i.DisplayName == name).transform);

        /// <summary>Lying down: the fight driver's story fall, the humanoid controller's fall, or the body tipped over.</summary>
        private static bool Lying(Transform body)
        {
            var driver = body.GetComponentsInChildren<FigureAnimator>().FirstOrDefault(f => f.isActiveAndEnabled);
            if (driver != null)
            {
                return driver.StoryDown;
            }

            var animator = body.GetComponentsInChildren<Animator>().FirstOrDefault(a => a.isActiveAndEnabled && a.runtimeAnimatorController != null);
            if (animator != null && animator.parameters.Any(p => p.name == HumanoidAnimatorParameters.Dead))
            {
                return animator.GetBool(HumanoidAnimatorParameters.DeadHash);
            }

            return Vector3.Dot(body.up, Vector3.up) < 0.5f;
        }

        /// <summary>Clicks on through the open conversation until the line containing <paramref name="words"/> is shown.</summary>
        private static IEnumerator OnTo(string words, string what, float seconds = 40f)
        {
            var panel = Object.FindAnyObjectByType<PartyScreens>().Dialogue;
            var until = Time.realtimeSinceStartup + seconds;
            while (!(DialogueController.IsAnyOpen && panel.IsWaitingOnLine && panel.Text != null && panel.Text.Contains(words)))
            {
                Assert.Less(Time.realtimeSinceStartup, until, "timed out waiting for " + what);
                if (panel.IsWaitingOnLine && panel.Text != null && !panel.Text.Contains(words))
                {
                    panel.Continue();
                }

                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator H7_TheBlast_ThrowsCoombsDown_AndHeIsStillDownAfterTheWaking()
        {
            GameSession.NewGame(Crpg.Unity.Content.ContentSource.Registry.Get<Crpg.Data.BuildData>("build.quickstart-fighter").Clone());
            GameSession.BeginNewGame();
            yield return OpeningSceneTests.WaitFor(() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == SceneNames.Opening
                && Object.FindAnyObjectByType<PartyController>() != null, "the opening");
            HeroPointQuiet.ForSceneParty();
            yield return OpeningSceneTests.Talk("the opening's first lines", OpeningSceneTests.Prefer());

            var coombsAt = Vector3.zero;
            yield return OpeningSceneTests.ThroughTheBlast(inAdit: () => Remember());
            IEnumerator Remember()
            {
                var marker = Object.FindObjectsByType<StageMarker>(FindObjectsInactive.Include).Single(m => m.Id == "coombs-face");
                coombsAt = marker.transform.position;
                Assert.IsFalse(Lying(marker.transform), "Coombs stands at the face before the blast");
                yield break;
            }

            // ThroughTheBlast plays on to the waking in the deep gallery: he must still be down at the face.
            var coombs = Object.FindObjectsByType<StageMarker>(FindObjectsInactive.Include).Single(m => m.Id == "coombs-face");
            var casualty = coombs.GetComponent<StoryCasualty>();
            Assert.IsNotNull(casualty, "the blast caught Coombs");
            Assert.IsTrue(casualty.IsDown, "Coombs is down");
            Assert.IsTrue(Lying(coombs.transform), "and lying, not standing, after the waking");
            Assert.Greater(Vector3.Distance(Flat(coombsAt), Flat(coombs.transform.position)), 0.5f, "thrown, not just dropped where he stood");
            Assert.IsTrue(GameSession.PartyForScene().Flags.GetBool("flag.m1-blast"), "the flag a later load lays him down by");
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        [UnityTest]
        public IEnumerator H11_Dace_LiesInTheCamerasView_AndTheHeroTurnsToHim()
        {
            GameSession.NewGame(Crpg.Unity.Content.ContentSource.Registry.Get<Crpg.Data.BuildData>("build.quickstart-fighter").Clone());
            GameSession.BeginNewGame();
            yield return OpeningSceneTests.WaitFor(() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == SceneNames.Opening
                && Object.FindAnyObjectByType<PartyController>() != null, "the opening");
            HeroPointQuiet.ForSceneParty();
            yield return OpeningSceneTests.Talk("the opening's first lines", OpeningSceneTests.Prefer());
            yield return OpeningSceneTests.ThroughTheBlast();
            OpeningSceneTests.Warp(new Vector3(51f, 0f, 0f));
            yield return OpeningSceneTests.Talk("the collapse", OpeningSceneTests.Prefer());
            yield return OpeningSceneTests.Fight("encounter.opening-rat", required: true);
            yield return OpeningSceneTests.Fight("encounter.opening-rat-tunnel", required: false);

            // In from the low tunnel, as the player comes: the trigger starts Dace's scene.
            OpeningSceneTests.Warp(new Vector3(23f, 0f, 0f));
            var hero = Leader.transform;
            hero.rotation = Quaternion.LookRotation(Vector3.back); // walking in, back to him
            yield return OpeningSceneTests.WaitFor(() => DialogueController.IsAnyOpen, "Dace's scene");
            yield return OnTo("Don't step on me", "Dace's first line");
            yield return new WaitForSeconds(2f);

            var dace = Person("Dace Hollin");
            Assert.IsTrue(Faces(hero, dace), $"the hero faces Dace (hero yaw {hero.eulerAngles.y:0}, Dace at {dace.position})");

            // Nothing solid between the game camera and him: his middle, and the head and hips of his figure.
            var camera = Camera.main;
            Assert.IsNotNull(camera);
            var points = new System.Collections.Generic.List<Vector3> { dace.position };
            var figure = dace.parent != null ? dace.parent.GetComponentsInChildren<Animator>().FirstOrDefault(a => a.isHuman && a.name.Contains("Dace")) : null;
            if (figure == null && dace.parent != null)
            {
                figure = dace.parent.GetComponentsInChildren<Animator>().FirstOrDefault(a => a.isHuman);
            }

            if (figure != null)
            {
                foreach (var bone in new[] { HumanBodyBones.Head, HumanBodyBones.Hips })
                {
                    var at = figure.GetBoneTransform(bone);
                    if (at != null)
                    {
                        points.Add(at.position);
                    }
                }
            }

            foreach (var point in points)
            {
                var from = camera.transform.position;
                var to = point - from;
                var blocker = Physics.RaycastAll(from, to.normalized, to.magnitude - 0.3f, ~0, QueryTriggerInteraction.Ignore)
                    .Where(h => !h.collider.transform.IsChildOf(dace) && (dace.parent == null || !h.collider.transform.IsChildOf(dace.parent)))
                    .OrderBy(h => h.distance)
                    .Select(h => h.collider.name)
                    .FirstOrDefault();
                Assert.IsNull(blocker, $"the camera sees Dace at {point} (blocked by {blocker})");
            }

            Object.FindAnyObjectByType<DialogueController>().Runner.Stop();
            yield return null;
        }

        /// <summary>A new game just carried up from the mine: the chapel's waking still to come.</summary>
        private static IEnumerator WakeInTheChapel()
        {
            var party = MainQuestTownSceneTests.AfterTheOpening();
            party.Flags.Set("flag.m1-woke", false);
            yield return MainQuestTownSceneTests.Go(SceneNames.Chapel, "chapel.cot");
            Assert.AreEqual(Crpg.Game.Travel.PassageKind.Wake, SceneTransition.LastArrival);
        }

        [UnityTest]
        public IEnumerator H13_WakingInTheChapel_TheHeroLiesOnThePallet()
        {
            yield return WakeInTheChapel();
            // Lying in the dark, then the light comes on Tobin's first line: the body is still down then.
            yield return OnTo("asleep three days", "Father Tobin's first line");
            var hero = Leader;
            var animator = hero.GetComponentsInChildren<Animator>().FirstOrDefault(a => a.isActiveAndEnabled && a.isHuman);
            Assume.That(animator != null, "the hero has a humanoid figure");
            Assert.IsTrue(hero.GetComponentInChildren<FigureAnimator>()?.StoryDown ?? true, "still lying down");

            var pallet = GameObject.Find(PalletName);
            Assert.IsNotNull(pallet, "the chapel has its wake-up pallet");
            var size = pallet.transform.localScale;
            foreach (var bone in new[] { HumanBodyBones.Hips, HumanBodyBones.Head, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
            {
                var at = animator.GetBoneTransform(bone);
                if (at == null)
                {
                    continue;
                }

                // In the pallet's own axes (a scaled cube: -0.5 to 0.5), turned back into meters, with a hand's margin.
                var local = pallet.transform.InverseTransformPoint(at.position);
                var across = Mathf.Abs(local.x) * size.x;
                var along = Mathf.Abs(local.z) * size.z;
                Assert.LessOrEqual(across, (size.x / 2f) + 0.2f, $"{bone} lies on the pallet, not beside it ({across:0.00} m from its middle line)");
                Assert.LessOrEqual(along, (size.z / 2f) + 0.2f, $"{bone} lies on the pallet, not past its end ({along:0.00} m along)");
                Assert.Greater(at.position.y, pallet.transform.position.y - 0.05f, $"{bone} isn't under the pallet");
            }

            Object.FindAnyObjectByType<DialogueController>().Runner.Stop();
            yield return null;
        }

        [UnityTest]
        public IEnumerator H11_WakingInTheChapel_TheHeroGetsUpFacingFatherTobin()
        {
            yield return WakeInTheChapel();
            var panel = Object.FindAnyObjectByType<PartyScreens>().Dialogue;
            yield return OnTo("asleep three days", "Father Tobin's first line");
            var hero = Leader.transform;
            // Whatever way the hero lay, they turn to him once they're up.
            hero.rotation = Quaternion.LookRotation(Vector3.back);
            panel.Continue();
            yield return OpeningSceneTests.WaitFor(() => panel.IsWaitingOnLine && panel.Text.Contains("brought you up"), "the line after getting up", 15f);
            yield return new WaitForSeconds(2f);

            var tobin = Person("Father Tobin");
            Assert.IsFalse(Leader.GetComponentInChildren<FigureAnimator>()?.StoryDown ?? false, "up on their feet");
            Assert.IsTrue(Faces(hero, tobin), $"the hero faces Father Tobin (hero yaw {hero.eulerAngles.y:0})");
            Assert.AreEqual(tobin, ConversationFacing.LookTarget(hero), "and looks at him");
            Object.FindAnyObjectByType<DialogueController>().Runner.Stop();
            yield return null;
        }

        [Test]
        public void H14_ALanternCanNeverLightItsCarrierPastTheBloomThreshold()
        {
            Assert.LessOrEqual(NamedLife.LightOnCarrier(NamedLife.LanternIntensity, NamedLife.LanternOffset), NamedLife.LanternMaxOnCarrier,
                "the lantern held where it is, at its strength, keeps a white robe under the bloom threshold");
            Assert.Greater(NamedLife.LightOnCarrier(1.2f, new Vector3(0.35f, -0.1f, 0.2f)), NamedLife.LanternMaxOnCarrier,
                "the old lantern (1.2, a hand's breadth out) is what made Tobin's robe glow");
        }

        [UnityTest]
        public IEnumerator H14_WhileFatherTobinSpeaks_NoLightOnHimMakesHisRobeGlow()
        {
            yield return WakeInTheChapel();
            yield return OnTo("asleep three days", "Father Tobin's first line");
            yield return new WaitForSeconds(0.5f);

            var tobin = Person("Father Tobin");
            var life = tobin.GetComponent<NamedLife>();
            Assert.IsTrue(life == null || life.Lantern == null || !life.Lantern.enabled, "no lantern indoors (his evening walk is in Old Dell, not the chapel)");

            // Every light in the scene that sits on or against him (within a metre of his middle) stays under the cap.
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.isActiveAndEnabled && l.type == LightType.Point))
            {
                var offset = light.transform.position - tobin.position;
                if (new Vector2(offset.x, offset.z).magnitude > 1f)
                {
                    continue;
                }

                Assert.LessOrEqual(NamedLife.LightOnCarrier(light.intensity, offset), NamedLife.LanternMaxOnCarrier,
                    $"'{light.name}' ({light.intensity:0.00} at {offset}) would make his robe glow");
            }

            Object.FindAnyObjectByType<DialogueController>().Runner.Stop();
            yield return null;
        }
    }
}
