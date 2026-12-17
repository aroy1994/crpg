using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// DD-7/DD-8: a puddle patch that fills in the rain: faint when dry, darker and shinier while it rains (from
    /// <see cref="WeatherDirector.Wetness"/>). Works on its own material copy so the shared one is never changed.
    /// </summary>
    public sealed class RainPuddle : MonoBehaviour
    {
        private Renderer _renderer;
        private Color _dry;
        private float _shown = -1f;

        private void Start()
        {
            _renderer = GetComponent<Renderer>();
            if (_renderer != null)
            {
                _dry = _renderer.sharedMaterial.GetColor("_BaseColor");
            }
        }

        private void Update()
        {
            var wet = WeatherDirector.Wetness;
            if (_renderer == null || Mathf.Abs(wet - _shown) < 0.02f)
            {
                return;
            }

            _shown = wet;
            var material = _renderer.material;
            material.SetColor("_BaseColor", new Color(_dry.r * (1f - (0.3f * wet)), _dry.g * (1f - (0.3f * wet)), _dry.b * (1f - (0.2f * wet)), Mathf.Lerp(_dry.a * 0.5f, 0.85f, wet)));
            material.SetFloat("_Smoothness", Mathf.Lerp(0.7f, 0.97f, wet));
        }
    }
}
