using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Crpg.Editor.Dressing
{
    /// <summary>
    /// Batch 16 QB-4 round 2: the ground people see is the painted mesh ("Ground-Silverdell", "Ground-Opening"); the
    /// ground they walk on is the shaped walk collider. The two are built on different 1 m grids, so in a hollow one
    /// can sit a few centimetres above the other. Marks laid flat on the collider (wear patches, decals) then had the
    /// painted ground poke up through them as hard-edged pale polygons (QB-2's Gate Street shot). While marks are
    /// laid, the painted meshes get temporary colliders, so a ray from above meets whichever surface is drawn on top.
    /// </summary>
    public static class DrawnGround
    {
        /// <summary>The painted ground meshes' name prefix (Greybox PaintedGround).</summary>
        public const string Prefix = "Ground-";

        /// <summary>True for a painted ground mesh's name.</summary>
        public static bool IsPainted(string name) => name.StartsWith(Prefix, System.StringComparison.Ordinal);

        /// <summary>Adds a temporary collider to each painted ground in the scene that has none. Remove them with <see cref="Remove"/>.</summary>
        public static List<MeshCollider> AddTemporary(Scene scene)
        {
            var added = new List<MeshCollider>();
            foreach (var filter in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshFilter>(true)))
            {
                if (!IsPainted(filter.name) || filter.sharedMesh == null || filter.GetComponent<Collider>() != null)
                {
                    continue;
                }

                var collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                added.Add(collider);
            }

            Physics.SyncTransforms();
            return added;
        }

        public static void Remove(List<MeshCollider> added)
        {
            foreach (var collider in added.Where(c => c != null))
            {
                Object.DestroyImmediate(collider);
            }

            Physics.SyncTransforms();
        }
    }
}
