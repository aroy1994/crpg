using System;
using System.Collections.Generic;
using Crpg.Game.World;
using Crpg.Unity.Settings;
using UnityEngine;
using UnityEngine.Rendering;

namespace Crpg.Unity.World
{
    /// <summary>
    /// EE-2: draws a scene's ground cover (grass, flowers, ferns, weeds, moss, reeds, crops) from its bake
    /// (<see cref="GroundCoverBake"/>, made by Crpg > World > Place Ground Cover). Tens of thousands of clumps, so no
    /// GameObjects: the clumps are sorted into 16 m cells, and each frame the cells near the camera's focus that the
    /// camera can see are drawn instanced (Graphics.RenderMeshInstanced). The Quality level sets how many clumps are drawn
    /// (a lower level leaves out the higher ranks) and how far; the shader dithers the edge out and sways the clumps.
    /// </summary>
    public sealed class GroundCover : MonoBehaviour
    {
        public const float CellSize = 16f;
        private const int MaxPerCall = 1023;

        [Serializable]
        public sealed class Kind
        {
            public string Name;
            public Mesh Mesh;
        }

        [SerializeField] private TextAsset _bake;
        [SerializeField] private Material _material;
        [SerializeField] private List<Kind> _kinds = new List<Kind>();

        private readonly List<Cell> _cells = new List<Cell>();
        private string _builtFor;
        private Plane[] _planes = new Plane[6];

        /// <summary>FF-18: kinds that lie flat and never sway (moss): the r3 pieces' sway colour would still bend them a little.</summary>
        private static readonly HashSet<string> StillKinds = new HashSet<string> { "gc_moss" };

        private static readonly int WindId = Shader.PropertyToID("_GroundCoverWind");
        private static readonly int WindClockId = Shader.PropertyToID("_GroundCoverWindClock");
        private static readonly int MaterialWindId = Shader.PropertyToID("_Wind");
        private MaterialPropertyBlock _still;
        private double _ownClock;
        private static readonly int FocusId = Shader.PropertyToID("_GroundCoverFocus");
        private static readonly int FadeBandId = Shader.PropertyToID("_GroundCoverFadeBand");

        /// <summary>The share of clumps drawn and how far from the camera's focus, by Quality level.</summary>
        public static (float share, float radius) ForQuality(string level)
        {
            switch (level)
            {
                case GraphicsQuality.Low: return (0.4f, 30f);
                case GraphicsQuality.Medium: return (0.7f, 45f);
                default: return (1f, 60f);
            }
        }

        public TextAsset Bake => _bake;

        public IReadOnlyList<Kind> Kinds => _kinds;

        /// <summary>Clumps drawn at the current Quality level (all cells, before culling): for tests and the perftest.</summary>
        public int DrawnClumps
        {
            get
            {
                Build();
                var total = 0;
                foreach (var cell in _cells)
                {
                    total += cell.Count;
                }

                return total;
            }
        }

        /// <summary>Clumps drawn in the last frame, after culling.</summary>
        public int LastFrameClumps { get; private set; }

        public void Set(TextAsset bake, Material material, List<Kind> kinds)
        {
            _bake = bake;
            _material = material;
            _kinds = kinds;
            _builtFor = null;
        }

        private sealed class Cell
        {
            public Bounds Bounds;
            public Mesh Mesh;
            public bool Still;
            public Matrix4x4[] Matrices;
            public int Count;
        }

        private void Build()
        {
            if (_builtFor == GraphicsQuality.Current || _bake == null)
            {
                return;
            }

            _builtFor = GraphicsQuality.Current;
            _cells.Clear();
            var share = ForQuality(GraphicsQuality.Current).share;
            var limit = Mathf.RoundToInt(share * 256f);
            var bake = GroundCoverBake.Read(_bake.bytes);
            foreach (var kind in _kinds)
            {
                if (kind.Mesh == null || !bake.Kinds.TryGetValue(kind.Name, out var clumps))
                {
                    continue;
                }

                var byCell = new Dictionary<Vector2Int, List<Matrix4x4>>();
                var boundsByCell = new Dictionary<Vector2Int, Bounds>();
                var size = kind.Mesh.bounds.size;
                var reach = Mathf.Max(size.x, size.y, size.z) * 2f;
                foreach (var c in clumps)
                {
                    if (c.Rank >= limit)
                    {
                        continue;
                    }

                    var key = new Vector2Int(Mathf.FloorToInt(c.X / CellSize), Mathf.FloorToInt(c.Z / CellSize));
                    if (!byCell.TryGetValue(key, out var list))
                    {
                        list = new List<Matrix4x4>();
                        byCell[key] = list;
                        boundsByCell[key] = new Bounds(new Vector3(c.X, c.Y, c.Z), Vector3.one * reach);
                    }

                    var at = new Vector3(c.X, c.Y, c.Z);
                    list.Add(Matrix4x4.TRS(at, Quaternion.Euler(0f, c.Yaw, 0f), Vector3.one * c.Scale));
                    var b = boundsByCell[key];
                    b.Encapsulate(new Bounds(at, Vector3.one * reach * c.Scale));
                    boundsByCell[key] = b;
                }

                foreach (var pair in byCell)
                {
                    _cells.Add(new Cell { Bounds = boundsByCell[pair.Key], Mesh = kind.Mesh, Still = StillKinds.Contains(kind.Name), Matrices = pair.Value.ToArray(), Count = pair.Value.Count });
                }
            }
        }

        private void LateUpdate()
        {
            LastFrameClumps = 0;
            var cam = Camera.main;
            if (_material == null || cam == null)
            {
                return;
            }

            Build();
            var radius = ForQuality(GraphicsQuality.Current).radius;
            var focus = Focus(cam);
            Shader.SetGlobalVector(FocusId, new Vector4(focus.x, focus.y, focus.z, radius));
            Shader.SetGlobalFloat(FadeBandId, Mathf.Min(8f, radius * 0.2f));
            // Playtest 2026-12-19 #1 (QB-1, keep it calm): a few centimetres of bend, swaying on a clock that only
            // moves on (Nature.GroundCoverBend, WindState), so a gust or a change of weather never makes it jump.
            if (NatureDirector.Instance != null)
            {
                // FF-1: the one wind that moves everything outdoors.
                var way = NatureDirector.WindDirection;
                var strength = NatureDirector.WindStrength;
                Shader.SetGlobalVector(WindId, new Vector4(way.x, way.y, (float)Nature.GroundCoverBend(strength), (float)Nature.SwayRate(strength)));
                Shader.SetGlobalFloat(WindClockId, NatureDirector.WindClock);
            }
            else
            {
                // No nature in this scene: a breeze that picks up a little with the weather's greyness (overcast, rain,
                // fog), on this component's own clock.
                var strength = 0.35 + (0.4 * WeatherDirector.Greyness);
                _ownClock += Nature.SwayRate(strength) * Time.deltaTime;
                Shader.SetGlobalVector(WindId, new Vector4(0.8f, 0.6f, (float)Nature.GroundCoverBend(strength), (float)Nature.SwayRate(strength)));
                Shader.SetGlobalFloat(WindClockId, (float)_ownClock);
            }

            GeometryUtility.CalculateFrustumPlanes(cam, _planes);
            var rp = new RenderParams(_material)
            {
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = true,
                layer = gameObject.layer,
            };
            var reach = radius + (CellSize * 0.75f);
            foreach (var cell in _cells)
            {
                var centre = cell.Bounds.center;
                var dx = centre.x - focus.x;
                var dz = centre.z - focus.z;
                if ((dx * dx) + (dz * dz) > reach * reach || !GeometryUtility.TestPlanesAABB(_planes, cell.Bounds))
                {
                    continue;
                }

                rp.worldBounds = cell.Bounds;
                if (cell.Still)
                {
                    _still ??= new MaterialPropertyBlock();
                    _still.SetFloat(MaterialWindId, 0f);
                }

                rp.matProps = cell.Still ? _still : null;
                for (var start = 0; start < cell.Count; start += MaxPerCall)
                {
                    Graphics.RenderMeshInstanced(rp, cell.Mesh, 0, cell.Matrices, Mathf.Min(MaxPerCall, cell.Count - start), start);
                }

                LastFrameClumps += cell.Count;
            }
        }

        /// <summary>Where the camera looks at the ground (the middle of the screen on the plane of this object).</summary>
        private Vector3 Focus(Camera cam)
        {
            var ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            var plane = new Plane(Vector3.up, new Vector3(0f, transform.position.y, 0f));
            return plane.Raycast(ray, out var distance) ? ray.GetPoint(distance) : cam.transform.position;
        }
    }
}
