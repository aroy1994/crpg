using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Spells;
using Crpg.Unity.Movement;
using UnityEngine;

namespace Crpg.Unity.Combat
{
    /// <summary>
    /// U-5: makes combat feel physical without new animations. It plays what the rules report (<see cref="CombatFx"/>):
    /// a hit flashes the target and pushes it back a little, a miss whiffs past, a shield throws sparks, a critical hit
    /// shakes the camera, and spells fly as bolts or bloom as areas in their damage type's color. Hovl effects from the
    /// library are used where the pack is in the project; plain particles stand in for anything missing.
    /// </summary>
    [RequireComponent(typeof(CombatController))]
    public sealed class CombatFeedback : MonoBehaviour
    {
        /// <summary>Meters a normal hit pushes its target back (a critical hit pushes twice as far).</summary>
        public const float HitNudge = 0.14f;

        /// <summary>Meters per second a spell bolt flies.</summary>
        public const float BoltSpeed = 16f;

        /// <summary>How long a hit flash lasts, in seconds.</summary>
        public const float FlashSeconds = 0.18f;

        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int ColorId = Shader.PropertyToID("_FlashColor");

        private readonly List<FlashState> _flashes = new List<FlashState>();
        private CombatController _controller;
        private CombatFxLibrary _library;
        private Material _glow;
        private Material _trail;
        private Material _flash;
        private float _boltArrives;

        /// <summary>Every beat played so far (tests check combat showed what happened).</summary>
        public List<CombatFxKind> Played { get; } = new List<CombatFxKind>();

        /// <summary>How many effect objects (bolts, bursts, impacts, lights) are alive right now.</summary>
        public int LiveEffects => transform.Cast<Transform>().Count(t => t.name.StartsWith("Fx "));

        private void Awake()
        {
            _controller = GetComponent<CombatController>();
            _library = CombatFxLibrary.Load();
            _glow = _library != null && _library.glow != null ? _library.glow : MakeMaterial("Crpg/Effects/SoftGlow");
            _flash = _library != null && _library.flash != null ? _library.flash : MakeMaterial("Crpg/Effects/HitFlash");
            if (_glow != null)
            {
                _trail = new Material(_glow);
                _trail.SetFloat("_Trail", 1f);
            }
        }

        private void OnEnable()
        {
            if (_controller != null)
            {
                _controller.FxShown += Play;
            }
        }

        private void OnDisable()
        {
            if (_controller != null)
            {
                _controller.FxShown -= Play;
            }

            foreach (var flash in _flashes)
            {
                flash.Restore();
            }

            _flashes.Clear();
        }

        public void Play(CombatFx fx)
        {
            if (fx == null)
            {
                return;
            }

            Played.Add(fx.Kind);
            Sound(fx);
            switch (fx.Kind)
            {
                case CombatFxKind.Strike:
                    Strike(fx);
                    break;
                case CombatFxKind.ShieldBlock:
                    ShieldBlock(fx);
                    break;
                case CombatFxKind.SpellCast:
                    SpellCast(fx);
                    break;
                case CombatFxKind.SpellHit:
                    var wait = _boltArrives - Time.time;
                    if (wait > 0.01f)
                    {
                        StartCoroutine(After(wait, () => SpellHit(fx)));
                    }
                    else
                    {
                        SpellHit(fx);
                    }

                    break;
            }
        }

        private void Update()
        {
            for (var i = _flashes.Count - 1; i >= 0; i--)
            {
                if (!_flashes[i].Step(Time.deltaTime))
                {
                    _flashes.RemoveAt(i);
                }
            }
        }

        // ---- Strikes ----

        /// <summary>U-6: each beat's sound, at the creature it happens to. Empty cues are silent.</summary>
        private void Sound(CombatFx fx)
        {
            var at = _controller.ViewOf(fx.Target)?.transform.position ?? _controller.ViewOf(fx.Source)?.transform.position;
            switch (fx.Kind)
            {
                case CombatFxKind.Strike:
                    if (fx.Ranged)
                    {
                        Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.BowShot, _controller.ViewOf(fx.Source)?.transform.position);
                    }

                    Crpg.Unity.Audio.AudioDirector.Play(!fx.IsHit ? Crpg.Game.Audio.AudioIds.WeaponMiss : fx.IsCritical ? Crpg.Game.Audio.AudioIds.WeaponCriticalHit : Crpg.Game.Audio.AudioIds.WeaponHit, at);
                    if (fx.IsHit)
                    {
                        HitVoice(fx);
                    }

                    break;
                case CombatFxKind.ShieldBlock:
                    Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.ShieldBlock, at);
                    break;
                case CombatFxKind.SpellCast:
                    Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.SpellCast, _controller.ViewOf(fx.Source)?.transform.position);
                    break;
                case CombatFxKind.SpellHit:
                    Crpg.Unity.Audio.AudioDirector.Play(fx.Healing ? Crpg.Game.Audio.AudioIds.Heal : Crpg.Game.Audio.AudioIds.SpellImpact(fx.DamageType), at);
                    break;
            }
        }

        /// <summary>BB-3: whoever was hit makes their own sound (a squeal, a hiss, a grunt), if their data names one.</summary>
        private void HitVoice(CombatFx fx)
        {
            var view = _controller.ViewOf(fx.Target);
            if (view == null)
            {
                return;
            }

            var cue = Crpg.Game.Audio.CreatureSounds.WhenHit(Crpg.Unity.Content.ContentSource.Registry, view.ContentId, view.Side == CombatSide.Party);
            Crpg.Unity.Audio.AudioDirector.Play(cue, view.transform.position, 0.8f);
        }

        private void Strike(CombatFx fx)
        {
            var target = _controller.ViewOf(fx.Target);
            var source = _controller.ViewOf(fx.Source);
            if (target == null)
            {
                return;
            }

            var away = Away(source, target);
            var delay = 0f;
            if (fx.Ranged && source != null)
            {
                // An arrow or bolt: a fast pale streak, and the hit lands when it arrives.
                delay = Bolt(Chest(source), Chest(target), new Color(0.95f, 0.9f, 0.8f), 0.05f, BoltSpeed * 1.6f, false);
            }

            StartCoroutine(After(delay, () =>
            {
                if (fx.IsHit)
                {
                    var heavy = fx.IsCritical;
                    Flash(target, heavy ? 1.7f : 1f, Color.white);
                    target.Nudge(away * HitNudge * (heavy ? 2f : 1f));
                    Impact(Chest(target) - (away * 0.25f), fx.DamageType, false, heavy ? 1f : 0.6f);
                    if (heavy)
                    {
                        Shake(1f);
                    }
                }
                else
                {
                    Whiff(target, away);
                }
            }));
        }

        private void ShieldBlock(CombatFx fx)
        {
            var target = _controller.ViewOf(fx.Target);
            if (target == null)
            {
                return;
            }

            var away = Away(_controller.ViewOf(fx.Source), target);
            var at = Chest(target) - (away * 0.4f);
            var spark = _library != null ? _library.shieldSpark : null;
            if (!Spawn(spark, at, 0.5f))
            {
                Burst(at, new Color(1f, 0.8f, 0.45f), 26, 4.5f, 0.09f, 0.35f, -away, 55f, 1.2f);
            }

            FlashLight(at, new Color(1f, 0.8f, 0.5f), 2.5f, 0.15f);
            target.Nudge(away * HitNudge * 0.5f);
        }

        /// <summary>A miss: a pale arc sweeps past the target, who sways aside.</summary>
        private void Whiff(CombatantView target, Vector3 away)
        {
            var side = Vector3.Cross(Vector3.up, away).normalized;
            var start = Chest(target) - (away * 0.6f) + (side * 0.7f) + (Vector3.up * 0.25f);
            var end = Chest(target) - (away * 0.3f) - (side * 0.8f) - (Vector3.up * 0.15f);
            Bolt(start, end, new Color(0.7f, 0.72f, 0.78f) * 0.7f, 0.0f, 9f, false);
            target.Nudge(side * 0.12f);
        }

        // ---- Spells ----

        private void SpellCast(CombatFx fx)
        {
            var caster = _controller.ViewOf(fx.Source);
            var target = _controller.ViewOf(fx.Target);
            var color = CombatFxColors.For(fx.DamageType, fx.Healing);
            if (caster != null)
            {
                // The gathering light in the caster's hands.
                Burst(Chest(caster) + (Vector3.up * 0.2f), color, 18, 1.2f, 0.12f, 0.45f, null, 180f, -0.3f);
                FlashLight(Chest(caster), color, 2f, 0.3f);
            }

            if (fx.Area != null)
            {
                _boltArrives = Time.time + Area(fx, color);
                return;
            }

            if (caster != null && target != null && target != caster)
            {
                _boltArrives = Time.time + Bolt(Chest(caster), Chest(target), color, 0.11f, BoltSpeed, true);
            }
        }

        /// <summary>Plays a spell's area; returns the seconds until it reaches the creatures in it.</summary>
        private float Area(CombatFx fx, Color color)
        {
            var area = fx.Area;
            var origin = _controller.Terrain.ToWorld(area.Origin) + (Vector3.up * 0.3f);
            var aim = _controller.Terrain.ToWorld(area.Aim) + (Vector3.up * 0.3f);
            var size = _controller.Feet.ToUnits(area.SizeFeet);
            var direction = Flat(aim - origin);
            switch (area.Shape)
            {
                case AreaShape.Cone:
                    // A spray from the caster's hands, filling the cone's 90 degrees out to its length.
                    Burst(origin + (direction * 0.4f), color * 1.6f, 160, size * 2.2f, 0.35f, 0.5f, direction, SpellArea.ConeHalfAngleDegrees * 0.9f, 0f);
                    Burst(origin + (direction * 0.4f), color, 60, size * 1.3f, 0.7f, 0.7f, direction, SpellArea.ConeHalfAngleDegrees * 0.7f, 0f);
                    FlashLight(origin + (direction * size * 0.5f), color, 5f, 0.5f, size + 3f);
                    return 0.25f;
                case AreaShape.Line:
                    var end = origin + (direction * size);
                    Bolt(origin, end, color, 0.18f, BoltSpeed * 2f, true);
                    return 0.2f;
                case AreaShape.Emanation:
                    Ring(origin, size, color);
                    return 0.15f;
                default:
                    var center = aim;
                    var delay = 0f;
                    var caster = _controller.ViewOf(fx.Source);
                    if (caster != null && (center - Chest(caster)).sqrMagnitude > 4f)
                    {
                        delay = Bolt(Chest(caster), center + (Vector3.up * 0.6f), color, 0.13f, BoltSpeed, true);
                    }

                    StartCoroutine(After(delay, () =>
                    {
                        var entry = _library?.For(fx.Healing ? "vitality" : fx.DamageType);
                        if (!Spawn(entry?.area, center, Mathf.Max(0.6f, size / 3f)))
                        {
                            Ring(center, size, color);
                        }

                        FlashLight(center + Vector3.up, color, 5f, 0.45f, size + 3f);
                    }));
                    return delay + 0.1f;
            }
        }

        private void SpellHit(CombatFx fx)
        {
            var target = _controller.ViewOf(fx.Target);
            if (target == null)
            {
                return;
            }

            var color = CombatFxColors.For(fx.DamageType, fx.Healing);
            if (fx.Healing)
            {
                // Warm light rising around the one healed.
                Burst(target.transform.position + (Vector3.up * 0.1f), color * 1.5f, 50, 1.6f, 0.26f, 1f, Vector3.up, 15f, -0.4f, 0.5f);
                Spawn(_library?.For("vitality")?.impact, Chest(target), 0.7f);
                FlashLight(Chest(target), color, 3.5f, 0.7f);
                return;
            }

            if (fx.Amount <= 0)
            {
                // Resisted or missed: a thin puff that doesn't take hold.
                Burst(Chest(target), color * 0.5f, 10, 1.2f, 0.1f, 0.35f, null, 180f, 0f);
                return;
            }

            var away = Away(_controller.ViewOf(fx.Source), target);
            Flash(target, fx.IsHeavy ? 1.6f : 1f, color);
            target.Nudge(away * HitNudge * (fx.IsHeavy ? 1.6f : 0.8f));
            Impact(Chest(target), fx.DamageType, true, fx.IsHeavy ? 1f : 0.7f);
            if (fx.IsHeavy)
            {
                Shake(0.8f);
            }
        }

        // ---- Pieces ----

        private void Impact(Vector3 at, string damageType, bool spell, float scale)
        {
            var color = CombatFxColors.For(damageType);
            var entry = _library?.For(damageType);
            var physical = CombatFxColors.Group(damageType) == "physical";
            if (!Spawn(entry?.impact, at, scale * (physical ? 0.8f : 0.9f)))
            {
                Burst(at, color, physical ? 20 : 30, physical ? 3.5f : 2.6f, physical ? 0.1f : 0.16f, 0.35f, null, 180f, physical ? 1f : 0f);
            }

            if (physical)
            {
                // Sparks thrown off the blow as well as the pack's flash, so a hit reads even on a dark body.
                Burst(at, new Color(1f, 0.85f, 0.6f), Mathf.RoundToInt(18 * scale), 4f, 0.08f, 0.3f, null, 180f, 1.5f);
            }

            if (spell || !physical)
            {
                FlashLight(at, color, 3f * scale, 0.25f);
            }
        }

        /// <summary>A glowing orb with a trail flying from one point to another; returns its flight time.</summary>
        private float Bolt(Vector3 from, Vector3 to, Color color, float size, float speed, bool light)
        {
            var bolt = new GameObject("Fx Bolt");
            bolt.transform.SetParent(transform, true);
            bolt.transform.position = from;
            var trail = bolt.AddComponent<TrailRenderer>();
            trail.sharedMaterial = _trail;
            trail.time = 0.18f;
            trail.widthMultiplier = Mathf.Max(0.05f, size * 2.5f);
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.startColor = color * 1.6f;
            trail.endColor = new Color(color.r, color.g, color.b, 0f);
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (size > 0f)
            {
                var head = Burst(from, color * 2f, 0, 0.3f, size * 4f, 0.15f, null, 0f, 0f);
                head.transform.SetParent(bolt.transform, true);
                var emission = head.emission;
                emission.rateOverDistance = 30f;
                emission.rateOverTime = 80f;
                var main = head.main;
                main.loop = true;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                head.Play();
            }

            if (light)
            {
                var glow = new GameObject("Bolt Light").AddComponent<Light>();
                glow.transform.SetParent(bolt.transform, false);
                glow.type = LightType.Point;
                glow.color = color;
                glow.intensity = 2.5f;
                glow.range = 4f;
                glow.shadows = LightShadows.None;
            }

            var seconds = Mathf.Clamp(Vector3.Distance(from, to) / speed, 0.08f, 0.6f);
            StartCoroutine(Fly(bolt.transform, from, to, seconds));
            return seconds;
        }

        private IEnumerator Fly(Transform bolt, Vector3 from, Vector3 to, float seconds)
        {
            var start = Time.time;
            var arc = Mathf.Min(0.6f, Vector3.Distance(from, to) * 0.04f);
            while (bolt != null && Time.time - start < seconds)
            {
                var t = (Time.time - start) / seconds;
                bolt.position = Vector3.Lerp(from, to, t) + (Vector3.up * arc * 4f * t * (1f - t));
                yield return null;
            }

            if (bolt == null)
            {
                yield break;
            }

            bolt.position = to;
            foreach (var system in bolt.GetComponentsInChildren<ParticleSystem>())
            {
                system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            foreach (var lamp in bolt.GetComponentsInChildren<Light>())
            {
                lamp.enabled = false;
            }

            Destroy(bolt.gameObject, 0.5f);
        }

        /// <summary>A ring of light spreading over the ground to the area's edge, with sparks thrown up inside it.</summary>
        private void Ring(Vector3 center, float radius, Color color)
        {
            var ring = Burst(center, color, Mathf.Clamp((int)(radius * 40f), 40, 260), radius * 2.2f, 0.28f, 0.45f, null, 0f, 0f);
            var shape = ring.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.2f;
            shape.radiusThickness = 0f;
            shape.rotation = new Vector3(90f, 0f, 0f);
            ring.Clear();
            ring.Play();
            var inner = Burst(center, color * 0.8f, Mathf.Clamp((int)(radius * 20f), 20, 120), 2.2f, 0.18f, 0.8f, Vector3.up, 25f, -0.2f);
            var innerShape = inner.shape;
            innerShape.radius = radius * 0.8f;
        }

        private ParticleSystem Burst(Vector3 at, Color color, int count, float speed, float size, float life, Vector3? direction, float angle, float gravity, float radius = 0.1f)
        {
            var go = new GameObject("Fx Burst");
            go.transform.SetParent(transform, true);
            go.transform.position = at;
            go.transform.rotation = direction.HasValue && direction.Value.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(direction.Value) : Quaternion.identity;
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.25f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(64, count * 2);

            var emission = system.emission;
            emission.rateOverTime = 0f;
            if (count > 0)
            {
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            }

            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = direction.HasValue ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere;
            shape.angle = Mathf.Clamp(angle, 0f, 90f);
            shape.radius = radius;

            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var shrink = system.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _glow;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            system.Play();
            Destroy(go, life + 1.5f);
            return system;
        }

        /// <summary>Plays a library effect (a Hovl prefab); false when there isn't one, so the caller draws its own.</summary>
        private bool Spawn(GameObject prefab, Vector3 at, float scale)
        {
            if (prefab == null)
            {
                return false;
            }

            var effect = Instantiate(prefab, at, Quaternion.identity, transform);
            effect.name = "Fx " + prefab.name;
            effect.transform.localScale = Vector3.one * scale;
            effect.SetActive(true);
            foreach (var system in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                system.Play(false);
            }

            Destroy(effect, 3f);
            return true;
        }

        private void FlashLight(Vector3 at, Color color, float intensity, float seconds, float range = 5f)
        {
            var lamp = new GameObject("Fx Light").AddComponent<Light>();
            lamp.transform.SetParent(transform, true);
            lamp.transform.position = at;
            lamp.type = LightType.Point;
            lamp.color = color;
            lamp.range = range;
            lamp.intensity = intensity;
            lamp.shadows = LightShadows.None;
            StartCoroutine(FadeLight(lamp, intensity, seconds));
        }

        private static IEnumerator FadeLight(Light lamp, float intensity, float seconds)
        {
            var start = Time.time;
            while (lamp != null && Time.time - start < seconds)
            {
                lamp.intensity = intensity * (1f - ((Time.time - start) / seconds));
                yield return null;
            }

            if (lamp != null)
            {
                Destroy(lamp.gameObject);
            }
        }

        private void Flash(CombatantView view, float strength, Color color)
        {
            if (_flash == null)
            {
                return;
            }

            _flashes.RemoveAll(f => f.View == view && f.Restore());
            var renderers = view.GetComponentsInChildren<Renderer>()
                .Where(r => r.enabled && (r is MeshRenderer || r is SkinnedMeshRenderer) && !r.name.Contains("Ring") && !r.name.Contains("Base"))
                .ToList();
            _flashes.Add(new FlashState(view, renderers, _flash, Color.Lerp(Color.white, color, 0.35f), strength));
        }

        private void Shake(float strength)
        {
            var rig = FindAnyObjectByType<IsometricCameraRig>();
            if (rig != null)
            {
                rig.Shake(strength);
            }
        }

        private static IEnumerator After(float seconds, System.Action action)
        {
            if (seconds > 0f)
            {
                yield return new WaitForSeconds(seconds);
            }

            action();
        }

        private static Vector3 Chest(CombatantView view) => view.transform.position + (Vector3.up * 1.1f * Mathf.Max(0.5f, view.transform.lossyScale.y));

        private static Vector3 Away(CombatantView source, CombatantView target)
        {
            var away = source != null ? Flat(target.transform.position - source.transform.position) : Vector3.zero;
            return away.sqrMagnitude > 0.0001f ? away : -target.transform.forward;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.zero;
        }

        private static Material MakeMaterial(string shaderName)
        {
            var shader = Shader.Find(shaderName);
            return shader != null ? new Material(shader) : null;
        }

        /// <summary>A flash laid over a creature's renderers, fading out, then taken off again.</summary>
        private sealed class FlashState
        {
            private readonly List<(Renderer Renderer, Material[] Materials)> _originals = new List<(Renderer, Material[])>();
            private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
            private readonly Color _color;
            private readonly float _strength;
            private float _age;
            private bool _restored;

            public FlashState(CombatantView view, IEnumerable<Renderer> renderers, Material flash, Color color, float strength)
            {
                View = view;
                _color = color;
                _strength = strength;
                foreach (var renderer in renderers)
                {
                    var materials = renderer.sharedMaterials;
                    _originals.Add((renderer, materials));
                    renderer.sharedMaterials = materials.Concat(new[] { flash }).ToArray();
                }

                Apply(1f);
            }

            public CombatantView View { get; }

            /// <summary>Advances the fade; false once the flash is over and taken off.</summary>
            public bool Step(float deltaTime)
            {
                _age += deltaTime;
                if (_age >= FlashSeconds)
                {
                    Restore();
                    return false;
                }

                var left = 1f - (_age / FlashSeconds);
                Apply(left * left);
                return true;
            }

            public bool Restore()
            {
                if (_restored)
                {
                    return true;
                }

                _restored = true;
                foreach (var (renderer, materials) in _originals)
                {
                    if (renderer != null)
                    {
                        renderer.sharedMaterials = materials;
                    }
                }

                return true;
            }

            private void Apply(float amount)
            {
                foreach (var (renderer, _) in _originals)
                {
                    if (renderer == null)
                    {
                        continue;
                    }

                    renderer.GetPropertyBlock(_block);
                    _block.SetFloat(IntensityId, amount * _strength);
                    _block.SetColor(ColorId, _color);
                    renderer.SetPropertyBlock(_block);
                }
            }
        }
    }
}
