using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// PT-3 (playtest #8): the door under the pointer brightens, so a door reads as a way in. PT-1 took the hover glow
    /// off everything else; doors keep it because the owner couldn't find them. A doorway with art of its own (the
    /// chapel's plank door) brightens itself; a home's street door is only a click box in front of the house model's
    /// door leaf, so the nearest leaf is brightened instead. Property blocks only: shared materials never change.
    /// </summary>
    public static class DoorHighlight
    {
        /// <summary>How far (meters) from a door's click box its house door leaf may stand.</summary>
        public const float LeafReach = 2.5f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly Dictionary<Interactable, Renderer[]> Leaves = new Dictionary<Interactable, Renderer[]>();
        private static MaterialPropertyBlock _block;
        private static Interactable _lit;
        private static Renderer[] _litLeaf;

        /// <summary>The door lit now (tests read it), or null.</summary>
        public static Interactable Lit => _lit;

        /// <summary>Lights this door (null: none), and puts out the one lit before.</summary>
        public static void Set(Interactable door)
        {
            if (door != null && !door.IsDoorway)
            {
                door = null;
            }

            if (door != _lit)
            {
                if (_lit != null)
                {
                    _lit.SetHovered(false);
                }

                Brighten(_litLeaf, false);
                _lit = door;
                _litLeaf = door != null && !HasOwnArt(door) ? LeafFor(door) : null;
            }

            if (_lit != null)
            {
                // Called every frame: the Alt overlay puts its lights out when the key is let go, so this lights it again.
                _lit.SetHovered(true);
                Brighten(_litLeaf, true);
            }
        }

        private static bool HasOwnArt(Interactable door) => door.GetComponentsInChildren<Renderer>().Any(r => r.enabled && !(r is ParticleSystemRenderer));

        private static Renderer[] LeafFor(Interactable door)
        {
            if (Leaves.TryGetValue(door, out var cached) && cached.All(r => r != null))
            {
                return cached;
            }

            var at = door.transform.position;
            var leaf = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                .Where(r => IsLeaf(r.transform) && Vector3.Distance(r.bounds.center, at) < LeafReach)
                .OrderBy(r => Vector3.Distance(r.bounds.center, at))
                .FirstOrDefault();
            var found = leaf != null ? new[] { leaf } : new Renderer[0];
            if (Leaves.Count > 256)
            {
                Leaves.Clear(); // doors of scenes long gone
            }

            Leaves[door] = found;
            return found;
        }

        /// <summary>A house kit door leaf, or a part of one (the swing code finds the same pieces by name).</summary>
        private static bool IsLeaf(Transform t)
        {
            for (var i = 0; i < 3 && t != null; i++, t = t.parent)
            {
                if (t.name.StartsWith("house_door_leaf", System.StringComparison.Ordinal) || t.name.Contains("door_leaf"))
                {
                    return true;
                }
            }

            return false;
        }

        private static void Brighten(Renderer[] renderers, bool on)
        {
            if (renderers == null)
            {
                return;
            }

            _block ??= new MaterialPropertyBlock();
            foreach (var renderer in renderers)
            {
                if (renderer == null || renderer.sharedMaterial == null)
                {
                    continue;
                }

                if (!on)
                {
                    renderer.SetPropertyBlock(null);
                    continue;
                }

                var material = renderer.sharedMaterial;
                var id = material.HasProperty(BaseColor) ? BaseColor : material.HasProperty(ColorId) ? ColorId : -1;
                if (id < 0)
                {
                    continue;
                }

                renderer.GetPropertyBlock(_block);
                _block.SetColor(id, Interactable.HoverColor(material.GetColor(id)));
                renderer.SetPropertyBlock(_block);
            }
        }
    }
}
