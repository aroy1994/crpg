using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// Z-1 (R5-4, D17): a place the player can read the name of by pointing at it: a building, a camp, a road. It's a
    /// trigger box on the Ignore Raycast layer, so nothing else in the game (clicks, sight lines, walking) notices it;
    /// only the hover-name lookup in <see cref="WorldPick.PlaceUnder"/> asks for that layer.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class PlaceName : MonoBehaviour
    {
        /// <summary>Unity's built-in "Ignore Raycast" layer.</summary>
        public const int Layer = 2;

        [SerializeField] private string displayName = "";

        public string DisplayName => displayName;

        /// <summary>Set up from builder code.</summary>
        public void Set(string name)
        {
            displayName = name;
            gameObject.layer = Layer;
            GetComponent<Collider>().isTrigger = true;
        }
    }
}
