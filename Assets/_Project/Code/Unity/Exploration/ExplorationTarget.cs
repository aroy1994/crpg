using Crpg.Data;
using Crpg.Game.Exploration;
using UnityEngine;

namespace Crpg.Unity.Exploration
{
    /// <summary>Something in the world the exploration panel acts on when clicked (a lock, a found trap, a secret door).</summary>
    public abstract class ExplorationTarget : MonoBehaviour
    {
        [SerializeField]
        private string displayName = "Something";

        public string DisplayName
        {
            get => displayName;
            set => displayName = value;
        }
    }
}
