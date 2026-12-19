using UnityEngine;

namespace Crpg.Unity.Characters
{
    /// <summary>
    /// HH-12 generator: the preview's turntable and camera while the appearance step is open. It holds the figure at
    /// the yaw the player turned it to (the creation screen spins it otherwise), and moves the scene camera from the
    /// whole figure (zoom 0) to a head-and-shoulders view (zoom 1). Switching it off puts the camera back where it was.
    /// </summary>
    public sealed class LookStage : MonoBehaviour
    {
        /// <summary>
        /// QA H-4: how far the figure is turned from facing the camera square on when the stage opens. A three-quarter
        /// view shows the nose, jaw and ears at once; the spinning figure could stop in profile before.
        /// </summary>
        public const float ThreeQuarterTurn = 30f;

        /// <summary>The face view looks slightly down, as a person a little taller than the hero would.</summary>
        private const float FacePitch = 6f;

        /// <summary>The most of the free area the head and shoulders may fill (the rest is a margin round them).</summary>
        public const float Fill = 0.9f;

        /// <summary>
        /// QA H-4: how much of the screen's height the head fills in the face view: big enough to read the face, not a
        /// close-up (the first face view was too close). The frame only pulls back from this when the free area is too
        /// small to hold the head and shoulders at this size.
        /// </summary>
        public const float HeadShare = 0.22f;

        private Camera _camera;
        private Vector3 _cameraPosition;
        private Quaternion _cameraRotation;
        private bool _haveCamera;

        /// <summary>Set when the stage opens: the figure is turned to the camera once its model (and its facing) is known.</summary>
        private bool _faceCamera;

        /// <summary>The figure's turn in degrees (world yaw of the figure's root).</summary>
        public float Yaw { get; set; } = 180f;

        /// <summary>0 shows the whole figure, 1 the face.</summary>
        public float Zoom { get; set; }

        /// <summary>
        /// QA H-4: the part of the screen (viewport coordinates, 0 to 1 from the bottom left) the face view frames the
        /// head in: the gap between the creation screen's panels, so the figure never sits under the sliders. The whole
        /// screen until the screen says otherwise.
        /// </summary>
        public Rect ScreenArea { get; set; } = new Rect(0f, 0f, 1f, 1f);

        public static LookStage On(GameObject figure)
        {
            if (figure == null)
            {
                return null;
            }

            var stage = figure.GetComponent<LookStage>();
            if (stage == null)
            {
                stage = figure.AddComponent<LookStage>();
                stage.Yaw = ThreeQuarterYaw(figure.transform, Camera.main);
                stage._faceCamera = true;
            }

            stage.enabled = true;
            return stage;
        }

        public void Turn(float degrees)
        {
            Yaw = Mathf.Repeat(Yaw + degrees, 360f);
            _faceCamera = false;
        }

        /// <summary>
        /// The root yaw that turns a figure's face <see cref="ThreeQuarterTurn"/> degrees off the camera's line of
        /// sight. The model inside the root may be built turned (a generated body is), so its own facing is allowed for.
        /// </summary>
        public static float ThreeQuarterYaw(Transform figure, Camera camera)
        {
            var toCamera = camera != null ? -camera.transform.forward : Vector3.back;
            toCamera.y = 0f;
            var towardCamera = toCamera.sqrMagnitude > 1e-6f ? Mathf.Atan2(toCamera.x, toCamera.z) * Mathf.Rad2Deg : 180f;
            var animator = figure != null ? figure.GetComponentInChildren<Animator>() : null;
            var modelTurn = animator != null ? Mathf.DeltaAngle(figure.eulerAngles.y, animator.transform.eulerAngles.y) : 0f;
            return Mathf.Repeat(towardCamera - modelTurn + ThreeQuarterTurn, 360f);
        }

        private void OnEnable()
        {
            _camera = Camera.main;
            if (_camera != null)
            {
                _cameraPosition = _camera.transform.position;
                _cameraRotation = _camera.transform.rotation;
                _haveCamera = true;
            }
        }

        private void OnDisable()
        {
            if (_haveCamera && _camera != null)
            {
                _camera.transform.SetPositionAndRotation(_cameraPosition, _cameraRotation);
            }

            _haveCamera = false;
        }

        private void LateUpdate()
        {
            if (_faceCamera && GetComponentInChildren<Animator>() != null)
            {
                // The generated body is built after the stage opens; turn again now its own facing is known.
                Yaw = ThreeQuarterYaw(transform, _camera != null ? _camera : Camera.main);
                _faceCamera = false;
            }

            transform.rotation = Quaternion.Euler(0f, Yaw, 0f);
            if (!_haveCamera || _camera == null)
            {
                return;
            }

            var t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Zoom));
            if (t <= 0f)
            {
                _camera.transform.SetPositionAndRotation(_cameraPosition, _cameraRotation);
                return;
            }

            var frame = HeadAndShoulders();
            var rotation = Quaternion.Euler(FacePitch, _cameraRotation.eulerAngles.y, 0f);
            var close = FramePosition(rotation, frame.center, frame.size.y, frame.size.x, Head().size.y, _camera.fieldOfView, _camera.aspect, ScreenArea);
            _camera.transform.SetPositionAndRotation(Vector3.Lerp(_cameraPosition, close, t), Quaternion.Slerp(_cameraRotation, rotation, t));
        }

        /// <summary>
        /// Where a camera turned to <paramref name="rotation"/> stands so that the head (<paramref name="headHeight"/> tall)
        /// fills <see cref="HeadShare"/> of the screen's height, with the head-and-shoulders box (<paramref name="width"/>
        /// by <paramref name="height"/>, round <paramref name="aim"/>) in the middle of <paramref name="area"/> (viewport
        /// coordinates). If the box wouldn't fit in <see cref="Fill"/> of the area at that size, the camera stands back
        /// until it does. Pure maths, so a test can check it without a scene.
        /// </summary>
        public static Vector3 FramePosition(Quaternion rotation, Vector3 aim, float height, float width, float headHeight, float fieldOfView, float aspect, Rect area)
        {
            var tanV = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
            var tanH = tanV * Mathf.Max(0.01f, aspect);
            var areaWidth = Mathf.Clamp(area.width, 0.05f, 1f);
            var areaHeight = Mathf.Clamp(area.height, 0.05f, 1f);
            var readable = headHeight / (2f * tanV * HeadShare);
            var fitsHeight = height / (2f * tanV * areaHeight * Fill);
            var fitsWidth = width / (2f * tanH * areaWidth * Fill);
            var distance = Mathf.Max(readable, Mathf.Max(fitsHeight, fitsWidth));
            var x = ((2f * area.center.x) - 1f) * distance * tanH;
            var y = ((2f * area.center.y) - 1f) * distance * tanV;
            return aim - (rotation * new Vector3(x, y, distance));
        }

        /// <summary>
        /// QA H-4: the head and shoulders as a box (centre and width/height, metres), sized by the figure's own height so
        /// a halfling and an orc are framed alike: from a little above the crown to the upper chest, and the width of
        /// the shoulders turned three-quarters (the first version made it as wide as tall, which pulled the camera
        /// back in the narrow gap between the panels).
        /// </summary>
        public Bounds HeadAndShoulders()
        {
            var (headAt, scale) = Measure();
            var top = headAt.y + (0.3f * scale);
            var span = 0.72f * scale;
            return new Bounds(new Vector3(headAt.x, top - (span * 0.5f), headAt.z), new Vector3(0.5f * scale, span, 0.5f * scale));
        }

        /// <summary>A box round the head itself, from the jaw to the crown (for checks that the face view shows all of it).</summary>
        public Bounds Head()
        {
            var (headAt, scale) = Measure();
            return new Bounds(headAt + (Vector3.up * 0.1f * scale), new Vector3(0.22f, 0.3f, 0.22f) * scale);
        }

        /// <summary>The head bone (the base of the skull) and the figure's size against a grown human's.</summary>
        private (Vector3 headAt, float scale) Measure()
        {
            var feet = transform.position.y;
            var head = HeadBone();
            if (head != null)
            {
                // A grown human's head bone stands about 1.6 m up.
                return (head.position, Mathf.Max(0.3f, (head.position.y - feet) / 1.6f));
            }

            var bounds = RendererBounds();
            var tall = bounds.HasValue ? bounds.Value.max.y - feet : 1.8f;
            return (new Vector3(transform.position.x, feet + (tall * 0.87f), transform.position.z), Mathf.Max(0.3f, tall / 1.8f));
        }

        private Transform HeadBone()
        {
            var animator = GetComponentInChildren<Animator>();
            return animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
        }

        private Bounds? RendererBounds()
        {
            Bounds? bounds = null;
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled)
                {
                    continue;
                }

                if (bounds.HasValue)
                {
                    var b = bounds.Value;
                    b.Encapsulate(r.bounds);
                    bounds = b;
                }
                else
                {
                    bounds = r.bounds;
                }
            }

            return bounds;
        }
    }
}
