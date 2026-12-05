using System.Collections.Generic;
using Crpg.Game.Combat;
using Crpg.Game.Movement;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.Combat
{
    /// <summary>
    /// Answers the combat rules' questions about the map with the NavMesh (walking distance) and physics (sight and
    /// cover). Creatures never block sight or count as terrain; the rules handle creature cover themselves.
    /// </summary>
    public sealed class UnityCombatTerrain : ICombatTerrain
    {
        /// <summary>Sight lines run at about head height, so low walls and tables don't block them.</summary>
        public const float EyeHeight = 1.3f;

        /// <summary>Cover lines run low, so anything waist-high or taller in the way gives cover.</summary>
        public const float CoverHeight = 0.5f;

        /// <summary>How close (in units) an obstacle must be to duck behind it.</summary>
        public const float NearCoverRadius = 1.2f;

        private readonly FeetConversion _feet;
        private readonly NavMeshPath _path = new NavMeshPath();
        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private readonly Collider[] _overlaps = new Collider[16];

        public UnityCombatTerrain(FeetConversion feet)
        {
            _feet = feet;
        }

        public Vector3 ToWorld(GroundPoint feet)
        {
            var x = _feet.ToUnits(feet.X);
            var z = _feet.ToUnits(feet.Z);
            return new Vector3(x, SurfaceHeight(x, z), z);
        }

        public GroundPoint ToFeet(Vector3 world) => new GroundPoint(_feet.ToFeet(world.x), _feet.ToFeet(world.z));

        public float PathLengthFeet(GroundPoint from, GroundPoint to)
        {
            var corners = Corners(ToWorld(from), ToWorld(to));
            return corners == null ? float.PositiveInfinity : _feet.ToFeet(GroundLength(corners));
        }

        public GroundPoint PointAlongPath(GroundPoint from, GroundPoint to, float maxFeet)
        {
            var corners = Corners(ToWorld(from), ToWorld(to));
            if (corners == null)
            {
                return from;
            }

            var left = _feet.ToUnits(maxFeet);
            for (var i = 1; i < corners.Count; i++)
            {
                var leg = Flat(corners[i - 1], corners[i]);
                if (leg >= left)
                {
                    var point = Vector3.Lerp(corners[i - 1], corners[i], leg < 1e-4f ? 1f : left / leg);
                    return ToFeet(point);
                }

                left -= leg;
            }

            return ToFeet(corners[corners.Count - 1]);
        }

        public bool HasLineOfSight(GroundPoint from, GroundPoint to) => !Blocked(from, to, EyeHeight);

        public bool ObstructsLine(GroundPoint from, GroundPoint to) => Blocked(from, to, CoverHeight);

        public bool IsNearCoverFeature(GroundPoint point)
        {
            var world = ToWorld(point);
            var count = Physics.OverlapSphereNonAlloc(world + (Vector3.up * CoverHeight), NearCoverRadius, _overlaps);
            for (var i = 0; i < count; i++)
            {
                var c = _overlaps[i];
                if (!IsCreature(c) && c.bounds.max.y > world.y + CoverHeight + 0.1f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Walking path corners between two world points, or null if there's no complete path.</summary>
        public List<Vector3> Corners(Vector3 from, Vector3 to)
        {
            if (!NavMesh.SamplePosition(from, out var start, 2f, NavMesh.AllAreas) || !NavMesh.SamplePosition(to, out var end, 2f, NavMesh.AllAreas))
            {
                return null;
            }

            if (!NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, _path) || _path.status != NavMeshPathStatus.PathComplete)
            {
                return null;
            }

            return new List<Vector3>(_path.corners);
        }

        public static float GroundLength(IReadOnlyList<Vector3> corners)
        {
            var total = 0f;
            for (var i = 1; i < corners.Count; i++)
            {
                total += Flat(corners[i - 1], corners[i]);
            }

            return total;
        }

        /// <summary>Height of the walkable surface at a spot (the top of the platform, the ramp or the floor).</summary>
        private float SurfaceHeight(float x, float z)
        {
            var count = Physics.RaycastNonAlloc(new Vector3(x, 30f, z), Vector3.down, _hits, 60f);
            var best = 0f;
            var found = false;
            for (var i = 0; i < count; i++)
            {
                if (IsCreature(_hits[i].collider))
                {
                    continue;
                }

                var probe = _hits[i].point;
                if (NavMesh.SamplePosition(probe, out var nav, 0.4f, NavMesh.AllAreas) && (!found || nav.position.y > best))
                {
                    best = nav.position.y;
                    found = true;
                }
            }

            return best;
        }

        private bool Blocked(GroundPoint from, GroundPoint to, float height)
        {
            var a = ToWorld(from) + (Vector3.up * height);
            var b = ToWorld(to) + (Vector3.up * height);
            var direction = b - a;
            var count = Physics.RaycastNonAlloc(a, direction.normalized, _hits, direction.magnitude);
            for (var i = 0; i < count; i++)
            {
                if (!IsCreature(_hits[i].collider))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsCreature(Collider collider) => collider.GetComponentInParent<CombatantView>() != null;

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }
}
