using Crpg.Data;
using UnityEngine;

namespace Crpg.Unity.Exploration
{
    /// <summary>
    /// A box in the scene that belongs to an area (area.* content): its light, resting rules and danger level (M7).
    /// A zone without a size covers the whole scene (the scene's default area); a smaller zone wins over a bigger one.
    /// </summary>
    public sealed class AreaZone : MonoBehaviour
    {
        [SerializeField, Tooltip("area.* content ID")]
        private string areaId;

        [SerializeField, Tooltip("Size of the box in units; zero covers the whole scene.")]
        private Vector3 size;

        public string AreaId
        {
            get => areaId;
            set => areaId = value;
        }

        public Vector3 Size
        {
            get => size;
            set => size = value;
        }

        public bool CoversEverything => size == Vector3.zero;

        public float Volume => CoversEverything ? float.MaxValue : size.x * size.y * size.z;

        public bool Contains(Vector3 point) => CoversEverything || new Bounds(transform.position, size).Contains(point);

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.5f);
            Gizmos.DrawWireCube(transform.position, size);
        }
    }
}
