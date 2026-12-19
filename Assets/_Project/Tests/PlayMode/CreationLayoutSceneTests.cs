using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Characters;
using Crpg.UI.Creation;
using Crpg.UI.Creation.Appearance;
using Crpg.Unity.Characters;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// QA 0.1.10 hands-on pass: the creation page holds one shape on every step (H-1), and the appearance step's face
    /// view shows the whole head in a three-quarter view, clear of the slider panel, for every ancestry and body type
    /// (H-4).
    /// </summary>
    public class CreationLayoutSceneTests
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

        private static IEnumerator OpenCreation()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(HeroBodySceneTests.CreationScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(SceneNames.CharacterCreation);
#endif
            yield return DialogueDriver.WaitFor(() => Object.FindAnyObjectByType<CharacterCreationScreen>()?.View != null, "character creation");
        }

        private static bool Laid(Rect r) => !float.IsNaN(r.width) && r.width > 1f && r.height > 1f;

        /// <summary>
        /// H-1: from the first step to the last, the title, the step list and the options column stay where they are,
        /// the step list never covers the title, and each step opens at the top of its list.
        /// </summary>
        [UnityTest]
        public IEnumerator EveryStep_KeepsTheTitleAndColumnsStill_AndOpensAtTheTop()
        {
            yield return OpenCreation();
            var screen = Object.FindAnyObjectByType<CharacterCreationScreen>();
            var view = screen.View;
            var draft = view.Draft;
            var root = screen.GetComponent<UIDocument>().rootVisualElement;

            // Make the long steps long: an ancestry, a background and a class with a saint and spells to list.
            draft.SetAncestry(draft.AncestryOptions.First().Id);
            draft.SetBackground(draft.BackgroundOptions.First().Id);
            draft.SetClass(draft.ClassOptions.FirstOrDefault(c => c.Id == "class.cleric")?.Id ?? draft.ClassOptions.First().Id);
            yield return null;

            var title = root.Q<Label>(className: "screen-title");
            var header = root.Q(className: "creation-header");
            var steps = root.Q(className: "steps");
            var options = root.Q<ScrollView>(className: "options");
            Assert.IsNotNull(title, "the title");
            Assert.IsNotNull(steps, "the step list");
            Assert.IsNotNull(options, "the options column");

            view.Go(CreationStep.Ancestry);
            yield return null;
            yield return null;
            if (!Laid(title.worldBound) || !Laid(steps.worldBound))
            {
                Assert.Ignore("The UI isn't laid out in this run (no graphics device): the layout can't be measured.");
            }

            var firstTitle = title.worldBound;
            var firstHeader = header.worldBound;
            var firstSteps = steps.worldBound;
            var firstOptions = options.worldBound;
            foreach (var step in draft.Steps.ToList())
            {
                // Scroll the old page down first, so a page that kept the old scroll would show it.
                options.scrollOffset = new Vector2(0f, 400f);
                view.Go(step);
                yield return null;
                yield return null;

                Assert.AreEqual(firstTitle.yMin, title.worldBound.yMin, 0.5f, $"{step}: the title doesn't move");
                Assert.AreEqual(firstTitle.height, title.worldBound.height, 0.5f, $"{step}: the title keeps its height");
                Assert.AreEqual(firstHeader.height, header.worldBound.height, 0.5f, $"{step}: the header keeps its height");
                Assert.AreEqual(firstSteps.yMin, steps.worldBound.yMin, 0.5f, $"{step}: the step list doesn't move");
                Assert.AreEqual(firstOptions.yMin, options.worldBound.yMin, 0.5f, $"{step}: the options column doesn't move");
                Assert.AreEqual(firstOptions.height, options.worldBound.height, 0.5f, $"{step}: the options column keeps its height");
                Assert.GreaterOrEqual(steps.worldBound.yMin, title.worldBound.yMax - 0.5f, $"{step}: the step list starts below the title");
                Assert.GreaterOrEqual(steps.worldBound.yMin, header.worldBound.yMax - 0.5f, $"{step}: the step list starts below the header");
                Assert.AreEqual(0f, options.scrollOffset.y, 0.5f, $"{step}: the step opens at the top of its list");

                // Every step button sits inside the window (the list scrolls when the screen is short).
                Assert.LessOrEqual(steps.worldBound.yMax, root.worldBound.yMax + 0.5f, $"{step}: the step list fits the screen");
            }
        }

        /// <summary>
        /// H-4: for every ancestry and both body types, the face view turns the figure three-quarters to the camera,
        /// shows the whole head inside the screen, and keeps it in the gap between the panels (not under the sliders or
        /// the sheet).
        /// </summary>
        [UnityTest]
        public IEnumerator TheFaceView_ShowsTheWholeHead_ThreeQuarters_ClearOfThePanels_ForEveryAncestryAndBody()
        {
            yield return OpenCreation();
            if (!GeneratedBodies.Ready)
            {
                Assert.Ignore("No generated bodies here: UMA isn't imported, or its UMAIgnore tag is missing.");
            }

            var screen = Object.FindAnyObjectByType<CharacterCreationScreen>();
            var view = screen.View;
            var draft = view.Draft;
            var root = screen.GetComponent<UIDocument>().rootVisualElement;
            var camera = Camera.main;
            Assert.IsNotNull(camera, "the creation scene's camera");
            var checkedYaw = false;
            var simulated = false;
            var problems = new List<string>();

            foreach (var ancestry in draft.AncestryOptions.Select(a => a.Id).ToList())
            {
                draft.SetAncestry(ancestry);
                view.Go(CreationStep.Appearance);
                yield return null;
                if (draft.Appearance.Look == null)
                {
                    continue; // an ancestry without an appearance profile keeps the older picker (no face view)
                }

                foreach (var body in GeneratedBodies.Book.ProfileFor(ancestry).BodyTypes)
                {
                    var name = $"{ancestry} {body.Id}";
                    draft.Appearance.Look.BodyType = body.Id;
                    view.Go(CreationStep.Appearance);
                    var stage = screen.PreviewFigure.GetComponent<LookStage>();
                    Assert.IsNotNull(stage, $"{name}: the appearance step holds the figure on its stage");
                    yield return DialogueDriver.WaitFor(() => HeadBone(screen) != null, $"{name}: the generated body", 10f);

                    if (!checkedYaw)
                    {
                        // The first time the step opens, the figure stands three-quarters to the camera, not in profile.
                        yield return null;
                        var model = screen.PreviewFigure.Model.GetComponentInChildren<Animator>().transform.forward;
                        var toCamera = -camera.transform.forward;
                        model.y = 0f;
                        toCamera.y = 0f;
                        var off = Vector3.Angle(model, toCamera);
                        Assert.AreEqual(LookStage.ThreeQuarterTurn, off, 6f, $"{name}: three-quarters to the camera (not in profile)");
                        checkedYaw = true;
                    }

                    // Measure what a player sees. A -nographics run has no real window: its camera shape and UI
                    // layout are not a player's, so there the camera is given a 1920x1080 shape and the stage the
                    // gap the panels leave at 1920x1080 (the same numbers the stylesheet gives them).
                    var options = PanelArea(root, "options");
                    var sheet = PanelArea(root, "live-sheet");
                    var gap = PanelArea(root, "stage");
                    var real = Mathf.Abs(camera.aspect - (16f / 9f)) < 0.05f && options.HasValue && sheet.HasValue && gap.HasValue && gap.Value.width > 0.15f;
                    if (!real)
                    {
                        simulated = true;
                        camera.aspect = 16f / 9f;
                        options = Options1080;
                        sheet = Sheet1080;
                        stage.ScreenArea = Gap1080;
                    }

                    stage.Zoom = 1f;
                    yield return null;
                    yield return null;

                    var head = stage.Head();
                    var corners = Corners(head).Select(c => camera.WorldToViewportPoint(c)).ToList();
                    if (corners.Any(c => c.z <= camera.nearClipPlane))
                    {
                        problems.Add($"{name}: part of the head is behind the camera");
                        stage.Zoom = 0f;
                        camera.ResetAspect();
                        continue;
                    }

                    var rect = Rect.MinMaxRect(corners.Min(c => c.x), corners.Min(c => c.y), corners.Max(c => c.x), corners.Max(c => c.y));
                    if (rect.xMin < 0f || rect.yMin < 0f || rect.xMax > 1f || rect.yMax > 1f)
                    {
                        problems.Add($"{name}: the head runs off the screen ({rect})");
                    }

                    if (rect.height < 0.15f)
                    {
                        problems.Add($"{name}: the head is too small to read ({rect.height:0.00} of the screen)");
                    }

                    if (rect.height > 0.35f)
                    {
                        problems.Add($"{name}: the camera is too close ({rect.height:0.00} of the screen)");
                    }

                    if (rect.xMin < options.Value.xMax)
                    {
                        problems.Add($"{name}: the head runs under the slider panel (head from x {rect.xMin:0.000}, panel to {options.Value.xMax:0.000})");
                    }

                    if (rect.xMax > sheet.Value.xMin)
                    {
                        problems.Add($"{name}: the head runs under the character sheet (head to x {rect.xMax:0.000}, sheet from {sheet.Value.xMin:0.000})");
                    }

                    stage.Zoom = 0f;
                    camera.ResetAspect();
                }
            }

            Assert.IsTrue(checkedYaw, "at least one ancestry has the generator");
            Assert.IsEmpty(problems, string.Join("\n", problems));
            if (simulated)
            {
                Debug.Log("H-4: no player-shaped window in this run; the face view was measured for a 1920x1080 screen.");
            }
        }

        /// <summary>H-4: the framing maths puts the aim point in the middle of the given screen area, at a size that fits it.</summary>
        [Test]
        public void FramePosition_CentresTheBox_InTheGivenArea()
        {
            var go = new GameObject("Frame Camera");
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.fieldOfView = 35f;
                camera.aspect = 16f / 9f;
                var area = new Rect(0.46f, 0.1f, 0.3f, 0.8f);
                var aim = new Vector3(2f, 1.5f, -3f);
                var rotation = Quaternion.Euler(6f, 200f, 0f);
                go.transform.SetPositionAndRotation(LookStage.FramePosition(rotation, aim, 0.7f, 0.7f, 0.3f, camera.fieldOfView, camera.aspect, area), rotation);
                var at = camera.WorldToViewportPoint(aim);
                Assert.AreEqual(area.center.x, at.x, 0.001f);
                Assert.AreEqual(area.center.y, at.y, 0.001f);
                foreach (var corner in new[] { new Vector3(-0.35f, -0.35f, 0f), new Vector3(0.35f, -0.35f, 0f), new Vector3(-0.35f, 0.35f, 0f), new Vector3(0.35f, 0.35f, 0f) }.Select(c => aim + (rotation * c)))
                {
                    var p = camera.WorldToViewportPoint(corner);
                    Assert.IsTrue(area.Contains(new Vector2(p.x, p.y)), $"{corner} lands at {p}, outside {area}");
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        /// <summary>
        /// H-4: at 1920x1080 the face view gives the head about <see cref="LookStage.HeadShare"/> of the screen's height
        /// (readable, not a close-up), halfling to orc, whatever the camera's field of view, and keeps the shoulders in the gap.
        /// </summary>
        [TestCase(25f, 0.55f)]
        [TestCase(35f, 1f)]
        [TestCase(50f, 1.25f)]
        public void AtFullHd_TheHeadFillsAboutAFifthOfTheScreen_InTheGap(float fieldOfView, float scale)
        {
            var go = new GameObject("Frame Camera");
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.fieldOfView = fieldOfView;
                camera.aspect = 16f / 9f;
                var rotation = Quaternion.Euler(6f, 180f, 0f);
                var frameCentre = new Vector3(0f, 1.5f * scale, 0f);
                var head = 0.3f * scale;
                go.transform.SetPositionAndRotation(LookStage.FramePosition(rotation, frameCentre, 0.72f * scale, 0.5f * scale, head, fieldOfView, camera.aspect, Gap1080), rotation);
                var low = camera.WorldToViewportPoint(frameCentre - (rotation * Vector3.up * head * 0.5f));
                var high = camera.WorldToViewportPoint(frameCentre + (rotation * Vector3.up * head * 0.5f));
                Assert.AreEqual(LookStage.HeadShare, high.y - low.y, 0.01f, "the head's share of the screen");
                var left = camera.WorldToViewportPoint(frameCentre - (rotation * Vector3.right * 0.25f * scale));
                var right = camera.WorldToViewportPoint(frameCentre + (rotation * Vector3.right * 0.25f * scale));
                Assert.Greater(Mathf.Min(left.x, right.x), Gap1080.xMin, "the shoulders clear the sliders");
                Assert.Less(Mathf.Max(left.x, right.x), Gap1080.xMax, "the shoulders clear the sheet");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        /// <summary>The creation panels at 1920x1080, from crpg.uss (padding 20, steps 210, options 10 + 640, sheet 430; header 64 and footer 88 px).</summary>
        private static readonly Rect Options1080 = Rect.MinMaxRect(250f / 1920f, 88f / 1080f, 880f / 1920f, 1016f / 1080f);

        private static readonly Rect Sheet1080 = Rect.MinMaxRect(1470f / 1920f, 88f / 1080f, 1900f / 1920f, 1016f / 1080f);

        private static readonly Rect Gap1080 = Rect.MinMaxRect(880f / 1920f, 88f / 1080f, 1470f / 1920f, 1016f / 1080f);

        private static Rect? PanelArea(VisualElement root, string className)
        {
            var element = root.Q(className: className);
            return element != null ? AppearanceGeneratorView.Viewport(element.worldBound, root.worldBound) : null;
        }

        private static Transform HeadBone(CharacterCreationScreen screen)
        {
            var animator = screen.PreviewFigure.Model != null ? screen.PreviewFigure.Model.GetComponentInChildren<Animator>() : null;
            return animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
        }

        private static IEnumerable<Vector3> Corners(Bounds b)
        {
            for (var i = 0; i < 8; i++)
            {
                yield return new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
            }
        }
    }
}
