using System.IO;
using Crpg.Unity.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Crpg.Editor
{
    /// <summary>
    /// PT-1 (owner playtest 0.1.9, item 1): a camp fire that looks lit, for any scene that needs one. The owner found
    /// the opening's fire a flat glowing orange disk. This one is a stone ring with charred logs (the village bot
    /// kit's campfire ring; a ring of rocks and greybox logs where that pack isn't on this computer), with tongues of
    /// flame and a hotter core over it, sparks spitting up, a thin smoke column leaning off with the air, and a light
    /// that breathes and crackles like a fire (<see cref="LightFlicker.MakeFire"/>) and sways a little so the shadows
    /// move. Its light carries "Fire" in its name, so the sound pass gives it the fire loop (GreyboxBuilder.Sounds).
    /// </summary>
    public static partial class GreyboxBuilder
    {
        private static readonly Color FireGlow = new Color(1f, 0.55f, 0.25f);

        /// <summary>Builds a camp fire centred on <paramref name="at"/> (on the ground). Returns its root.</summary>
        /// <param name="lights">Where its light goes (the scene's Lights root).</param>
        /// <param name="scale">1 is a camp fire about a metre and a quarter across.</param>
        private static GameObject CampFire(GameObject parent, GameObject lights, string name, Vector3 at, float scale = 1f)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent.transform, false);
            root.transform.position = at;

            if (Bot(root, "world-village-and-road-clutter", "campfire-ring", at, 0f, scale) == null)
            {
                FireRingFallback(root, at, scale);
            }

            FireFlames(root, at, scale);
            FireEmbers(root, at, scale);
            FireSmoke(root, at, scale);

            // The light sits low among the flames (Lamp puts it 1.6 m over the point it's given, with no post below 0).
            var glowName = name + " Glow";
            Lamp(lights, glowName, at + new Vector3(0f, -1f, 0f), FireGlow, 9f * scale, "bright");
            var light = lights.transform.Find(glowName + " Light");
            if (light != null)
            {
                light.GetComponent<Light>().intensity = 2.8f;
                light.GetComponent<LightFlicker>().MakeFire(0.32f, 0.06f * scale);
            }

            return root;
        }

        /// <summary>Eight stones round a bed of coals and a few charred logs leaning in, when the bot kit isn't here.</summary>
        private static void FireRingFallback(GameObject root, Vector3 at, float scale)
        {
            for (var i = 0; i < 8; i++)
            {
                var stoneAt = at + (Quaternion.Euler(0f, i * 45f, 0f) * new Vector3(0f, 0f, 0.6f * scale));
                Decor(root, "rock_c", "Fire Stone", stoneAt, i * 70f, 0.3f * scale);
            }

            var coals = Cylinder(root, "Coals", at + new Vector3(0f, 0.02f, 0f), new Vector3(0.7f, 0.02f, 0.7f) * scale,
                Mat("Fire Coals", new Color(0.12f, 0.05f, 0.03f), 0.05f, new Color(0.9f, 0.25f, 0.05f)));
            Object.DestroyImmediate(coals.GetComponent<Collider>());
            var charred = Mat("Charred Wood", new Color(0.13f, 0.1f, 0.08f), 0.05f);
            for (var i = 0; i < 4; i++)
            {
                var log = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                log.name = "Fire Log";
                Object.DestroyImmediate(log.GetComponent<Collider>());
                log.transform.SetParent(root.transform, false);
                // Leaning in to a point over the middle, like a teepee that has half burned down.
                var yaw = (i * 90f) + 20f;
                log.transform.position = at + (Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0.18f * scale, 0.22f * scale));
                log.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-55f, 0f, 0f);
                log.transform.localScale = new Vector3(0.09f, 0.3f, 0.09f) * scale;
                log.GetComponent<Renderer>().sharedMaterial = charred;
            }
        }

        private static void FireFlames(GameObject root, Vector3 at, float scale)
        {
            var tongue = ParticleMaterial("Kit Flame", additive: true, FlameTongue());

            // The flames: tongues licking up, yellow at the root, orange, then deep red as they thin out.
            var flames = FireSystem(root, "Flames", at + new Vector3(0f, 0.12f * scale, 0f), tongue);
            var main = flames.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f * scale, 1f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f * scale, 0.7f * scale);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            main.gravityModifier = -0.15f;
            main.maxParticles = 120;
            var emission = flames.emission;
            emission.rateOverTime = 34f;
            var shape = flames.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 6f;
            shape.radius = 0.22f * scale;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            FireColour(flames, new Color(1f, 0.82f, 0.45f), new Color(1f, 0.48f, 0.14f), new Color(0.65f, 0.15f, 0.04f), 0.85f);
            FireSize(flames, 0.6f, 1f, 0.2f);
            FireNoise(flames, 0.35f, 1.5f);

            // The heart of it: smaller, hotter, shorter-lived.
            var core = FireSystem(root, "Flame Core", at + new Vector3(0f, 0.1f * scale, 0f), tongue);
            main = core.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f * scale, 0.7f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f * scale, 0.38f * scale);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            main.maxParticles = 60;
            emission = core.emission;
            emission.rateOverTime = 22f;
            shape = core.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.12f * scale;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            FireColour(core, new Color(1f, 0.95f, 0.75f), new Color(1f, 0.72f, 0.3f), new Color(1f, 0.45f, 0.12f), 0.9f);
            FireSize(core, 0.8f, 1f, 0.3f);
            FireNoise(core, 0.2f, 2f);
        }

        /// <summary>Sparks: a steady few, and now and then a crackle that spits a handful.</summary>
        private static void FireEmbers(GameObject root, Vector3 at, float scale)
        {
            var embers = FireSystem(root, "Embers", at + new Vector3(0f, 0.25f * scale, 0f), ParticleMaterial("Kit Fire", additive: true));
            var main = embers.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f * scale, 1.8f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f * scale, 0.06f * scale);
            main.gravityModifier = -0.05f;
            main.maxParticles = 60;
            var emission = embers.emission;
            emission.rateOverTime = 6f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0.4f, 3, 7, 0, 1.7f) { probability = 0.55f } });
            var shape = embers.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.2f * scale;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            FireColour(embers, new Color(1f, 0.8f, 0.4f), new Color(1f, 0.45f, 0.12f), new Color(0.8f, 0.2f, 0.05f), 1f);
            FireSize(embers, 1f, 1f, 0.3f);
            FireNoise(embers, 0.7f, 0.8f);
        }

        /// <summary>A thin column of grey smoke from just over the flames, drifting off with the air.</summary>
        private static void FireSmoke(GameObject root, Vector3 at, float scale)
        {
            var smoke = FireSystem(root, "Smoke", at + new Vector3(0f, 1f * scale, 0f), ParticleMaterial("Kit Smoke", additive: false));
            var main = smoke.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f * scale, 0.75f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f * scale, 0.8f * scale);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.03f;
            main.maxParticles = 50;
            var emission = smoke.emission;
            emission.rateOverTime = 4f;
            var shape = smoke.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 6f;
            shape.radius = 0.15f * scale;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var drift = smoke.velocityOverLifetime;
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.World;
            drift.x = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
            drift.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            drift.z = new ParticleSystem.MinMaxCurve(0.05f, 0.1f);
            var rotation = smoke.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            FireColour(smoke, new Color(0.3f, 0.28f, 0.27f), new Color(0.26f, 0.25f, 0.25f), new Color(0.22f, 0.22f, 0.23f), 0.3f);
            FireSize(smoke, 0.6f, 1.6f, 3.2f);
            FireNoise(smoke, 0.35f, 0.25f);
        }

        private static ParticleSystem FireSystem(GameObject parent, string name, Vector3 at, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.position = at;
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = true;
            main.loop = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        /// <summary>Three colours over a particle's life, fading in fast and out slowly.</summary>
        private static void FireColour(ParticleSystem system, Color birth, Color middle, Color death, float alpha)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(birth, 0f), new GradientColorKey(middle, 0.4f), new GradientColorKey(death, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(alpha, 0.1f), new GradientAlphaKey(alpha * 0.75f, 0.55f), new GradientAlphaKey(0f, 1f) });
            var colour = system.colorOverLifetime;
            colour.enabled = true;
            colour.color = new ParticleSystem.MinMaxGradient(gradient);
        }

        private static void FireSize(ParticleSystem system, float birth, float peak, float death)
        {
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, birth), new Keyframe(0.25f, peak), new Keyframe(1f, death)));
        }

        private static void FireNoise(ParticleSystem system, float strength, float frequency)
        {
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = strength;
            noise.frequency = frequency;
            noise.scrollSpeed = 0.8f;
        }

        /// <summary>A tongue of flame: round at the root, tapering to a point, soft at the edges. Generated, no pack art.</summary>
        private static Texture2D FlameTongue()
        {
            KitLibrary.EnsureFolder(GeneratedTextures);
            var path = $"{GeneratedTextures}/FlameTongue.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
            {
                return existing;
            }

            const int width = 64;
            const int height = 128;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (var y = 0; y < height; y++)
            {
                var v = (y + 0.5f) / height; // 0 at the root, 1 at the tip
                // Widest a quarter of the way up, then narrowing to the tip.
                var halfWidth = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Min(1f, v * 2f) * 0.5f), 0.7f) * Mathf.Pow(1f - v, 0.8f) * 0.9f;
                for (var x = 0; x < width; x++)
                {
                    var u = Mathf.Abs(((x + 0.5f) / width * 2f) - 1f);
                    var inside = halfWidth <= 0.001f ? 0f : Mathf.Clamp01(1f - (u / halfWidth));
                    var a = Mathf.SmoothStep(0f, 1f, inside) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(v * 8f));
                    // Brighter down the middle, so overlapping tongues build a hot core.
                    var hot = Mathf.Lerp(0.75f, 1f, inside);
                    texture.SetPixel(x, y, new Color(hot, hot, hot, a));
                }
            }

            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
