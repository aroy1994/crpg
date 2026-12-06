using Crpg.Unity.Session;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// M8a: shows its children only while a boolean story flag has the wanted value. Used for people who are placed
    /// in a scene but arrive later in the story (the inquisitor, the Collegium wizard).
    /// </summary>
    public sealed class FlagGate : MonoBehaviour
    {
        [SerializeField, Tooltip("A boolean flag.* content ID")]
        private string flagId = "";

        [SerializeField, Tooltip("Show the children when the flag is this value")]
        private bool showWhen = true;

        public string FlagId
        {
            get => flagId;
            set => flagId = value;
        }

        public bool ShowWhen
        {
            get => showWhen;
            set => showWhen = value;
        }

        /// <summary>Whether the children show right now.</summary>
        public bool Showing { get; private set; } = true;

        private void Update()
        {
            var party = GameSession.PartyForScene();
            var show = party != null && !string.IsNullOrEmpty(flagId) && party.Flags.GetBool(flagId) == showWhen;
            if (show == Showing)
            {
                return;
            }

            Showing = show;
            foreach (Transform child in transform)
            {
                child.gameObject.SetActive(show);
            }
        }
    }
}
