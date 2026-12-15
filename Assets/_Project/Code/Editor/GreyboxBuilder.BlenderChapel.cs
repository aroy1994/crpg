using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Unity.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Crpg.Editor
{
    /// <summary>
    /// AA-2: the Chapel of St. Wendel dressed with the Blender chapel kit (Y-1's import; sizes and pivots in
    /// docs/art/blender-models.md and Tools/Blender/Models/chapel-interior/README.md).
    /// The rule from T-2 still holds: every greybox piece that blocks keeps its collider, name and place. The greybox
    /// walls and floor stay as unseen blockers and the kit is what you see; furniture that is swapped (the altar table,
    /// the bench) gets a new box collider of its own. The room, the spawn points, the door, the people and the lore
    /// texts are where BuildChapel put them.
    /// The game camera looks north-east (yaw 45), so the south and west walls are the kit's low cut-away pieces and the
    /// north and east walls stand full height; there is no roof (the kit's truss bay carries its slates, which would
    /// hide the whole nave). Nothing here can stand between the camera and the party, so nothing needs a Fadeable.
    /// The model files are on the laptop only: without them the chapel is left as greybox, with a warning.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        /// <summary>Every kit piece is a child of this object (under Environment, so solid pieces shape the NavMesh). ChapelKitSceneTests finds it by name.</summary>
        private const string ChapelKitRootName = "Chapel Kit";

        /// <summary>In a solid piece's name when a lore text lies on it (ChapelKitSceneTests lets that text sit on it).</summary>
        private const string ChapelKitBookRest = "(book rest)";

        private const string ChapelKitSet = "chapel-interior";
        private const string ChapelKitSunSet = "sun-artifacts";
        private const string ChapelKitShrineSet = "sun-shrine-and-guild-sign";
        private const string ChapelKitClutterSet = "clutter";

        /// <summary>The kit's walls are 0.6 m thick on the same centre lines as the greybox walls (inner faces at x = ±4, z = ±9).</summary>
        private const float ChapelKitWallX = 4.3f;
        private const float ChapelKitWallZ = 9.3f;

        /// <summary>The flagstones are 0.08 m thick with their pivot underneath: sunk so their top is the floor everyone walks on.</summary>
        private const float ChapelKitFloorY = -0.08f;

        /// <summary>Top of the altar cloth, the offering table's runner, a pew seat and a stool (from the kit's build scripts).</summary>
        private const float ChapelKitAltarTop = 0.985f;
        private const float ChapelKitTableTop = 0.906f;
        private const float ChapelKitSeatTop = 0.45f;

        /// <summary>Where a candle stand's wick is: the pan at 1.29 m plus a 0.24 m candle.</summary>
        private const float ChapelKitFlameHeight = 1.58f;

        private static void ChapelBlenderKit(GameObject env, GameObject props)
        {
            if (ChapelKitModel(ChapelKitSet, "chapel_wall_plain") == null)
            {
                Debug.LogWarning("AA-2: the Blender chapel kit isn't in Art/Generated/Blender (the model files are laptop-only): Chapel_StWendel keeps its greybox.");
                return;
            }

            var kit = new GameObject(ChapelKitRootName);
            kit.transform.SetParent(env.transform, false);

            ChapelKitShell(env, kit);
            ChapelKitDoor(env);
            ChapelKitSanctuary(kit, props);
            ChapelKitNave(kit, props);
            ChapelKitReadables(kit, props);
            ChapelKitClutter(kit);
        }

        // ---- Walls and floor ----

        private static void ChapelKitShell(GameObject env, GameObject kit)
        {
            // The greybox walls and floor go on blocking and carrying the NavMesh, unseen. The warm glass boxes go: the
            // lancet walls have their own windows.
            foreach (var name in new[] { "Nave Floor", "West Wall", "East Wall", "North Wall", "South Wall West", "South Wall East" })
            {
                foreach (var old in ChapelKitOld(env, name, 1))
                {
                    HideRenderer(old);
                }
            }

            foreach (var window in ChapelKitOld(env, "Window", 6))
            {
                Object.DestroyImmediate(window);
            }

            // Flagstones: 2 m tiles over the 8 x 18 m nave.
            for (var x = -3f; x <= 3f; x += 2f)
            {
                for (var z = -8f; z <= 8f; z += 2f)
                {
                    ChapelKitPiece(kit, ChapelKitSet, "chapel_floor_flagstone", $"{x:0} {z:0}", new Vector3(x, ChapelKitFloorY, z));
                }
            }

            // North (far) wall, full height: a chancel arch in the middle with the apse behind it. At yaw 0 a wall's
            // outer face looks north (+Z), which is what this wall needs.
            ChapelKitWallRun(kit, "North", new Vector3(-4f, 0f, ChapelKitWallZ), Vector3.right, 0f, 1f,
                "chapel_wall_plain_2m", "chapel_arcade_bay", "chapel_wall_plain_2m");

            // The apse opens off the arch: its open side on the wall's outer face, bulging north. Nobody walks in (the
            // greybox north wall still blocks); it is there to be seen through the arch, behind the altar.
            const float apseZ = 9.55f;
            ChapelKitPiece(kit, ChapelKitSet, "chapel_apse", null, new Vector3(0f, 0f, apseZ));
            ChapelKitPiece(kit, ChapelKitSet, "chapel_floor_flagstone", "apse west", new Vector3(-0.9f, ChapelKitFloorY, 10f), 0f, new Vector3(0.9f, 1f, 1f));
            ChapelKitPiece(kit, ChapelKitSet, "chapel_floor_flagstone", "apse east", new Vector3(0.9f, ChapelKitFloorY, 10f), 0f, new Vector3(0.9f, 1f, 1f));
            ChapelKitPiece(kit, ChapelKitSet, "chapel_floor_flagstone", "apse end", new Vector3(0f, ChapelKitFloorY, 11.3f), 0f, new Vector3(0.85f, 1f, 0.3f));

            // East (far) wall, full height, three lancets. It runs past both end walls (z -9.6 to 9.6) to close the
            // corners, so its seven pieces (20 m) are drawn in by 4 %.
            ChapelKitWallRun(kit, "East", new Vector3(ChapelKitWallX, 0f, -9.6f), Vector3.forward, 90f, 19.2f / 20f,
                "chapel_wall_plain_2m", "chapel_wall_lancet", "chapel_wall_plain_2m", "chapel_wall_lancet", "chapel_wall_plain_2m", "chapel_wall_lancet", "chapel_wall_plain_2m");

            // West (near) wall: the low cut-away pieces, so the camera sees over it. z -9 to 9.6: 18 m of pieces let out by 3 %.
            ChapelKitWallRun(kit, "West", new Vector3(-ChapelKitWallX, 0f, -9f), Vector3.forward, 270f, 18.6f / 18f,
                "chapel_wall_plain_low", "chapel_wall_plain_low", "chapel_wall_plain_low", "chapel_wall_plain_low", "chapel_wall_plain_2m_low");

            // South (near) wall, low, with the doorway in the middle (its steps on the outside). The two 4 m pieces are
            // drawn in to 3.6 m: the west one reaches the corner, the east one ends inside the east wall.
            var low = new Vector3(0.9f, 1f, 1f);
            ChapelKitPiece(kit, ChapelKitSet, "chapel_wall_plain_low", "South west", new Vector3(-2.8f, 0f, -ChapelKitWallZ), 180f, low);
            ChapelKitPiece(kit, ChapelKitSet, "chapel_wall_doorway_low", "South", new Vector3(0f, 0f, -ChapelKitWallZ), 180f);
            ChapelKitPiece(kit, ChapelKitSet, "chapel_wall_plain_low", "South east", new Vector3(2.8f, 0f, -ChapelKitWallZ), 180f, low);

            // The kit's walls have no end faces. Three ends show from the game camera: each gets a plain cap, and the
            // two full-height ones a buttress against it (its flat back goes on the wall; it stands out along its +Z).
            var wash = Surface("Chapel Whitewash", new Color(0.76f, 0.74f, 0.72f));
            ChapelKitCap(kit, "Wall End North-West", new Vector3(-4.02f, 2.25f, ChapelKitWallZ), new Vector3(0.04f, 4.5f, 0.6f), wash);
            ChapelKitPiece(kit, ChapelKitSet, "chapel_buttress", "North-west", new Vector3(-4f, 0f, ChapelKitWallZ), 270f);
            ChapelKitCap(kit, "Wall End South-East", new Vector3(ChapelKitWallX, 2.25f, -9.62f), new Vector3(0.6f, 4.5f, 0.04f), wash);
            ChapelKitPiece(kit, ChapelKitSet, "chapel_buttress", "South-east", new Vector3(ChapelKitWallX, 0f, -9.6f), 180f);
            ChapelKitCap(kit, "Wall End South-West", new Vector3(-4.62f, 0.45f, -ChapelKitWallZ), new Vector3(0.04f, 0.9f, 0.7f), wash);
        }

        /// <summary>
        /// The way out keeps its name, place, click box and Interactable (Z-4: it never fades); the timber block that
        /// stood for the door becomes the kit's door leaf, closed in the low doorway.
        /// </summary>
        private static void ChapelKitDoor(GameObject env)
        {
            var exit = ChapelKitOld(env, "Exit Door to Old Dell", 1).FirstOrDefault();
            if (exit == null)
            {
                return;
            }

            // The block was a scaled cube: the size moves onto the collider, so the door under it isn't stretched.
            var size = exit.transform.localScale;
            exit.transform.localScale = Vector3.one;
            exit.GetComponent<BoxCollider>().size = size;
            Object.DestroyImmediate(exit.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(exit.GetComponent<MeshFilter>());

            // The leaf's pivot is the foot of its hinge edge and it stands on the 0.2 m sill. Turned to the south wall
            // (yaw 180) it runs from the pivot towards +X, its strapped outer face to the outside.
            ChapelKitPiece(exit, ChapelKitSet, "chapel_door", null, new Vector3(-0.58f, 0.2f, -ChapelKitWallZ), 180f, null, false);
        }

        // ---- The altar end ----

        private static void ChapelKitSanctuary(GameObject kit, GameObject props)
        {
            // The altar stands where the table did, facing the nave (furniture faces +Z at yaw 0).
            foreach (var old in ChapelKitOld(props, "Altar", 1))
            {
                Object.DestroyImmediate(old);
            }

            var altarAt = new Vector3(0f, 0f, 7.6f);
            var altar = ChapelKitPiece(kit, ChapelKitSet, "chapel_altar", null, altarAt, 180f);
            ChapelKitSolid(altar, new Vector3(0f, 0.5f, 0f), new Vector3(1.8f, 1f, 0.83f));
            ChapelKitPiece(kit, ChapelKitSet, "chapel_sun_relief", "altar front", altarAt + new Vector3(0f, 0.7f, -0.43f), 180f);

            // On the altar (its own two candlesticks are at x = ±0.35): the standing Sun plaque at the back, the chalice
            // before it, an open book to one side.
            ChapelKitPiece(kit, ChapelKitSunSet, "sun_plaque_standing", "altar", new Vector3(0f, ChapelKitAltarTop, 7.78f), 180f, null, false);
            ChapelKitPiece(kit, ChapelKitSunSet, "sun_chalice", "altar", new Vector3(0f, ChapelKitAltarTop, 7.45f), 180f, null, false);
            ChapelKitPiece(kit, ChapelKitClutterSet, "book_open", "altar", new Vector3(0.62f, ChapelKitAltarTop, 7.5f), 0f, null, false);

            // Two candle stands flank the altar; the two old candle clusters on the table give them their light.
            var stands = new[] { new Vector3(-1.25f, 0f, 8.3f), new Vector3(1.25f, 0f, 8.3f) };
            ChapelKitCandleStands(kit, "altar", stands, ChapelKitOld(props, "Altar Candles", 2));

            // On the north wall either side of the arch: the Sun (the wall emblem from the shrine set, its back to the
            // plaster) and St. Wendel's pick, which hung where the arch now opens.
            ChapelKitPiece(kit, ChapelKitShrineSet, "sun_emblem", "north wall", new Vector3(-3f, 2.9f, 9.05f), 180f);
            foreach (var pick in ChapelKitOld(props, "St. Wendel's Pick", 1))
            {
                pick.transform.position = new Vector3(3f, 2.6f, 8.95f);
            }

            // Two pews pushed back against the north wall, out of the way of the cots (the sitter looks along +Z at yaw 0).
            foreach (var x in new[] { -2.8f, 2.8f })
            {
                var pew = ChapelKitPiece(kit, ChapelKitSet, "chapel_pew", x < 0f ? "north-west" : "north-east", new Vector3(x, 0f, 8.65f), 180f);
                ChapelKitSolid(pew, new Vector3(0f, 0.45f, -0.01f), new Vector3(2f, 0.9f, 0.54f));
            }
        }

        // ---- The nave ----

        private static void ChapelKitNave(GameObject kit, GameObject props)
        {
            // The bench went across the aisle a hand's breadth from the last cots, leaving 0.9 m either side of it: too
            // tight for the NavMesh, so the altar end hung on that gap. The pew that takes its place stands along the
            // aisle with its back to the east cots: 2.2 m stays clear on its west side and 1.9 m between it and the
            // altar. The sermon (Z-5) is still at its spot, which is now this pew's seat.
            foreach (var old in ChapelKitOld(props, "Bench", 1))
            {
                Object.DestroyImmediate(old);
            }

            var pew = ChapelKitPiece(kit, ChapelKitSet, "chapel_pew", "aisle " + ChapelKitBookRest, new Vector3(0.74f, 0f, 4.3f), 270f);
            ChapelKitSolid(pew, new Vector3(0f, 0.45f, -0.01f), new Vector3(2f, 0.9f, 0.54f));

            // By the door: the font to the west, the offering table to the east (clear of the firewood and the door spawn).
            var font = ChapelKitPiece(kit, ChapelKitSet, "chapel_font", null, new Vector3(-2.8f, 0f, -7.9f));
            ChapelKitSolid(font, new Vector3(0f, 0.465f, 0f), new Vector3(0.83f, 0.93f, 0.83f));
            var tableAt = new Vector3(1.95f, 0f, -8.5f);
            var table = ChapelKitPiece(kit, ChapelKitSet, "chapel_offering_table", null, tableAt);
            ChapelKitSolid(table, new Vector3(0f, 0.49f, 0f), new Vector3(1.2f, 0.98f, 0.62f));

            // On the table, beside its own bowl (local x 0.2) and plate (local x -0.33): the reliquary casket and the
            // censer. The censer's pivot is the top of its chains (it hangs 0.45 m), so it is set that far above the cloth.
            ChapelKitPiece(kit, ChapelKitSunSet, "sun_casket", "offering table", tableAt + new Vector3(0.43f, ChapelKitTableTop, -0.18f), 0f, null, false);
            ChapelKitPiece(kit, ChapelKitSunSet, "sun_censer", "offering table", tableAt + new Vector3(-0.06f, ChapelKitTableTop + 0.45f, -0.1f), 0f, null, false);

            // Candle stands between the cots take the light of the three old candle clusters. The third cluster stood
            // inside the last west cot; its stand is in the gap south of that cot.
            var stands = new[] { new Vector3(-3.5f, 0f, -4.3f), new Vector3(3.5f, 0f, 2.5f), new Vector3(-3.5f, 0f, 2.5f) };
            ChapelKitCandleStands(kit, "nave", stands, ChapelKitOld(props, "Candles", 3));
        }

        /// <summary>
        /// The texts to read keep their spots (Z-5); what they rest on becomes kit furniture. The primer lies on the
        /// lectern, Father Tobin's commonplace book on a writing desk, the sermon on the aisle pew, and the Miners'
        /// Prayer hangs on a board, because the west wall is cut down to 0.9 m and it would float.
        /// </summary>
        private static void ChapelKitReadables(GameObject kit, GameObject props)
        {
            var library = GameObject.Find("Library");
            if (library == null)
            {
                Debug.LogWarning("AA-2: no Library root in the chapel: the lore texts keep their plain stands.");
            }
            else
            {
                // The plain stands stay as click blockers under Library; only their look goes.
                foreach (var stand in new[] { "Stand A Little Primer of the Seven Saints", "Stand Father Tobin's Commonplace Book" })
                {
                    foreach (var old in ChapelKitOld(library, stand, 1))
                    {
                        HideRenderer(old);
                    }
                }

                // The sermon was 0.25 m above the old bench's seat. Same spot, lowered onto the pew's seat.
                var sermon = library.transform.Find("Ashen Sermon (from Rook's arrival)/Book Sermon on Honest Ash");
                if (sermon != null)
                {
                    sermon.position = new Vector3(sermon.position.x, ChapelKitSeatTop + 0.02f, sermon.position.z);
                }
                else
                {
                    Debug.LogWarning("AA-2: the sermon's text wasn't found in the chapel's Library.");
                }
            }

            // The primer (1.9, 1.1, 7.2): a lectern, its reader's side to the south so the camera sees the sloped top.
            var lectern = ChapelKitPiece(kit, ChapelKitSet, "chapel_lectern", "primer " + ChapelKitBookRest, new Vector3(1.9f, 0f, 7.2f), 180f);
            ChapelKitSolid(lectern, new Vector3(0f, 0.6f, 0f), new Vector3(0.6f, 1.19f, 0.51f));

            // The commonplace book (3.3, 0.95, 6.4, yaw 20): Father Tobin's slant-top desk, its front to the room, and his stool.
            var desk = ChapelKitPiece(kit, ChapelKitClutterSet, "writing_desk", "Father Tobin's " + ChapelKitBookRest, new Vector3(3.3f, 0f, 6.4f), 200f);
            ChapelKitSolid(desk, new Vector3(0f, 0.5f, 0f), new Vector3(0.9f, 1f, 0.53f));
            ChapelKitPiece(kit, ChapelKitClutterSet, "stool", "Father Tobin's", new Vector3(3.08f, 0f, 5.79f), 15f);

            // The Miners' Prayer (-3.9, 1.6, 6.6): laid flat to the wall, on a timber board that stands on the floor. Its
            // width and depth change places rather than the sheet being turned, so its developer label still faces the camera.
            foreach (var prayer in ChapelKitOld(props, "Readable Miners' Prayer", 1))
            {
                var size = prayer.transform.localScale;
                prayer.transform.localScale = new Vector3(size.z, size.y, size.x);
            }

            var board = Box(kit, "Prayer Board", new Vector3(-3.92f, 1.1f, 6.6f), new Vector3(0.06f, 2.2f, 0.9f), Mat("Timber", new Color(0.4f, 0.29f, 0.2f)));
            Object.DestroyImmediate(board.GetComponent<Collider>());
        }

        /// <summary>
        /// Small things for a chapel turned sickroom. None has a collider and all stand in the gaps between the cots
        /// beyond their feet (|x| over 2.3), on furniture or against a wall, so the aisle stays as wide as it was.
        /// The cots themselves are still the T-2 kit's: the Blender sets have a rolled bedroll but no cot or bed.
        /// </summary>
        private static void ChapelKitClutter(GameObject kit)
        {
            void Small(string piece, string label, float x, float y, float z, float yaw = 0f) =>
                ChapelKitPiece(kit, ChapelKitClutterSet, piece, label, new Vector3(x, y, z), yaw, null, false);

            // West side, south to north.
            Small("stool", "west 1", -2.4f, 0f, -4.4f);
            Small("bowl_clay", "west 1", -2.4f, ChapelKitSeatTop, -4.4f);
            Small("bucket", "west 1", -3.1f, 0f, -3.4f, 40f);
            Small("bedroll", "west 1", -3.3f, 0f, -5.1f, 20f);
            Small("basin_stone", "west 2", -3.2f, 0f, -0.9f);
            Small("jug_clay", "west 2", -2.75f, 0f, -0.55f, 130f);
            Small("bedroll", "west 2", -3.4f, 0f, -1.7f, 80f);
            Small("stool", "west 3", -2.6f, 0f, 2.2f, 30f);
            Small("candlestick_iron", "west 3", -2.6f, ChapelKitSeatTop, 2.2f);
            Small("backpack", "west 3", -3.3f, 0f, 3.2f, 40f);

            // East side. Inquisitor Rook stands at (2, -0.6) once he has come: that gap's things keep to the wall.
            Small("bucket", "east 1", 3.2f, 0f, -4.9f, 200f);
            Small("satchel", "east 1", 2.7f, 0f, -3.5f, 150f);
            Small("bedroll", "east 1", 3.4f, 0f, -3.7f, 100f);
            Small("stool", "east 2", 3.3f, 0f, -1.6f, 60f);
            Small("herb_bundle", "east 2", 3.3f, ChapelKitSeatTop, -1.6f, 70f);
            Small("jug_stoneware", "east 2", 3.5f, 0f, -0.2f);
            Small("bedroll", "east 3", 3.3f, 0f, 1.8f, 350f);
            Small("bowl_wood", "east 3", 2.9f, 0f, 3.3f);

            // Father Tobin's corner, and books left on the north-east pew (its seat is 0.04 m north of its pivot here).
            Small("chest_wood", "Father Tobin's", 3.62f, 0f, 7.7f, 270f);
            Small("book_stack", "pew", 2.4f, ChapelKitSeatTop, 8.61f, 10f);
            Small("book_clasped", "pew", 3.1f, ChapelKitSeatTop, 8.59f, 30f);
        }

        // ---- Helpers ----

        private static GameObject ChapelKitModel(string set, string piece) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{BlenderModelsImporter.TargetRoot}/{set}/Models/{piece}.fbx");

        /// <summary>
        /// Places one of Y-1's models (not a KitLibrary prefab: those would lose the baked painted material). The model
        /// keeps its LOD group and has no collider. Position and yaw are the world's; <paramref name="scale"/> stretches
        /// along the piece's own axes (x is a wall's length).
        /// </summary>
        private static GameObject ChapelKitPiece(GameObject parent, string set, string piece, string label, Vector3 at, float yaw = 0f, Vector3? scale = null, bool batch = true)
        {
            var model = ChapelKitModel(set, piece);
            if (model == null)
            {
                throw new InvalidOperationException($"No Blender model '{piece}' in {BlenderModelsImporter.TargetRoot}/{set}/Models: run CRPG > Art > Import Blender Models.");
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(model, parent.transform);
            go.name = string.IsNullOrEmpty(label) ? piece : $"{piece} ({label})";
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = scale ?? Vector3.one;
            if (batch)
            {
                // Walls, floor and furniture never move: let Unity batch them. Small table things and the door (which
                // brightens under the pointer) are left out.
                foreach (var part in go.GetComponentsInChildren<Transform>())
                {
                    GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic);
                }
            }

            return go;
        }

        /// <summary>
        /// A straight run of wall pieces laid end to end from <paramref name="start"/> along <paramref name="along"/>.
        /// A piece is 4 m long, or 2 m when its name says so; <paramref name="stretch"/> scales every length.
        /// </summary>
        private static void ChapelKitWallRun(GameObject kit, string label, Vector3 start, Vector3 along, float yaw, float stretch, params string[] pieces)
        {
            var at = start;
            for (var i = 0; i < pieces.Length; i++)
            {
                var length = (pieces[i].Contains("_2m") ? 2f : 4f) * stretch;
                ChapelKitPiece(kit, ChapelKitSet, pieces[i], $"{label} {i + 1}", at + (along * (length / 2f)), yaw, new Vector3(stretch, 1f, 1f));
                at += along * length;
            }
        }

        /// <summary>A plain plaster face over a wall piece's open end. No collider: the greybox wall behind it blocks.</summary>
        private static void ChapelKitCap(GameObject kit, string name, Vector3 center, Vector3 size, Material material)
        {
            var cap = Box(kit, name, center, size, material);
            Object.DestroyImmediate(cap.GetComponent<Collider>());

            // It closes a wall that can never stand between the camera and the party.
            var fadeable = cap.GetComponent<Fadeable>();
            if (fadeable != null)
            {
                Object.DestroyImmediate(fadeable);
            }
        }

        /// <summary>The kit has no colliders (Y-1): furniture that should block gets one box, in the piece's own axes.</summary>
        private static void ChapelKitSolid(GameObject piece, Vector3 center, Vector3 size)
        {
            var box = piece.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        /// <summary>
        /// Candle stands, each a small carving obstacle so nobody walks through it. Each stand takes one old candle
        /// cluster's light (the cluster's model goes, its flickering light moves to the wick), so the chapel has the same
        /// lights as before. The kit's candles are unlit wax: a flame is a light, not part of the model.
        /// </summary>
        private static void ChapelKitCandleStands(GameObject kit, string label, IReadOnlyList<Vector3> stands, IReadOnlyList<GameObject> clusters)
        {
            for (var i = 0; i < stands.Count; i++)
            {
                var stand = ChapelKitPiece(kit, ChapelKitSet, "chapel_candle_stand", $"{label} {i + 1}", stands[i], i * 50f);
                var obstacle = stand.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.center = new Vector3(0f, 0.75f, 0f);
                obstacle.size = new Vector3(0.4f, 1.5f, 0.4f);
                obstacle.carving = true;
                obstacle.carveOnlyStationary = true;

                if (i >= clusters.Count)
                {
                    continue;
                }

                var cluster = clusters[i];
                if (PrefabUtility.IsPartOfPrefabInstance(cluster))
                {
                    PrefabUtility.UnpackPrefabInstance(cluster, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                }

                for (var c = cluster.transform.childCount - 1; c >= 0; c--)
                {
                    var child = cluster.transform.GetChild(c);
                    if (child.GetComponentInChildren<Light>() == null)
                    {
                        Object.DestroyImmediate(child.gameObject);
                    }
                    else
                    {
                        child.localPosition = Vector3.zero;
                    }
                }

                cluster.transform.SetPositionAndRotation(stands[i] + new Vector3(0f, ChapelKitFlameHeight, 0f), Quaternion.identity);
                cluster.transform.localScale = Vector3.one;
            }
        }

        /// <summary>The greybox pieces of that name directly under <paramref name="parent"/>, with a warning when BuildChapel no longer makes as many as this file expects.</summary>
        private static List<GameObject> ChapelKitOld(GameObject parent, string name, int expected)
        {
            var found = new List<GameObject>();
            foreach (Transform child in parent.transform)
            {
                if (child.name == name)
                {
                    found.Add(child.gameObject);
                }
            }

            if (found.Count != expected)
            {
                Debug.LogWarning($"AA-2: expected {expected} '{name}' under {parent.name} in the chapel, found {found.Count}.");
            }

            return found;
        }
    }
}
