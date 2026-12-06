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

        /// <summary>A way to another scene (M8a): travels to <see cref="Interactable.TargetScene"/> at its spawn point.</summary>
        Exit,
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

        [SerializeField, Tooltip("Merchants only: a merchant data ID (merchant.*); its name and stock win over the fields here.")]
        private string merchantId = "";

        [SerializeField, Tooltip("Talk only: the Yarn node the conversation starts at.")]
        private string yarnNode = "";

        [SerializeField, Tooltip("Exit only: the scene to travel to.")]
        private string targetScene = "";

        [SerializeField, Tooltip("Exit only: the SpawnPoint id the party arrives at in that scene.")]
        private string targetSpawn = "";

        public InteractableKind Kind => kind;

        public string TargetScene => targetScene;

        public string TargetSpawn => targetSpawn;

        public string DisplayName => displayName;

        public string[] StockItemIds => stockItemIds;

        public string MerchantId => merchantId;

        public string YarnNode => yarnNode;
    }
}
