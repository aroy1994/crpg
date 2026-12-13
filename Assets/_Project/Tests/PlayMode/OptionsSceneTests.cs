using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Settings;
using Crpg.Game.Story;
using Crpg.Unity.Combat;
using Crpg.Unity.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Crpg.Tests.PlayMode
{
    /// <summary>B-8: options apply and survive a restart; tutorial hints show once each.</summary>
    public class OptionsSceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test_Movement.unity";

        private Crpg.UI.Party.PartyScreens _screens;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Runs in the editor only.");
            yield break;
#endif
            yield return null;
            HeroPointQuiet.ForSceneParty();
            _screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
        }

        [UnityTearDown]
        public IEnumerator PutOptionsBack()
        {
            SaveFolderSetup.UseTestOptions();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Options_ApplyAtOnce_AndSurviveARestart()
        {
            _screens.GameMenu.Open();
            _screens.GameMenu.OpenOptions();
            var view = _screens.GameMenu.OptionsScreen;
            foreach (Crpg.UI.Menu.OptionsView.Tab tab in System.Enum.GetValues(typeof(Crpg.UI.Menu.OptionsView.Tab)))
            {
                view.ShowTab(tab);
                yield return null;
                Assert.Greater(view.Panel.Query<VisualElement>().ToList().Count, 5, $"{tab} draws");
            }

            var options = OptionsService.Current;
            options.Graphics.VSync = false;
            options.Graphics.FrameCap = 60;
            options.Audio.Master = 0.4f;
            options.Gameplay.EnemyTurnPace = 0f;
            options.Gameplay.ShowRollBreakdowns = false;
            options.Gameplay.Autosave = false;
            OptionsService.ApplyAll();
            GameInput.CameraFollow.ApplyBindingOverride(0, "<Keyboard>/k");
            OptionsService.Save();

            Assert.AreEqual(0, QualitySettings.vSyncCount);
            Assert.AreEqual(60, Application.targetFrameRate);
            Assert.AreEqual(0.4f, AudioListener.volume, 0.001f);
            Assert.AreEqual(0f, GameplayOptions.EnemyTurnPace);

            // A restart: everything comes back from the file.
            GameInput.ResetToDefaults();
            GameplayOptions.Apply(new GameplayOptionsData());
            AudioListener.volume = 1f;
            OptionsService.Reload();
            Assert.AreEqual(0.4f, AudioListener.volume, 0.001f);
            Assert.AreEqual(60, Application.targetFrameRate);
            Assert.IsFalse(GameplayOptions.ShowRollBreakdowns);
            Assert.IsFalse(GameplayOptions.Autosave);
            Assert.AreEqual("<Keyboard>/k", GameInput.CameraFollow.bindings[0].effectivePath);
            StringAssert.Contains("K", GameInput.Keys(GameInput.CameraFollow));

            GameInput.ResetToDefaults();
            Assert.AreEqual("<Keyboard>/f", GameInput.CameraFollow.bindings[0].effectivePath);
            _screens.GameMenu.Close();
        }

        [UnityTest]
        public IEnumerator Hints_ShowOnceEach_AndTheJournalKeepsThem()
        {
            OptionsService.Current.Gameplay.Hints = true;
            GameplayOptions.Apply(OptionsService.Current.Gameplay);

            // V-4: the moving hint would come up as soon as the party walks; this test is about the others.
            OptionsService.Current.SeenHints.Add("hint.move");
            HintEvents.Raise(HintData.LockedDoor);
            yield return null;
            Assert.AreEqual("hint.locked", _screens.Hints.Showing?.Id);
            _screens.Hints.Dismiss();

            HintEvents.Raise(HintData.LockedDoor);
            Assert.IsNull(_screens.Hints.Showing, "once only");

            // Walking into the cutthroats starts a fight, which brings up the combat hint by itself.
            var combat = Object.FindAnyObjectByType<CombatController>();
            combat.AiStepDelay = 0.02f;
            Object.FindAnyObjectByType<Crpg.Unity.Movement.PartyController>().OrderMove(new Vector3(-4f, 0f, 7f));
            var waited = 0f;
            while (!combat.InCombat && waited < 30f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.IsTrue(combat.InCombat);
            Assert.AreEqual("hint.combat", _screens.Hints.Showing?.Id);
            CollectionAssert.AreEquivalent(new[] { "hint.move", "hint.locked", "hint.combat" }, OptionsService.Hints.Seen().Select(h => h.Id));

            // Seen hints are kept in the options file, so a restart doesn't show them again.
            OptionsService.Reload();
            CollectionAssert.Contains(OptionsService.Current.SeenHints, "hint.combat");
            Assert.IsNull(OptionsService.Hints.Fire(HintData.CombatStarted));
        }
    }
}
