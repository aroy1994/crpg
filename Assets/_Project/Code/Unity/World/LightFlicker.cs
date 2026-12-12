using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>T-2: a torch, lantern or hearth light that wavers a little, so firelight reads as fire.</summary>
    [RequireComponent(typeof(Light))]
    public sealed class LightFlicker : MonoBehaviour
    {
        [SerializeField, Range(0f, 0.6f)] private float amount = 0.18f;
        [SerializeField] private float speed = 7f;

        private Light _light;
        private float _base;
        private float _seed;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _base = _light.intensity;
            _seed = Random.value * 100f;
        }

        private void Update()
        {
            var noise = Mathf.PerlinNoise(_seed, Time.time * speed) - 0.5f;
            _light.intensity = _base * (1f + (noise * 2f * amount));
        }
    }
}
