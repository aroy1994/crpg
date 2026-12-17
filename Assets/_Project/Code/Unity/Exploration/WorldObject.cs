using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using UnityEngine;

namespace Crpg.Unity.Exploration
{
    /// <summary>
    /// DD-4: a pickup or container the editor placed from a world-object set (Crpg > World > Place World Objects). It
    /// knows only its ids; what it holds and whether it's been taken, searched or unlocked come from the data and the
    /// party's ledger when the scene starts, so saves and content changes need no scene change.
    /// </summary>
    public sealed class WorldObject : MonoBehaviour
    {
        [SerializeField, Tooltip("worldobjects.* set the object is listed in")]
        private string setId = "";

        [SerializeField, Tooltip("wo.* permanent id")]
        private string objectId = "";

        public string SetId => setId;

        public string ObjectId => objectId;

        /// <summary>Its data (after Bind).</summary>
        public WorldObjectData Data { get; private set; }

        public Searchable Searchable { get; private set; }

        /// <summary>DD-5: someone's things show red under the pointer until they've been taken.</summary>
        private void MarkOwned(WorldObjectRecord record)
        {
            GetComponent<Crpg.Unity.World.Interactable>().Owned = !string.IsNullOrEmpty(Data.Owner) && !record.Stolen;
        }

        /// <summary>DD-5: whose it is (null: nobody's).</summary>
        public string Owner => string.IsNullOrEmpty(Data?.Owner) ? null : Data.Owner;

        /// <summary>Set by the editor placer.</summary>
        public void Set(string set, string id)
        {
            setId = set;
            objectId = id;
        }

        /// <summary>Finds its data, fills it from the ledger, and makes it clickable (or hides a pickup already taken).</summary>
        public void Bind(PartyState party, ContentRegistry registry)
        {
            if (party == null || registry == null || !registry.TryGet<WorldObjectSetData>(setId, out var set))
            {
                return;
            }

            Data = set.Objects.FirstOrDefault(o => o.Id == objectId);
            if (Data == null)
            {
                gameObject.SetActive(false); // removed from the data since the scene was built
                return;
            }

            var ledger = party.WorldObjects;
            var record = ledger.For(Data.Id);
            var pile = ledger.PileFor(Data, registry);
            if (Data.Kind == WorldObjectData.Pickup)
            {
                if (record.Taken)
                {
                    gameObject.SetActive(false);
                    return;
                }

                Searchable = Searchable.For(gameObject, Data.Name, pile, () => record.Taken, () => record.Taken = true);
                Searchable.IsPickup = true;
                MarkOwned(record);
                return;
            }

            Searchable = Searchable.For(gameObject, Data.Name, pile, () => record.Searched, () => record.Searched = true);
            MarkOwned(record);
            if (!string.IsNullOrEmpty(Data.Lock))
            {
                var box = GetComponent<LockedContainer>() ?? gameObject.AddComponent<LockedContainer>();
                box.Configure(Data.Name, Data.Lock, Data.Key, record.Unlocked);
                box.Unlocked += () => record.Unlocked = true;
            }
        }
    }
}
