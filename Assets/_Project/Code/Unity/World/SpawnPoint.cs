using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// M8a: where the party arrives when it travels into this scene through an exit naming this id. The party stands
    /// in pairs behind it, facing the way it faces.
    /// </summary>
    public sealed class SpawnPoint : MonoBehaviour
    {
        [SerializeField, Tooltip("Exits in other scenes name this id")]
        private string id = "";

        public string Id
        {
            get => id;
            set => id = value;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 0.9f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, 0.5f);
            Gizmos.DrawLine(transform.position, transform.position + transform.forward);
        }
    }
}
