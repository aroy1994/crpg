using System.Collections.Generic;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// Where a scene's water lies, from the water meshes' own triangles (not their bounds: the Silverrun's bounds cover half
    /// the valley). Placers ask it so nothing painted on the ground (decals, marks) ends up floating over or under the water.
    /// </summary>
    public sealed class WaterFootprint
    {
        private readonly List<(Vector2 a, Vector2 b, Vector2 c)> _triangles = new List<(Vector2, Vector2, Vector2)>();
        private readonly List<Rect> _boxes = new List<Rect>();

        /// <summary>Every enabled renderer drawn with a water material (by shader or by name) in the scene.</summary>
        public static WaterFootprint Of(UnityEngine.SceneManagement.Scene scene)
        {
            var footprint = new WaterFootprint();
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(false))
                {
                    var material = renderer.sharedMaterial;
                    var filter = renderer.GetComponent<MeshFilter>();
                    if (!renderer.enabled || material == null || filter == null || filter.sharedMesh == null || !IsWater(material))
                    {
                        continue;
                    }

                    footprint.Add(filter.sharedMesh, renderer.transform);
                }
            }

            return footprint;
        }

        public static bool IsWater(Material material)
        {
            return (material.shader != null && material.shader.name == "Crpg/Water")
                || material.name.IndexOf("Water", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public int TriangleCount => _triangles.Count;

        public void Add(Mesh mesh, Transform transform)
        {
            if (!mesh.isReadable)
            {
                return;
            }

            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            for (var k = 0; k + 2 < triangles.Length; k += 3)
            {
                var a = Flat(transform.TransformPoint(vertices[triangles[k]]));
                var b = Flat(transform.TransformPoint(vertices[triangles[k + 1]]));
                var c = Flat(transform.TransformPoint(vertices[triangles[k + 2]]));
                _triangles.Add((a, b, c));
                var min = Vector2.Min(a, Vector2.Min(b, c));
                var max = Vector2.Max(a, Vector2.Max(b, c));
                _boxes.Add(Rect.MinMaxRect(min.x, min.y, max.x, max.y));
            }
        }

        /// <summary>True when (x, z) is on the water or within <paramref name="margin"/> metres of it.</summary>
        public bool Near(float x, float z, float margin)
        {
            var p = new Vector2(x, z);
            for (var i = 0; i < _triangles.Count; i++)
            {
                var box = _boxes[i];
                if (p.x < box.xMin - margin || p.x > box.xMax + margin || p.y < box.yMin - margin || p.y > box.yMax + margin)
                {
                    continue;
                }

                var (a, b, c) = _triangles[i];
                if (Inside(p, a, b, c) || DistanceToSegment(p, a, b) <= margin || DistanceToSegment(p, b, c) <= margin
                    || DistanceToSegment(p, c, a) <= margin)
                {
                    return true;
                }
            }

            return false;
        }

        private static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        private static bool Inside(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            var d1 = Cross(p, a, b);
            var d2 = Cross(p, b, c);
            var d3 = Cross(p, c, a);
            var negative = d1 < 0f || d2 < 0f || d3 < 0f;
            var positive = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(negative && positive);
        }

        private static float Cross(Vector2 p, Vector2 a, Vector2 b) => ((a.x - p.x) * (b.y - p.y)) - ((b.x - p.x) * (a.y - p.y));

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var length = ab.sqrMagnitude;
            var t = length < 1e-8f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / length);
            return Vector2.Distance(p, a + (ab * t));
        }
    }
}
