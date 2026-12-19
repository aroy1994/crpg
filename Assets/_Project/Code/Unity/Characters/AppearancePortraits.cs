using System.Collections.Generic;
using Crpg.Data;
using UnityEngine;

namespace Crpg.Unity.Characters
{
    /// <summary>
    /// V-2: portraits of the player's own appearance. The appearance figure is built out of sight, photographed by
    /// <see cref="PortraitStudio"/> over the chosen background (hearth, dusk or stone) and kept until the appearance
    /// changes. BB-5: a character with a model body is photographed as that model, framed as the cast's portraits
    /// are; a painted portrait for the body (Art/Portraits/Painted/portrait.body.model.&lt;name&gt;.png) wins over it.
    /// </summary>
    public static class AppearancePortraits
    {
        private static readonly Vector3 OutOfSight = new Vector3(0f, -400f, 0f);

        private static readonly Dictionary<string, Color> Backgrounds = new Dictionary<string, Color>
        {
            ["appearance:hearth"] = new Color(0.55f, 0.3f, 0.16f),
            ["appearance:dusk"] = new Color(0.24f, 0.26f, 0.42f),
            ["appearance:stone"] = new Color(0.36f, 0.35f, 0.33f),
        };

        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        /// <summary>The portrait, or null where nothing can be rendered (no graphics device: batch runs, servers).</summary>
        public static Texture2D Get(string portrait, BuildAppearanceData appearance, AncestryData ancestry = null)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                return null;
            }

            // HH-12: a generated look is photographed as its body, in travelling clothes.
            var generated = GeneratedBodies.RecipeOf(appearance);
            if (generated != null)
            {
                var generatedKey = $"{portrait}|{GeneratedBodies.WearKey(generated)}";
                if (Cache.TryGetValue(generatedKey, out var generatedShot) && generatedShot != null)
                {
                    return generatedShot;
                }

                var backdrop = Backgrounds.TryGetValue(portrait ?? string.Empty, out var c) ? c : Backgrounds["appearance:hearth"];
                generatedShot = RenderGenerated(generated, backdrop, Mathf.Abs(generatedKey.GetHashCode() % 97));
                if (generatedShot != null)
                {
                    Cache[generatedKey] = generatedShot;
                    return generatedShot;
                }
            }

            // BB-5: the owner's painted portrait of a model body wins, whatever the background or tint.
            var model = appearance != null && Crpg.Unity.Art.PartyFigures.CanShow(appearance.Body);
            var painted = Crpg.Game.Characters.HeroBodies.IsModel(appearance?.Body) ? PaintedPortraits.For(PaintedIdFor(appearance.Body)) : null;
            if (painted != null)
            {
                return painted;
            }

            var height = AppearanceView.HeightFor(ancestry);
            var key = $"{portrait}|{appearance?.Body}|{appearance?.Head}|{appearance?.Hair}|{appearance?.SkinColor}|{appearance?.HairColor}|{appearance?.EyeColor}|{appearance?.ClothingColor}|{height}|{appearance?.ClothingTint}|{model}";
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var background = Backgrounds.TryGetValue(portrait ?? string.Empty, out var color) ? color : Backgrounds["appearance:hearth"];
            var seed = Mathf.Abs(key.GetHashCode() % 97);
            var shot = (model ? RenderModel(appearance, background, seed) : null) ?? Render(appearance, height, background, seed);
            Cache[key] = shot;
            return shot;
        }

        /// <summary>The portrait ID a painted portrait of a model body is filed under: "portrait." plus the body's ID.</summary>
        public static string PaintedIdFor(string bodyId) => "portrait." + bodyId;

        /// <summary>
        /// BB-5: the model body, in its clothes tint and its idle pose, framed on the head by the model's own height
        /// (so a halfling fills the frame as a human does), as the editor frames the cast. Null if the scene can't
        /// show the body after all.
        /// </summary>
        private static Texture2D RenderModel(BuildAppearanceData appearance, Color background, int seed)
        {
            var root = new GameObject("Appearance Portrait Figure");
            try
            {
                root.transform.position = OutOfSight;
                var figure = Crpg.Unity.Art.PartyFigures.SpawnBody(appearance, root.transform, false);
                if (figure == null)
                {
                    return null;
                }

                var modelHeight = Crpg.Unity.Art.PartyFigures.HeightOf(appearance.Body);
                var scale = modelHeight / 1.75f;
                Transform head = null;
                var animator = figure.GetComponent<Animator>();
                if (animator != null)
                {
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    animator.Rebind();
                    animator.Update(0.6f); // into the idle pose: a rest pose has the arms straight out
                    head = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
                }

                var at = head != null ? head.position + (Vector3.up * 0.08f * scale) : OutOfSight + new Vector3(0f, modelHeight * 0.92f, 0f);
                return PortraitStudio.Shoot(at, scale, background, seed);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// HH-12: a generated body in its idle pose, framed on its head by its own height, under the portrait
        /// studio's lights. Null if the body can't be built here.
        /// </summary>
        public static Texture2D RenderGenerated(Crpg.Game.Characters.Looks.LookRecipe recipe, Color background, int seed)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null || recipe == null)
            {
                return null;
            }

            var root = new GameObject("Generated Portrait Figure");
            try
            {
                root.transform.position = OutOfSight;
                var figure = GeneratedBodies.Spawn(recipe, root.transform, false);
                if (figure == null)
                {
                    return null;
                }

                var scale = recipe.Height / 1.75f;
                Transform head = null;
                var animator = figure.GetComponentInChildren<Animator>();
                if (animator != null)
                {
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    animator.Rebind();
                    animator.Update(0.6f); // into the idle pose: a rest pose has the arms straight out
                    head = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
                }

                var at = head != null ? head.position + (Vector3.up * 0.08f * scale) : OutOfSight + new Vector3(0f, recipe.Height * 0.92f, 0f);
                return PortraitStudio.Shoot(at, scale, background, seed);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Texture2D Render(BuildAppearanceData appearance, float height, Color background, int seed)
        {
            var root = new GameObject("Appearance Portrait Figure");
            try
            {
                root.transform.position = OutOfSight;
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "Body";
                Object.DestroyImmediate(body.GetComponent<Collider>());
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.75f, 0f);
                body.transform.localScale = new Vector3(1f, 0.75f, 1f);
                var figure = root.AddComponent<AppearanceView>();
                figure.Body = body.transform;
                figure.BodyRenderer = body.GetComponent<Renderer>();
                figure.Apply(appearance ?? new BuildAppearanceData(), height);
                var head = root.transform.Find("Appearance/Head");
                var at = head != null ? head.position : OutOfSight + new Vector3(0f, 1.6f * height, 0f);
                // The placeholder figure's head is about twice a real one's, so it frames as a bigger person would.
                return PortraitStudio.Shoot(at, 1.7f * height, background, seed);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
