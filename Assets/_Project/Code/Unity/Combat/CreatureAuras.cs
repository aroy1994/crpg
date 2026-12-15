using UnityEngine;

namespace Crpg.Unity.Combat
{
    /// <summary>
    /// BB-4: the small standing effects around a creature, made in code (no prefabs): violet frost drifting off the
    /// Touched, pale ward motes rising from the Vigil's ghosts, and the knot of frost, shadow and stolen ward-light
    /// around the Touched horror. W17 colour rules: violet only for the Touched, blue-white only for the Vigil and the
    /// wards. All of it is thin and slow, so it never hides the fight.
    /// </summary>
    public static class CreatureAuras
    {
        /// <summary>The Touched violet (#7A4FB0), lifted a little so it glows.</summary>
        public static readonly Color TouchedViolet = new Color(0.48f, 0.31f, 0.69f) * 1.5f;

        /// <summary>Ward-light (#BFD8FF).</summary>
        public static readonly Color WardLight = new Color(0.75f, 0.85f, 1f);

        public const string Prefix = "Aura ";

        private static Material _glow;
        private static Material _shade;

        /// <summary>Additive soft dot (the combat library's, or made from the shader where the library isn't built).</summary>
        public static Material Glow
        {
            get
            {
                if (_glow == null)
                {
                    var library = CombatFxLibrary.Load();
                    _glow = library != null && library.glow != null ? library.glow : Make("Crpg/Effects/SoftGlow");
                }

                return _glow;
            }
        }

        /// <summary>Blended dark soft dot, for shadow; null when the shader isn't in the build (shadow is then left out).</summary>
        public static Material Shade
        {
            get
            {
                if (_shade == null)
                {
                    var library = CombatFxLibrary.Load();
                    _shade = library != null && library.shade != null ? library.shade : Make("Crpg/Effects/SoftShade");
                }

                return _shade;
            }
        }

        /// <summary>Flecks of violet frost hanging about a Touched creature and sinking slowly.</summary>
        public static ParticleSystem Frost(Transform creature, float height, float scale)
        {
            var system = Motes(creature, Prefix + "Frost", new Vector3(0f, height * 0.6f, 0f), Glow, TouchedViolet, 4f * scale, 2.4f, 0.06f, 0.05f * scale + 0.03f, 0.35f * scale + 0.1f);
            if (system != null)
            {
                var main = system.main;
                main.gravityModifier = 0.02f;
            }

            return system;
        }

        /// <summary>A few motes of ward-light rising off one of the Vigil's ghosts.</summary>
        public static ParticleSystem WardMotes(Transform creature, float height, float scale)
        {
            var system = Motes(creature, Prefix + "Ward Motes", new Vector3(0f, height * 0.5f, 0f), Glow, WardLight * 0.9f, 2.5f * scale, 2.2f, 0.12f, 0.05f * scale + 0.02f, 0.3f * scale + 0.1f);
            if (system != null)
            {
                var main = system.main;
                main.gravityModifier = -0.04f;
            }

            return system;
        }

        /// <summary>
        /// The Touched horror: thick frost, a slow wheel of shadow close about the shell, and motes of ward-light drawn
        /// in from around it (the light it has stolen). Returns the root so it can be switched off when the thing dies.
        /// </summary>
        public static GameObject Knot(Transform creature, float radius)
        {
            var root = new GameObject(Prefix + "Knot");
            root.transform.SetParent(creature, false);
            root.transform.localPosition = new Vector3(0f, radius * 0.45f, 0f);

            var frost = Motes(root.transform, Prefix + "Knot Frost", Vector3.zero, Glow, TouchedViolet, 14f, 2.2f, 0.1f, 0.09f, radius * 0.8f);
            if (frost != null)
            {
                var velocity = frost.velocityOverLifetime;
                velocity.enabled = true;
                velocity.orbitalY = 0.35f;
            }

            if (Shade != null)
            {
                var shadow = Motes(root.transform, Prefix + "Knot Shadow", Vector3.zero, Shade, new Color(0.04f, 0.03f, 0.07f, 0.32f), 9f, 2f, 0.05f, 0.75f, radius * 0.6f);
                var velocity = shadow.velocityOverLifetime;
                velocity.enabled = true;
                velocity.orbitalY = 0.6f;
                shadow.GetComponent<ParticleSystemRenderer>().sortingFudge = 2f; // behind the frost and the light
            }

            // Ward-light starts on a shell out past the body and is pulled in, turning as it comes.
            var stolen = Motes(root.transform, Prefix + "Knot Ward-Light", Vector3.zero, Glow, WardLight * 1.2f, 7f, 1.5f, 0f, 0.08f, radius * 1.5f);
            if (stolen != null)
            {
                var shape = stolen.shape;
                shape.radiusThickness = 0f;
                var velocity = stolen.velocityOverLifetime;
                velocity.enabled = true;
                velocity.radial = -radius * 0.9f;
                velocity.orbitalY = 1.1f;
            }

            return root;
        }

        private static ParticleSystem Motes(Transform parent, string name, Vector3 at, Material material, Color color, float rate, float life, float speed, float size, float radius)
        {
            if (material == null)
            {
                return null;
            }

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.3f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = Mathf.CeilToInt(rate * life * 1.5f) + 8;

            var emission = system.emission;
            emission.rateOverTime = rate;

            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;

            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            system.Play();
            return system;
        }

        private static Material Make(string shaderName)
        {
            var shader = Shader.Find(shaderName);
            return shader != null ? new Material(shader) : null;
        }
    }
}
