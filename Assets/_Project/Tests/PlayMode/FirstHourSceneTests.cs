using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Dialogue;
using Crpg.Game.Settings;
using Crpg.UI.Common;
using Crpg.UI.Menu;
using Crpg.UI.Party;
using Crpg.UI.Story;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using Crpg.Unity.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// V-4: the first hour. A new game plays the opening to the chapel (and out into Old Dell) with hints switched on,
    /// and every first-hour hint comes up exactly once at its moment; a companion joining brings up the last one. Also the
    /// loading screen's tip, the How to Play page and the new-game difficulty choice.
    /// </summary>
    public class FirstHourSceneTests
    {
        /// <summary>The hints the opening must show, in roughly the order they come.</summary>
        public static readonly string[] OpeningHints =
        {
            "hint.quest", "hint.move", "hint.mark-whisper", "hint.combat", "hint.action-bar", "hint.rest",
        };

        /// <summary>Plays the part of a player who reads each hint and clicks "Got it".</summary>
        private sealed class HintReader : MonoBehaviour
        {
            public readonly List<string> Shown = new List<string>();
            private HintData _last;
            private float _since;

            private void Update()
            {
                var screens = FindAnyObjectByType<PartyScreens>();
                var showing = screens?.Hints?.Showing;
                if (showing == null)
                {
                    _last = null;
                    return;
                }

                if (showing != _last)
                {
                    _last = showing;
                    _since = Time.unscaledTime;
                    Shown.Add(showing.Id);
                    Debug.Log($"[first hour] hint: {showing.Id}");
                }
                else if (Time.unscaledTime - _since > 0.3f)
                {
                    screens.Hints.Dismiss();
                }
            }
        }

        private HintReader _reader;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            SaveFolderSetup.UseTestOptions();
            OptionsService.Current.Gameplay.Hints = true;
            GameplayOptions.Apply(OptionsService.Current.Gameplay);
            var go = new GameObject("Hint reader");
            Object.DontDestroyOnLoad(go);
            _reader = go.AddComponent<HintReader>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(_reader.gameObject);
            Time.timeScale = 1f;
            GameSession.Clear();
            SaveFolderSetup.UseTestOptions();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheOpening_ShowsEveryFirstHourHint_OnceEach()
        {
            var tipsBefore = LoadingScreen.History.Count;
            yield return OpeningSceneTests.Play(null, StandAround);

            foreach (var id in OpeningHints)
            {
                CollectionAssert.Contains(_reader.Shown, id, $"{id} came up during the opening");
            }

            Assert.AreEqual(_reader.Shown.Count, _reader.Shown.Distinct().Count(), "no hint twice: " + string.Join(", ", _reader.Shown));

            // Leaving the opening for the chapel (and the chapel for Old Dell) shows the loading screen with a tip.
            Assert.Greater(LoadingScreen.History.Count, tipsBefore, "a loading tip between scenes");
            var registry = ContentSource.Registry;
            foreach (var id in LoadingScreen.History.Skip(tipsBefore))
            {
                var tip = registry.Get<TipData>(id);
                Assert.IsTrue(string.IsNullOrEmpty(tip.AfterFlag) || GameSession.PartyForScene().Flags.GetBool(tip.AfterFlag), $"{id} waits for {tip.AfterFlag}");
            }

            // The first companion: Wren joins in Old Dell, which brings up the companions hint.
            yield return WaitForNoHint();
            new DialogueApi(GameSession.PartyForScene()).JoinParty("companion.wren-ashby");
            yield return null;
            yield return WaitForNoHint();
            CollectionAssert.Contains(_reader.Shown, "hint.companion");
            Assert.AreEqual(_reader.Shown.Count, _reader.Shown.Distinct().Count(), "no hint twice: " + string.Join(", ", _reader.Shown));

            // Every hint shown is in the journal to reread, beside the How to Play page.
            var seen = OptionsService.Hints.Seen().Select(h => h.Id).ToList();
            CollectionAssert.IsSubsetOf(OpeningHints.Concat(new[] { "hint.companion" }).ToList(), seen);
            var screens = Object.FindAnyObjectByType<PartyScreens>();
            screens.ToggleJournal();
            yield return null;
            screens.Journal.ShowHowTo();
            screens.Journal.Refresh(GameSession.PartyForScene());
            yield return null;
            Assert.IsTrue(screens.Journal.HowToTab);
            var titles = screens.Journal.Body.Query<Label>(className: "journal-title").ToList().Select(l => l.text).ToList();
            CollectionAssert.AreEqual(HowToPlay.Sections().Select(s => s.title).ToList(), titles);
            screens.ToggleJournal();
        }

        [UnityTest]
        public IEnumerator ANewGame_AsksForDifficulty_WithOneLineEach()
        {
            SceneManager.LoadScene(SceneNames.MainMenu);
            yield return WaitFor(() => Object.FindAnyObjectByType<MainMenuScreen>() != null, "the main menu");
            var menu = Object.FindAnyObjectByType<MainMenuScreen>();
            var went = false;
            menu.AskDifficulty(() => went = true);
            yield return null;
            Assert.IsTrue(menu.DifficultyOpen);
            var root = menu.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement.Q(className: "difficulty-choice");
            var titles = root.Query<Label>(className: "option-title").ToList().Select(l => l.text.TrimStart('✓', ' ')).ToList();
            CollectionAssert.AreEqual(new[] { "Story", "Normal", "Hard" }, titles);
            foreach (var difficulty in new[] { Difficulty.Story, Difficulty.Normal, Difficulty.Hard })
            {
                var line = MainMenuScreen.DifficultyLine(difficulty);
                Assert.Less(line.Split(' ').Length, 30);
                Assert.IsTrue(root.Query<Label>(className: "option-facts").ToList().Any(l => l.text == line), $"{difficulty}: one line");
            }

            menu.ChooseDifficulty(Difficulty.Hard);
            Assert.IsTrue(went, "then the new game goes on");
            Assert.AreEqual(Difficulty.Hard, OptionsService.Current.Gameplay.Difficulty);
            OptionsService.Reload();
            Assert.AreEqual(Difficulty.Hard, OptionsService.Current.Gameplay.Difficulty, "kept in the options file");
        }

        /// <summary>After the first lines: no conversation for a moment, so the moving hint can come up.</summary>
        private IEnumerator StandAround()
        {
            yield return WaitFor(() => _reader.Shown.Contains("hint.move"), "the moving hint");
            yield return WaitForNoHint();
        }

        private IEnumerator WaitForNoHint()
        {
            yield return WaitFor(() => Object.FindAnyObjectByType<PartyScreens>()?.Hints?.Showing == null, "hints read");
        }

        private static IEnumerator WaitFor(System.Func<bool> done, string what, float seconds = 20f)
        {
            var start = Time.realtimeSinceStartup;
            while (!done())
            {
                if (Time.realtimeSinceStartup - start > seconds)
                {
                    Assert.Fail("timed out waiting for " + what);
                }

                yield return null;
            }
        }
    }
}
