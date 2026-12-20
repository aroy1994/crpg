using System.Collections.Generic;
using Crpg.Game.Fx;
using UnityEngine;
using UnityEngine.Rendering;

namespace Crpg.Unity.Fx
{
    /// <summary>QB-6: the kinds of particle the pooled emitters draw (each one shared particle system).</summary>
    public enum FxRecipe
    {
        /// <summary>Hot flecks thrown off and falling (forge, steel on steel).</summary>
        Spark,

        /// <summary>Soft light that hangs or rises (divine motes).</summary>
        Mote,

        /// <summary>Pale dust kicked up from the ground, swelling and settling.</summary>
        Dust,

        /// <summary>Arcane's hard-edged facets, lying flat.</summary>
        Facet,

        /// <summary>Frost flakes: the Mark's violet-grey, the Touched's violet.</summary>
        Flake,

        /// <summary>Primal's green flecks.</summary>
        Growth,

        /// <summary>Real leaves (blended).</summary>
        Leaf,

        /// <summary>Clods of earth: heavy, dark, falling.</summary>
        Clod,

        /// <summary>A raindrop's splash: a quick pale flick up.</summary>
        Splash,

        /// <summary>Breath in the cold: a small pale puff that swells and goes.</summary>
        Breath,

        /// <summary>A puff of grey smoke.</summary>
        Smoke,

        /// <summary>Occult's dusky wisps, slow and thin.</summary>
        Wisp,
    }

    /// <summary>
    /// QB-6: pooled one-shot effects. Each recipe is one world-space particle system made once and reused: a burst is a
    /// handful of particles emitted into it, so a hit, a sigil or a breath costs no new objects, no instantiation and
    /// no garbage. Each system's particle cap and the count of bursts alive at once follow the graphics level
    /// (<see cref="EffectBudget"/>); Unity culls a system whose bounds are off screen.
    /// </summary>
    public static class FxEmitters
    {
        private sealed class Recipe
        {
            public float Gravity;
            public int Max;
            public bool Stretch;
            public bool Flat;
            public float Grow = 1f;
            public float Drag;
            public float Spin;
        }

        private static readonly Dictionary<FxRecipe, Recipe> Recipes = new Dictionary<FxRecipe, Recipe>
        {
            [FxRecipe.Spark] = new Recipe { Gravity = 1.1f, Max = 240, Stretch = true, Grow = 0.4f },
            [FxRecipe.Mote] = new Recipe { Gravity = -0.04f, Max = 200, Grow = 0.6f, Drag = 0.8f },
            [FxRecipe.Dust] = new Recipe { Gravity = 0.02f, Max = 200, Grow = 2.4f, Drag = 2.5f },
            [FxRecipe.Facet] = new Recipe { Max = 160, Flat = true, Grow = 0.8f, Drag = 3f, Spin = 0.5f },
            [FxRecipe.Flake] = new Recipe { Gravity = 0.03f, Max = 200, Grow = 0.7f, Drag = 1.2f, Spin = 0.8f },
            [FxRecipe.Growth] = new Recipe { Gravity = -0.05f, Max = 160, Grow = 0.7f, Drag = 1f, Spin = 2f },
            [FxRecipe.Leaf] = new Recipe { Gravity = 0.06f, Max = 120, Drag = 0.6f, Spin = 2.5f },
            [FxRecipe.Clod] = new Recipe { Gravity = 1.6f, Max = 120, Grow = 0.8f },
            [FxRecipe.Splash] = new Recipe { Gravity = 1.4f, Max = 300, Stretch = true, Grow = 0.5f },
            [FxRecipe.Breath] = new Recipe { Gravity = -0.015f, Max = 90, Grow = 3f, Drag = 1.8f },
            [FxRecipe.Smoke] = new Recipe { Gravity = -0.03f, Max = 120, Grow = 2.5f, Drag = 0.8f },
            [FxRecipe.Wisp] = new Recipe { Max = 80, Grow = 1.8f, Drag = 0.5f },
        };

        private static readonly Dictionary<FxRecipe, ParticleSystem> Systems = new Dictionary<FxRecipe, ParticleSystem>();
        private static readonly List<float> BurstEnds = new List<float>();
        private static Transform _root;
        private static string _level;

        /// <summary>The budget in force (set by the life director from the options; Medium until then).</summary>
        public static EffectBudget Budget { get; private set; } = EffectBudget.For(EffectBudget.Medium);

        /// <summary>How many bursts are alive now (tests).</summary>
        public static int LiveBursts
        {
            get
            {
                Prune();
                return BurstEnds.Count;
            }
        }

        /// <summary>Particles alive across all recipes (tests).</summary>
        public static int LiveParticles
        {
            get
            {
                var total = 0;
                foreach (var system in Systems.Values)
                {
                    total += system != null ? system.particleCount : 0;
                }

                return total;
            }
        }

        /// <summary>Applies a graphics level's budget: each recipe's particle cap follows it.</summary>
        public static void SetLevel(string level)
        {
            if (level == _level)
            {
                return;
            }

            _level = level;
            Budget = EffectBudget.For(level);
            foreach (var pair in Systems)
            {
                if (pair.Value != null)
                {
                    var main = pair.Value.main;
                    main.maxParticles = Budget.MaxParticles(Recipes[pair.Key].Max);
                }
            }
        }

        /// <summary>
        /// Reserves room for one burst lasting <paramref name="seconds"/>; false when the budget is full, and the caller
        /// skips it (a missing puff is better than a dropped frame).
        /// </summary>
        public static bool TryBurst(float seconds)
        {
            Prune();
            if (!Budget.CanBurst(BurstEnds.Count))
            {
                return false;
            }

            BurstEnds.Add(Time.time + Mathf.Max(0.1f, seconds));
            return true;
        }

        /// <summary>One particle of a recipe.</summary>
        public static void Emit(FxRecipe recipe, Vector3 position, Vector3 velocity, float size, float life, Color color, float rotationDegrees = 0f)
        {
            var system = SystemFor(recipe);
            if (system == null)
            {
                return;
            }

            var spin = Recipes[recipe].Spin;
            system.Emit(new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = size,
                startLifetime = life,
                startColor = color,
                rotation = rotationDegrees,
                angularVelocity = spin > 0f ? Random.Range(-spin, spin) * Mathf.Rad2Deg : 0f,
            }, 1);
        }

        /// <summary>A ring of particles spreading out from a point on the ground (dust at the feet, a sigil's edge).</summary>
        public static void Ring(FxRecipe recipe, Vector3 center, int count, float radius, float outSpeed, float upSpeed, float size, float life, Color color)
        {
            for (var i = 0; i < count; i++)
            {
                var angle = ((i + Random.value * 0.6f) / count) * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Emit(recipe, center + (dir * radius), (dir * outSpeed * Random.Range(0.6f, 1f)) + (Vector3.up * upSpeed * Random.Range(0.5f, 1f)), size * Random.Range(0.7f, 1.1f), life * Random.Range(0.75f, 1f), color, angle * Mathf.Rad2Deg);
            }
        }

        /// <summary>A loose spray of particles from a point, in any direction within the cone around <paramref name="direction"/>.</summary>
        public static void Spray(FxRecipe recipe, Vector3 at, Vector3 direction, float coneDegrees, int count, float speed, float size, float life, Color color)
        {
            var forward = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.up;
            for (var i = 0; i < count; i++)
            {
                var dir = Quaternion.AngleAxis(Random.Range(0f, coneDegrees), Random.onUnitSphere) * forward;
                Emit(recipe, at, dir * speed * Random.Range(0.4f, 1f), size * Random.Range(0.6f, 1.1f), life * Random.Range(0.7f, 1f), color, Random.Range(0f, 360f));
            }
        }

        private static void Prune()
        {
            var now = Time.time;
            BurstEnds.RemoveAll(end => end <= now);
        }

        private static ParticleSystem SystemFor(FxRecipe recipe)
        {
            if (Systems.TryGetValue(recipe, out var existing) && existing != null)
            {
                return existing;
            }

            if (_root == null)
            {
                var root = new GameObject("Fx Pool");
                Object.DontDestroyOnLoad(root);
                _root = root.transform;
            }

            var spec = Recipes[recipe];
            var go = new GameObject("Fx Pool " + recipe);
            go.transform.SetParent(_root, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = spec.Gravity;
            main.maxParticles = Budget.MaxParticles(spec.Max);
            main.startSpeed = 0f;
            main.cullingMode = ParticleSystemCullingMode.PauseAndCatchup;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;

            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.75f, 0.55f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, spec.Grow));

            if (spec.Drag > 0f)
            {
                var limit = system.limitVelocityOverLifetime;
                limit.enabled = true;
                limit.limit = 100f; // never reached: only the drag is wanted
                limit.dampen = 0f;
                limit.drag = spec.Drag;
            }
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = FxLibrary.For(recipe);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.alignment = ParticleSystemRenderSpace.View;
            if (spec.Stretch)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = 0.04f;
                renderer.lengthScale = 1.5f;
            }
            else if (spec.Flat)
            {
                renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            }

            system.Play();
            Systems[recipe] = system;
            return system;
        }
    }
}
