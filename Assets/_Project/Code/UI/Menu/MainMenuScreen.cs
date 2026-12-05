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
    /// The main menu: New Game (character creation), Quick Start (one of the ready-made characters straight into the
    /// test scene), and Quit. Load Game arrives with saves.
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
            _menu.Add(UiKit.Button("New Game", () => SceneManager.LoadScene(SceneNames.CharacterCreation), "menu-button"));
            _menu.Add(UiKit.Button("Quick Start", () => Show(_quickStart), "menu-button"));
            _menu.Add(UiKit.Button("Test Fight (stand-in party)", () => SceneManager.LoadScene(SceneNames.TestMovement), "menu-button"));
            _menu.Add(UiKit.Button("Quit", Quit, "menu-button"));
            screen.Add(_menu);

            _quickStart = BuildQuickStart();
            screen.Add(_quickStart);
            root.Add(screen);
            Show(_menu);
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
            SceneManager.LoadScene(SceneNames.TestMovement);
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
