using UnityEditor;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// DD-1 (Batch 12): the owner's 2026-12-15 art fixes. The flat greybox ways out (the chapel doors, the road ends,
    /// the pale "Daylight" slab in the Upper Workings) become real things: a plank door, a fingerpost, a timbered mine
    /// doorway with grey daylight beyond. Each keeps its box: the collider, the click and the label stay as they were;
    /// only the box's own mesh goes, and the art hangs under it so the hover outline still finds it.
    /// Where a piece isn't on this computer (a fresh clone without the Blender sets), the box stays as before.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        /// <summary>The house kit's plank door leaf (house-interior set): about 1.1 m wide and 2.0 m high.</summary>
        private const string DoorLeaf = "house_door_leaf";

        private const float DoorLeafWidth = 1.1f;
        private const float DoorLeafHeight = 2.0f;

        /// <summary>A door-shaped way out shown as a plank door that fills its box (width and height).</summary>
        private static void DoorArt(GameObject exit, float yaw)
        {
            var size = exit.transform.localScale;
            var bottom = exit.transform.position - new Vector3(0f, size.y / 2f, 0f);
            // The door leaf is a Y-1 model (house-interior set), not a kit prefab, so it goes in through TownPiece.
            var holder = ArtHolder(exit);
            var door = TownPiece(holder, TownHouseKit, DoorLeaf, bottom, yaw);
            if (door == null)
            {
                Object.DestroyImmediate(holder);
                return;
            }

            door.transform.localScale = Vector3.Scale(door.transform.localScale, new Vector3(size.x / DoorLeafWidth, size.y / DoorLeafHeight, 1f));
            HideRenderer(exit);
        }

        /// <summary>A road's end: no wall across the road, only a fingerpost at its side. The box stays as the click target.</summary>
        private static void RoadEndArt(GameObject exit, Vector3 post, float yaw)
        {
            WayMarker(exit, post, yaw); // PT-3
            if (!KitLibrary.Has("signpost_fingerpost"))
            {
                return;
            }

            ArtFor(exit, "signpost_fingerpost", post, yaw, Vector3.one);
        }

        /// <summary>PT-3: the waymarker stone at a road's end (the tall milestone, or the short one where that's missing).</summary>
        internal static readonly string[] WayMarkerModels = { "road-milestone-tall", "road-milestone" };

        /// <summary>
        /// PT-3 (playtest #8): an exit marker where a road leaves the area: a painted milestone across the road from the
        /// fingerpost, so the road's end reads as a way on from the game camera. Always there rather than shown only
        /// near or under the pointer: a stone in the world never pops in or out, and it fits the look (no glowing
        /// arrows). It hangs under the exit, so a road that opens later (a story gate) shows its marker with it, and the
        /// Alt overlay brightens it with the way out. No collider: the exit's own box stays the click target.
        /// </summary>
        private static void WayMarker(GameObject exit, Vector3 post, float yaw)
        {
            var model = System.Array.Find(WayMarkerModels, Available);
            if (model == null || exit == null)
            {
                return;
            }

            var box = exit.transform;
            var road = new Vector3(box.position.x, post.y, box.position.z);
            var across = post - road;
            across.y = 0f;
            // Across the road from the fingerpost, sunk a little so a gentle slope never leaves it standing on air.
            var at = road - across + new Vector3(0f, -0.08f, 0f);
            var holder = ArtHolder(exit);
            holder.name = "Way Marker";
            var stone = PutAt(holder, model, "Way Marker (" + exit.name + ")", at, yaw + 180f, Vector3.one, false);
            if (stone != null)
            {
                RemoveColliders(stone);
            }
        }

        /// <summary>
        /// The Upper Workings' way out: the mine kit's timber frame (made in Blender for the mine kit) with shoring
        /// boards, and a dim, cool haze behind it where daylight comes down the adit. Nothing glows (glow is for fire,
        /// lamps, spells, ward-light and the Mark); a soft cool light carries the daylight in.
        /// </summary>
        private static void MineDoorwayArt(GameObject exit, GameObject lights, Vector3 floorAt, float yaw)
        {
            // The frame is the Y-1 mine kit model (or the old kit frame when that set is missing).
            var holder = ArtHolder(exit);
            if (MineKitFrame(holder, "Adit Frame", floorAt, yaw) == null)
            {
                Object.DestroyImmediate(holder);
                return;
            }

            HideRenderer(exit);
            // The frame stands against the gallery's west rock: the haze fills the opening just behind it.
            var back = Quaternion.Euler(0f, yaw, 0f) * Vector3.back;
            var haze = Box(exit.transform.parent.gameObject, "Daylight Haze", floorAt + (back * 0.35f) + new Vector3(0f, 1.4f, 0f), new Vector3(3.6f, 2.8f, 0.05f), Mat("Daylight Haze", new Color(0.42f, 0.46f, 0.5f)), yaw);
            Object.DestroyImmediate(haze.GetComponent<Collider>());
            var light = new GameObject("Daylight Down The Adit").AddComponent<Light>();
            light.transform.SetParent(lights.transform, false);
            light.transform.position = floorAt - (back * 1.2f) + new Vector3(0f, 2.2f, 0f);
            light.type = LightType.Point;
            light.color = new Color(0.72f, 0.78f, 0.88f);
            light.range = 7f;
            light.intensity = 1.4f;
            light.shadows = LightShadows.None;
        }

        /// <summary>An empty holder under a stretched box that undoes the stretch, so art placed in it keeps its own size.</summary>
        private static GameObject ArtHolder(GameObject box)
        {
            var holder = new GameObject("Art");
            holder.transform.SetParent(box.transform, false);
            holder.transform.rotation = Quaternion.identity;
            var stretch = box.transform.lossyScale;
            holder.transform.localScale = new Vector3(1f / stretch.x, 1f / stretch.y, 1f / stretch.z);
            return holder;
        }

        /// <summary>Like PropFor, with a non-uniform scale: the art under the box, in a holder that undoes the box's stretch.</summary>
        private static GameObject ArtFor(GameObject box, string kitName, Vector3 at, float yaw, Vector3 scale)
        {
            if (!KitLibrary.Has(kitName))
            {
                return null;
            }

            var holder = new GameObject("Art");
            holder.transform.SetParent(box.transform, false);
            holder.transform.rotation = Quaternion.identity;
            var stretch = box.transform.lossyScale;
            holder.transform.localScale = new Vector3(1f / stretch.x, 1f / stretch.y, 1f / stretch.z);
            var art = Decor(holder, kitName, kitName, at, yaw, scale);
            HideRenderer(box);
            return art;
        }

        // ---- The Lucky Strike: firelight and lamp pools inside (its own warm look is the "tavern" area look) ----

        private static void LuckyStrikeInterior(GameObject lights, GameObject dressing)
        {
            // The hearth's glow at the back of the taproom, and a lamp over each table. Only the hearth casts shadows:
            // a few point-light shadows cost a lot on High (DD-1 item 6).
            InteriorLight(lights, "Lucky Strike Hearth Glow", new Vector3(21.4f, 0.9f, 12.2f), new Color(1f, 0.55f, 0.25f), 7f, 2.2f, true);
            InteriorLight(lights, "Lucky Strike Lamp West", new Vector3(14.5f, 2.6f, 9f), new Color(1f, 0.72f, 0.42f), 5f, 1.6f, false);
            InteriorLight(lights, "Lucky Strike Lamp East", new Vector3(19.5f, 2.6f, 8.5f), new Color(1f, 0.72f, 0.42f), 5f, 1.6f, false);
            InteriorLight(lights, "Lucky Strike Bar Lamp", new Vector3(17f, 2.4f, 12.8f), new Color(1f, 0.7f, 0.4f), 4.5f, 1.3f, false);
            DecorIfHere(dressing, "lantern_hanging", "Lamp over the west table", new Vector3(14.5f, 2.35f, 9f));
            DecorIfHere(dressing, "lantern_hanging", "Lamp over the east table", new Vector3(19.5f, 2.35f, 8.5f));
        }

        private static void InteriorLight(GameObject parent, string name, Vector3 at, Color color, float range, float intensity, bool shadows)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent.transform, false);
            light.transform.position = at;
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            light.gameObject.AddComponent<Crpg.Unity.World.LightFlicker>();
        }
    }
}
