using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Animation;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Unity.World
{
    /// <summary>
    /// QB-7: feet on the ground. The clips are made on flat floor; QB-1 shaped the ground (slopes in Silverdell, the
    /// opening yard, the mine), so a body standing on a slope had one foot in the air and the other in the ground. After
    /// the clip (and the idle life) have posed a figure, this looks at the ground under each foot, drops the hips for the
    /// lower foot and bends each leg (a two-bone solve on the humanoid bones, so no IK pass or extra package is needed and
    /// every controller works) so both soles stand on it, tilted to the slope. Only for figures near the view and on
    /// screen, standing or walking (not seated, kneeling, abed or down).
    /// </summary>
    [DefaultExecutionOrder(210)]
    public sealed class FootGrounding : MonoBehaviour
    {
        /// <summary>Only figures this near the point the camera looks at get their feet placed (meters).</summary>
        public const float Range = 18f;

        /// <summary>A foot tilts to the ground's slope at most this far (degrees).</summary>
        public const float MaxTilt = 30f;

        private sealed class Legs
        {
            public Animator Animator;
            public Renderer Skin;
            public Transform Body, Hips, LeftThigh, LeftKnee, LeftFoot, RightThigh, RightKnee, RightFoot;
            public FootSolve Solve;
            public Vector3 LeftNormal = Vector3.up, RightNormal = Vector3.up;
        }

        private readonly Dictionary<Animator, Legs> _legs = new Dictionary<Animator, Legs>();
        private readonly Dictionary<Collider, bool> _isBody = new Dictionary<Collider, bool>();
        private readonly RaycastHit[] _hits = new RaycastHit[6];
        private readonly FootSettings _settings = FootSettings.Default;
        private float _nextScan;

        public static FootGrounding Instance { get; private set; }

        /// <summary>For tests: the hips' and feet's offsets on a figure now (meters), or null when it isn't placed.</summary>
        public FootSolve? SolveFor(Animator animator) => animator != null && _legs.TryGetValue(animator, out var legs) ? legs.Solve : (FootSolve?)null;

        /// <summary>For tests and the performance check: how many figures had their feet placed last frame.</summary>
        public int Placed { get; private set; }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void LateUpdate()
        {
            if (Time.time >= _nextScan)
            {
                Scan();
                _nextScan = Time.time + 2f;
            }

            Placed = 0;
            var camera = Camera.main;
            if (camera == null)
            {
                return;
            }

            var focus = LookPoint(camera);
            foreach (var legs in _legs.Values)
            {
                if (legs.Animator == null || !legs.Animator.isActiveAndEnabled || legs.Skin == null || !legs.Skin.isVisible || legs.Animator.speed <= 0f)
                {
                    continue;
                }

                var flat = legs.Animator.transform.position - focus;
                flat.y = 0f;
                if (flat.sqrMagnitude > Range * Range || !Grounded(legs))
                {
                    legs.Solve = FootSolve.None;
                    continue;
                }

                Place(legs);
                Placed++;
            }
        }

        /// <summary>Where the camera's centre meets the ground (the middle of what's seen).</summary>
        public static Vector3 LookPoint(Camera camera)
        {
            var ray = new Ray(camera.transform.position, camera.transform.forward);
            var plane = new Plane(Vector3.up, Vector3.zero);
            return plane.Raycast(ray, out var along) && along < 200f ? ray.GetPoint(along) : camera.transform.position + (camera.transform.forward * 20f);
        }

        private void Scan()
        {
            foreach (var animator in FindObjectsByType<Animator>(FindObjectsSortMode.None))
            {
                if (_legs.ContainsKey(animator) || !animator.isHuman || animator.avatar == null)
                {
                    continue;
                }

                var legs = new Legs
                {
                    Animator = animator,
                    Skin = animator.GetComponentInChildren<SkinnedMeshRenderer>(),
                    Body = Dialogue.ConversationFacing.BodyOf(animator.transform),
                    Hips = animator.GetBoneTransform(HumanBodyBones.Hips),
                    LeftThigh = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg),
                    LeftKnee = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg),
                    LeftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot),
                    RightThigh = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg),
                    RightKnee = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg),
                    RightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot),
                };
                if (legs.Hips != null && legs.LeftThigh != null && legs.LeftKnee != null && legs.LeftFoot != null
                    && legs.RightThigh != null && legs.RightKnee != null && legs.RightFoot != null)
                {
                    _legs[animator] = legs;
                }
            }

            foreach (var gone in _legs.Keys.Where(a => a == null).ToList())
            {
                _legs.Remove(gone);
            }
        }

        /// <summary>Standing or walking on their feet: not seated, abed, kneeling, praying, down or carried by a story.</summary>
        private static bool Grounded(Legs legs)
        {
            var body = legs.Body;
            if (body == null || Vector3.Dot(legs.Animator.transform.up, Vector3.up) < 0.95f || Dialogue.ConversationFacing.KeepsPose(body))
            {
                return false;
            }

            var life = body.GetComponent<NamedLife>();
            if (life != null && (!life.IsShown || (life.Using != null && !life.IsWalking && life.Using.Kind != Crpg.Data.UseKinds.Rail
                && life.Using.Kind != Crpg.Data.UseKinds.Fire && life.Using.Kind != Crpg.Data.UseKinds.Anvil && life.Using.Kind != Crpg.Data.UseKinds.Well
                && life.Using.Kind != Crpg.Data.UseKinds.Workbench)))
            {
                // Seated, abed, kneeling at a grave or the washing stone: the clip's pose is made for that furniture.
                return false;
            }

            var figure = legs.Animator.GetComponentInParent<Art.FigureAnimator>() ?? legs.Animator.GetComponent<Art.FigureAnimator>();
            return figure == null || (!figure.ShowsDown && !figure.StoryDown && figure.Pose == Crpg.Game.Animation.StoryPose.Standing);
        }

        private void Place(Legs legs)
        {
            var root = legs.Animator.transform;
            var leftSole = legs.LeftFoot.position.y - legs.Animator.leftFeetBottomHeight * root.lossyScale.y;
            var rightSole = legs.RightFoot.position.y - legs.Animator.rightFeetBottomHeight * root.lossyScale.y;
            // The level the clip's floor is at: the body's own origin when it stands at its feet, else the planted sole.
            var level = Mathf.Abs(Mathf.Min(leftSole, rightSole) - root.position.y) < 0.25f ? root.position.y : Mathf.Min(leftSole, rightSole);
            var left = Ground(legs.LeftFoot.position, level, out var leftNormal);
            var right = Ground(legs.RightFoot.position, level, out var rightNormal);
            // Each foot keeps the lift the clip gives it in a step: it moves by the ground's offset under it, not to it.
            var target = FootPlacement.Solve(level, left, right, _settings);
            legs.Solve = FootPlacement.Ease(legs.Solve, target, Time.deltaTime);
            legs.LeftNormal = Vector3.Slerp(legs.LeftNormal, leftNormal, 1f - Mathf.Exp(-12f * Time.deltaTime));
            legs.RightNormal = Vector3.Slerp(legs.RightNormal, rightNormal, 1f - Mathf.Exp(-12f * Time.deltaTime));
            if (Mathf.Abs(legs.Solve.Hips) < 0.002f && Mathf.Abs(legs.Solve.Left) < 0.002f && Mathf.Abs(legs.Solve.Right) < 0.002f
                && legs.LeftNormal.y > 0.999f && legs.RightNormal.y > 0.999f)
            {
                return;
            }

            var leftFoot = legs.LeftFoot.rotation;
            var rightFoot = legs.RightFoot.rotation;
            var leftTarget = legs.LeftFoot.position + (Vector3.up * (legs.Solve.Left + legs.Solve.Hips));
            var rightTarget = legs.RightFoot.position + (Vector3.up * (legs.Solve.Right + legs.Solve.Hips));
            legs.Hips.position += Vector3.up * legs.Solve.Hips;
            var bend = -legs.Body.right;
            Bend(legs.LeftThigh, legs.LeftKnee, legs.LeftFoot, leftTarget, bend);
            Bend(legs.RightThigh, legs.RightKnee, legs.RightFoot, rightTarget, bend);
            legs.LeftFoot.rotation = Tilt(legs.LeftNormal) * leftFoot;
            legs.RightFoot.rotation = Tilt(legs.RightNormal) * rightFoot;
        }

        private static Quaternion Tilt(Vector3 normal)
        {
            var tilt = Quaternion.FromToRotation(Vector3.up, normal);
            var angle = Quaternion.Angle(Quaternion.identity, tilt);
            return angle > MaxTilt ? Quaternion.Slerp(Quaternion.identity, tilt, MaxTilt / angle) : tilt;
        }

        /// <summary>The ground under a foot (its height), or null when there's none in reach. People and their colliders don't count.</summary>
        private float? Ground(Vector3 foot, float level, out Vector3 normal)
        {
            normal = Vector3.up;
            var from = new Vector3(foot.x, level + _settings.MaxRaise + 0.1f, foot.z);
            var count = Physics.RaycastNonAlloc(from, Vector3.down, _hits, _settings.MaxRaise + _settings.MaxDrop + 0.3f, ~0, QueryTriggerInteraction.Ignore);
            var best = float.NegativeInfinity;
            for (var i = 0; i < count; i++)
            {
                var hit = _hits[i];
                if (hit.point.y > best && !IsBody(hit.collider))
                {
                    best = hit.point.y;
                    normal = hit.normal;
                }
            }

            return float.IsNegativeInfinity(best) ? (float?)null : best;
        }

        private bool IsBody(Collider collider)
        {
            var id = collider;
            if (!_isBody.TryGetValue(id, out var body))
            {
                body = collider.GetComponentInParent<Animator>() != null || collider.GetComponentInParent<NavMeshAgent>() != null
                    || collider.GetComponentInParent<Movement.PartyMember>() != null || collider.GetComponentInParent<Interactable>() != null && collider is CapsuleCollider;
                _isBody[id] = body;
            }

            return body;
        }

        /// <summary>
        /// A two-bone leg solve: bends the knee so the ankle reaches the target, then swings the thigh to point at it. The
        /// knee bends forward (<paramref name="bendAxis"/>) when the leg is straight.
        /// </summary>
        public static void Bend(Transform thigh, Transform knee, Transform foot, Vector3 target, Vector3 bendAxis)
        {
            var a = thigh.position;
            var b = knee.position;
            var c = foot.position;
            var upper = (b - a).magnitude;
            var lower = (c - b).magnitude;
            if (upper < 0.01f || lower < 0.01f)
            {
                return;
            }

            var reach = Mathf.Clamp((target - a).magnitude, 0.05f, upper + lower - 0.001f);
            var hipAngle = Angle(c - a, b - a);
            var kneeAngle = Angle(a - b, c - b);
            var hipWanted = Mathf.Acos(Mathf.Clamp(((lower * lower) - (upper * upper) - (reach * reach)) / (-2f * upper * reach), -1f, 1f));
            var kneeWanted = Mathf.Acos(Mathf.Clamp(((reach * reach) - (upper * upper) - (lower * lower)) / (-2f * upper * lower), -1f, 1f));
            var axis = Vector3.Cross(c - a, b - a);
            axis = axis.sqrMagnitude < 1e-8f ? bendAxis.normalized : axis.normalized;

            thigh.rotation = Quaternion.AngleAxis((hipWanted - hipAngle) * Mathf.Rad2Deg, axis) * thigh.rotation;
            knee.rotation = Quaternion.AngleAxis((kneeWanted - kneeAngle) * Mathf.Rad2Deg, axis) * knee.rotation;

            // Swing the whole leg from where the ankle was aimed to the target.
            var toAnkle = c - a;
            var toTarget = target - a;
            var swing = Vector3.Cross(toAnkle, toTarget);
            if (swing.sqrMagnitude > 1e-10f)
            {
                thigh.rotation = Quaternion.AngleAxis(Angle(toAnkle, toTarget) * Mathf.Rad2Deg, swing.normalized) * thigh.rotation;
            }
        }

        private static float Angle(Vector3 from, Vector3 to) => Mathf.Acos(Mathf.Clamp(Vector3.Dot(from.normalized, to.normalized), -1f, 1f));
    }
}
