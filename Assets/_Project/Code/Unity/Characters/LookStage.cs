using UnityEngine;

namespace Crpg.Unity.Characters
{
    /// <summary>
    /// HH-12 generator: the preview's turntable and camera while the appearance step is open. It holds the figure at
    /// the yaw the player turned it to (the creation screen spins it otherwise), and moves the scene camera from the
    /// whole figure (zoom 0) to a close-up on the face (zoom 1). Switching it off puts the camera back where it was.
    /// </summary>
    public sealed class LookStage : MonoBehaviour
    {
        private const float FaceDistance = 0.85f;

        private Camera _camera;
        private Vector3 _cameraPosition;
        private Quaternion _cameraRotation;
        private bool _haveCamera;

        /// <summary>The figure's turn in degrees (0 faces the camera's side the figure was built facing).</summary>
        public float Yaw { get; set; } = 180f;

        /// <summary>0 shows the whole figure, 1 the face.</summary>
        public float Zoom { get; set; }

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
                stage.Yaw = figure.transform.eulerAngles.y;
            }

            stage.enabled = true;
            return stage;
        }

        public void Turn(float degrees) => Yaw = Mathf.Repeat(Yaw + degrees, 360f);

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
            transform.rotation = Quaternion.Euler(0f, Yaw, 0f);
            if (!_haveCamera || _camera == null)
            {
                return;
            }

            var zoom = Mathf.Clamp01(Zoom);
            var face = FacePoint();
            var close = face - (_cameraRotation * Vector3.forward * FaceDistance);
            var lookAtFace = Quaternion.LookRotation(face - close, Vector3.up);
            var t = Mathf.SmoothStep(0f, 1f, zoom);
            _camera.transform.SetPositionAndRotation(Vector3.Lerp(_cameraPosition, close, t), Quaternion.Slerp(_cameraRotation, lookAtFace, t));
        }

        /// <summary>The head of a humanoid figure under this one, else a point at head height.</summary>
        private Vector3 FacePoint()
        {
            var animator = GetComponentInChildren<Animator>();
            var head = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            if (head != null)
            {
                return head.position + (Vector3.up * 0.05f);
            }

            var renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                var bounds = renderers[0].bounds;
                foreach (var r in renderers)
                {
                    if (r.enabled)
                    {
                        bounds.Encapsulate(r.bounds);
                    }
                }

                return new Vector3(bounds.center.x, bounds.max.y - (bounds.size.y * 0.07f), bounds.center.z);
            }

            return transform.position + (Vector3.up * 1.6f);
        }
    }
}
