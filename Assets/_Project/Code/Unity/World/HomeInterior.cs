using System.Collections.Generic;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// DD-10: marks the room of an enterable home (built off to one side of the town). While the camera looks into one,
    /// the weather stays outside (no rain, no fog in the room).
    /// </summary>
    public sealed class HomeInterior : MonoBehaviour
    {
        private static readonly List<HomeInterior> Live = new List<HomeInterior>();

        [SerializeField] private string homeId;
        [SerializeField] private Bounds bounds;

        public string HomeId => homeId;

        public Bounds Room => bounds;

        public void Set(string id, Bounds room)
        {
            homeId = id;
            bounds = room;
        }

        private void OnEnable() => Live.Add(this);

        private void OnDisable() => Live.Remove(this);

        /// <summary>The home a point is in (null: out of doors).</summary>
        public static HomeInterior At(Vector3 point)
        {
            foreach (var home in Live)
            {
                var room = home.bounds;
                room.Expand(new Vector3(4f, 20f, 4f)); // the camera's look point can sit a little off the floor
                if (room.Contains(point))
                {
                    return home;
                }
            }

            return null;
        }
    }
}
