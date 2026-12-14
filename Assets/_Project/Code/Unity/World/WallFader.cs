using System.Collections.Generic;
using Crpg.Unity.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Crpg.Unity.World
{
    /// <summary>
    /// T-1: Owlcat-style wall fading. Each frame, every <see cref="Fadeable"/> whose box stands between the camera and a
    /// party member (or the ground under the cursor) fades to a see-through dither; the rest fade back. Sits on the
    /// camera. Distances are world units.
    /// </summary>
    public sealed class WallFader : MonoBehaviour
    {
        [SerializeField, Range(0f, 0.95f), Tooltip("How see-through a fading wall gets (1 would be invisible).")]
        private float fadedAmount = 0.75f;

        [SerializeField, Tooltip("Fade change per second (1 = a full fade in one second).")]
        private float fadeSpeed = 4f;

        [SerializeField, Tooltip("Only walls within this distance of the one they hide are faded, so far ridges stay solid.")]
        private float maxDistanceFromTarget = 18f;

        [SerializeField, Tooltip("How wide a gap to open around each target, so a whole stretch of wall fades, not a pinhole.")]
        private float revealRadius = 1.6f;

        [SerializeField, Tooltip("Also fade what hides the ground under the mouse cursor.")]
        private bool includeCursor = true;

        [SerializeField, Tooltip("Height above a party member's feet to look at (the chest).")]
        private float targetHeight = 1.1f;

        private readonly List<Vector3> _targets = new List<Vector3>();
        private Camera _camera;
        private PartyController _party;
        private float _nextOutline;

        public float FadedAmount
        {
            get => fadedAmount;
            set => fadedAmount = Mathf.Clamp(value, 0f, 0.95f);
        }

        public float FadeSpeed
        {
            get => fadeSpeed;
            set => fadeSpeed = Mathf.Max(0.01f, value);
        }

        /// <summary>
        /// Does the box stand between the eye and the target: does the segment from eye to target pass through it
        /// before reaching the target, with the box near enough to the target to matter?
        /// </summary>
        public static bool Occludes(Bounds box, Vector3 eye, Vector3 target, float maxDistanceFromTarget, float revealRadius = 0f)
        {
            if (box.Contains(target))
            {
                // The party is inside it (a doorway, a roofed room): fade it so they can be seen.
                return true;
            }

            // Only what stands on the camera side of the target; a wall right behind the party stays solid.
            var flatToEye = eye - target;
            flatToEye.y = 0f;
            var flatToBox = box.center - target;
            flatToBox.y = 0f;
            if (Vector3.Dot(flatToBox, flatToEye) <= 0f)
            {
                return false;
            }

            box.Expand(revealRadius * 2f);
            var toTarget = target - eye;
            var length = toTarget.magnitude;
            if (length < 0.001f || !box.IntersectRay(new Ray(eye, toTarget / length), out var hit))
            {
                return false;
            }

            return hit < length && (length - hit) <= maxDistanceFromTarget;
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>() ?? GetComponentInChildren<Camera>();
        }

        private void LateUpdate()
        {
            if (_camera == null)
            {
                return;
            }

            CollectTargets();
            OutlineFigures();
            var eye = _camera.transform.position;
            var step = fadeSpeed * Time.unscaledDeltaTime;
            var fadeables = Fadeable.All;
            for (var i = 0; i < fadeables.Count; i++)
            {
                var fadeable = fadeables[i];
                var hides = false;
                for (var t = 0; t < _targets.Count && !hides; t++)
                {
                    hides = Occludes(fadeable.Bounds, eye, _targets[t], maxDistanceFromTarget, revealRadius);
                }

                fadeable.TargetFade = hides ? fadedAmount : 0f;
                fadeable.StepTowardsTarget(step);
            }
        }

        /// <summary>P-2 fix 7: party members and creatures get their behind-a-prop outline (checked once a second, so new or swapped models get it too).</summary>
        private Combat.CombatController _combat;

        private void OutlineFigures()
        {
            if (Time.unscaledTime < _nextOutline)
            {
                return;
            }

            _nextOutline = Time.unscaledTime + 1f;
            // Z-1 (D2): enemies get the outline only once the party has seen them; in darkness those also get a ring.
            var exploration = Exploration.ExplorationController.Instance;
            var dark = exploration != null && exploration.PlaceLight == Crpg.Game.Exploration.LightLevel.Darkness;
            if (_combat == null)
            {
                _combat = FindAnyObjectByType<Combat.CombatController>();
            }

            var fighting = _combat != null && _combat.InCombat;
            foreach (var view in FindObjectsByType<Combat.CombatantView>(FindObjectsSortMode.None))
            {
                var enemy = view.Side == Crpg.Game.Combat.CombatSide.Enemies;
                if (enemy)
                {
                    var seen = SeenEnemies.Look(view, _party != null ? _party.Members : null, dark, fighting);
                    SeenEnemies.ShowRing(view, dark);
                    if (!seen)
                    {
                        continue;
                    }
                }

                BehindSilhouette.Apply(view.gameObject, enemy);
            }

            if (_party != null)
            {
                foreach (var member in _party.Members)
                {
                    if (member != null)
                    {
                        BehindSilhouette.Apply(member.gameObject, false);
                    }
                }
            }
        }

        private void CollectTargets()
        {
            _targets.Clear();
            if (_party == null)
            {
                _party = FindAnyObjectByType<PartyController>();
            }

            if (_party != null)
            {
                foreach (var member in _party.Members)
                {
                    if (member != null && member.isActiveAndEnabled)
                    {
                        _targets.Add(member.transform.position + (Vector3.up * targetHeight));
                    }
                }
            }

            if (includeCursor && Mouse.current != null)
            {
                var ray = _camera.ScreenPointToRay(Mouse.current.position.ReadValue());
                if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out var distance))
                {
                    _targets.Add(ray.GetPoint(distance) + (Vector3.up * targetHeight));
                }
            }
        }
    }
}
