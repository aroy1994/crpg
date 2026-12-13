using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Crpg.Unity.Settings
{
    /// <summary>
    /// U-3 (owner): the Brightness option. A global post-process volume above every scene's own, whose exposure is the
    /// scene's exposure plus the player's offset, so each scene keeps its grade and only gets lighter or darker.
    /// </summary>
    public sealed class BrightnessVolume : MonoBehaviour
    {
        /// <summary>Above any volume a scene builder places (they use 0 to 10).</summary>
        public const float Priority = 1000f;

        private static BrightnessVolume _instance;
        private Volume _volume;
        private ColorAdjustments _color;
        private float _offset;

        public static float Offset => _instance != null ? _instance._offset : 0f;

        /// <summary>The exposure it applies now (the scene's own plus the offset); for tests.</summary>
        public static float AppliedExposure => _instance != null && _instance._color != null ? _instance._color.postExposure.value : 0f;

        public static void Apply(float offset)
        {
            if (_instance == null)
            {
                var go = new GameObject("Brightness (options)");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<BrightnessVolume>();
                _instance.Build();
            }

            _instance._offset = offset;
            _instance.Refresh();
        }

        private void Build()
        {
            _volume = gameObject.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = Priority;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Brightness (runtime)";
            _color = profile.Add<ColorAdjustments>(true);
            _volume.sharedProfile = profile;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Refresh();

        private void Refresh()
        {
            if (_color == null)
            {
                return;
            }

            // Every other effect on the scene's grade (bloom, contrast, color) is left alone: only exposure is set.
            _color.postExposure.Override(SceneExposure() + _offset);
            _volume.enabled = !Mathf.Approximately(_offset, 0f);
        }

        /// <summary>The exposure the scene's own highest-priority global volume sets (0 if none sets it).</summary>
        private float SceneExposure()
        {
            var own = FindObjectsByType<Volume>(FindObjectsSortMode.None)
                .Where(v => v != _volume && v.isGlobal && v.enabled && v.sharedProfile != null)
                .OrderByDescending(v => v.priority)
                .Select(v => v.sharedProfile.TryGet<ColorAdjustments>(out var c) && c.postExposure.overrideState ? (float?)c.postExposure.value : null)
                .FirstOrDefault(e => e.HasValue);
            return own ?? 0f;
        }
    }
}
