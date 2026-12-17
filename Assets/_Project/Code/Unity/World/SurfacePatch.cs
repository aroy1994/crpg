using System.Collections.Generic;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// DD-11: a patch of ground that sounds different underfoot (the mud and straw wear patches of DD-7). The patch is
    /// the quad's footprint, so footsteps change exactly where the ground looks different.
    /// </summary>
    public sealed class SurfacePatch : MonoBehaviour
    {
        private static readonly List<SurfacePatch> Live = new List<SurfacePatch>();

        [SerializeField] private string surface;

        public string Surface { get => surface; set => surface = value; }

        private void OnEnable() => Live.Add(this);

        private void OnDisable() => Live.Remove(this);

        /// <summary>The surface of the patch under a point, or null when there's none.</summary>
        public static string At(Vector3 point)
        {
            foreach (var patch in Live)
            {
                // The patch is a quad lying flat: its local x and y span -0.5 to 0.5.
                var local = patch.transform.InverseTransformPoint(point);
                if (Mathf.Abs(local.x) <= 0.4f && Mathf.Abs(local.y) <= 0.4f && Mathf.Abs(point.y - patch.transform.position.y) < 1f)
                {
                    return patch.surface;
                }
            }

            return null;
        }
    }
}
