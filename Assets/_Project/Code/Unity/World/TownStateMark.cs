using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>FF-7: the props and people of one town state (built by the editor; <see cref="TownStateDirector"/> shows them).</summary>
    public sealed class TownStateMark : MonoBehaviour
    {
        public const string RootName = "Town States";

        [SerializeField] private string stateId = "";

        public string StateId
        {
            get => stateId;
            set => stateId = value;
        }
    }
}
