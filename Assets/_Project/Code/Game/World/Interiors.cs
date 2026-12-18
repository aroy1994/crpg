using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;

namespace Crpg.Game.World
{
    /// <summary>FF-14: the rooms the party can walk into, and why a door won't open now.</summary>
    public static class Interiors
    {
        public static InteriorRoomData Room(ContentRegistry registry, string roomId) =>
            registry?.OfType<InteriorSetData>().Select(s => s.Room(roomId)).FirstOrDefault(r => r != null);

        /// <summary>Why the room's door won't open now (locked for good, or out of hours), or null when it opens.</summary>
        public static string WhyShut(PartyState party, string roomId)
        {
            var room = Room(party?.Registry, roomId);
            if (room == null)
            {
                return null;
            }

            if (!string.IsNullOrEmpty(room.Locked))
            {
                return room.Locked;
            }

            return room.IsOpen(Activities.Hour(party)) ? null : Comfort.Closed(room);
        }
    }
}
