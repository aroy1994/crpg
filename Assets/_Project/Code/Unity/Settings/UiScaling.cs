using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Crpg.Unity.Settings
{
    /// <summary>
    /// X-5 (V-3): the UI Scale option. The panels scale with the screen from a 1920 x 1080 reference; a bigger interface
    /// is the same thing drawn from a smaller reference. Each panel settings asset's own reference is remembered and put
    /// back when the game stops (so the editor's asset is left as it was).
    /// </summary>
    public static class UiScaling
    {
        private static readonly Dictionary<PanelSettings, Vector2Int> Reference = new Dictionary<PanelSettings, Vector2Int>();

        /// <summary>The scale last applied (1 is 100%).</summary>
        public static float Current { get; private set; } = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded += (_, __) => Apply(Current);
            Application.quitting += Restore;
            Apply(OptionsService.Current.Graphics.UiScale);
        }

        public static void Apply(float scale)
        {
            Current = scale <= 0f ? 1f : scale;
            foreach (var document in Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
            {
                var settings = document.panelSettings;
                if (settings == null || settings.scaleMode != PanelScaleMode.ScaleWithScreenSize)
                {
                    continue;
                }

                if (!Reference.TryGetValue(settings, out var reference))
                {
                    reference = settings.referenceResolution;
                    Reference[settings] = reference;
                }

                settings.referenceResolution = new Vector2Int(Mathf.RoundToInt(reference.x / Current), Mathf.RoundToInt(reference.y / Current));
            }
        }

        public static void Restore()
        {
            foreach (var pair in Reference)
            {
                if (pair.Key != null)
                {
                    pair.Key.referenceResolution = pair.Value;
                }
            }

            Reference.Clear();
            Current = 1f;
        }
    }
}
