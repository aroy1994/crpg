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

        [SerializeField, Tooltip("PT-2: how the party comes in here (Auto: from the id, e.g. a ladder or a door; Wake: the scene opens on black and the hero gets up).")]
        private Crpg.Game.Travel.PassageKind arrival;

        /// <summary>PT-2: how the party comes in here (see <see cref="Crpg.Unity.Session.SceneTransition"/>).</summary>
        public Crpg.Game.Travel.PassageKind Arrival
        {
            get => arrival;
            set => arrival = value;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 0.9f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, 0.5f);
            Gizmos.DrawLine(transform.position, transform.position + transform.forward);
        }
    }
}
