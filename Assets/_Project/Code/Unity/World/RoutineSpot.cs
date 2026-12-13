using System.Collections.Generic;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// V-1: a named place in a scene that routines send people to (a stall, the mine gate, a cottage door). The ID is
    /// what routine data names, such as "silverdell.market"; a person picks a point within the radius.
    /// </summary>
    public sealed class RoutineSpot : MonoBehaviour
    {
        [SerializeField] private string id;
        [SerializeField, Tooltip("Metres around the spot a person may stand or walk to.")] private float radius = 2f;

        private static readonly Dictionary<string, RoutineSpot> Spots = new Dictionary<string, RoutineSpot>();

        public string Id { get => id; set => id = value; }

        public float Radius { get => radius; set => radius = value; }

        /// <summary>The spot with this ID in the open scene, or null.</summary>
        public static RoutineSpot Find(string spotId)
        {
            if (spotId != null && Spots.TryGetValue(spotId, out var spot) && spot != null)
            {
                return spot;
            }

            foreach (var candidate in FindObjectsByType<RoutineSpot>(FindObjectsInactive.Exclude))
            {
                Spots[candidate.Id] = candidate;
            }

            return spotId != null && Spots.TryGetValue(spotId, out spot) ? spot : null;
        }

        /// <summary>A point within the radius (same each time for the same seed, so people don't jostle).</summary>
        public Vector3 PointFor(int seed)
        {
            var random = new System.Random(seed);
            var angle = random.NextDouble() * Mathf.PI * 2f;
            var distance = Mathf.Sqrt((float)random.NextDouble()) * radius;
            return transform.position + new Vector3(Mathf.Cos((float)angle), 0f, Mathf.Sin((float)angle)) * distance;
        }

        private void OnDisable() => Spots.Remove(id ?? string.Empty);

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
