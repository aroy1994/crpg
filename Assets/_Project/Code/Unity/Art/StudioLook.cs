using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Crpg.Unity.Art
{
    /// <summary>
    /// CC-2: the portrait studio's light. Neutral and the same for everyone: a soft key a little warm of white from
    /// the upper left, a cool rim from behind, a low fill, and the studio's own sky fill for the length of the shot
    /// (before this, a portrait took whatever fill the open scene had, so the same face came out differently in the
    /// mine and in town). The numbers are here and nowhere else; change them and re-render every portrait together.
    /// </summary>
    public static class StudioLook
    {
        public static readonly Color KeyColor = new Color(1f, 0.93f, 0.84f);
        public const float KeyIntensity = 1.35f;
        public static readonly Vector3 KeyAngles = new Vector3(35f, 215f, 0f);

        public static readonly Color RimColor = new Color(0.62f, 0.72f, 1f);
        public const float RimIntensity = 0.95f;
        public static readonly Vector3 RimAngles = new Vector3(20f, 30f, 0f);

        public static readonly Color FillColor = new Color(0.62f, 0.6f, 0.62f);
        public const float FillIntensity = 0.4f;
        public static readonly Vector3 FillAngles = new Vector3(10f, 135f, 0f);

        public static readonly Color Sky = new Color(0.3f, 0.3f, 0.33f);
        public static readonly Color Equator = new Color(0.24f, 0.23f, 0.23f);
        public static readonly Color Ground = new Color(0.14f, 0.12f, 0.11f);

        /// <summary>The figure rim in the studio: a little, so a dark hood still parts from a dark background.</summary>
        public const float FigureRim = 0.25f;

        private static readonly int RimId = Shader.PropertyToID(AreaLookDirector.RimGlobal);

        /// <summary>The three studio lights, as children of the studio's rig (they go when the rig does).</summary>
        public static void AddLights(GameObject rig)
        {
            Light(rig, "Key", KeyColor, KeyIntensity, KeyAngles);
            Light(rig, "Rim", RimColor, RimIntensity, RimAngles);
            Light(rig, "Fill", FillColor, FillIntensity, FillAngles);
        }

        /// <summary>The studio's fill, no fog and its rim until the returned scope is disposed; then the scene's own again.</summary>
        public static IDisposable Begin() => new Scope();

        private static void Light(GameObject rig, string name, Color colour, float intensity, Vector3 angles)
        {
            var go = new GameObject(name);
            go.transform.SetParent(rig.transform, false);
            go.transform.rotation = Quaternion.Euler(angles);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = colour;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }

        private sealed class Scope : IDisposable
        {
            private readonly AmbientMode _mode = RenderSettings.ambientMode;
            private readonly Color _light = RenderSettings.ambientLight;
            private readonly Color _sky = RenderSettings.ambientSkyColor;
            private readonly Color _equator = RenderSettings.ambientEquatorColor;
            private readonly Color _ground = RenderSettings.ambientGroundColor;
            private readonly bool _fog = RenderSettings.fog;
            private readonly float _rim = Shader.GetGlobalFloat(RimId);

            public Scope()
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = Sky;
                RenderSettings.ambientEquatorColor = Equator;
                RenderSettings.ambientGroundColor = Ground;
                RenderSettings.fog = false;
                Shader.SetGlobalFloat(RimId, FigureRim);
            }

            public void Dispose()
            {
                RenderSettings.ambientMode = _mode;
                // Flat mode's colour and trilight's sky colour are one value in Unity: restore the mode first, then both.
                RenderSettings.ambientSkyColor = _sky;
                RenderSettings.ambientEquatorColor = _equator;
                RenderSettings.ambientGroundColor = _ground;
                if (_mode == AmbientMode.Flat)
                {
                    RenderSettings.ambientLight = _light;
                }

                RenderSettings.fog = _fog;
                Shader.SetGlobalFloat(RimId, _rim);
            }
        }
    }
}
