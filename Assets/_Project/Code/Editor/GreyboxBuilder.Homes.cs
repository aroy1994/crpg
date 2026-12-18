using Crpg.Unity.World;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// DD-10: four homes the party can walk into: a miner's family home and the widow Gerta Stone's house in Old Dell,
    /// a shack in the Diggings and Old Hamm's cottage. Each is one room built off to the east of the town (outside the
    /// map), reached through its street door with a fade (<see cref="HomeDoor"/>). The walls toward the camera are low,
    /// like the tavern, so the room reads from the game camera. Their owned things are world objects (DD-4 data) and a
    /// family member lives there on a routine (DD-9 data).
    /// </summary>
    public static partial class GreyboxBuilder
    {
        /// <summary>(home id, name, street door, room centre, furnishing style).</summary>
        internal static readonly (string id, string name, Vector3 door, Vector3 room, string style)[] SilverdellHomes =
        {
            ("home.coombs", "The Coombs Home", new Vector3(-16f, 0f, -6.5f), new Vector3(170f, 0f, 30f), "family"),
            ("home.gerta-stone", "Gerta Stone's House", new Vector3(-52f, 0f, -6.5f), new Vector3(186f, 0f, 30f), "widow"),
            ("home.diggings-shack", "A Diggings Shack", new Vector3(42f, 0f, -3.5f), new Vector3(170f, 0f, 14f), "shack"),
            ("home.old-hamm", "Old Hamm's Cottage", new Vector3(-30f, 0f, 5f), new Vector3(186f, 0f, 14f), "cottage"),
        };

        private static void SilverdellHomeRooms(GameObject env, GameObject lights)
        {
            if (TownModel(TownHouseKit, "house_wall_plain") == null)
            {
                Debug.LogWarning("DD-10: the house kit isn't in this checkout: the homes are left out.");
                return;
            }

            // Rooms go under the environment (their floors and walls make the NavMesh); doors stay outside it.
            var root = new GameObject("Homes");
            root.transform.SetParent(env.transform, false);
            var doors = Root("Home Doors");
            var floorWood = Mat("Home Floor", new Color(0.36f, 0.27f, 0.19f));
            var floorEarth = Mat("Home Earth Floor", new Color(0.3f, 0.25f, 0.19f));
            foreach (var (id, name, door, room, style) in SilverdellHomes)
            {
                var home = new GameObject(name);
                home.transform.SetParent(root.transform, false);
                home.transform.position = room;
                // The floor carries the NavMesh; walls are kit pieces with one invisible box per side to stop walking.
                Box(home, "Floor", room + new Vector3(0f, -0.1f, 0f), new Vector3(6.4f, 0.2f, 4.4f), style == "shack" ? floorEarth : floorWood);
                Walls(home, room, style);
                Furnish(home, room, style);
                var light = new GameObject("Hearth Light").AddComponent<Light>();
                light.transform.SetParent(home.transform, false);
                light.transform.position = room + new Vector3(0f, 1.4f, 1.3f);
                light.type = LightType.Point;
                light.color = new Color(1f, 0.62f, 0.32f);
                light.range = 7f;
                light.intensity = 2.2f;
                light.shadows = LightShadows.Soft;
                home.AddComponent<HomeInterior>().Set(id, new Bounds(room + new Vector3(0f, 1.5f, 0f), new Vector3(7f, 4f, 5f)));

                // Doors: the street door leads in, the inside door (south wall, toward the camera) leads out.
                var inside = new GameObject("Inside").transform;
                inside.SetParent(home.transform, false);
                inside.position = room + new Vector3(0f, 0f, -1.1f);
                var outside = new GameObject(name + " (outside)").transform;
                outside.SetParent(doors.transform, false);
                outside.position = door;
                Door(doors, name, door + new Vector3(0f, 1f, 0f), inside, id, false);
                Door(doors, "Way out", room + new Vector3(0f, 1f, -2.05f), outside, id, true);
            }
        }

        private static void Door(GameObject parent, string name, Vector3 at, Transform through, string homeId, bool leadsOut)
        {
            var go = new GameObject("Door " + name);
            go.transform.SetParent(parent.transform, false);
            go.transform.position = at;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true; // clickable without cutting the NavMesh at the threshold
            box.size = new Vector3(1.3f, 2.2f, 0.8f);
            TestMovementSceneBuilder.Interactable(go, InteractableKind.Door, leadsOut ? "Way out" : name, new string[0]);
            var door = go.AddComponent<HomeDoor>();
            door.Through = through;
            door.HomeId = homeId;
            door.LeadsOut = leadsOut;
        }

        private static void Walls(GameObject home, Vector3 room, string style)
        {
            // North and east face away from the camera (it looks from the south-west): full height. South and west: low.
            var full = style == "shack" ? "house_wall_wattle" : style == "brick" ? "house_wall_brick" : "house_wall_plain";
            void Piece(string piece, float x, float z, float yaw) => TownPiece(home, TownHouseKit, piece, room + new Vector3(x, 0f, z), yaw);
            Piece(full, -2f, 2f, 0f);
            Piece(style == "shack" ? full : "house_wall_window", 0f, 2f, 0f);
            Piece(full, 2f, 2f, 0f);
            Piece(full, 3f, 1f, 90f);
            Piece(full, 3f, -1f, 90f);
            Piece("house_wall_plain_low", -2f, -2f, 180f);
            Piece("house_wall_doorway_low", 0f, -2f, 180f);
            Piece("house_wall_plain_low", 2f, -2f, 180f);
            Piece("house_wall_plain_low", -3f, 1f, 270f);
            Piece("house_wall_plain_low", -3f, -1f, 270f);
            foreach (var (x, z) in new[] { (-3f, 2f), (3f, 2f), (3f, -2f), (-3f, -2f) })
            {
                Piece(x < 0f || z < 0f ? "house_corner_post_low" : "house_corner_post", x, z, 0f);
            }

            // Invisible blockers (the doorway in the south wall left open).
            var blocker = Mat("Home Blocker", Color.black);
            HideRenderer(Box(home, "Block North", room + new Vector3(0f, 1f, 2.1f), new Vector3(6.4f, 2f, 0.2f), blocker));
            HideRenderer(Box(home, "Block East", room + new Vector3(3.1f, 1f, 0f), new Vector3(0.2f, 2f, 4.4f), blocker));
            HideRenderer(Box(home, "Block West", room + new Vector3(-3.1f, 1f, 0f), new Vector3(0.2f, 2f, 4.4f), blocker));
            HideRenderer(Box(home, "Block South West", room + new Vector3(-1.85f, 1f, -2.1f), new Vector3(2.7f, 2f, 0.2f), blocker));
            HideRenderer(Box(home, "Block South East", room + new Vector3(1.85f, 1f, -2.1f), new Vector3(2.7f, 2f, 0.2f), blocker));
        }

        private static void Furnish(GameObject home, Vector3 room, string style)
        {
            void Thing(string set, string piece, float x, float z, float yaw = 0f, float lift = 0f) =>
                TownPiece(home, set, piece, room + new Vector3(x, lift, z), yaw);
            if (style != "shack")
            {
                Thing(TownHouseKit, "house_hearth", 0f, 1.6f, 180f);
            }
            else
            {
                Thing("clutter", "brazier_iron", 0.4f, 0.9f, 20f);
            }

            switch (style)
            {
                case "family":
                    // A miner's family: beds for three, the table laid, his pick and lamp by the door.
                    Thing("b2-dressing", "table", -1.2f, 0.1f, 90f);
                    Thing("clutter", "stool", -1.2f, -0.8f, 15f);
                    Thing("clutter", "stool", -0.3f, 0.2f, 80f);
                    Thing("clutter", "bowl_wood", -1.3f, 0.2f, 0f, 0.78f);
                    Thing("clutter", "loaf_round", -1.0f, -0.1f, 30f, 0.78f);
                    Thing("clutter", "bedroll", 2.2f, 1.2f, 90f);
                    Thing("clutter", "bedroll", 2.2f, 0.1f, 95f);
                    Thing("clutter", "bedroll", 2.3f, -1.0f, 85f);
                    Thing("clutter", "pickaxe", -2.6f, -1.5f, 60f);
                    Thing("clutter", "lantern_iron", -2.5f, -1.0f, 0f);
                    Thing("clutter", "shelf_unit", -2.6f, 1.6f, 0f);
                    break;
                case "widow":
                    // Gerta Stone: one bed, a candle by his letters, herbs drying, everything kept neat.
                    Thing("b2-dressing", "table", -1.5f, 0.3f, 0f);
                    Thing("clutter", "stool", -1.5f, -0.5f, 10f);
                    Thing("clutter", "candle_dish_clay", -1.7f, 0.3f, 0f, 0.78f);
                    Thing("clutter", "letter_sealed", -1.3f, 0.4f, 20f, 0.78f);
                    Thing("clutter", "bedroll", 2.2f, 0.6f, 90f);
                    Thing("clutter", "herbs_hanging", 2.6f, 1.6f, 0f, 1.6f);
                    Thing("clutter", "basket_lidded", 1.6f, -1.4f, 30f);
                    Thing("clutter", "shelf_unit", -2.6f, 1.6f, 0f);
                    Thing("clutter", "jug_clay", -2.6f, -1.4f, 0f);
                    break;
                case "shack":
                    // A Diggings shack: two men sleeping on sacks, a crate for a table, tools everywhere.
                    Thing("clutter", "crate_small", -0.8f, 0.2f, 25f);
                    Thing("clutter", "tankard_wood", -0.8f, 0.2f, 0f, 0.5f);
                    Thing("clutter", "bedroll", 2.2f, 1.0f, 80f);
                    Thing("clutter", "bedroll", 2.2f, -0.4f, 100f);
                    Thing("clutter", "sack_slumped", -2.4f, 1.4f, 40f);
                    Thing("clutter", "pickaxe", -2.5f, -1.2f, 120f);
                    Thing("clutter", "shovel", -2.2f, -1.6f, 70f);
                    Thing("clutter", "bucket", 1.2f, -1.5f, 0f);
                    break;
                default:
                    // Old Hamm: a chair by the fire, his books and his tankard, a bed in the corner.
                    Thing("clutter", "stool", 0.8f, 0.6f, 200f);
                    Thing("b2-dressing", "table", -1.6f, 0.2f, 90f);
                    Thing("clutter", "book_stack", -1.7f, 0.4f, 15f, 0.78f);
                    Thing("clutter", "tankard_wood", -1.4f, -0.1f, 0f, 0.78f);
                    Thing("clutter", "bedroll", 2.3f, -0.8f, 90f);
                    Thing("clutter", "shelf_unit", -2.6f, 1.6f, 0f);
                    Thing("b2-dressing", "firewood_stack", 1.4f, 1.6f, 0f);
                    break;
            }
        }
    }
}
