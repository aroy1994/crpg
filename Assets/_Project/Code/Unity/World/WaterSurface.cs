using System.Collections.Generic;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// FF-1: marks a water mesh (the Silverrun, the ponds) so creatures can find the water's height near a point: fish
    /// rise from it, frogs hop into it, the heron stands in its shallows. Reads the mesh once, then answers from that.
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    public sealed class WaterSurface : MonoBehaviour
    {
        private static readonly List<WaterSurface> All = new List<WaterSurface>();

        private Vector3[] _points;

        private void OnEnable() => All.Add(this);

        private void OnDisable() => All.Remove(this);

        /// <summary>The nearest water to (x, z) within reach: its height and where it is. False when none is near.</summary>
        public static bool Near(Vector3 at, float reach, out Vector3 water)
        {
            water = at;
            var best = reach * reach;
            var found = false;
            foreach (var surface in All)
            {
                foreach (var p in surface.Points())
                {
                    var d = ((p.x - at.x) * (p.x - at.x)) + ((p.z - at.z) * (p.z - at.z));
                    if (d < best)
                    {
                        best = d;
                        water = p;
                        found = true;
                    }
                }
            }

            return found;
        }

        private Vector3[] Points()
        {
            if (_points == null)
            {
                var mesh = GetComponent<MeshFilter>().sharedMesh;
                var local = mesh != null && mesh.isReadable ? mesh.vertices : new Vector3[0];
                _points = new Vector3[local.Length];
                for (var i = 0; i < local.Length; i++)
                {
                    _points[i] = transform.TransformPoint(local[i]);
                }
            }

            return _points;
        }
    }
}
