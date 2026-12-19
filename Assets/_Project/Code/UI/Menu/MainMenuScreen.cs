using System.Linq;
using Crpg.Data;
using Crpg.UI.Common;
using Crpg.Unity.Characters;
using Crpg.Unity.Content;
using Crpg.Game.Combat;
using Crpg.Unity.Session;
using Crpg.Unity.Settings;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Crpg.UI.Menu
{
    /// <summary>
    /// The main menu: Continue (the newest save), New Game (character creation), Quick Start (one of the ready-made
    /// characters straight into the test scene), Load Game, and Quit.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MainMenuScreen : MonoBehaviour
    {
        /// <summary>The ready-made quick-start characters, in menu order.</summary>
        public static readonly string[] QuickStartBuildIds =
        {
            "build.quickstart-fighter", "build.quickstart-rogue", "build.quickstart-cleric", "build.quickstart-sorcerer",
        };

        private VisualElement _menu;
        private VisualElement _quickStart;
        private VisualElement _difficulty;
        private VisualElement _credits;
        private System.Action _afterDifficulty;
        private HoverTip _tip;
        private VisualElement _screen;
        private SaveLoadView _load;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.AddToClassList("crpg-root");
            // Z-3 (R5-18): as in character creation, a tip sits beside the card it describes (the difficulty cards and
            // the Quick Start cards) instead of trailing the pointer.
            _tip = new HoverTip(root) { BesideElement = true };

            var screen = UiKit.Box("menu-screen");
            // X-1: the series title large, this release below it.
            screen.Add(UiKit.Label(GameTitle.Series, "game-title"));
            screen.Add(UiKit.Label(GameTitle.Release, "game-subtitle"));
            screen.Add(UiKit.Label("Version " + Application.version, "muted", "menu-version"));

            _menu = UiFrame.Apply(UiKit.Box("menu-buttons"), UiFrame.Wood); // QB-8
            var latest = SaveService.Instance.Slots.Latest();
            if (latest != null)
            {
                var resume = UiKit.Button("Continue", () => SaveService.Instance.Load(latest), "menu-button", "crpg-button--primary");
                _tip.Attach(resume, () => $"{latest.Label} · {latest.Header.Location} · {latest.Header.SavedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm}");
                _menu.Add(resume);
            }

            _menu.Add(UiKit.Button("New Game", () => AskDifficulty(() => SceneManager.LoadScene(SceneNames.CharacterCreation)), "menu-button"));
            _menu.Add(UiKit.Button("Quick Start", () => AskDifficulty(() => Show(_quickStart)), "menu-button"));
            if (DeveloperMode.IsOn)
            {
                // P-4 fix 21: the test fight is a developer tool.
                _menu.Add(UiKit.Button("Test Fight (stand-in party)", () => SceneManager.LoadScene(SceneNames.TestMovement), "menu-button"));
            }
            _menu.Add(UiKit.Button("Load Game", OpenLoad, "menu-button"));
            _menu.Add(UiKit.Button("Options", OpenOptions, "menu-button"));
            _menu.Add(UiKit.Button("Credits", ShowCredits, "menu-button"));
            _menu.Add(UiKit.Button("Quit", Quit, "menu-button"));
            screen.Add(_menu);

            _quickStart = BuildQuickStart();
            screen.Add(_quickStart);
            _difficulty = UiFrame.Apply(UiKit.Box("difficulty-choice"), UiFrame.Wood);
            screen.Add(_difficulty);
            _credits = BuildCredits();
            screen.Add(_credits);
            root.Add(screen);
            _screen = screen;
            Show(_menu);
        }

        /// <summary>B-8: the Options screen while it's open (tests and screenshots use it).</summary>
        public OptionsView Options { get; private set; }

        public void OpenOptions()
        {
            Show(null); // every menu panel hides, the Credits too
            Options = new OptionsView(_screen, () =>
            {
                Options?.Close();
                Options = null;
                Show(_menu);
            });
        }

        /// <summary>The Load Game screen while it's open (tests use it).</summary>
        public SaveLoadView LoadScreen => _load;

        public void OpenLoad()
        {
            Show(null); // every menu panel hides, the Credits too
            _load = new SaveLoadView(_screen, SaveLoadMode.Load, () =>
            {
                _load = null;
                Show(_menu);
            });
        }

        private VisualElement BuildQuickStart()
        {
            var registry = ContentSource.Registry;
            var panel = UiFrame.Apply(UiKit.Box("quick-start"), UiFrame.Wood);
            panel.Add(UiKit.Label("Choose a ready-made character", "section-title"));
            var row = UiKit.Box("quick-start-row");
            foreach (var id in QuickStartBuildIds.Where(registry.Contains))
            {
                var build = registry.Get<BuildData>(id);
                var card = new Button();
                UiKit.ActOnPress(card, () => StartWith(build));
                card.AddToClassList("quick-card");
                var image = new Image { image = PortraitLibrary.For(build), scaleMode = ScaleMode.ScaleAndCrop };
                image.AddToClassList("portrait-image");
                card.Add(image);
                card.Add(UiKit.Label(build.Name, "option-title"));
                card.Add(UiKit.Label($"{Names.Of(registry, build.HeritageId)} {Names.Of(registry, build.ClassId)}", "option-facts"));
                _tip.Attach(card, () => $"<b>{build.Name}</b>\n{build.Description}");
                row.Add(card);
            }

            panel.Add(row);
            panel.Add(UiKit.Button("Back", () => Show(_menu)));
            return panel;
        }

        /// <summary>V-4: one plain line on each difficulty, for the new-game choice.</summary>
        public static string DifficultyLine(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Story: return "For the tale. Enemies are weaker, so fights forgive mistakes.";
                case Difficulty.Hard: return "For veterans of the rules. Every enemy is tougher and hits harder.";
                default: return "Fights as they were made. Plan your turns and use your whole party.";
            }
        }

        /// <summary>The difficulty choice while it's open (tests use it).</summary>
        public bool DifficultyOpen => _difficulty.style.display == DisplayStyle.Flex;

        /// <summary>V-4: a new game first asks how hard the fights should be (it can be changed later in Options).</summary>
        public void AskDifficulty(System.Action then)
        {
            _afterDifficulty = then;
            _difficulty.Clear();
            _difficulty.Add(UiKit.Label("How hard should the fights be?", "section-title"));
            var current = OptionsService.Current.Gameplay.Difficulty;
            foreach (var difficulty in new[] { Difficulty.Story, Difficulty.Normal, Difficulty.Hard })
            {
                var choice = difficulty;
                _difficulty.Add(UiKit.Option(choice.ToString(), DifficultyLine(choice), GameMenuView.DifficultyText(choice), choice == current, () => ChooseDifficulty(choice), _tip));
            }

            _difficulty.Add(UiKit.Label("You can change this at any time in Options.", "muted"));
            _difficulty.Add(UiKit.Button("Back", () => Show(_menu)));
            Show(_difficulty);
        }

        public void ChooseDifficulty(Difficulty difficulty)
        {
            OptionsService.Current.Gameplay.Difficulty = difficulty;
            OptionsService.Save();
            var then = _afterDifficulty;
            _afterDifficulty = null;
            then?.Invoke();
        }

        public static void StartWith(BuildData build)
        {
            GameSession.NewGame(build.Clone());
            GameSession.BeginNewGame();
        }

        private void Show(VisualElement panel)
        {
            _menu.style.display = panel == _menu ? DisplayStyle.Flex : DisplayStyle.None;
            _quickStart.style.display = panel == _quickStart ? DisplayStyle.Flex : DisplayStyle.None;
            _difficulty.style.display = panel == _difficulty ? DisplayStyle.Flex : DisplayStyle.None;
            _credits.style.display = panel == _credits ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void ShowCredits() => Show(_credits);

        /// <summary>True while the Credits panel is showing (for tests).</summary>
        public bool CreditsOpen => _credits != null && _credits.style.display == DisplayStyle.Flex;

        /// <summary>V-7: the Credits panel, from <see cref="Credits"/>.</summary>
        private VisualElement BuildCredits()
        {
            var panel = UiFrame.Apply(UiKit.Box("credits"), UiFrame.Wood);
            panel.Add(UiFrame.AsTitle(UiKit.Label("Credits", "window-title")));
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("credits-scroll");
            foreach (var (heading, lines) in Credits.Sections())
            {
                scroll.Add(UiKit.Label(heading, "credits-heading"));
                foreach (var line in lines)
                {
                    scroll.Add(UiKit.Label(line, "credits-line"));
                }
            }

            panel.Add(scroll);
            panel.Add(UiKit.Button("Back", () => Show(_menu)));
            return panel;
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Debug.Log("Quit chosen on the main menu.");
            Application.Quit();
#endif
        }
    }
}
