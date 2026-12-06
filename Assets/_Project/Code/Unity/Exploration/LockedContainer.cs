using Crpg.Data;
using Crpg.Game.Exploration;
using UnityEngine;

namespace Crpg.Unity.Exploration
{
    /// <summary>A locked door or chest (M7): opened with its key, by Picking the Lock or by Forcing it Open.</summary>
    public sealed class LockedContainer : ExplorationTarget
    {
        [SerializeField, Tooltip("poor, simple, average, good or superior")]
        private string grade = "simple";

        [SerializeField, Tooltip("item.* key that opens it (optional)")]
        private string keyItemId = "";

        [SerializeField, Tooltip("An interact trap on the lock (optional): it goes off on whoever works the lock")]
        private HiddenSpot trap;

        [SerializeField]
        private string[] itemIds = new string[0];

        [SerializeField]
        private int copper;

        [SerializeField, Tooltip("Shown when opened (a lifted lid); optional")]
        private GameObject lid;

        [SerializeField, Tooltip("A boolean story flag set when it's opened (quests can watch it); optional")]
        private string setFlagWhenOpened = "";

        public string SetFlagWhenOpened
        {
            get => setFlagWhenOpened;
            set => setFlagWhenOpened = value;
        }

        public string Grade
        {
            get => grade;
            set => grade = value;
        }

        public string KeyItemId
        {
            get => keyItemId;
            set => keyItemId = value;
        }

        public HiddenSpot Trap
        {
            get => trap;
            set => trap = value;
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

        public GameObject Lid
        {
            get => lid;
            set => lid = value;
        }

        public LockState Lock => _lock ??= new LockState(grade, string.IsNullOrEmpty(keyItemId) ? null : keyItemId);

        public bool Emptied { get; set; }

        private LockState _lock;
    }
}
