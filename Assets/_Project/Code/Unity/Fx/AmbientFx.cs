using System.Collections.Generic;
using Crpg.Game.Fx;
using UnityEngine;

namespace Crpg.Unity.Fx
{
    /// <summary>QB-6: what turns an ambient emitter up or down.</summary>
    public enum AmbientGate
    {
        /// <summary>Always at its full rate (a campfire, mine dust).</summary>
        Always,

        /// <summary>A chimney: thick at breakfast and supper, thin at night (<see cref="LifeEffects.HearthSmoke"/>).</summary>
        Hearth,

        /// <summary>Forge sparks: only while the smith works.</summary>
        ForgeWork,

        /// <summary>Eave drips: with the rain and a while after it.</summary>
        Drips,

        /// <summary>Low mist over the water: with the morning mist.</summary>
        Mist,

        /// <summary>Dust motes in a light's beam: with the light, and off on Low.</summary>
        Motes,

        /// <summary>Leaves shaken off a tree: with the wind.</summary>
        Wind,
    }

    /// <summary>
    /// QB-6: one looping ambient emitter (chimney smoke, forge sparks, motes, drips, mist, leaves), kept within the
    /// budget: its rate and cap follow the graphics level and its gate, and it pauses (and stops drawing) when it's off
    /// screen or far from the camera's focus. The life director ticks every emitter a few times a second; the
    /// emitters have no Update of their own.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class AmbientFx : MonoBehaviour
    {
        private static readonly List<AmbientFx> Registered = new List<AmbientFx>();

        [SerializeField] private AmbientGate gate = AmbientGate.Always;

        [SerializeField, Tooltip("Particles a second at full strength on High.")]
        private float fullRate = 4f;

        [SerializeField, Tooltip("The particle cap on High.")]
        private int fullMax = 60;

        [SerializeField, Tooltip("How far (metres) its particles spread from it, for the on-screen test.")]
        private float reach = 3f;

        private ParticleSystem _system;
        private ParticleSystemRenderer _renderer;
        private bool _paused;

        public static IReadOnlyList<AmbientFx> All => Registered;

        public AmbientGate Gate => gate;

        public bool Playing => !_paused;

        /// <summary>Set up from builder code.</summary>
        public void Setup(AmbientGate kind, float rate, int max, float spread)
        {
            gate = kind;
            fullRate = rate;
            fullMax = max;
            reach = spread;
        }

        private void OnEnable()
        {
            _system = GetComponent<ParticleSystem>();
            _renderer = GetComponent<ParticleSystemRenderer>();
            Registered.Add(this);
        }

        private void OnDisable() => Registered.Remove(this);

        /// <summary>
        /// Brings the emitter up to date: <paramref name="strength"/> (0-1) is its gate's value now; it plays only when
        /// on screen and within the budget's reach of the focus.
        /// </summary>
        public void Tick(EffectBudget budget, float strength, Plane[] frustum, Vector3 focus)
        {
            if (_system == null)
            {
                return;
            }

            var bounds = new Bounds(transform.position, Vector3.one * (reach * 2f));
            var onScreen = frustum == null || GeometryUtility.TestPlanesAABB(frustum, bounds);
            var near = Vector3.Distance(new Vector3(focus.x, 0f, focus.z), new Vector3(transform.position.x, 0f, transform.position.z)) - reach;
            var play = budget.ShouldPlay(onScreen, near) && (gate != AmbientGate.Motes || budget.SmallTouches) && (gate != AmbientGate.Drips || budget.SmallTouches);
            if (!play)
            {
                if (!_paused)
                {
                    _paused = true;
                    _system.Pause(true);
                    _renderer.enabled = false;
                }

                return;
            }

            if (_paused)
            {
                _paused = false;
                _renderer.enabled = true;
                _system.Play(true);
            }

            var main = _system.main;
            var max = budget.MaxParticles(fullMax);
            if (main.maxParticles != max)
            {
                main.maxParticles = max;
            }

            var emission = _system.emission;
            emission.rateOverTime = fullRate * budget.RateScale * Mathf.Clamp01(strength);
        }
    }
}
