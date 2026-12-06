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
            _overlay.Clear();
            Screen = null;
            _buttons = UiKit.Box("game-menu-buttons");
            _buttons.Add(UiKit.Label("Paused", "screen-title"));
            _buttons.Add(UiKit.Button("Resume", Close, "menu-button"));
            var save = UiKit.Button("Save", () => OpenScreen(SaveLoadMode.Save), "menu-button");
            _buttons.Add(save);
            _buttons.Add(UiKit.Button("Load", () => OpenScreen(SaveLoadMode.Load), "menu-button"));
            _buttons.Add(UiKit.Button("Options", OpenOptions, "menu-button"));
            _buttons.Add(UiKit.Button("Main Menu", ConfirmMainMenu, "menu-button"));
            _buttons.Add(UiKit.Button("Quit", Quit, "menu-button"));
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

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
