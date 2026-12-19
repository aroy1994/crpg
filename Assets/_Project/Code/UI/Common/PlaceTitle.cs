using System.Linq;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.UI.Common
{
    /// <summary>
    /// PT-2 (item 8): the place's name, shown for a few seconds high on the screen as the party arrives in a scene
    /// (<see cref="SceneTransition.Title"/>), in the loading card's lettering. Made once and kept across scenes.
    /// </summary>
    public sealed class PlaceTitle : MonoBehaviour
    {
        private static PlaceTitle _instance;
        private UIDocument _document;
        private Label _label;

        /// <summary>The name on screen now (tests read it), or null.</summary>
        public static string Showing { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook()
        {
            if (_instance == null)
            {
                var go = new GameObject("Place Title");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<PlaceTitle>();
            }
        }

        private void Update()
        {
            var alpha = SceneTransition.TitleAlpha;
            if (alpha <= 0f)
            {
                if (_label != null && _label.style.display != DisplayStyle.None)
                {
                    _label.style.display = DisplayStyle.None;
                }

                Showing = null;
                return;
            }

            if (!Ready())
            {
                return;
            }

            _label.text = SceneTransition.Title;
            _label.style.opacity = alpha;
            _label.style.display = DisplayStyle.Flex;
            Showing = SceneTransition.Title;
        }

        private bool Ready()
        {
            if (_label != null && _label.panel != null)
            {
                return true;
            }

            // Borrow the panel settings of the scene's own screens; a bare scene without any has nowhere to show it.
            var settings = FindObjectsByType<UIDocument>(FindObjectsSortMode.None).Where(d => d != _document).Select(d => d.panelSettings).FirstOrDefault(p => p != null);
            if (settings == null)
            {
                return false;
            }

            if (_document == null)
            {
                _document = gameObject.AddComponent<UIDocument>();
                _document.sortingOrder = 900;
            }

            _document.panelSettings = settings;
            var root = _document.rootVisualElement;
            root.Clear();
            root.AddToClassList("crpg-root");
            root.pickingMode = PickingMode.Ignore;
            root.style.position = Position.Absolute;
            root.style.left = 0;
            root.style.right = 0;
            root.style.top = 0;
            root.style.bottom = 0;
            root.style.alignItems = Align.Center;
            _label = UiKit.Label(string.Empty, "loading-title");
            _label.pickingMode = PickingMode.Ignore;
            _label.style.position = Position.Absolute;
            // QA 0.1.10: below the quest and standing toasts (top 84 px, just right of centre), which it used to cover.
            _label.style.top = Length.Percent(26);
            _label.style.display = DisplayStyle.None;
            root.Add(_label);
            return true;
        }
    }
}
