using Crpg.Game.World;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>T-2: a torch, lantern or hearth light that wavers a little, so firelight reads as fire.</summary>
    [RequireComponent(typeof(Light))]
    public sealed class LightFlicker : MonoBehaviour
    {
        [SerializeField, Range(0f, 0.6f)] private float amount = 0.18f;
        [SerializeField] private float speed = 7f;

        [SerializeField, Tooltip("PT-1: flicker like an open fire (slow breathing, quick crackle, the odd dip) instead of a lamp's even wobble.")]
        private bool fire;

        [SerializeField, Tooltip("PT-1: how far (metres) a fire's light drifts sideways, so its shadows move with the flames.")]
        private float sway;

        /// <summary>CC-2: an area look makes lamps burn stronger or weaker by the hour; the flicker rides on top.</summary>
        public float Scale { get; set; } = 1f;

        public bool IsFire => fire;

        private Light _light;
        private float _base;
        private float _seed;
        private Vector3 _home;

        /// <summary>PT-1: set up from builder code as an open fire's light.</summary>
        public void MakeFire(float strength, float swayMetres)
        {
            fire = true;
            amount = Mathf.Clamp(strength, 0f, 0.6f);
            sway = Mathf.Max(0f, swayMetres);
        }

        private void Awake()
        {
            _light = GetComponent<Light>();
            _base = _light.intensity;
            _seed = Random.value * 100f;
            _home = transform.localPosition;
        }

        private void Update()
        {
            if (fire)
            {
                var t = Time.time;
                _light.intensity = _base * Scale * (float)FlameFlicker.Brightness(_seed, t, amount);
                if (sway > 0f)
                {
                    transform.localPosition = _home + new Vector3((float)FlameFlicker.Sway(_seed, t, sway), 0f, (float)FlameFlicker.Sway(_seed + 5f, t, sway));
                }

                return;
            }

            var noise = Mathf.PerlinNoise(_seed, Time.time * speed) - 0.5f;
            _light.intensity = _base * Scale * (1f + (noise * 2f * amount));
        }
    }
}
