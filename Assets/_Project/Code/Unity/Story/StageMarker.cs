using UnityEngine;

namespace Crpg.Unity.Story
{
    /// <summary>
    /// T-3: a named spot or prop that scripted scenes refer to from Yarn: a camera target (<c>&lt;&lt;camera_to id&gt;&gt;</c>),
    /// where the party is moved to (<c>&lt;&lt;move_party id&gt;&gt;</c>), something shown or hidden (<c>&lt;&lt;show id&gt;&gt;</c>),
    /// or a particle effect played (<c>&lt;&lt;burst id&gt;&gt;</c>). Ids are local to the scene.
    /// </summary>
    public sealed class StageMarker : MonoBehaviour
    {
        [SerializeField, Tooltip("The name Yarn uses for this marker (unique in the scene).")]
        private string id;

        public string Id
        {
            get => id;
            set => id = value;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.3f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, 0.4f);
        }
    }
}
