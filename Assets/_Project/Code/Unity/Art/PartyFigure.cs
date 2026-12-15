using UnityEngine;

namespace Crpg.Unity.Art
{
    /// <summary>AA-1: marks a companion's model on a party slot, so the slot knows whose it is (see <see cref="PartyFigures"/>).</summary>
    public sealed class PartyFigure : MonoBehaviour
    {
        public string CompanionId { get; set; }

        /// <summary>BB-5: what this figure is a copy of: the companion's ID, or the hero's body and clothes tint ("body.model.carter|blue").</summary>
        public string Wears { get; set; }
    }
}
