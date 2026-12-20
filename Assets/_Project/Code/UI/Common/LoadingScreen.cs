using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Crpg.UI.Common
{
    /// <summary>
    /// V-4: the loading screen between scenes: the painted backdrop, where you're going, and a tip (<c>tip.*</c> data,
    /// never one whose story flag isn't set yet). Scenes load in one go, so the card goes up as the load starts, stays
    /// through it, and fades once the new scene has had a moment to settle.
    /// </summary>
    public sealed class LoadingScreen : MonoBehaviour
    {
        /// <summary>The least time the card stays up, so the tip can be read.</summary>
        public const float MinimumSeconds = 1.6f;

        public const float FadeSeconds = 0.5f;

        private static LoadingScreen _instance;
        private UIDocument _document;
        private VisualElement _card;
        private Label _title;
        private Label _lore;
        private Label _tip;
        private float _shownAt;
        private bool _loaded;
        private string _lateWarmScene;
        private int _framesSinceLoad;

        /// <summary>The tip on screen (tests read it), or null when hidden.</summary>
        public static string ShowingTip { get; private set; }

        /// <summary>QB-8: the lore line on screen (tests read it), or null when hidden.</summary>
        public static string ShowingLore { get; private set; }

        /// <summary>Every tip shown since the game started, in order (tests read it).</summary>
        public static List<string> History { get; } = new List<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook()
        {
            GameSession.SceneLoading -= OnSceneLoading;
            GameSession.SceneLoading += OnSceneLoading;
        }

        private static void OnSceneLoading(string scene)
        {
            // Borrow the panel settings of the screen we're leaving; without one (a bare test scene) there's nothing to show on.
            var settings = FindObjectsByType<UIDocument>(FindObjectsSortMode.None).Select(d => d.panelSettings).FirstOrDefault(p => p != null);
            if (settings == null)
            {
                return;
            }

            if (_instance == null)
            {
                var go = new GameObject("Loading Screen");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<LoadingScreen>();
                _instance._document = go.AddComponent<UIDocument>();
                _instance._document.sortingOrder = 1000;
            }

            _instance.Show(settings, scene);
        }

        private void Show(PanelSettings settings, string scene)
        {
            if (_document.panelSettings != settings)
            {
                _document.panelSettings = settings;
            }

            var root = _document.rootVisualElement;
            if (_card == null || _card.panel == null)
            {
                root.Clear();
                root.AddToClassList("crpg-root");
                root.pickingMode = PickingMode.Ignore;
                _card = new VisualElement { pickingMode = PickingMode.Ignore };
                _card.AddToClassList("loading-screen");
                // QB-8: the place name, a line of lore and the tip sit in one framed caption over the painted backdrop.
                var caption = UiFrame.Apply(UiKit.Box("loading-caption"), UiFrame.Dark);
                caption.pickingMode = PickingMode.Ignore;
                _title = UiFrame.AsTitle(UiKit.Label(string.Empty, "loading-title"));
                _lore = UiKit.Label(string.Empty, "loading-lore");
                _tip = UiKit.Label(string.Empty, "loading-tip");
                // H-6: the card is only a picture; clicks go through it to the world the moment the scene is playable.
                _title.pickingMode = PickingMode.Ignore;
                _lore.pickingMode = PickingMode.Ignore;
                _tip.pickingMode = PickingMode.Ignore;
                var rule = UiFrame.NewRule();
                caption.Add(_title);
                caption.Add(rule);
                caption.Add(_lore);
                caption.Add(_tip);
                _card.Add(caption);
                root.Add(_card);
                root.style.position = Position.Absolute;
                root.style.left = 0;
                root.style.right = 0;
                root.style.top = 0;
                root.style.bottom = 0;
            }

            var registry = ContentSource.Registry;
            _title.text = Crpg.Game.Story.LoadingTips.PlaceName(registry, scene);
            var tip = Crpg.Game.Story.LoadingTips.Pick(registry, GameSession.Party?.Flags, n => Random.Range(0, n));
            _tip.text = tip?.Text ?? string.Empty;
            var lore = Crpg.Game.Story.LoadingTips.PickLore(registry, GameSession.Party?.Flags, n => Random.Range(0, n));
            _lore.text = lore?.Text ?? string.Empty;
            _lore.style.display = lore == null ? DisplayStyle.None : DisplayStyle.Flex;
            ShowingLore = lore?.Text;
            ShowingTip = tip?.Text;
            if (tip != null)
            {
                History.Add(tip.Id);
            }

            _card.style.display = DisplayStyle.Flex;
            _card.style.opacity = 1f;
            Crpg.Unity.Interface.HudLayout.Loading = true;
            Crpg.Unity.Interface.HudLayout.LoadingCardShown = true;
            _shownAt = Time.unscaledTime;
            _loaded = false;
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }

        private void OnDestroy()
        {
            Crpg.Unity.Interface.HudLayout.Loading = false;
            Crpg.Unity.Interface.HudLayout.LoadingCardShown = false;
        }

        private void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= OnLoaded;
            _loaded = true;
            WarmShaders(scene.name);
            _lateWarmScene = scene.name;
            _framesSinceLoad = 0;
            // The load itself took real time: count the minimum from here, at least a short beat after it.
            _shownAt = Mathf.Max(_shownAt, Time.unscaledTime - MinimumSeconds + 0.4f);
        }

        private static readonly HashSet<string> Warmed = new HashSet<string>();
        private static readonly HashSet<string> WarmedLate = new HashSet<string>();

        /// <summary>QB-13: frames after the load before the second warm-up: every Awake and Start in the scene has run by then.</summary>
        public const int LateWarmFrames = 3;

        /// <summary>QB-13: materials the life effects load from Resources the first time they're used, often mid-scene.</summary>
        private static readonly string[] LateMaterials = { "Prints/Footprint", "Wildlife/Wildlife", "Wildlife/Moth", "Wildlife/Leaf", "Wildlife/Mist" };

        /// <summary>
        /// DD-1 (item 6): the single slow frames on arrival (4–17 fps in the perftest) were shaders compiled the first
        /// time something was drawn. Compiling every loaded shader while this card is still up moves that wait behind
        /// the loading screen. Once per scene per session; the built game only (the editor compiles shaders its own way).
        /// </summary>
        private static void WarmShaders(string scene)
        {
            if (Application.isEditor || !Warmed.Add(scene))
            {
                return;
            }

#pragma warning disable CS0618 // still the way to compile every loaded variant on Direct3D 11
            Shader.WarmupAllShaders();
#pragma warning restore CS0618
        }

        /// <summary>
        /// QB-13 (Q-11): the first warm-up runs as the scene finishes loading, before its objects' Start: what they load
        /// then (the animals, the camp and combat pieces, the effect pools) and the effect libraries a scene reaches for
        /// on first use were compiled the first time they were drawn, mid-scene. A few frames later, with the card still
        /// up, those are loaded and the warm-up runs again; it only compiles what is new, so it costs a few hundredths of
        /// a second. Once per scene per session; the built game only.
        /// </summary>
        private static void WarmShadersLate(string scene)
        {
            if (Application.isEditor || !WarmedLate.Add(scene))
            {
                return;
            }

            Crpg.Unity.Fx.FxLibrary.Load();
            Crpg.Unity.Combat.CombatFxLibrary.Load();
            foreach (var path in LateMaterials)
            {
                Resources.Load<Material>(path);
            }

#pragma warning disable CS0618 // as above
            Shader.WarmupAllShaders();
#pragma warning restore CS0618
        }

        private void Update()
        {
            if (_card == null || _card.style.display == DisplayStyle.None || !_loaded)
            {
                return;
            }

            if (_lateWarmScene != null && ++_framesSinceLoad >= LateWarmFrames)
            {
                WarmShadersLate(_lateWarmScene);
                _lateWarmScene = null;
            }

            var t = Time.unscaledTime - _shownAt - MinimumSeconds;
            if (t <= 0f)
            {
                return;
            }

            _card.style.opacity = Mathf.Clamp01(1f - (t / FadeSeconds));
            Crpg.Unity.Interface.HudLayout.Loading = false;
            if (t >= FadeSeconds)
            {
                _card.style.display = DisplayStyle.None;
                ShowingTip = null;
                ShowingLore = null;
                Crpg.Unity.Interface.HudLayout.LoadingCardShown = false;
            }
        }
    }
}
