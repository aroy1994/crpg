using System;
using Crpg.Game.Combat;
using Crpg.Game.Saves;
using Crpg.UI.Common;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Crpg.UI.Menu
{
    /// <summary>The in-game Esc menu: Resume, Save, Load, Options, Main Menu, Quit (SV-2, SV-4, 4-8).</summary>
    public sealed class GameMenuView
    {
        private readonly VisualElement _overlay;
        private readonly Func<bool> _inCombat;
        private VisualElement _buttons;
        private Label _status;

        public GameMenuView(VisualElement root, Func<bool> inCombat)
        {
            _inCombat = inCombat;
            _overlay = UiKit.Box("game-menu");
            _overlay.style.display = DisplayStyle.None;
            root.Add(_overlay);
        }

        public bool IsOpen => _overlay.style.display == DisplayStyle.Flex;

        /// <summary>The Save or Load screen while it's open (tests use it).</summary>
        public SaveLoadView Screen { get; private set; }

        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        public void Open()
        {
            Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.UiOpen); // BB-3
            _overlay.Clear();
            Screen = null;
            _buttons = UiFrame.Apply(UiKit.Box("game-menu-buttons"), UiFrame.Wood); // QB-8
            _buttons.Add(UiFrame.AsTitle(UiKit.Label("Paused", "screen-title")));
            _buttons.Add(UiKit.Button("Resume", Close, "menu-button"));
            var save = UiKit.Button("Save", () => OpenScreen(SaveLoadMode.Save), "menu-button");
            _buttons.Add(save);
            _buttons.Add(UiKit.Button("Load", () => OpenScreen(SaveLoadMode.Load), "menu-button"));
            _buttons.Add(UiKit.Button("Options", OpenOptions, "menu-button"));
            _buttons.Add(UiKit.Button("Main Menu", ConfirmMainMenu, "menu-button"));
            _buttons.Add(UiKit.Button("Quit", AskQuit, "menu-button"));
            _status = UiKit.Label(string.Empty, "muted");
            _buttons.Add(_status);
            if (_inCombat())
            {
                save.SetEnabled(false);
                _status.text = SaveSlots.CombatMessage;
            }

            _overlay.Add(_buttons);
            _overlay.style.display = DisplayStyle.Flex;
        }

        public void Close()
        {
            if (IsOpen)
            {
                Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.UiClose); // BB-3
            }

            Screen?.Close();
            OptionsScreen?.Close();
            OptionsScreen = null;
            Screen = null;
            _overlay.Clear();
            _overlay.style.display = DisplayStyle.None;
        }

        public void OpenScreen(SaveLoadMode mode)
        {
            if (mode == SaveLoadMode.Save && _inCombat())
            {
                _status.text = SaveSlots.CombatMessage;
                return;
            }

            _buttons.style.display = DisplayStyle.None;
            Screen = new SaveLoadView(_overlay, mode, () =>
            {
                Screen = null;
                if (_buttons != null)
                {
                    _buttons.style.display = DisplayStyle.Flex;
                }
            });
        }

        /// <summary>The Options screen while it's open (tests use it).</summary>
        public VisualElement Options => OptionsScreen?.Panel;

        public OptionsView OptionsScreen { get; private set; }

        /// <summary>B-8: the full Options screen; difficulty there changes this game (4-8) and new games' default.</summary>
        public void OpenOptions()
        {
            _buttons.style.display = DisplayStyle.None;
            OptionsScreen = new OptionsView(_overlay, CloseOptions, () => new PartyStateAccess(() => GameSession.PartyForScene().Difficulty, SetDifficulty));
            OptionsScreen.ShowTab(OptionsView.Tab.Gameplay);
        }

        public void SetDifficulty(Difficulty difficulty)
        {
            GameSession.PartyForScene().Difficulty = difficulty;
            UnityEngine.Object.FindAnyObjectByType<Crpg.Unity.Combat.CombatController>()?.OnDifficultyChanged();
        }

        public static string DifficultyText(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Story: return "Story: every enemy has the weak adjustment (−2 to its numbers, fewer HP). XP is unchanged.";
                case Difficulty.Hard: return "Hard: every enemy has the elite adjustment (+2 to its numbers, more HP). XP is unchanged.";
                default: return "Normal: enemies as written.";
            }
        }

        private void CloseOptions()
        {
            OptionsScreen?.Close();
            OptionsScreen = null;
            _buttons.style.display = DisplayStyle.Flex;
        }

        private void ConfirmMainMenu()
        {
            _status.text = "Unsaved progress will be lost.";
            _buttons.Add(UiKit.Button("Leave to the main menu", () => SceneManager.LoadScene(SceneNames.MainMenu), "crpg-button--primary"));
        }

        /// <summary>The "Are you sure?" row while it's up (tests look at it).</summary>
        public VisualElement QuitConfirm { get; private set; }

        /// <summary>
        /// Z-4 (R5-26): Quit asks first when something would be lost: a fight is on (it can't be saved), or the game
        /// has been played since its last save. With nothing to lose it quits at once, as before.
        /// </summary>
        public void AskQuit()
        {
            var service = SaveService.Current;
            if (service == null || !service.QuitNeedsConfirm)
            {
                Quit();
                return;
            }

            if (QuitConfirm != null && QuitConfirm.parent != null)
            {
                return;
            }

            _status.text = _inCombat() ? PlayTime.QuitInFightQuestion : PlayTime.QuitQuestion;
            QuitConfirm = UiKit.Row(
                UiKit.Button("Quit the game", Quit, "crpg-button--primary"),
                UiKit.Button("Cancel", () =>
                {
                    QuitConfirm?.RemoveFromHierarchy();
                    QuitConfirm = null;
                    _status.text = _inCombat() ? SaveSlots.CombatMessage : string.Empty;
                }, "crpg-button--quiet"));
            _buttons.Add(QuitConfirm);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Debug.Log("Quit chosen in the game menu.");
            Application.Quit();
#endif
        }
    }
}
