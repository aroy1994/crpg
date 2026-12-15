using System.Linq;
using Crpg.Unity.Combat;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// P-2 fix 7: a figure behind a prop or wall still shows as a soft outline (party members gold, enemies red). Adds
    /// the silhouette material on top of each of the figure's renderers once.
    /// </summary>
    public static class BehindSilhouette
    {
        public static readonly Color PartyColor = new Color(0.95f, 0.82f, 0.45f, 0.6f);
        public static readonly Color EnemyColor = new Color(0.95f, 0.35f, 0.3f, 0.6f);

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static Material _party;
        private static Material _enemy;

        /// <summary>Adds the outline to this figure (skipped when there's no material, or it already has one).</summary>
        public static void Apply(GameObject figure, bool enemy)
        {
            var material = For(enemy);
            if (figure == null || material == null)
            {
                return;
            }

            foreach (var renderer in figure.GetComponentsInChildren<Renderer>(true))
            {
                // Rings, labels and effects aren't the figure.
                if (!(renderer is MeshRenderer || renderer is SkinnedMeshRenderer) || !renderer.gameObject.activeSelf || renderer.name.Contains("Ring"))
                {
                    continue;
                }

                // AA-1: a thing in the figure's hand or on its back isn't outlined. It is often behind its owner's own body
                // from the camera, so it showed as a bright blob on every armed figure.
                if (IsHeld(renderer.transform, figure.transform))
                {
                    continue;
                }

                var materials = renderer.sharedMaterials;
                if (materials.Any(m => m != null && m.shader == material.shader))
                {
                    continue;
                }

                renderer.sharedMaterials = materials.Concat(new[] { material }).ToArray();
            }
        }

        /// <summary>The names of the sockets a character model carries things in (set where the models are built).</summary>
        private static readonly string[] HeldSockets = { "Hand_R", "Hand_L", "Back" };

        private static bool IsHeld(Transform part, Transform figure)
        {
            for (var at = part; at != null && at != figure; at = at.parent)
            {
                if (System.Array.IndexOf(HeldSockets, at.name) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static Material _darkRing;

        /// <summary>
        /// Z-1 (R5-5): an unlit material in <paramref name="color"/> that always draws, for the ring under a seen enemy
        /// in darkness (a lit ring is as black as the floor there). It's the silhouette shader with its depth test
        /// turned inside out, so the build needs no new shader. Null when the shader is missing.
        /// </summary>
        public static Material DarkRing(Color color)
        {
            if (_darkRing != null)
            {
                return _darkRing;
            }

            var source = For(true);
            if (source == null)
            {
                return null;
            }

            _darkRing = new Material(source) { name = "Dark Ring" };
            _darkRing.SetColor(ColorId, color);
            _darkRing.SetFloat("_Margin", -10000f);
            return _darkRing;
        }

        private static Material For(bool enemy)
        {
            if ((enemy ? _enemy : _party) != null)
            {
                return enemy ? _enemy : _party;
            }

            var library = CombatFxLibrary.Load();
            var source = library != null ? library.behind : null;
            if (source == null)
            {
                var shader = Shader.Find("Crpg/Effects/BehindSilhouette");
                if (shader == null)
                {
                    return null;
                }

                source = new Material(shader);
            }

            var made = new Material(source) { name = enemy ? "Behind (enemy)" : "Behind (party)" };
            made.SetColor(ColorId, enemy ? EnemyColor : PartyColor);
            return enemy ? _enemy = made : _party = made;
        }
    }
}
