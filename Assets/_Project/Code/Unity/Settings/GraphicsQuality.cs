using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Crpg.Unity.Settings
{
    /// <summary>
    /// V-5: the Quality setting (Low / Medium / High). High is the project's own render settings; Medium and Low trim
    /// the costliest parts for slower machines: shadow distance and detail first, then the render scale. The changes
    /// are made to the active render pipeline asset in memory, in the built game only: in the editor they would be
    /// saved back into the project's asset.
    /// </summary>
    public static class GraphicsQuality
    {
        public const string Low = "low";
        public const string Medium = "medium";
        public const string High = "high";

        public static readonly string[] Levels = { Low, Medium, High };

        /// <summary>DD-1: the lamp-shadow atlas on High (the URP asset asks for 4096).</summary>
        public const int HighAdditionalShadowResolution = 2048;

        /// <summary>The level last applied (also in the editor, where nothing changes).</summary>
        public static string Current { get; private set; } = High;

        private static Original _original;

        private sealed class Original
        {
            public float RenderScale;
            public float ShadowDistance;
            public int Cascades;
            public int MainShadowResolution;
            public int AdditionalShadowResolution;
            public float LodBias;
        }

        public static string Label(string level) => level == Low ? "Low" : level == Medium ? "Medium" : "High";

        /// <summary>One line on what the level gives up, for the Options screen.</summary>
        public static string Description(string level)
        {
            switch (level)
            {
                case Low: return "Low: shorter, softer-edged shadows, no contact shading and a slightly lower render resolution. For older or small laptops.";
                case Medium: return "Medium: shadows reach less far and with less detail. Most laptops.";
                default: return "High: the full look. Gaming laptops and desktops.";
            }
        }

        public static void Apply(string level)
        {
            Current = System.Array.IndexOf(Levels, level) >= 0 ? level : High;
            if (Application.isEditor || !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp))
            {
                return;
            }

            if (_original == null)
            {
                _original = new Original
                {
                    RenderScale = urp.renderScale,
                    ShadowDistance = urp.shadowDistance,
                    Cascades = urp.shadowCascadeCount,
                    MainShadowResolution = urp.mainLightShadowmapResolution,
                    AdditionalShadowResolution = urp.additionalLightsShadowmapResolution,
                    LodBias = QualitySettings.lodBias,
                };
            }

            var o = _original;
            switch (Current)
            {
                case Low:
                    urp.renderScale = 0.8f;
                    urp.shadowDistance = Mathf.Min(o.ShadowDistance, 25f);
                    urp.shadowCascadeCount = 1;
                    urp.mainLightShadowmapResolution = 1024;
                    urp.additionalLightsShadowmapResolution = 512;
                    QualitySettings.lodBias = o.LodBias * 0.7f;
                    break;
                case Medium:
                    urp.renderScale = o.RenderScale;
                    urp.shadowDistance = Mathf.Min(o.ShadowDistance, 35f);
                    urp.shadowCascadeCount = Mathf.Min(o.Cascades, 2);
                    urp.mainLightShadowmapResolution = Mathf.Min(o.MainShadowResolution, 2048);
                    urp.additionalLightsShadowmapResolution = Mathf.Min(o.AdditionalShadowResolution, 1024);
                    QualitySettings.lodBias = o.LodBias;
                    break;
                default:
                    urp.renderScale = o.RenderScale;
                    urp.shadowDistance = o.ShadowDistance;
                    urp.shadowCascadeCount = o.Cascades;
                    urp.mainLightShadowmapResolution = o.MainShadowResolution;
                    // DD-1 (item 6): a 4096 atlas for lamp shadows (six faces per point light) gave Silverdell its slow frames on
                    // High; 2048 keeps the lamps' shadows crisp at the game camera's distance.
                    urp.additionalLightsShadowmapResolution = Mathf.Min(o.AdditionalShadowResolution, HighAdditionalShadowResolution);
                    QualitySettings.lodBias = o.LodBias;
                    break;
            }

            // CC-2: ambient occlusion is the new look's one costly part: half resolution on Medium, off on Low.
            Art.AreaLookQuality.Apply(urp, Current);
        }
    }
}
