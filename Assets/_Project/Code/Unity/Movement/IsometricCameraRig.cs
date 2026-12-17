using Crpg.Unity.Settings;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Crpg.Unity.Movement
{
    /// <summary>
    /// Fixed-angle isometric camera: the rig sits on the ground and the camera looks down at it from
    /// <see cref="pitch"/> degrees, always from the same <see cref="yaw"/> (no rotation, as decided for the game).
    /// Pans with WASD/arrows, the screen edge and middle-mouse drag; zooms with the scroll wheel; F follows the
    /// selected character.
    /// </summary>
    public sealed class IsometricCameraRig : MonoBehaviour
    {
        [Header("View")]
        [SerializeField, Tooltip("The camera this rig moves (a child of the rig).")]
        private Camera viewCamera;

        [SerializeField, Range(20f, 89f), Tooltip("Degrees down from horizontal.")]
        private float pitch = 50f;

        [SerializeField, Tooltip("Fixed compass direction the camera looks along. Never changes in play.")]
        private float yaw = 45f;

        [Header("Zoom")]
        [SerializeField, Tooltip("Distance from the camera to the point it looks at.")]
        private float distance = 20f;

        [SerializeField] private float minDistance = 8f;
        [SerializeField] private float maxDistance = 40f;

        [SerializeField, Tooltip("Distance change per scroll-wheel notch.")]
        private float zoomStep = 2f;

        [Header("Pan")]
        [SerializeField, Tooltip("Pan speed in units per second at the default distance of 20; scales with zoom.")]
        private float panSpeed = 14f;

        [SerializeField] private bool edgePanEnabled = true;

        [SerializeField, Tooltip("How close to the screen edge (in pixels) the mouse must be to pan.")]
        private float edgePanMargin = 12f;

        [SerializeField, Tooltip("How far the view moves per pixel of middle-mouse drag, at the default distance.")]
        private float dragUnitsPerPixel = 0.04f;

        [SerializeField, Tooltip("The rig stays inside this area (X and Z, world units).")]
        private Rect panBounds = new Rect(-20f, -20f, 40f, 40f);

        [Header("Follow")]
        // B-8: the follow key is now the rebindable "Camera Follow" action (GameInput); the field stays so scenes that
        // saved it still load cleanly.
#pragma warning disable CS0414
        [SerializeField, Tooltip("Unused since B-8: Options > Controls > Camera Follow sets this key.")]
        private Key followKey = Key.F;
#pragma warning restore CS0414

        [SerializeField] private bool following;

        private Transform _followTarget;

        public bool IsFollowing => following;

        /// <summary>The fixed compass direction the camera looks along (degrees; 0 is north, +Z).</summary>
        public float Yaw => yaw;

        /// <summary>Set by the party controller: the character to follow when following is on.</summary>
        public void SetFollowTarget(Transform target) => _followTarget = target;

        /// <summary>Distance from the camera to the point it looks at (the zoom); saves keep it.</summary>
        public float Distance
        {
            get => distance;
            set
            {
                distance = Mathf.Clamp(value, minDistance, maxDistance);
                ApplyView();
            }
        }

        /// <summary>Moves the view to look at a point, e.g. the leader at the start.</summary>
        /// <summary>U-5: how hard a shake is at strength 1 (meters of camera movement); tune here.</summary>
        [SerializeField, Tooltip("Meters the camera moves at shake strength 1.")]
        private float shakeAmplitude = 0.18f;

        private float _shakeUntil;
        private float _shakeDuration;
        private float _shakeStrength;

        /// <summary>U-5: a short shake (a critical hit). Does nothing when the player has turned camera shake off.</summary>
        public void Shake(float strength = 1f, float duration = 0.25f)
        {
            if (!Crpg.Game.Settings.GameplayOptions.CameraShake)
            {
                return;
            }

            _shakeStrength = Mathf.Max(_shakeStrength * ShakeLeft(), strength);
            _shakeDuration = duration;
            _shakeUntil = Time.unscaledTime + duration;
        }

        public bool IsShaking => Time.unscaledTime < _shakeUntil;

        private float ShakeLeft() => _shakeDuration <= 0f ? 0f : Mathf.Clamp01((_shakeUntil - Time.unscaledTime) / _shakeDuration);

        public void LookAt(Vector3 point)
        {
            transform.position = ClampToBounds(new Vector3(point.x, 0f, point.z));
            ApplyView();
        }

        private void Reset()
        {
            viewCamera = GetComponentInChildren<Camera>();
        }

        /// <summary>P-4 fix 22: the zoom range every scene gets (closer and further than the old 8 to 40).</summary>
        /// <remarks>Z-4 (R5-26): wider again, 4 to 70: close enough to see a face, far enough to see a whole street.</remarks>
        public const float WideMinDistance = 4f;

        public const float WideMaxDistance = 70f;

        private void Awake()
        {
            // P-4 fix 22: follow is on when a scene starts (panning turns it off; the Camera Follow key turns it back on).
            following = true;
            minDistance = Mathf.Min(minDistance, WideMinDistance);
            maxDistance = Mathf.Max(maxDistance, WideMaxDistance);
        }

        /// <summary>
        /// P-4 fix 22: while a conversation, a menu or a typing box is up, or the pointer is over a panel, the view holds
        /// still: no edge panning from a pointer resting on a panel near the screen edge, no keys moving it behind a menu.
        /// </summary>
        private static bool Held(Vector2 pointer) =>
            Crpg.Unity.Dialogue.DialogueController.IsAnyOpen || Interface.UiPointer.IsMenuOpen() || Interface.UiPointer.IsTyping() || Interface.UiPointer.IsOver(pointer);

        private void LateUpdate()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;

            if (keyboard != null && Crpg.Unity.Settings.GameInput.Pressed(Crpg.Unity.Settings.GameInput.CameraFollow))
            {
                following = !following;
            }

            var held = Held(mouse != null ? mouse.position.ReadValue() : Vector2.zero);
            if (!held)
            {
                Zoom(mouse);
            }

            var panned = !held && Pan(keyboard, mouse);
            if (panned)
            {
                following = false;
            }
            else if (following && _followTarget != null)
            {
                var target = _followTarget.position;
                transform.position = Vector3.Lerp(transform.position, new Vector3(target.x, 0f, target.z), 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
            }

            transform.position = ClampToBounds(transform.position);
            ApplyView();
        }

        private void Zoom(Mouse mouse)
        {
            if (mouse == null)
            {
                return;
            }

            var scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                distance = Mathf.Clamp(distance - (Mathf.Sign(scroll) * zoomStep), minDistance, maxDistance);
            }
        }

        /// <summary>Returns true if the player panned this frame (which stops following).</summary>
        private bool Pan(Keyboard keyboard, Mouse mouse)
        {
            var input = Vector2.zero;
            if (keyboard != null)
            {
                if (GameInput.Held(GameInput.PanUp)) input.y += 1f;
                if (GameInput.Held(GameInput.PanDown)) input.y -= 1f;
                if (GameInput.Held(GameInput.PanRight)) input.x += 1f;
                if (GameInput.Held(GameInput.PanLeft)) input.x -= 1f;
            }

            var dragging = false;
            if (mouse != null)
            {
                var position = mouse.position.ReadValue();
                if (mouse.middleButton.isPressed)
                {
                    dragging = true;
                    var delta = mouse.delta.ReadValue();
                    Move(-delta * dragUnitsPerPixel * ZoomScale);
                }
                else if (edgePanEnabled && Application.isFocused && IsInsideScreen(position))
                {
                    if (position.x <= edgePanMargin) input.x -= 1f;
                    if (position.x >= Screen.width - edgePanMargin) input.x += 1f;
                    if (position.y <= edgePanMargin) input.y -= 1f;
                    if (position.y >= Screen.height - edgePanMargin) input.y += 1f;
                }
            }

            if (input != Vector2.zero)
            {
                Move(Vector2.ClampMagnitude(input, 1f) * panSpeed * ZoomScale * Time.unscaledDeltaTime);
                return true;
            }

            return dragging;
        }

        private float ZoomScale => distance / 20f;

        /// <summary>Moves along the ground relative to the view: x is screen-right, y is screen-up.</summary>
        private void Move(Vector2 screenAligned)
        {
            var flatRotation = Quaternion.Euler(0f, yaw, 0f);
            var right = flatRotation * Vector3.right;
            var forward = flatRotation * Vector3.forward;
            transform.position += (right * screenAligned.x) + (forward * screenAligned.y);
        }

        private void ApplyView()
        {
            if (viewCamera == null)
            {
                return;
            }

            var rotation = Quaternion.Euler(pitch, yaw, 0f);
            var shake = Vector3.zero;
            var left = ShakeLeft();
            if (left > 0f)
            {
                // Fading noise in the camera's own plane, so the view jolts without tilting.
                var t = Time.unscaledTime * 38f;
                var amount = shakeAmplitude * _shakeStrength * left * left;
                shake = (rotation * Vector3.right * (Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f + rotation * Vector3.up * (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f) * amount;
            }

            viewCamera.transform.SetPositionAndRotation(transform.position - (rotation * Vector3.forward * distance) + shake, rotation);
        }

        private Vector3 ClampToBounds(Vector3 position)
        {
            // DD-10: in an enterable home (a room built off to one side of the town) the camera keeps to that room.
            var home = Crpg.Unity.World.HomeInterior.At(position);
            if (home != null)
            {
                var room = home.Room;
                return new Vector3(Mathf.Clamp(position.x, room.min.x - 1f, room.max.x + 1f), 0f, Mathf.Clamp(position.z, room.min.z - 1f, room.max.z + 1f));
            }

            return new Vector3(
                Mathf.Clamp(position.x, panBounds.xMin, panBounds.xMax),
                0f,
                Mathf.Clamp(position.z, panBounds.yMin, panBounds.yMax));
        }

        private static bool IsInsideScreen(Vector2 position)
        {
            return position.x >= 0f && position.y >= 0f && position.x <= Screen.width && position.y <= Screen.height;
        }

        private void OnValidate()
        {
            minDistance = Mathf.Max(1f, minDistance);
            maxDistance = Mathf.Max(minDistance, maxDistance);
            distance = Mathf.Clamp(distance, minDistance, maxDistance);
            ApplyView();
        }
    }
}
