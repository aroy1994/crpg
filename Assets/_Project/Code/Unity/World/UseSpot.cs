using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// FF-A: a place a body can use (sit on the bench, lean on the rail, work the anvil), placed by the scene builder
    /// from Data/UseSpots. One body at a time: whoever claims it has it until they let it go.
    /// </summary>
    public sealed class UseSpot : MonoBehaviour
    {
        private static readonly List<UseSpot> Spots = new List<UseSpot>();

        public string Id;
        public string Kind;

        /// <summary>"anyone", "party" or a person id.</summary>
        public string User = UseSpotData.Anyone;

        /// <summary>QB-10: for a seat on furniture, the middle of where the body sits (<see cref="UseSpotData.Seat"/>).</summary>
        public bool HasSeat;

        public Vector3 Seat;

        /// <summary>A seat spot made before QB-10 has no seat point: the furniture is behind the stand point, about this far.</summary>
        public const float FallbackSeatDepth = 0.5f;

        public Component Occupant { get; private set; }

        /// <summary>True for a spot sat on (a bench, chair, stool or pew; steps are sat on where the body stands).</summary>
        public bool IsFurnitureSeat => Kind != UseKinds.Steps && UseKinds.Seats.Contains(Kind);

        /// <summary>Where the hips go when sitting here: the recorded seat, else just behind the stand point.</summary>
        public Vector3 SeatPoint => HasSeat ? Seat : transform.position - (transform.forward * FallbackSeatDepth);

        public static IReadOnlyList<UseSpot> All => Spots;

        private void OnEnable() => Spots.Add(this);

        private void OnDisable()
        {
            Spots.Remove(this);
            Occupant = null;
        }

        public bool FreeFor(Component who) => Occupant == null || Occupant == who;

        /// <summary>Whether this person may use it (the party's spots and someone else's anvil aren't theirs).</summary>
        public bool AllowedFor(string personId) => User == UseSpotData.Anyone || (personId != null && User == personId);

        public bool TryClaim(Component who)
        {
            if (!FreeFor(who))
            {
                return false;
            }

            Occupant = who;
            return true;
        }

        public void Release(Component who)
        {
            if (Occupant == who)
            {
                Occupant = null;
            }
        }

        /// <summary>The nearest free spot of one of these kinds within range of a point, theirs first.</summary>
        public static UseSpot Best(ICollection<string> kinds, Vector3 near, float range, Component who, string personId)
        {
            if (kinds == null || kinds.Count == 0)
            {
                return null;
            }

            UseSpot best = null;
            var bestScore = float.MaxValue;
            foreach (var spot in Spots)
            {
                if (!kinds.Contains(spot.Kind) || !spot.FreeFor(who) || !spot.AllowedFor(personId))
                {
                    continue;
                }

                var offset = spot.transform.position - near;
                offset.y = 0f;
                var distance = offset.magnitude;
                if (distance > range)
                {
                    continue;
                }

                // Their own spot (the smith's anvil) wins over any nearer one.
                var score = distance - (spot.User == personId ? 1000f : 0f);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = spot;
                }
            }

            return best;
        }

        public static UseSpot Find(string id) => Spots.FirstOrDefault(s => s.Id == id);
    }
}
