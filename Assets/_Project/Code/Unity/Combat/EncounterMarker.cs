using Crpg.Game.Combat;
using UnityEngine;

namespace Crpg.Unity.Combat
{
    /// <summary>
    /// Puts an encounter (4-8) in a scene: the enemy figures under this object are its creatures. When the scene builds
    /// the fight, the encounter is planned for the party (scaled, difficulty applied); figures are reused by creature,
    /// copied when the plan wants more, and hidden when it wants fewer.
    /// </summary>
    public sealed class EncounterMarker : MonoBehaviour
    {
        [SerializeField, Tooltip("encounter.* content ID")]
        private string encounterId;

        public string EncounterId
        {
            get => encounterId;
            set => encounterId = value;
        }

        [SerializeField, Tooltip("Asleep until woken (a rest interruption): its figures stay hidden until then (M7)")]
        private bool dormant;

        public bool Dormant
        {
            get => dormant;
            set => dormant = value;
        }

        [SerializeField, Tooltip("Waits to talk (T-5): its creatures don't spot the party; a story beat (Yarn fight) or the player attacking starts the fight")]
        private bool parley;

        public bool Parley
        {
            get => parley;
            set => parley = value;
        }

        /// <summary>The figures the last plan used.</summary>
        public System.Collections.Generic.List<CombatantView> PlannedFigures { get; internal set; } = new System.Collections.Generic.List<CombatantView>();

        /// <summary>Brings a dormant encounter into the scene: its planned figures appear.</summary>
        public void Wake()
        {
            dormant = false;
            foreach (var figure in PlannedFigures)
            {
                figure.gameObject.SetActive(true);
            }
        }

        /// <summary>The plan the figures were last built from (null before the first build, or if the encounter is off).</summary>
        public EncounterPlan Plan { get; internal set; }
    }
}
