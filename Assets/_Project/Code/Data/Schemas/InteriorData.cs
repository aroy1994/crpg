using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// FF-14: the rooms of a scene the party can walk into: shops, the Compact hall, the guardhouse, the chapel's
    /// vestry and stores, Lady Thorne's manor, the Lucky Strike upstairs, more homes. Each room is built off to one side
    /// of the town (like DD-10's homes) and reached through its street door, or through a door in another room. A room
    /// keeps hours (shut, its door says why), and a door can be locked for good (the manor's private rooms).
    /// </summary>
    public sealed class InteriorSetData : ContentItem
    {
        public string Scene { get; set; }

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<InteriorRoomData> Rooms { get; set; } = new List<InteriorRoomData>();

        public InteriorRoomData Room(string id) => Rooms.FirstOrDefault(r => r.Id == id);

        public override IEnumerable<string> CheckFields()
        {
            if (string.IsNullOrWhiteSpace(Scene))
            {
                yield return "an interior set needs its scene";
            }

            foreach (var room in Rooms)
            {
                if (string.IsNullOrWhiteSpace(room.Id) || !room.Id.StartsWith("room."))
                {
                    yield return $"room {room.Id}: ids start with room.";
                    continue;
                }

                if (string.IsNullOrWhiteSpace(room.Name))
                {
                    yield return $"{room.Id}: needs a name";
                }

                var linked = !string.IsNullOrEmpty(room.Parent);
                if (linked && Room(room.Parent) == null)
                {
                    yield return $"{room.Id}: no room {room.Parent} to open from";
                }

                if (room.Door == null || room.Door.Count != 2)
                {
                    yield return $"{room.Id}: needs a door [x, z] (in the street, or inside its parent room)";
                }

                if (string.IsNullOrEmpty(room.Locked) && (room.At == null || room.At.Count != 2))
                {
                    yield return $"{room.Id}: needs its place [x, z] (only a locked door has none)";
                }

                if (room.Open < 0 || room.Open > 23 || room.Close < 1 || room.Close > 24)
                {
                    yield return $"{room.Id}: hours are 0-23 to 1-24";
                }

                foreach (var thing in room.Things.Where(t => t.Count < 3))
                {
                    yield return $"{room.Id}: a thing is [set, piece, x, z, yaw?, lift?]";
                }
            }

            foreach (var twice in Rooms.GroupBy(r => r.Id).Where(g => g.Count() > 1))
            {
                yield return $"{twice.Key}: listed twice";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var room in Rooms.Where(r => !string.IsNullOrEmpty(r.Keeper)))
            {
                yield return new ContentReference(room.Id + " keeper", room.Keeper, typeof(PersonData));
            }

            foreach (var room in Rooms.Where(r => !string.IsNullOrEmpty(r.Area)))
            {
                yield return new ContentReference(room.Id + " area", room.Area, typeof(AreaData));
            }
        }
    }

    /// <summary>One room. Its hours (from <see cref="HoursData"/>) default to always open.</summary>
    public sealed class InteriorRoomData : HoursData
    {
        /// <summary>room.* (permanent; saves and tests know rooms by it).</summary>
        public string Id { get; set; }

        public string Name { get; set; }

        /// <summary>Where its door is: in the street, or, with a <see cref="Parent"/>, inside that room (relative to its middle).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<float> Door { get; set; }

        /// <summary>The room it opens from (null: the street).</summary>
        public string Parent { get; set; }

        /// <summary>The middle of the room, off to one side of the town.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<float> At { get; set; }

        /// <summary>"plain", "wattle" or "brick" walls.</summary>
        public string Walls { get; set; } = "plain";

        /// <summary>"wood", "earth" or "stone".</summary>
        public string Floor { get; set; } = "wood";

        /// <summary>"hearth", "brazier", "forge" or "none".</summary>
        public string Heat { get; set; } = "hearth";

        /// <summary>A door that never opens: what it says (the manor's private rooms).</summary>
        public string Locked { get; set; }

        /// <summary>Who keeps it (a person, for the room's hours and tests).</summary>
        public string Keeper { get; set; }

        /// <summary>The area the room counts as (rest, the HUD's name); null: the district its street door is in.</summary>
        public string Area { get; set; }

        /// <summary>A routine spot inside (named "room.*.inside"), for schedules that bring people in.</summary>
        public bool Spot { get; set; }

        /// <summary>What's in it, by DD-7 rules (each with a reason in docs/world-objects.md): [set, piece, x, z, yaw, lift].</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<List<object>> Things { get; set; } = new List<List<object>>();
    }
}
