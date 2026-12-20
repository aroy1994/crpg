using System.Collections.Generic;
using Crpg.Game.Fx;
using UnityEngine;

namespace Crpg.Unity.Combat
{
    /// <summary>
    /// Batch 16: the effect objects (bursts, bolts, beams, flash lights, pack effects) are kept and reused instead of
    /// made and destroyed for every hit, so a long fight doesn't churn garbage. A finished object is switched off and
    /// waits under this component; <see cref="CombatFeedback.LiveEffects"/> counts only the ones switched on.
    /// </summary>
    public sealed partial class CombatFeedback
    {
        // Enough for a big area spell plus a round of hits; anything over this is destroyed as before.
        private const int IdleBursts = 96;
        private const int IdleLights = 24;
        private const int IdleLines = 24;
        private const int IdleBolts = 12;
        private const int IdlePerPrefab = 6;

        private readonly List<ParticleSystem> _childSystems = new List<ParticleSystem>();
        private readonly List<ParticleSystem> _dueBursts = new List<ParticleSystem>();
        private readonly List<GameObject> _dueObjects = new List<GameObject>();
        private readonly ReturnSchedule<ParticleSystem> _burstDue = new ReturnSchedule<ParticleSystem>();
        private readonly ReturnSchedule<GameObject> _boltDue = new ReturnSchedule<GameObject>();
        private readonly ReturnSchedule<GameObject> _spawnDue = new ReturnSchedule<GameObject>();
        private readonly Dictionary<GameObject, RecyclePool<GameObject>> _spawnPools = new Dictionary<GameObject, RecyclePool<GameObject>>();
        private readonly Dictionary<GameObject, GameObject> _spawnedFrom = new Dictionary<GameObject, GameObject>();
        private RecyclePool<ParticleSystem> _bursts;
        private RecyclePool<Light> _lights;
        private RecyclePool<LineRenderer> _lines;
        private RecyclePool<TrailRenderer> _bolts;
        private Gradient _burstFade;
        private ParticleSystem.MinMaxCurve _burstShrink;

        /// <summary>For tests: how many burst objects were ever made, and how many times one was reused.</summary>
        public int BurstsCreated => _bursts?.Created ?? 0;

        public int BurstsReused => _bursts?.Reused ?? 0;

        private void SetUpPools()
        {
            _bursts = new RecyclePool<ParticleSystem>(NewBurst, IdleBursts, s => s != null);
            _lights = new RecyclePool<Light>(NewLight, IdleLights, l => l != null);
            _lines = new RecyclePool<LineRenderer>(NewLine, IdleLines, l => l != null);
            _bolts = new RecyclePool<TrailRenderer>(NewBolt, IdleBolts, t => t != null);
            _burstFade = new Gradient();
            _burstFade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
            _burstShrink = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
        }

        /// <summary>Hands back everything whose time is up (the pooled stand-in for the old timed Destroy calls).</summary>
        private void ReturnDue()
        {
            var now = Time.time;
            if (_burstDue.Collect(now, _dueBursts) > 0)
            {
                foreach (var system in _dueBursts)
                {
                    ReleaseBurst(system);
                }

                _dueBursts.Clear();
            }

            if (_boltDue.Collect(now, _dueObjects) > 0)
            {
                foreach (var bolt in _dueObjects)
                {
                    ReleaseBolt(bolt);
                }

                _dueObjects.Clear();
            }

            if (_spawnDue.Collect(now, _dueObjects) > 0)
            {
                foreach (var effect in _dueObjects)
                {
                    ReleaseSpawn(effect);
                }

                _dueObjects.Clear();
            }
        }

        // ---- Bursts ----

        private ParticleSystem NewBurst()
        {
            var go = new GameObject("Fx Burst");
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;

            // These two never change from burst to burst, so they're set once.
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            fade.color = _burstFade;
            var shrink = system.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = _burstShrink;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        /// <summary>
        /// A burst ready to set up: switched on, stopped and empty, with everything a caller may have changed last time
        /// (shape, swirl, stretched flecks, the shadow material, a bolt's trickle) put back to a fresh one's values.
        /// </summary>
        private ParticleSystem TakeBurst()
        {
            var system = _bursts.Take();
            var go = system.gameObject;
            go.transform.SetParent(transform, true);
            go.transform.localScale = Vector3.one;
            go.SetActive(true);
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var emission = system.emission;
            emission.rateOverDistance = 0f;

            var shape = system.shape;
            shape.scale = Vector3.one;
            shape.rotation = Vector3.zero;
            shape.radiusThickness = 1f;

            var velocity = system.velocityOverLifetime;
            velocity.orbitalZ = 0f;
            velocity.radial = 0f;
            velocity.enabled = false;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.velocityScale = 0f;
            renderer.lengthScale = 2f;
            renderer.sharedMaterial = _glow;
            return system;
        }

        private void ReleaseBurst(ParticleSystem system)
        {
            _burstDue.Cancel(system);
            if (system == null)
            {
                return;
            }

            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var go = system.gameObject;
            go.transform.SetParent(transform, true);
            go.SetActive(false);
            if (!_bursts.Return(system))
            {
                Destroy(go);
            }
        }

        // ---- Lights and lines ----

        private Light NewLight()
        {
            var lamp = new GameObject("Fx Light").AddComponent<Light>();
            lamp.transform.SetParent(transform, true);
            return lamp;
        }

        private Light TakeLight()
        {
            var lamp = _lights.Take();
            lamp.gameObject.SetActive(true);
            lamp.enabled = true;
            return lamp;
        }

        private void ReleaseLight(Light lamp)
        {
            if (lamp == null)
            {
                return;
            }

            lamp.gameObject.SetActive(false);
            if (!_lights.Return(lamp))
            {
                Destroy(lamp.gameObject);
            }
        }

        private LineRenderer NewLine()
        {
            var go = new GameObject("Fx Line");
            go.transform.SetParent(transform, true);
            return go.AddComponent<LineRenderer>();
        }

        private void ReleaseLine(LineRenderer line)
        {
            if (line == null)
            {
                return;
            }

            line.positionCount = 0;
            line.gameObject.SetActive(false);
            if (!_lines.Return(line))
            {
                Destroy(line.gameObject);
            }
        }

        // ---- Bolts ----

        private TrailRenderer NewBolt()
        {
            var go = new GameObject("Fx Bolt");
            go.transform.SetParent(transform, true);
            var trail = go.AddComponent<TrailRenderer>();
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var glow = new GameObject("Bolt Light").AddComponent<Light>();
            glow.transform.SetParent(go.transform, false);
            glow.type = LightType.Point;
            glow.shadows = LightShadows.None;
            glow.enabled = false;
            return trail;
        }

        /// <summary>A bolt placed at <paramref name="from"/> with no trail left over from its last flight.</summary>
        private TrailRenderer TakeBolt(Vector3 from)
        {
            var trail = _bolts.Take();
            var go = trail.gameObject;
            go.transform.SetParent(transform, true);
            go.transform.position = from;
            go.SetActive(true);
            trail.Clear();
            trail.emitting = true;
            return trail;
        }

        private void ReleaseBolt(GameObject bolt)
        {
            _boltDue.Cancel(bolt);
            if (bolt == null)
            {
                return;
            }

            // The bolt's head sparks go back with it, not on their own clock.
            bolt.GetComponentsInChildren(true, _childSystems);
            foreach (var head in _childSystems)
            {
                ReleaseBurst(head);
            }

            _childSystems.Clear();
            var trail = bolt.GetComponent<TrailRenderer>();
            trail.Clear();
            bolt.SetActive(false);
            if (!_bolts.Return(trail))
            {
                Destroy(bolt);
            }
        }

        // ---- Pack effects ----

        private GameObject TakeSpawn(GameObject prefab, Vector3 at)
        {
            if (!_spawnPools.TryGetValue(prefab, out var pool))
            {
                pool = new RecyclePool<GameObject>(() => Instantiate(prefab, at, Quaternion.identity, transform), IdlePerPrefab, g => g != null);
                _spawnPools[prefab] = pool;
            }

            var effect = pool.Take();
            _spawnedFrom[effect] = prefab;
            effect.transform.SetParent(transform, true);
            effect.transform.SetPositionAndRotation(at, Quaternion.identity);
            return effect;
        }

        private void ReleaseSpawn(GameObject effect)
        {
            _spawnDue.Cancel(effect);
            if (effect == null)
            {
                return;
            }

            effect.SetActive(false);
            if (!_spawnedFrom.TryGetValue(effect, out var prefab) || !_spawnPools.TryGetValue(prefab, out var pool) || !pool.Return(effect))
            {
                _spawnedFrom.Remove(effect);
                Destroy(effect);
            }
        }
    }
}
