using System.Collections.Generic;
using Crpg.Game.World;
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

        private bool[] _clear;

        private void OnEnable() => All.Add(this);

        private void OnDisable() => All.Remove(this);

        /// <summary>The nearest water to (x, z) within reach: its height and where it is. False when none is near.</summary>
        public static bool Near(Vector3 at, float reach, out Vector3 water) => Near(at, reach, false, out water);

        /// <summary>
        /// QB-4 round 2: the nearest clear water (fish live only there): grey water below the tailings seep is
        /// skipped, the Clearspring's clear tongue along its own bank is not (Crpg.Game.World.FishWater).
        /// </summary>
        public static bool NearClear(Vector3 at, float reach, out Vector3 water) => Near(at, reach, true, out water);

        private static bool Near(Vector3 at, float reach, bool clearOnly, out Vector3 water)
        {
            water = at;
            var best = reach * reach;
            var found = false;
            foreach (var surface in All)
            {
                var points = surface.Points();
                var clear = clearOnly ? surface.ClearPoints() : null;
                for (var i = 0; i < points.Length; i++)
                {
                    if (clear != null && !clear[i])
                    {
                        continue;
                    }

                    var p = points[i];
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

        /// <summary>Per vertex: is the water there clear? From the ribbon's vertex colour and tongue channels; all clear when it has none (ponds, the brook).</summary>
        private bool[] ClearPoints()
        {
            if (_clear == null)
            {
                var mesh = GetComponent<MeshFilter>().sharedMesh;
                var count = Points().Length;
                _clear = new bool[count];
                var colors = mesh != null && mesh.isReadable ? mesh.colors : new Color[0];
                var uv0 = new List<Vector2>();
                var uv1 = new List<Vector2>();
                if (mesh != null && mesh.isReadable)
                {
                    mesh.GetUVs(0, uv0);
                    mesh.GetUVs(1, uv1);
                }

                for (var i = 0; i < count; i++)
                {
                    var grey = i < colors.Length ? colors[i].r : 0f;
                    var tongue = i < uv1.Count ? uv1[i] : Vector2.zero;
                    var edge = i < uv0.Count ? uv0[i].x : 0f;
                    _clear[i] = FishWater.Clear(FishWater.SiltAtEdge(grey, tongue.x, tongue.y, edge));
                }
            }

            return _clear;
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
