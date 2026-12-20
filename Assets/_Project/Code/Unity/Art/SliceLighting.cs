using System.Collections;
using Crpg.Unity.Settings;
using UnityEngine;

namespace Crpg.Unity.Art
{
    /// <summary>
    /// QB-5: the run-time half of a scene's placed lighting (GreyboxBuilder.Lighting puts it on the scene's
    /// "QB5 Lighting" root). Two jobs:
    /// - Reflection probes: the scene's light changes with the clock and the area look, so its probes are realtime ones
    ///   rendered only when asked: once a moment after the scene starts, then again when the look's light has changed
    ///   enough to show (a new hour, a new area). One probe a frame, a face a frame. On Low they render once only.
    /// - Quality: the lamps it lists as "shadows on High only" lose their shadows on Medium and Low (the lamps still
    ///   light; only their shadow maps go).
    /// Nothing here touches the rules' light levels.
    /// </summary>
    public sealed class SliceLighting : MonoBehaviour
    {
        /// <summary>How much the key light's strength or the fog's colour must move before the probes render again.</summary>
        public const float RefreshChange = 0.12f;

        /// <summary>Real seconds between looks at the light.</summary>
        public const float CheckSeconds = 3f;

        [SerializeField] private ReflectionProbe[] probes = new ReflectionProbe[0];

        [SerializeField, Tooltip("Lamps whose shadows only show on High.")]
        private Light[] highOnlyShadows = new Light[0];

        private LightShadows[] _shadowsAsBuilt;
        private float _renderedKey = float.NaN;
        private Color _renderedFog;
        private bool _rendering;

        public ReflectionProbe[] Probes
        {
            get => probes;
            set => probes = value ?? new ReflectionProbe[0];
        }

        public Light[] HighOnlyShadows
        {
            get => highOnlyShadows;
            set => highOnlyShadows = value ?? new Light[0];
        }

        /// <summary>Times the probes have been rendered since the scene started (tests and the fps readout).</summary>
        public int Renders { get; private set; }

        /// <summary>True when the lamps on the list keep their shadows at a quality level.</summary>
        public static bool LampShadowsAt(string level) => level == GraphicsQuality.High;

        /// <summary>True when the probes follow the light after the first render at a quality level.</summary>
        public static bool ProbesFollowAt(string level) => level != GraphicsQuality.Low;

        /// <summary>
        /// True when the light has moved far enough from what the probes last saw to render them again. NaN for the
        /// last key means they were never rendered.
        /// </summary>
        public static bool NeedsRender(float lastKey, Color lastFog, float key, Color fog)
        {
            if (float.IsNaN(lastKey))
            {
                return true;
            }

            var keyChange = Mathf.Abs(key - lastKey) / Mathf.Max(0.1f, lastKey);
            var fogChange = Mathf.Abs(fog.r - lastFog.r) + Mathf.Abs(fog.g - lastFog.g) + Mathf.Abs(fog.b - lastFog.b);
            return keyChange > RefreshChange || fogChange > RefreshChange;
        }

        private void OnEnable()
        {
            // No graphics device (batch tests run with -nographics): rendering a probe there crashes the editor.
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                ApplyQuality(GraphicsQuality.Current);
                return;
            }

            // The project's quality levels have realtime probes off; these are rendered only on demand, so they cost
            // nothing between renders. The switch is a run-time one (no ProjectSettings change).
            QualitySettings.realtimeReflectionProbes = true;
            ApplyQuality(GraphicsQuality.Current);
            StartCoroutine(Watch());
        }

        private void OnDisable()
        {
            ApplyQuality(GraphicsQuality.High);
            _rendering = false;
        }

        /// <summary>Gives the listed lamps their shadows on High and takes them away below it.</summary>
        public void ApplyQuality(string level)
        {
            if (_shadowsAsBuilt == null || _shadowsAsBuilt.Length != highOnlyShadows.Length)
            {
                _shadowsAsBuilt = new LightShadows[highOnlyShadows.Length];
                for (var i = 0; i < highOnlyShadows.Length; i++)
                {
                    _shadowsAsBuilt[i] = highOnlyShadows[i] != null ? highOnlyShadows[i].shadows : LightShadows.None;
                }
            }

            var keep = LampShadowsAt(level);
            for (var i = 0; i < highOnlyShadows.Length; i++)
            {
                if (highOnlyShadows[i] != null)
                {
                    highOnlyShadows[i].shadows = keep ? _shadowsAsBuilt[i] : LightShadows.None;
                }
            }
        }

        private IEnumerator Watch()
        {
            // A couple of frames first: the area look lights the scene on its first frames.
            yield return null;
            yield return null;
            while (isActiveAndEnabled)
            {
                var look = AreaLookShots.Director != null ? AreaLookShots.Director.Current : null;
                var key = look != null ? look.KeyIntensity : 1f;
                var fog = look != null ? look.FogColor : RenderSettings.fogColor;
                var follow = ProbesFollowAt(GraphicsQuality.Current) || Renders == 0;
                if (!_rendering && follow && NeedsRender(_renderedKey, _renderedFog, key, fog))
                {
                    _renderedKey = key;
                    _renderedFog = fog;
                    yield return RenderAll();
                }

                yield return new WaitForSecondsRealtime(CheckSeconds);
            }
        }

        private IEnumerator RenderAll()
        {
            _rendering = true;
            foreach (var probe in probes)
            {
                if (!_rendering)
                {
                    yield break;
                }

                if (probe == null || !probe.isActiveAndEnabled)
                {
                    continue;
                }

                var id = probe.RenderProbe();
                while (_rendering && probe != null && !probe.IsFinishedRendering(id))
                {
                    yield return null;
                }
            }

            Renders++;
            _rendering = false;
        }
    }
}
