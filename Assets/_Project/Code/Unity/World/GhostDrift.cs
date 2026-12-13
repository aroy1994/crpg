using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// U-4: a rigid drift for the Vigil's ghosts and the ward-wraiths: a slow rise and fall and a slight sway. It moves
    /// the model only (a child of the creature), so the rules' position never changes.
    /// </summary>
    public sealed class GhostDrift : MonoBehaviour
    {
        [SerializeField, Tooltip("Meters up and down.")] private float rise = 0.08f;
        [SerializeField, Tooltip("Seconds for one rise and fall.")] private float period = 3.2f;
        [SerializeField, Tooltip("Degrees of sway either way.")] private float sway = 2.5f;

        private Vector3 _home;
        private Quaternion _homeRotation;
        private float _phase;

        private void Awake()
        {
            _home = transform.localPosition;
            _homeRotation = transform.localRotation;
            _phase = Mathf.Abs(transform.position.x * 0.37f + transform.position.z * 0.61f) % 6.2832f;
        }

        private void Update()
        {
            var t = Time.time * 6.2832f / Mathf.Max(0.1f, period) + _phase;
            transform.localPosition = _home + new Vector3(0f, (Mathf.Sin(t) * 0.5f + 0.5f) * rise, 0f);
            transform.localRotation = _homeRotation * Quaternion.Euler(Mathf.Sin(t * 0.5f) * sway, 0f, Mathf.Cos(t * 0.7f) * sway);
        }
    }
}
