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

        [SerializeField, Tooltip("QB-3: the ground the view may show (X and Z). The rig keeps the whole picture inside it at every zoom, so the scenery past the walkable edge never runs out on screen. Zero size: no limit.")]
        private Rect viewLimits;

        [Header("Follow")]
        // B-8: the follow key is now the rebindable "Camera Follow" action (GameInput); the field stays so scenes that
        // saved it still load cleanly.
#pragma warning disable CS0414
        [SerializeField, Tooltip("Unused since B-8: Options > Controls > Camera Follow sets this key.")]
        private Key followKey = Key.F;
#pragma warning restore CS0414

        [SerializeField] private bool following;

        private Transform _followTarget;

        /// <summary>Following the selected character. QB-0: the scripted walk turns it back on (a camera spot turns it off).</summary>
        public bool IsFollowing
        {
            get => following;
            set => following = value;
        }

        /// <summary>
        /// QB-0: while true (the quality-bar captures and the scripted walk) the keys, the mouse and the screen edges don't
        /// move or zoom the view, so a pointer resting at a window edge in a batch run can't pan it away.
        /// </summary>
        public static bool InputLocked { get; set; }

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

        /// <summary>
        /// QB-0: puts the view on a fixed camera spot: follow off, the zoom (distance) set, the rig on the point. The angle
        /// never changes, as in play.
        /// </summary>
        public void JumpTo(Vector3 point, float zoom)
        {
            following = false;
            distance = Mathf.Clamp(zoom, minDistance, maxDistance);
            LookAt(point);
        }

        private void Reset()
        {
            viewCamera = GetComponentInChildren<Camera>();
        }

        /// <summary>P-4 fix 22: the zoom range every scene gets (closer and further than the old 8 to 40).</summary>
        /// <remarks>Z-4 (R5-26): wider again, 4 to 70: close enough to see a face, far enough to see a whole street.</remarks>
        public const float WideMinDistance = 4f;

        public const float WideMaxDistance = 70f;

        // ---- FF-8: conversation framing ----

        /// <summary>In a conversation the view comes this much closer (a share of the player's zoom)...</summary>
        public const float ConversationZoom = 0.72f;

        /// <summary>...but never closer than this, and never further out than the player had it.</summary>
        public const float ConversationMinDistance = 7f;

        /// <summary>How far toward the speaker the view slides from the leader (0: the leader, 1: the speaker).</summary>
        public const float ConversationLean = 0.55f;

        /// <summary>A speaker further than this from the party (meters) isn't leaned to (a voice from elsewhere).</summary>
        public const float ConversationReach = 12f;

        /// <summary>Seconds to ease in or out.</summary>
        public const float ConversationEaseSeconds = 0.6f;

        /// <summary>FF-8: who is speaking now (the dialogue panel sets it per line; null when no figure speaks).</summary>
        public static Transform ConversationFocus { get; set; }

        private float _frameBlend;
        private bool _middleDragOnUi;
        private Vector3 _framePoint;
        private float _shotSwing;
        private float _frameHeight;

        /// <summary>QB-7: the conversation shot's numbers (swing, tilt, push-in, face height).</summary>
        public static readonly Crpg.Game.Animation.DialogueFramingSettings ShotSettings = Crpg.Game.Animation.DialogueFramingSettings.Default;

        /// <summary>FF-8: how far into conversation framing the view is (0 to 1).</summary>
        public float FrameBlend => _frameBlend;

        /// <summary>QB-7: how far the view has swung round toward a three-quarter view of the speaker now (degrees).</summary>
        public float ShotSwing => _shotSwing;

        /// <summary>The distance the camera actually stands at now (the zoom, eased in for a conversation).</summary>
        public float ViewDistance => Shot().Distance;

        /// <summary>
        /// QB-7: the view now: the player's own (fixed angle, their zoom) blended toward the conversation shot. At blend 0
        /// it is exactly the player's, so a conversation hands the view back as it found it.
        /// </summary>
        private Crpg.Game.Animation.CameraShot Shot()
        {
            var player = new Crpg.Game.Animation.CameraShot(yaw, pitch, distance, 0f);
            if (_frameBlend <= 0f)
            {
                return player;
            }

            var talk = Crpg.Game.Animation.DialogueFraming.Shot(yaw, pitch, distance, null, ShotSettings);
            talk = new Crpg.Game.Animation.CameraShot(yaw + _shotSwing, talk.Pitch, talk.Distance, talk.LookHeight);
            return Crpg.Game.Animation.DialogueFraming.Blend(player, talk, _frameBlend);
        }

        private static float Smooth(float t) => t * t * (3f - (2f * t));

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

            if (!InputLocked && keyboard != null && Crpg.Unity.Settings.GameInput.Pressed(Crpg.Unity.Settings.GameInput.CameraFollow))
            {
                following = !following;
            }

            var held = InputLocked || Held(mouse != null ? mouse.position.ReadValue() : Vector2.zero);

            // Playtest #10: a middle-button drag belongs to whatever was under the pointer when it went down, so one
            // that starts on a panel or in a conversation doesn't pan the view once it slides out over the world.
            if (mouse == null || !mouse.middleButton.isPressed)
            {
                _middleDragOnUi = false;
            }
            else if (mouse.middleButton.wasPressedThisFrame)
            {
                _middleDragOnUi = held;
            }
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
            Frame();
            ApplyView();
        }

        /// <summary>
        /// FF-8: in a conversation the view eases in a little and slides toward whoever speaks, and eases back after. The
        /// rig's own position and zoom are untouched, so nothing is lost.
        /// QB-7: it also swings a little round (at most <see cref="Crpg.Game.Animation.DialogueFramingSettings.MaxSwing"/>)
        /// toward a three-quarter view of the speaker's face, tips up and looks at faces, not feet; the swing follows each
        /// new speaker smoothly and the angle returns exactly to the player's fixed one when the talk ends.
        /// </summary>
        private void Frame()
        {
            var talking = Crpg.Unity.Dialogue.DialogueController.IsAnyOpen;
            if (talking)
            {
                var from = _followTarget != null ? _followTarget.position : transform.position;
                // Narration (nobody seen speaking) keeps to whoever the hero is talking with.
                var focus = ConversationFocus != null ? ConversationFocus : Crpg.Unity.Dialogue.ConversationFacing.Partner;
                var near = focus != null && Vector3.Distance(from, focus.position) <= ConversationReach;
                var to = near ? Vector3.Lerp(from, focus.position, ConversationLean) : from;
                var aim = new Vector3(to.x, 0f, to.z);
                var ease = 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime);
                _framePoint = _frameBlend <= 0f ? aim : Vector3.Lerp(_framePoint, aim, ease);
                // The faces stand on the ground there (a slope, the mine floor), not on the rig's level plane.
                var ground = UnityEngine.AI.NavMesh.SamplePosition(new Vector3(to.x, from.y, to.z), out var hit, 2.5f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position.y : 0f;
                _frameHeight = _frameBlend <= 0f ? ground : Mathf.Lerp(_frameHeight, ground, ease);
                if (near)
                {
                    var swing = Crpg.Game.Animation.DialogueFraming.Swing(yaw, FacingOf(focus), ShotSettings);
                    _shotSwing = _frameBlend <= 0f ? swing : Mathf.Lerp(_shotSwing, swing, ease * 0.6f);
                }
            }

            _frameBlend = Mathf.MoveTowards(_frameBlend, talking ? 1f : 0f, Time.unscaledDeltaTime / ConversationEaseSeconds);
            if (_frameBlend <= 0f)
            {
                _shotSwing = 0f;
            }
        }

        /// <summary>The way a speaker faces (degrees), or null when they're lying or have no clear facing.</summary>
        private static float? FacingOf(Transform speaker)
        {
            var body = Crpg.Unity.Dialogue.ConversationFacing.BodyOf(speaker);
            if (body == null || Vector3.Dot(body.up, Vector3.up) < 0.9f)
            {
                return null;
            }

            var forward = body.forward;
            forward.y = 0f;
            return forward.sqrMagnitude < 0.01f ? (float?)null : Quaternion.LookRotation(forward).eulerAngles.y;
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
                    if (!_middleDragOnUi)
                    {
                        dragging = true;
                        Move(-mouse.delta.ReadValue() * dragUnitsPerPixel * ZoomScale);
                    }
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

            var shot = Shot();
            var rotation = Quaternion.Euler(shot.Pitch, shot.Yaw, 0f);
            var shake = Vector3.zero;
            var left = ShakeLeft();
            if (left > 0f)
            {
                // Fading noise in the camera's own plane, so the view jolts without tilting.
                var t = Time.unscaledTime * 38f;
                var amount = shakeAmplitude * _shakeStrength * left * left;
                shake = (rotation * Vector3.right * (Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f + rotation * Vector3.up * (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f) * amount;
            }

            var look = _frameBlend > 0f
                ? Vector3.Lerp(transform.position, ClampToBounds(_framePoint), Smooth(_frameBlend)) + (Vector3.up * (shot.LookHeight + (_frameHeight * Smooth(_frameBlend))))
                : transform.position;
            viewCamera.transform.SetPositionAndRotation(look - (rotation * Vector3.forward * shot.Distance) + shake, rotation);
            Crpg.Unity.Dialogue.DialogueDepthOfField.Follow(viewCamera, _frameBlend, look, shot.Distance);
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

            var kept = new Vector3(
                Mathf.Clamp(position.x, panBounds.xMin, panBounds.xMax),
                0f,
                Mathf.Clamp(position.z, panBounds.yMin, panBounds.yMax));
            return KeepViewInside(kept);
        }

        /// <summary>QB-3: the view limits for this scene (set by the scene builder); zero size turns them off.</summary>
        public Rect ViewLimits
        {
            get => viewLimits;
            set => viewLimits = value;
        }

        /// <summary>
        /// QB-3: moves the point looked at just enough that the whole picture (its corners on the ground, at this zoom)
        /// stays inside <see cref="viewLimits"/>: zoomed out at the edge of the map the view stops short of the end of
        /// the backdrop instead of showing past it.
        /// </summary>
        private Vector3 KeepViewInside(Vector3 position)
        {
            if (viewLimits.width <= 0f || viewLimits.height <= 0f || viewCamera == null)
            {
                return position;
            }

            var footprint = Crpg.Game.World.ViewFootprint.Of(pitch, yaw, distance, viewCamera.fieldOfView, viewCamera.aspect, viewCamera.farClipPlane);
            var (x, z) = footprint.Keep(position.x, position.z, viewLimits.xMin, viewLimits.xMax, viewLimits.yMin, viewLimits.yMax);
            return new Vector3(x, 0f, z);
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
