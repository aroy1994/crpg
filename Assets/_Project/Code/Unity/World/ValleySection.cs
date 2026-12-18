using System.Collections.Generic;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// FF-0: one part of the Dell valley (the fields, the Dellwood, the mine hill...). Its art is drawn only while the
    /// party is near it: <see cref="ValleyStreamer"/> switches its renderers, lights and particles on and off by
    /// distance. Colliders, people and everything that keeps state stay as they are, so saves, bodies, containers and
    /// schedules work across the whole valley with no loading screen.
    /// </summary>
    public sealed class ValleySection : MonoBehaviour
    {
        [SerializeField] private string id;
        [SerializeField] private Rect bounds;

        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly List<Light> _lights = new List<Light>();
        private readonly List<ParticleSystem> _particles = new List<ParticleSystem>();
        private bool _gathered;

        public string Id
        {
            get => id;
            set => id = value;
        }

        /// <summary>The ground the section covers (x, z), in world metres.</summary>
        public Rect Bounds
        {
            get => bounds;
            set => bounds = value;
        }

        public bool Shown { get; private set; } = true;

        /// <summary>How far a point lies outside the section (0 inside).</summary>
        public float DistanceTo(Vector3 point)
        {
            var dx = Mathf.Max(bounds.xMin - point.x, point.x - bounds.xMax, 0f);
            var dz = Mathf.Max(bounds.yMin - point.z, point.z - bounds.yMax, 0f);
            return Mathf.Sqrt((dx * dx) + (dz * dz));
        }

        public void Show(bool shown)
        {
            Gather();
            if (shown == Shown)
            {
                return;
            }

            Shown = shown;
            foreach (var renderer in _renderers)
            {
                if (renderer != null)
                {
                    renderer.enabled = shown;
                }
            }

            foreach (var light in _lights)
            {
                if (light != null)
                {
                    light.enabled = shown;
                }
            }

            foreach (var particles in _particles)
            {
                if (particles == null)
                {
                    continue;
                }

                if (shown)
                {
                    particles.Play(true);
                }
                else
                {
                    particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }

        private void Gather()
        {
            if (_gathered)
            {
                return;
            }

            // Only what was drawn when the scene opened: something a story flag keeps hidden stays its owner's business.
            _gathered = true;
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.enabled)
                {
                    _renderers.Add(renderer);
                }
            }

            foreach (var light in GetComponentsInChildren<Light>(true))
            {
                if (light.enabled)
                {
                    _lights.Add(light);
                }
            }

            _particles.AddRange(GetComponentsInChildren<ParticleSystem>(true));
        }
    }
}
