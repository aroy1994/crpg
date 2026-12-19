using System.Collections.Generic;
using Crpg.Data;
using Crpg.Game.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Crpg.Unity.Audio
{
    /// <summary>
    /// QB-9: what the footstep player knows about one scene's ground, read once per scene. Two things, both found by
    /// what the scene builders already make, so nothing extra is placed and reshaped ground keeps working:
    ///  - named pieces walked on as a surface (<see cref="FootstepSettingsData.GroundObjects"/>: a bridge deck is
    ///    wood, a cobbled street is cobbles), by their bounds;
    ///  - the painted ground meshes, whose vertex colours say where grass, trodden earth, wet mud and gravel lie.
    /// </summary>
    public sealed class GroundIndex
    {
        private const float Cell = 2f;

        private readonly List<(Bounds bounds, string surface, float size)> _pieces = new List<(Bounds, string, float)>();
        private readonly List<PaintedMesh> _painted = new List<PaintedMesh>();

        public Scene Scene { get; }

        /// <summary>How many named pieces and painted grounds were found (tests and the log).</summary>
        public int Pieces => _pieces.Count;

        public int PaintedGrounds => _painted.Count;

        private GroundIndex(Scene scene)
        {
            Scene = scene;
        }

        public static GroundIndex Read(Scene scene, FootstepSettingsData settings)
        {
            var index = new GroundIndex(scene);
            if (!scene.IsValid() || !scene.isLoaded || settings == null)
            {
                return index;
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    var surface = GroundSounds.SurfaceOfName(new[] { t.name }, settings.GroundObjects);
                    if (surface != null && Extent(t, out var bounds))
                    {
                        index._pieces.Add((bounds, surface, bounds.size.x * bounds.size.z));
                    }

                    if (!string.IsNullOrEmpty(settings.PaintedGround) && t.name.StartsWith(settings.PaintedGround, System.StringComparison.Ordinal)
                        && t.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null)
                    {
                        var renderer = t.GetComponent<MeshRenderer>();
                        var mix = renderer != null && renderer.sharedMaterial != null && !string.IsNullOrEmpty(settings.PaintedMixMaterial)
                            && renderer.sharedMaterial.name.IndexOf(settings.PaintedMixMaterial, System.StringComparison.OrdinalIgnoreCase) >= 0;
                        var painted = PaintedMesh.Read(filter, mix);
                        if (painted != null)
                        {
                            index._painted.Add(painted);
                        }
                    }
                }
            }

            return index;
        }

        /// <summary>The surface of the smallest named piece under a point, or null.</summary>
        public string PieceAt(Vector3 point)
        {
            string best = null;
            var smallest = float.MaxValue;
            foreach (var (bounds, surface, size) in _pieces)
            {
                if (point.x >= bounds.min.x && point.x <= bounds.max.x && point.z >= bounds.min.z && point.z <= bounds.max.z
                    && point.y >= bounds.min.y - 0.5f && point.y <= bounds.max.y + 0.8f && size < smallest)
                {
                    best = surface;
                    smallest = size;
                }
            }

            return best;
        }

        /// <summary>The painted ground's layers under a point, when a painted ground lies there (near the foot's height).</summary>
        public bool PaintedAt(Vector3 point, out GroundLayers layers)
        {
            foreach (var painted in _painted)
            {
                if (painted.Near(point, out layers))
                {
                    return true;
                }
            }

            layers = default;
            return false;
        }

        /// <summary>The world bounds of a piece's renderers and colliders (a bridge deck's renderer is hidden; its collider is not).</summary>
        private static bool Extent(Transform t, out Bounds bounds)
        {
            bounds = default;
            var found = false;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (found)
                {
                    bounds.Encapsulate(r.bounds);
                }
                else
                {
                    bounds = r.bounds;
                    found = true;
                }
            }

            foreach (var c in t.GetComponentsInChildren<Collider>(true))
            {
                if (c.isTrigger || !c.enabled)
                {
                    continue;
                }

                if (found)
                {
                    bounds.Encapsulate(c.bounds);
                }
                else
                {
                    bounds = c.bounds;
                    found = true;
                }
            }

            return found && bounds.size.x > 0.01f && bounds.size.z > 0.01f;
        }

        /// <summary>One painted ground: its vertices in world space, bucketed by 2 m cells for a quick nearest look.</summary>
        private sealed class PaintedMesh
        {
            private readonly Dictionary<long, List<int>> _cells = new Dictionary<long, List<int>>();
            private Vector3[] _points;
            private Color[] _colours;
            private bool _mix;

            public static PaintedMesh Read(MeshFilter filter, bool mix)
            {
                var mesh = filter.sharedMesh;
                if (!mesh.isReadable)
                {
                    Debug.LogWarning($"Footsteps: {filter.name}'s mesh can't be read at run time, so its painted ground isn't heard.");
                    return null;
                }

                var colours = mesh.colors;
                var local = mesh.vertices;
                if (colours == null || colours.Length != local.Length || local.Length == 0)
                {
                    return null;
                }

                var painted = new PaintedMesh { _colours = colours, _points = new Vector3[local.Length], _mix = mix };
                var matrix = filter.transform.localToWorldMatrix;
                for (var i = 0; i < local.Length; i++)
                {
                    var p = matrix.MultiplyPoint3x4(local[i]);
                    painted._points[i] = p;
                    var key = Key(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell));
                    if (!painted._cells.TryGetValue(key, out var list))
                    {
                        painted._cells[key] = list = new List<int>(4);
                    }

                    list.Add(i);
                }

                return painted;
            }

            public bool Near(Vector3 point, out GroundLayers layers)
            {
                layers = default;
                var cx = Mathf.FloorToInt(point.x / Cell);
                var cz = Mathf.FloorToInt(point.z / Cell);
                var best = -1;
                var nearest = Cell * Cell * 2f;
                for (var dx = -1; dx <= 1; dx++)
                {
                    for (var dz = -1; dz <= 1; dz++)
                    {
                        if (!_cells.TryGetValue(Key(cx + dx, cz + dz), out var list))
                        {
                            continue;
                        }

                        foreach (var i in list)
                        {
                            var p = _points[i];
                            var d = ((p.x - point.x) * (p.x - point.x)) + ((p.z - point.z) * (p.z - point.z));
                            if (d < nearest)
                            {
                                nearest = d;
                                best = i;
                            }
                        }
                    }
                }

                // A painted ground a storey away (under a raised floor, over a cellar) isn't this foot's ground.
                if (best < 0 || Mathf.Abs(_points[best].y - point.y) > 1.5f)
                {
                    return false;
                }

                var c = _colours[best];
                if (_mix)
                {
                    layers = GroundSounds.FromMixColour(c.r, c.g, c.b);
                }
                else
                {
                    // The untextured ground's colours were converted to linear when painted; read them back in sRGB.
                    var srgb = c.gamma;
                    layers = GroundSounds.FromPaint(srgb.r, srgb.g, srgb.b);
                }

                return true;
            }

            private static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
        }
    }
}
