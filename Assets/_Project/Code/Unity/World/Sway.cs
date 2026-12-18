using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// V-1: something moving in the wind: a hanging sign swinging, washing on a line, a banner. A slow, uneven rock
    /// about one local axis (two sine waves, so it never looks mechanical). Decoration only.
    /// </summary>
    public sealed class Sway : MonoBehaviour
    {
        [SerializeField] private Vector3 axis = Vector3.right;
        [SerializeField, Tooltip("Degrees either way.")] private float degrees = 6f;
        [SerializeField, Tooltip("Swings per second.")] private float speed = 0.35f;

        private Quaternion _rest;
        private float _phase;

        public Vector3 Axis { get => axis; set => axis = value; }

        public float Degrees { get => degrees; set => degrees = value; }

        public float Speed { get => speed; set => speed = value; }

        private void Awake()
        {
            _rest = transform.localRotation;
            _phase = (transform.position.x * 1.7f) + (transform.position.z * 0.9f);
        }

        private void Update()
        {
            var t = (Time.time * speed * Mathf.PI * 2f) + _phase;
            // FF-1: signs, banners, cloth and laundry swing as hard as the wind blows.
            var angle = degrees * NatureDirector.SwayScale * ((0.7f * Mathf.Sin(t)) + (0.3f * Mathf.Sin((t * 2.3f) + 1.1f)));
            transform.localRotation = _rest * Quaternion.AngleAxis(angle, axis);
        }
    }
}
