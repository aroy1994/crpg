using Crpg.Data;
using UnityEngine;

namespace Crpg.Unity.Exploration
{
    /// <summary>A box with its own light, over the area's (a dim tunnel mouth, a lit hall in a dark mine).</summary>
    public sealed class LightZone : MonoBehaviour
    {
        [SerializeField, Tooltip("bright, dim or darkness")]
        private string light = Lights.Dim;

        [SerializeField]
        private Vector3 size = new Vector3(4f, 4f, 4f);

        public string Light
        {
            get => light;
            set => light = value;
        }

        public Vector3 Size
        {
            get => size;
            set => size = value;
        }

        public float Volume => size.x * size.y * size.z;

        public bool Contains(Vector3 point) => new Bounds(transform.position, size).Contains(point);

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.9f, 0.4f, 0.5f);
            Gizmos.DrawWireCube(transform.position, size);
        }
    }
}
