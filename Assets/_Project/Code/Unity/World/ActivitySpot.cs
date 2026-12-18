using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>FF-4: marks a placed activity spot with its permanent id (for tests and screenshots); clicking it is its Talk interactable.</summary>
    public sealed class ActivitySpot : MonoBehaviour
    {
        [SerializeField] private string id;
        [SerializeField] private string kind;

        public string Id => id;

        public string Kind => kind;

        public void Set(string spotId, string spotKind)
        {
            id = spotId;
            kind = spotKind;
        }
    }
}
