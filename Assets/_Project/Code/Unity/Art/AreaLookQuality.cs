using System.Reflection;
using UnityEngine.Rendering.Universal;

namespace Crpg.Unity.Art
{
    /// <summary>
    /// CC-2: what the Quality setting does to the new look's one costly part, screen-space ambient occlusion. High
    /// keeps it as the renderer asset has it; Medium computes it at half resolution; Low turns it off. Called by
    /// <see cref="Crpg.Unity.Settings.GraphicsQuality"/>, which only acts in the built game (in the editor a change
    /// would be saved into the project's asset). Fog stays on at every level: linear fog costs next to nothing.
    /// </summary>
    public static class AreaLookQuality
    {
        public const string AmbientOcclusionFeature = "ScreenSpaceAmbientOcclusion";

        private static bool _known;
        private static bool _wasActive;
        private static bool _wasDownsampled;

        /// <summary>What was last asked for, for tests and the fps readout: "off", "half" or "full".</summary>
        public static string AmbientOcclusion { get; private set; } = "full";

        public static void Apply(UniversalRenderPipelineAsset urp, string level)
        {
            if (urp == null)
            {
                return;
            }

            foreach (var renderer in urp.rendererDataList)
            {
                if (renderer == null)
                {
                    continue;
                }

                foreach (var feature in renderer.rendererFeatures)
                {
                    if (feature == null || feature.GetType().Name != AmbientOcclusionFeature)
                    {
                        continue;
                    }

                    if (!_known)
                    {
                        _known = true;
                        _wasActive = feature.isActive;
                        _wasDownsampled = Downsample(feature, null);
                    }

                    var low = level == Settings.GraphicsQuality.Low;
                    var medium = level == Settings.GraphicsQuality.Medium;
                    feature.SetActive(_wasActive && !low);
                    Downsample(feature, medium || _wasDownsampled);
                    AmbientOcclusion = !feature.isActive ? "off" : medium || _wasDownsampled ? "half" : "full";
                }
            }
        }

        /// <summary>
        /// Reads (and, given a value, sets) the feature's "Downsample" setting. URP keeps its settings class internal,
        /// so this goes by name; if a later URP renames it, nothing is changed and Medium simply keeps full resolution.
        /// </summary>
        private static bool Downsample(ScriptableRendererFeature feature, bool? value)
        {
            try
            {
                const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                var settings = feature.GetType().GetField("m_Settings", any)?.GetValue(feature);
                var field = settings?.GetType().GetField("Downsample", any);
                if (field == null || field.FieldType != typeof(bool))
                {
                    return false;
                }

                if (value.HasValue)
                {
                    field.SetValue(settings, value.Value);
                }

                return (bool)field.GetValue(settings);
            }
            catch (System.Exception)
            {
                return false;
            }
        }
    }
}
