using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>T-2: turns something steadily about one of its own axes (the mill wheel, a winch drum).</summary>
    public sealed class SlowSpin : MonoBehaviour
    {
        [SerializeField] private Vector3 axis = Vector3.right;
        [SerializeField, Tooltip("Degrees per second.")] private float speed = 20f;

        public float Speed
        {
            get => speed;
            set => speed = value;
        }

        private void Update() => transform.Rotate(axis, speed * Time.deltaTime, Space.Self);
    }
}
