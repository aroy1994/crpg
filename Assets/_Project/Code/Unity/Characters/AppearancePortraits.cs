using System.Collections.Generic;
using Crpg.Data;
using UnityEngine;

namespace Crpg.Unity.Characters
{
    /// <summary>
    /// V-2: portraits of the player's own appearance. The appearance figure is built out of sight, photographed by
    /// <see cref="PortraitStudio"/> over the chosen background (hearth, dusk or stone) and kept until the appearance
    /// changes.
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

            var height = AppearanceView.HeightFor(ancestry);
            var key = $"{portrait}|{appearance?.Body}|{appearance?.Head}|{appearance?.Hair}|{appearance?.SkinColor}|{appearance?.HairColor}|{appearance?.EyeColor}|{appearance?.ClothingColor}|{height}";
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var background = Backgrounds.TryGetValue(portrait ?? string.Empty, out var color) ? color : Backgrounds["appearance:hearth"];
            var shot = Render(appearance, height, background, Mathf.Abs(key.GetHashCode() % 97));
            Cache[key] = shot;
            return shot;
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
