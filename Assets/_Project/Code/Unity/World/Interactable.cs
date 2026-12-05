using UnityEngine;

namespace Crpg.Unity.World
{
    public enum InteractableKind
    {
        Stash,
        Merchant,
    }

    /// <summary>
    /// Something in the world the party can use out of combat by clicking it: the stash chest or a merchant.
    /// The UI (Crpg.UI) opens the matching window.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Interactable : MonoBehaviour
    {
        [SerializeField] private InteractableKind kind;

        [SerializeField] private string displayName = "Chest";

        [SerializeField, Tooltip("Merchants only: item IDs for sale (endless stock).")]
        private string[] stockItemIds = new string[0];

        public InteractableKind Kind => kind;

        public string DisplayName => displayName;

        public string[] StockItemIds => stockItemIds;
    }
}
