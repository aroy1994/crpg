using Crpg.Game.Exploration;
using Crpg.Unity.Session;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// FF-18: the horn panes of a lamp piece (the r3 lantern post, the lychgate's lamp) glow while its light is on and go
    /// dark when it is out (put out by the party) and by day. The piece's second material slot is the panes.
    /// </summary>
    public sealed class LampGlass : MonoBehaviour
    {
        private const float CheckSeconds = 0.5f;

        [SerializeField] private Light _light;
        [SerializeField] private Renderer _renderer;
        [SerializeField] private int _slot = 1;
        [SerializeField] private Material _lit;
        [SerializeField] private Material _dark;

        private float _next;
        private bool? _shown;

        public bool Lit => _shown == true;

        public void Set(Light light, Renderer renderer, int slot, Material lit, Material dark)
        {
            _light = light;
            _renderer = renderer;
            _slot = slot;
            _lit = lit;
            _dark = dark;
        }

        private void Update()
        {
            if (Time.unscaledTime < _next || _renderer == null)
            {
                return;
            }

            _next = Time.unscaledTime + CheckSeconds;
            // Lit in the lamp-lit hours, unless its light has been put out.
            var hours = TimeOfDay.LampsLit(GameSession.PartyForScene()?.Clock.Minutes ?? RoutineWalker.NoClockMinutes);
            var on = hours && (_light == null || (_light.enabled && _light.gameObject.activeInHierarchy));
            if (_shown == on)
            {
                return;
            }

            _shown = on;
            var materials = _renderer.sharedMaterials;
            if (_slot < materials.Length)
            {
                materials[_slot] = on ? _lit : _dark;
                _renderer.sharedMaterials = materials;
            }
        }
    }
}
