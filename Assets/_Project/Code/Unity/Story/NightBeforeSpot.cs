using UnityEngine;

namespace Crpg.Unity.Story
{
    /// <summary>
    /// BB-2: where a witness (or the evidence chest) stands in Lady Thorne's yard on the night before the council. The
    /// spot is hidden until the night comes and that witness is one the player secured; a raider who reaches it
    /// unguarded carries it off (the rule is <see cref="Crpg.Game.Combat.RaidTargets"/>).
    /// </summary>
    public sealed class NightBeforeSpot : MonoBehaviour
    {
        [SerializeField, Tooltip("The target's id in settings.night-before (vettel, tobs, miner, tarrow, holloway, chest).")]
        private string targetId;

        public string TargetId
        {
            get => targetId;
            set => targetId = value;
        }
    }
}
