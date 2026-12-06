using UnityEngine;

namespace Crpg.Unity.World
{
    public enum InteractableKind
    {
        Stash,
        Merchant,

        /// <summary>Someone to talk to: starts a Yarn conversation at <see cref="Interactable.YarnNode"/>.</summary>
        Talk,

        /// <summary>A camp (M5): companions can be swapped in and out of the party here.</summary>
        Camp,
    }

    /// <summary>
    /// Something in the world the party can use out of combat by clicking it: the stash chest, a merchant or a person to talk to.
    /// The UI (Crpg.UI) opens the matching window.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Interactable : MonoBehaviour
    {
        [SerializeField] private InteractableKind kind;

        [SerializeField] private string displayName = "Chest";

        [SerializeField, Tooltip("Merchants only: item IDs for sale (endless stock).")]
        private string[] stockItemIds = new string[0];

        [SerializeField, Tooltip("Talk only: the Yarn node the conversation starts at.")]
        private string yarnNode = "";

        public InteractableKind Kind => kind;

        public string DisplayName => displayName;

        public string[] StockItemIds => stockItemIds;

        public string YarnNode => yarnNode;
    }
}
