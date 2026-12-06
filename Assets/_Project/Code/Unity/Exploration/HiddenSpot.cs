using Crpg.Data;
using Crpg.Game.Exploration;
using UnityEngine;

namespace Crpg.Unity.Exploration
{
    /// <summary>
    /// A trap, secret door or hidden cache (M7). Hidden until a character notices it; then <see cref="whenFound"/> shows
    /// (the trap plate, a highlight ring). A trap goes off when someone steps within its radius ("enter" traps) or
    /// touches what it guards ("interact" traps, see <see cref="LockedContainer"/>). A secret door blocks the way until
    /// found and opened; a cache gives up its contents when found and clicked.
    /// </summary>
    public sealed class HiddenSpot : ExplorationTarget
    {
        [SerializeField]
        private HiddenKind kind;

        [SerializeField, Tooltip("Perception DC to notice it (traps: from the trap data)")]
        private int dc = 15;

        [SerializeField, Tooltip("Traps only: trap.* content ID")]
        private string trapId = "";

        [SerializeField, Tooltip("Gives off magic (Detect Magic senses it)")]
        private bool magical;

        [SerializeField, Tooltip("Enter traps: how close (feet) a creature must step to set it off")]
        private float triggerRadiusFeet = 2.5f;

        [SerializeField, Tooltip("Shown once found: the trap plate, a highlight")]
        private GameObject whenFound;

        [SerializeField, Tooltip("Secret doors: the door, hidden (and out of the way) once opened")]
        private GameObject door;

        [SerializeField, Tooltip("Caches: item IDs inside")]
        private string[] itemIds = new string[0];

        [SerializeField, Tooltip("Caches: coins inside, in copper")]
        private int copper;

        [SerializeField, Tooltip("A boolean story flag set when it's found (quests can watch it); optional")]
        private string setFlagWhenFound = "";

        public string SetFlagWhenFound
        {
            get => setFlagWhenFound;
            set => setFlagWhenFound = value;
        }

        public HiddenKind Kind
        {
            get => kind;
            set => kind = value;
        }

        public int Dc
        {
            get => dc;
            set => dc = value;
        }

        public string TrapId
        {
            get => trapId;
            set => trapId = value;
        }

        public bool Magical
        {
            get => magical;
            set => magical = value;
        }

        public float TriggerRadiusFeet => triggerRadiusFeet;

        public GameObject WhenFound
        {
            get => whenFound;
            set => whenFound = value;
        }

        public GameObject Door
        {
            get => door;
            set => door = value;
        }

        public string[] ItemIds
        {
            get => itemIds;
            set => itemIds = value;
        }

        public int Copper
        {
            get => copper;
            set => copper = value;
        }

        /// <summary>The engine side: found, disabled, who has checked (made on first use).</summary>
        public HiddenThing Thing { get; private set; }

        public bool Opened { get; set; }

        public bool Emptied { get; set; }

        public HiddenThing Prepare(ContentRegistry registry)
        {
            if (Thing == null)
            {
                Thing = kind == HiddenKind.Trap && registry.TryGet<TrapData>(trapId, out var trap)
                    ? HiddenThing.ForTrap(name, trap)
                    : new HiddenThing(name, kind, dc, magical: magical);
                Show();
            }

            return Thing;
        }

        /// <summary>Makes the scene match the state: the found marker, the door open or shut.</summary>
        public void Show()
        {
            if (whenFound != null)
            {
                whenFound.SetActive(Thing != null && Thing.Found && !(Kind == HiddenKind.Cache && Emptied));
            }

            if (door != null)
            {
                door.SetActive(!Opened);
            }
        }
    }
}
