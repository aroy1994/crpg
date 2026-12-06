using System.Linq;
using Crpg.Data;
using Crpg.UI.Common;
using Crpg.Unity.Characters;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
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
        private HoverTip _tip;
        private VisualElement _screen;
        private SaveLoadView _load;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.AddToClassList("crpg-root");
            _tip = new HoverTip(root);

            var screen = UiKit.Box("menu-screen");
            screen.Add(UiKit.Label("Untitled CRPG", "game-title"));
            screen.Add(UiKit.Label("Test build: milestone 3", "muted"));

            _menu = UiKit.Box("menu-buttons");
            var latest = SaveService.Instance.Slots.Latest();
            if (latest != null)
            {
                var resume = UiKit.Button("Continue", () => SaveService.Instance.Load(latest), "menu-button", "crpg-button--primary");
                _tip.Attach(resume, () => $"{latest.Label} · {latest.Header.Location} · {latest.Header.SavedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm}");
                _menu.Add(resume);
            }

            _menu.Add(UiKit.Button("New Game", () => SceneManager.LoadScene(SceneNames.CharacterCreation), "menu-button"));
            _menu.Add(UiKit.Button("Quick Start", () => Show(_quickStart), "menu-button"));
            _menu.Add(UiKit.Button("Test Fight (stand-in party)", () => SceneManager.LoadScene(SceneNames.TestMovement), "menu-button"));
            _menu.Add(UiKit.Button("Load Game", OpenLoad, "menu-button"));
            _menu.Add(UiKit.Button("Options", OpenOptions, "menu-button"));
            _menu.Add(UiKit.Button("Quit", Quit, "menu-button"));
            screen.Add(_menu);

            _quickStart = BuildQuickStart();
            screen.Add(_quickStart);
            root.Add(screen);
            _screen = screen;
            Show(_menu);
        }

        /// <summary>B-8: the Options screen while it's open (tests and screenshots use it).</summary>
        public OptionsView Options { get; private set; }

        public void OpenOptions()
        {
            _menu.style.display = DisplayStyle.None;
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
            _menu.style.display = DisplayStyle.None;
            _load = new SaveLoadView(_screen, SaveLoadMode.Load, () =>
            {
                _load = null;
                Show(_menu);
            });
        }

        private VisualElement BuildQuickStart()
        {
            var registry = ContentSource.Registry;
            var panel = UiKit.Box("quick-start");
            panel.Add(UiKit.Label("Choose a ready-made character", "section-title"));
            var row = UiKit.Box("quick-start-row");
            foreach (var id in QuickStartBuildIds.Where(registry.Contains))
            {
                var build = registry.Get<BuildData>(id);
                var card = new Button(() => StartWith(build));
                card.AddToClassList("quick-card");
                var image = new Image { image = PortraitLibrary.Get(build.Portrait), scaleMode = ScaleMode.ScaleAndCrop };
                image.AddToClassList("portrait-image");
                card.Add(image);
                card.Add(UiKit.Label(build.Name, "option-title"));
                card.Add(UiKit.Label($"{Names.Of(registry, build.HeritageId)} {Names.Of(registry, build.ClassId)}", "option-facts"));
                _tip.Attach(card, () => build.Description);
                row.Add(card);
            }

            panel.Add(row);
            panel.Add(UiKit.Button("Back", () => Show(_menu)));
            return panel;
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
