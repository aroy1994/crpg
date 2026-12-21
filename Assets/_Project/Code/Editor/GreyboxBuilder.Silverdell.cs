using System.Collections.Generic;
using Crpg.Unity.Art;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using Crpg.Unity.World;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Editor
{
    /// <summary>
    /// M8a: Silverdell as one scene (120 x 80 units, 1 unit = 5 ft). Old Dell to the west, the Diggings to the east
    /// with the mine gate against the hill, and the outskirts along the south: the road to Ravensmoor, the edge of
    /// the deep woods and the Grey Company camp.
    /// T-2: dressed with the Blender kit: kit buildings (with their own colliders) where the boxes stood, a painted
    /// ground that rises into hills past the edges, dusk grading, chimney smoke, a campfire, and townsfolk.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        public const string SilverdellRoadSpawn = "silverdell.road";
        public const string SilverdellMineGateSpawn = "silverdell.mine-gate";

        public const string OutfitterId = "merchant.silverdell-outfitter";

        private static readonly Rect SilverdellBounds = new Rect(-60f, -40f, 120f, 80f);

        /// <summary>Roads and bare yards, painted into the ground (and kept clear of scattered grass).</summary>
        private static readonly (Rect rect, Color color, float feather)[] SilverdellPaths =
        {
            (new Rect(-60f, -2.5f, 112f, 5f), new Color(0.42f, 0.34f, 0.25f), 1.6f),     // main street
            (new Rect(-3f, -40f, 6f, 42f), new Color(0.42f, 0.35f, 0.26f), 1.6f),        // Ravensmoor road
            (new Rect(40f, 2f, 6f, 16f), new Color(0.36f, 0.3f, 0.23f), 1.4f),           // mine track
            (new Rect(40f, 13f, 12f, 10f), new Color(0.34f, 0.29f, 0.23f), 2f),          // gate yard
            (new Rect(-8f, -16f, 58f, 12f), new Color(0.37f, 0.3f, 0.22f), 3f),          // the Diggings' trodden mud
            (new Rect(-47.5f, 2f, 3f, 15f), new Color(0.5f, 0.46f, 0.4f), 0.8f),         // manor drive (gravel)
            (new Rect(-23f, 2f, 2.5f, 17f), new Color(0.44f, 0.37f, 0.28f), 0.8f),       // chapel path
            (new Rect(4.8f, 2f, 2.5f, 16f), new Color(0.44f, 0.37f, 0.28f), 0.8f),       // counting-house path
            (new Rect(24.8f, 2f, 2.5f, 19f), new Color(0.44f, 0.37f, 0.28f), 0.8f),      // guildhall path
            (new Rect(11f, 2f, 12f, 4f), new Color(0.4f, 0.33f, 0.24f), 1f),             // Lucky Strike front
            (new Rect(3f, -31.5f, 18f, 3f), new Color(0.42f, 0.35f, 0.26f), 1.2f),       // track to the camp
            (new Rect(21f, -37f, 14f, 14f), new Color(0.38f, 0.32f, 0.24f), 2.5f),       // camp ground
            // X-3: worn footpaths: across the green to the well, and up to the cottages' doors.
            (new Rect(-30.6f, -11f, 1.4f, 8.5f), new Color(0.4f, 0.36f, 0.25f), 1f),
            (new Rect(-30.7f, 2f, 1.4f, 5f), new Color(0.4f, 0.36f, 0.25f), 0.9f),
            (new Rect(-14.7f, 2f, 1.4f, 5.5f), new Color(0.4f, 0.36f, 0.25f), 0.9f),
            (new Rect(-16.7f, -8.5f, 1.4f, 6f), new Color(0.4f, 0.36f, 0.25f), 0.9f),
        };

        private static void BuildSilverdell()
        {
            var scene = StartScene(SceneNames.Silverdell);
            var template = TemplateRoots(scene);
            // U-3 (owner): the town at dusk, brighter: more sky fill and a higher sun; the warmth stays in the color.
            SetLighting(new Color(1f, 0.72f, 0.5f), 1.15f, new Vector3(32f, -55f, 0f),
                new Color(0.52f, 0.54f, 0.66f), new Color(0.4f, 0.37f, 0.38f), new Color(0.2f, 0.18f, 0.16f), new Color(0.34f, 0.32f, 0.35f), 0.0035f);

            var env = Root("Environment");
            var grass = Mat("Town Grass", new Color(0.3f, 0.35f, 0.24f));
            var mud = Mat("Town Mud", new Color(0.33f, 0.27f, 0.2f));
            var green = Mat("Village Green", new Color(0.36f, 0.45f, 0.27f));
            var stone = Mat("Town Stone", new Color(0.5f, 0.48f, 0.45f));
            var timber = Mat("Timber", new Color(0.4f, 0.29f, 0.2f));
            var rock = Mat("Hill Rock", new Color(0.36f, 0.35f, 0.34f));
            var dark = Mat("Mine Mouth", new Color(0.04f, 0.04f, 0.05f));

            // The flat floor still carries the collider and NavMesh; the painted ground over it is what you see.
            HideRenderer(Floor(env, "Ground", SilverdellBounds, grass));
            var dressing = Root("Dressing");
            // FF-0: the painted ground now covers the whole Dell valley (the town's own lift inside the town, as before).
            PaintedGround(dressing, "Ground-Silverdell", ValleyBounds, 30f, ValleyPaint, ValleyLift);
            // X-3: cobbles in Old Dell: its stretch of the main street and the chapel's forecourt.
            Cobbles(dressing, "Cobbles-OldDell-Street", new Rect(-60f, -2.9f, 51f, 5.8f));
            Cobbles(dressing, "Cobbles-Chapel-Forecourt", new Rect(-28.5f, 14.5f, 10f, 5f));
            var labels = Root("Labels");
            var people = Root("People");
            var spawns = Root("Spawn Points");
            var areas = Root("Areas");
            var lights = Root("Lights");
            var life = Root("Life");
            Grade(lights, ArtLookTestBuilder.TownProfilePath);

            // Roads: the main street east-west, the Ravensmoor road south, and the track to the mine gate (painted
            // into the ground now; the strips stay, unseen, so the layout reads the same in the editor's hierarchy).
            HideRenderer(Strip(env, "Main Street", new Rect(-60f, -2.5f, 112f, 5f), mud));
            HideRenderer(Strip(env, "Ravensmoor Road", new Rect(-3f, -40f, 6f, 42f), mud));
            HideRenderer(Strip(env, "Mine Track", new Rect(40f, 2f, 6f, 16f), mud));
            HideRenderer(Strip(env, "Gate Yard", new Rect(40f, 13f, 12f, 10f), mud));
            HideRenderer(Strip(env, "Diggings Mud", new Rect(-8f, -16f, 58f, 12f), mud, 0.015f));

            // ---- Old Dell ----
            HideRenderer(Strip(env, "Village Green", new Rect(-42f, -16f, 20f, 12f), green, 0.03f));
            Kit(env, "tree_b", "Tree", new Vector3(-35f, 0f, -12.5f), 40f, 1.2f);
            Kit(env, "well", "Well", new Vector3(-29.5f, 0f, -12.5f), 15f);
            Kit(env, "bench", "Bench", new Vector3(-37.5f, 0f, -7.5f), 80f);
            Kit(env, "bench", "Bench", new Vector3(-25f, 0f, -14.5f), 10f);
            Decor(env, "banner_pole", "Green Banner", new Vector3(-23.5f, 0f, -5f), 200f);
            PlaceLabel(labels, "Village green", new Vector3(-32f, 7f, -10f));
            // T-4 review: Rook holds his hearings in Father Tobin's chapel; between them he stands at its door.
            // 4c fix 10: a Cleared verdict sends Rook home after the ending.
            LatePerson(Gate(people, "Rook (unless cleared)", "flag.m7-rook-cleared", false), "Inquisitor Rook", new Vector3(-18.5f, 0f, 20.5f), "Silverdell_Rook", new Color(0.15f, 0.12f, 0.12f), "flag.rook-arrived");

            Kit(env, "thorne_manor", "Thorne Manor", new Vector3(-46f, 0f, 24.5f), 180f);
            StoneWall(env, "Manor Wall West", new Vector3(-54f, 0f, 14f), 12f, stone);
            StoneWall(env, "Manor Wall East", new Vector3(-36f, 0f, 12f), 8f, stone);
            PlaceLabel(labels, "Thorne Manor", new Vector3(-46f, 14f, 24f), 1.3f, lockedDoor: true);
            Person(people, "Lady Elinor Thorne", new Vector3(-46f, 0f, 16.5f), "Silverdell_LadyThorne", new Color(0.35f, 0.18f, 0.32f));

            Kit(env, "chapel_st_wendel", "Chapel of St. Wendel", new Vector3(-22f, 0f, 26f), 90f);
            Decor(env, "candle_cluster", "Chapel Candles", new Vector3(-20.6f, 0f, 19.6f));
            PlaceLabel(labels, "Chapel of St. Wendel", new Vector3(-22f, 16f, 26f), 1.2f);
            // Z-4 (R5-25): one door. The way in used to be a second slab beside the chapel's own door (which did
            // nothing, with Father Tobin standing in front of it); now the way in is the chapel's own door, in the
            // middle of the south gable, and Father Tobin stands to one side of it.
            Person(people, "Father Tobin", new Vector3(-20.2f, 0f, 18.5f), "Silverdell_FatherTobin", new Color(0.3f, 0.28f, 0.24f));
            Spawn(spawns, SilverdellChapelSpawn, new Vector3(-22f, 0f, 17.2f), 180f);
            DoorArt(Exit(env, "Chapel door", new Vector3(-22f, 1.4f, 20.1f), new Vector3(1.8f, 2.8f, 0.5f), SceneNames.Chapel, ChapelDoorSpawn, timber), 180f); // DD-1
            ReadSpot(env, "List of the Dead", new Vector3(-27f, 1.4f, 19.9f), "Read_ChapelList", "notice_sheet", 3f);

            // PT-3 #4: the mill stands on its own race in the valley, south-west of the green (GreyboxBuilder.DellMill.cs).
            DellMill(env, labels);
            Label(labels, "OLD DELL", new Vector3(-36f, 16f, 6f), 2.2f, new Color(0.85f, 0.8f, 0.6f));

            // Cottages around Old Dell, with a little yard each.
            Kit(env, "house_small_a", "Cottage", new Vector3(-30f, 0f, 8.5f), 180f);
            Kit(env, "house_small_b", "Cottage", new Vector3(-14f, 0f, 9f), 180f);
            Kit(env, "house_long", "Cottage", new Vector3(-9f, 0f, 27f), 180f);
            Kit(env, "house_small_a", "Cottage", new Vector3(-16f, 0f, -10f));
            Kit(env, "house_small_b", "Cottage", new Vector3(-52f, 0f, -10f));
            Kit(env, "house_small_b", "Cottage", new Vector3(-31f, 0f, 36f), 180f);
            for (var i = 0; i < 3; i++)
            {
                Kit(env, "fence_section", "Fence", new Vector3(-33f + (i * 3f), 0f, 13f));
                Kit(env, "fence_section", "Fence", new Vector3(-19f + (i * 3f), 0f, -14.5f));
            }

            Kit(env, "firewood_stack", "Firewood", new Vector3(-25.5f, 0f, 9f), 90f);
            Kit(env, "trough", "Trough", new Vector3(-17.5f, 0f, -5.4f));
            Person(people, "Hettie Larch", new Vector3(-20f, 0f, -5f), "Silverdell_HettieLarch", new Color(0.55f, 0.5f, 0.42f));

            // ---- The Diggings ----
            // The Lucky Strike is open at the front so the party can walk in and rest (its prefab blocks only the back,
            // the sides and the bar).
            Kit(env, "lucky_strike", "Lucky Strike", new Vector3(17f, 0f, 10f), 180f);
            Kit(env, "table", "Table 1", new Vector3(14.5f, 0f, 9f), 0f);
            Kit(env, "table", "Table 2", new Vector3(19.5f, 0f, 8.5f), 0f);
            foreach (var (x, z) in new[] { (14.5f, 8.1f), (14.5f, 9.9f), (19.5f, 7.6f), (19.5f, 9.4f) })
            {
                Decor(env, "bench", "Bench", new Vector3(x, 0f, z));
            }

            Kit(env, "hitching_rail", "Hitching Rail", new Vector3(11f, 0f, 4.2f));
            PlaceLabel(labels, "The Lucky Strike (rest here)", new Vector3(17f, 12f, 10f), 1.2f);
            Area(areas, "area.lucky-strike", new Vector3(17f, 1f, 10f), new Vector3(10f, 6f, 8f));
            Lamp(lights, "Lucky Strike Lamp", new Vector3(17f, 0f, 6.5f), new Color(1f, 0.7f, 0.4f), 10f, "bright");
            LuckyStrikeInterior(lights, env); // DD-1: firelight and lamp pools inside
            TavernStaff(people); // AA-1: the keeper and the cook behind the bar (only when their models are here)
            // Refused (M4), he goes down into the mine on his own: gone from town until M6.
            var vanceGate = Gate(people, "Vance (until refused)", "flag.vance-refused", false);
            LatePerson(vanceGate, "Magister Aurelian Vance", new Vector3(24f, 0f, 5f), "Silverdell_Vance", new Color(0.2f, 0.22f, 0.45f), "flag.vance-arrived");
            ReadSpot(env, "Notice Board", new Vector3(21.5f, 1.4f, 4.4f), "Read_NoticeBoard", "notice_sheets", 1.4f);

            Kit(env, "assay_house", "Assay House", new Vector3(32f, 0f, 9f), 180f);
            Person(people, "Master Ludo Brack", new Vector3(29.5f, 0f, 3.8f), "Silverdell_LudoBrack", new Color(0.4f, 0.36f, 0.3f));
            Kit(env, "barrel", "Barrel", new Vector3(36.2f, 0f, 5.4f));
            Kit(env, "barrel", "Barrel", new Vector3(36.9f, 0f, 6.3f));
            PlaceLabel(labels, "Assay house", new Vector3(32f, 8f, 9f), lockedDoor: true);

            Kit(env, "counting_house", "Fennimore Counting-House", new Vector3(6f, 0f, 26f), 180f);
            PlaceLabel(labels, "House Fennimore counting-house", new Vector3(6f, 13f, 25f), 1.1f, lockedDoor: true);
            Person(Gate(people, "Penn (until exposed in S2)", "flag.s2-penn-exposed", false), "Master Osric Penn", new Vector3(6f, 0f, 19.5f), "Silverdell_OsricPenn", new Color(0.55f, 0.45f, 0.2f));

            Kit(env, "guildhall", "Compact Guildhall", new Vector3(26f, 0f, 28.5f), 180f);
            PlaceLabel(labels, "Deepdelve Compact guildhall", new Vector3(26f, 13f, 27f), 1.1f, lockedDoor: true);
            Person(people, "Brunna Ironvein", new Vector3(26f, 0f, 21.5f), "Silverdell_Brunna", new Color(0.45f, 0.3f, 0.2f));
            // T-5: a miner saved in M3 back in town, by the Compact hall.
            Person(Gate(people, "Gil Haddow (if saved)", "flag.m3-gil-saved", true), "Gil Haddow", new Vector3(28.5f, 0f, 19.5f), "Silverdell_GilHaddow", new Color(0.4f, 0.33f, 0.25f));

            // X-3: proper stalls (Tools/Blender/build_market_stalls.py) in place of the kit's box stalls.
            // Z-4 (D21): two facing rows of four stalls with the Ravensmoor road as the lane between them, so the way
            // into town from the south runs through the market. A stall's counter faces the lane; its keeper stands
            // behind it. (At yaw 180 a stall faces +z, so 270 faces east and 90 faces west.)
            // QB-4: no two neighbours alike, each a little off true (GreyboxBuilder.Story.cs, MarketStalls).
            MarketRows(env);

            Decor(env, "market_goods", "Market Goods", new Vector3(-8f, 0f, -9.2f), 90f);
            Kit(env, "sack_pile", "Market Sacks", new Vector3(9.6f, 0f, -9.6f));
            Kit(env, "cart", "Handcart", new Vector3(12.5f, 0f, -13.5f), 30f);
            Decor(env, "banner_pole", "Market Banner", new Vector3(3.7f, 0f, -5.2f), 170f);
            PlaceLabel(labels, "Market", new Vector3(0f, 5f, MarketLane.z), 1f, 12f);

            // B-7: an outfitter at the first stall sells clothes that hide the Mark and replacement picks (merchant data).
            var outfitter = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            TestMovementSceneBuilder.Place(outfitter, people, "Nell Hesketh (Hesketh's Wares)", new Vector3(-MarketKeeperX, 1f, MarketRowZ(0)), new Vector3(0.8f, 1f, 0.8f), Mat("Person Maren", new Color(0.5f, 0.35f, 0.45f)));
            TestMovementSceneBuilder.Interactable(outfitter, InteractableKind.Merchant, "Hesketh's Wares", new string[0], merchantId: OutfitterId);
            Label(outfitter, "Hesketh's Wares", new Vector3(-MarketKeeperX, 2.8f, MarketRowZ(0)), 0.7f);
            DressPerson(outfitter, "Nell Hesketh (Hesketh's Wares)", new Color(0.32f, 0.3f, 0.3f));

            // T-9: three more shops for levels 1-3: a smith in the Diggings, the chapel's stores and an alchemist.
            Shop(people, "Ironvein Smithy", new Vector3(38f, 0f, -3f), "merchant.silverdell-smith", new Color(0.35f, 0.3f, 0.28f));
            // CC-0b: a picture sign for each shop that has one (Blender 2 props; no text, as in a town where few read).
            // The posts are dressing with no collider, set behind the counters, so nobody's path changes.
            ShopSign(env, "shop_sign_anvil", "Smithy Sign", new Vector3(35f, 0f, -3.4f), 0f);
            ShopSign(env, "shop_sign_sheaf", "Hesketh's Sign", new Vector3(-7f, 0f, -7f), 0f);
            ShopSign(env, "shop_sign_bottle", "Pike's Sign", new Vector3(7.6f, 0f, MarketRowZ(1)), 180f);
            ShopSign(env, "shop_sign_ray", "Chapel Stores Sign", new Vector3(-29.6f, 0f, 16.2f), 0f);
            Shop(people, "St. Wendel's Stores", new Vector3(-28f, 0f, 16.5f), "merchant.chapel-stores", new Color(0.4f, 0.4f, 0.42f));
            Shop(people, "Fennick's Alchemicals", new Vector3(12f, 0f, -7f), "merchant.diggings-alchemist", new Color(0.3f, 0.45f, 0.35f));
            // 4c fix 5: Goodwife Agna Pike, herbalist (Pike's Remedies): S3's last resort, wakeroot for sale.
            Person(people, "Goodwife Agna Pike", new Vector3(MarketKeeperX, 0f, MarketRowZ(1)), "Silverdell_AgnaPike", new Color(0.4f, 0.42f, 0.3f));

            var shacks = new[] { "shack_a", "shack_b", "lean_to" };
            for (var i = 0; i < 6; i++)
            {
                var x = 30f + ((i % 3) * 6f);
                var z = -13f + ((i / 3) * 6f);
                Kit(env, shacks[i % 3], $"Shack {i + 1}", new Vector3(x, 0f, z), i * 17f);
            }

            KeepOut(Kit(env, "tent_canvas", "Prospector's Tent", new Vector3(18.5f, 0f, -14.5f), 5f));
            KeepOut(Kit(env, "tent_large", "Store Tent", new Vector3(47f, 0f, -12f), 90f));
            Kit(env, "firewood_stack", "Firewood", new Vector3(44.5f, 0f, -7.5f), 20f);
            Kit(env, "signboard", "Diggings Sign", new Vector3(-6.5f, 0f, -4.6f), 0f);
            ReadSpot(env, "Ashen Proclamation", new Vector3(-4.6f, 1.4f, -4.6f), "Read_AshenProclamation", "notice_sheet", 3f);
            Label(labels, "THE DIGGINGS", new Vector3(20f, 16f, 0f), 2.2f, new Color(0.85f, 0.8f, 0.6f));

            // The mine gate, cut into the hill at the east edge: the hill box still blocks, the painted ground climbs over
            // it, and rock chunks frame the mouth under a big timber frame.
            HideRenderer(Box(env, "Hill", new Vector3(58f, 5f, 18f), new Vector3(8f, 10f, 30f), rock));
            Box(env, "Mine Mouth", new Vector3(53.6f, 2f, 18f), new Vector3(1f, 4f, 5f), dark);
            var gatePost = Cylinder(env, "Gate Post North", new Vector3(52f, 2.5f, 21.5f), new Vector3(0.8f, 2.5f, 0.8f), timber);
            Dress(gatePost, "mine_support_frame", new Vector3(52.2f, 0f, 18f), 90f, new Vector3(2.5f, 1.8f, 1.6f));
            HideRenderer(Cylinder(env, "Gate Post South", new Vector3(52f, 2.5f, 14.5f), new Vector3(0.8f, 2.5f, 0.8f), timber));
            HideRenderer(Box(env, "Gate Lintel", new Vector3(52f, 5.2f, 18f), new Vector3(0.8f, 0.6f, 8f), timber));
            foreach (var (kitName, x, z, scale) in new[]
            {
                ("rock_wall_c", 55.5f, 12f, 1.6f), ("rock_wall_c", 55.5f, 24.5f, 1.6f), ("rock_wall_a", 56f, 7f, 1.5f), ("rock_wall_a", 56f, 29f, 1.5f),
                ("rock_wall_b", 58f, 18f, 1.8f), ("boulder", 55f, 3f, 1f), ("boulder", 49.6f, 33.6f, 1.1f), // QB-13: was (55, 33), inside the lamp room (DellValley MineHill, 54, 33.5)
            })
            {
                Decor(env, kitName, "Hill Rock", new Vector3(x, 0f, z), x * z, scale);
            }

            for (var z = 3f; z < 18f; z += 2f)
            {
                Decor(env, "rail_straight", "Track", new Vector3(43f, 0f, z));
            }

            Kit(env, "ore_cart", "Ore Cart", new Vector3(47.6f, 0f, 8f));
            Kit(env, "headframe", "Headframe", new Vector3(47f, 0f, 29f));
            Kit(env, "powder_kegs_stack", "Powder Kegs", new Vector3(44.5f, 0f, 13.8f), 30f);
            Kit(env, "crate", "Crate", new Vector3(50.6f, 0f, 22.4f), 10f);
            Kit(env, "crate_small", "Crate", new Vector3(49.4f, 0f, 22.8f), 35f);
            // T-4 review: the gate opens once two leads are done (Brunna's crews clear it); until then a digger turns the party back.
            Exit(Gate(env, "Mine Gate (open)", "flag.m2-leads-done", true), "Mine gate to the Upper Workings", new Vector3(51.5f, 1f, 18f), new Vector3(1.2f, 2f, 5f), SceneNames.MineUpperWorkings, UpperFromTownSpawn, dark);
            Person(Gate(people, "Mine Gate (shut)", "flag.m2-leads-done", false), "Compact Digger", new Vector3(49.5f, 0f, 16f), "M2_GateShut", new Color(0.45f, 0.35f, 0.25f));
            Spawn(spawns, SilverdellMineGateSpawn, new Vector3(46f, 0f, 18f), 270f);
            Lamp(lights, "Mine Gate Lantern", new Vector3(49f, 0f, 13f), new Color(1f, 0.68f, 0.38f), 9f, "bright");
            // CC-0b: the Compact's board by the gate (blank: the "Going in alone?" warning is the gate's own scene).
            // Dressing, north of the way in, turned to face whoever walks up from the town.
            DecorIfHere(env, "gate_board", "Mine Gate Board", new Vector3(48.4f, 0f, 21.6f), 60f);
            // 4c fix 10: after the ending, Vane stays only if Blackwood kept the proof or it was too thin to touch him.
            var vane = people;
            foreach (var gone in new[] { "flag.m7-vane-arrested", "flag.m7-vane-church-court", "flag.m7-vane-left", "flag.m7-vane-fled" })
            {
                vane = Gate(vane, "Vane (not after " + gone.Replace("flag.", string.Empty) + ")", gone, false);
            }

            Person(vane, "Sir Garrick Vane", new Vector3(43f, 0f, 24f), "Silverdell_GarrickVane", new Color(0.12f, 0.12f, 0.16f));

            // ---- The outskirts ----
            PlaceLabel(labels, "Road to Ravensmoor", new Vector3(0f, 4f, -37f), 1.1f);
            var signpost = Box(env, "Signpost", new Vector3(4f, 1.2f, -34f), new Vector3(0.25f, 2.4f, 0.25f), timber);
            // CC-0b: the Blender 2 fingerpost (three blank arms) where it is on this computer; the old signboard otherwise.
            if (KitLibrary.Has("signpost_fingerpost"))
            {
                Dress(signpost, "signpost_fingerpost", new Vector3(4f, 0f, -34f), 20f, Vector3.one);
            }
            else
            {
                Dress(signpost, "signboard", new Vector3(4.9f, 0f, -34f), 0f, Vector3.one * 0.8f);
            }

            Sign(signpost, "Signpost", "South: the Ravensmoor road. East: the Grey Company camp. North: the market and the Diggings. West: Reed's Hollow and the deep woods.");
            HideRenderer(Box(env, "Signpost Arm", new Vector3(4f, 2.1f, -34.6f), new Vector3(0.15f, 0.4f, 1.4f), timber));
            Decor(env, "cart", "Broken Cart", new Vector3(-6.5f, 0f, -24f), 70f);
            var start = Spawn(spawns, SilverdellRoadSpawn, new Vector3(0f, 0f, -30f), 0f);

            var trees = SilverdellWoodTrees(KitLibrary.Has);
            for (var i = 0; i < 26; i++)
            {
                var x = -58f + ((i % 7) * 3.6f) + Mathf.PerlinNoise(i * 0.7f, 1f) * 2.5f;
                var z = -38f + ((i / 7) * 5.5f) + Mathf.PerlinNoise(1f, i * 0.7f) * 2.5f;
                Kit(env, trees[(int)(Hash(x, z) * 4f) % 4], "Tree", new Vector3(x, 0f, z), Hash(z, x) * 360f, 0.9f + (Mathf.PerlinNoise(i, i) * 0.6f));
            }

            foreach (var (x, z) in new[] { (-58f, 22f), (-57f, 35f), (-40f, 38f), (-14f, 38f), (16f, 37f), (36f, 37f), (50f, -30f), (56f, -22f), (57f, -38f), (-20f, -30f), (-14f, -36f), (14f, -38f) })
            {
                Kit(env, trees[(int)(Hash(x, z) * 3f) % 3], "Tree", new Vector3(x, 0f, z), Hash(z, x) * 360f, 0.9f + (Hash(x * 2f, z) * 0.5f));
            }

            PlaceLabel(labels, "Edge of the deep woods", new Vector3(-46f, 11f, -28f), 1.2f);

            for (var i = 0; i < 4; i++)
            {
                var angle = (i * 90f) + 45f;
                var at = new Vector3(28f, 0f, -30f) + (Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, 6f));
                KeepOut(Kit(env, "tent_canvas", $"Company Tent {i + 1}", at, angle));
            }

            var fire = Cylinder(env, "Campfire", new Vector3(28f, 0.15f, -30f), new Vector3(1.4f, 0.15f, 1.4f), Mat("Campfire", new Color(0.55f, 0.24f, 0.08f), 0.1f, new Color(0.6f, 0.2f, 0.05f)));
            TestMovementSceneBuilder.Interactable(fire, InteractableKind.Camp, "Campfire", new string[0]);
            // X-3: the bot's campfire ring shows; the cylinder stays, unseen, for the click.
            if (Bot(dressing, "world-village-and-road-clutter", "campfire-ring", new Vector3(28f, 0f, -30f)) != null)
            {
                HideRenderer(fire);
            }
            else
            {
                for (var i = 0; i < 8; i++)
                {
                    var stoneAt = new Vector3(28f, 0f, -30f) + (Quaternion.Euler(0f, i * 45f, 0f) * new Vector3(0f, 0f, 0.95f));
                    Decor(env, "rock_c", "Fire Stone", stoneAt, i * 70f, 0.35f);
                }
            }

            Particles(life, "Campfire Flames", new Vector3(28f, 0.2f, -30f), ParticleLook.Fire);
            Particles(life, "Campfire Smoke", new Vector3(28f, 1.4f, -30f), ParticleLook.Smoke, 0.6f);
            Lamp(lights, "Camp Fire Glow", new Vector3(28f, -1f, -30f), new Color(1f, 0.55f, 0.25f), 10f, "bright");
            Kit(env, "firewood_stack", "Firewood", new Vector3(31f, 0f, -27.6f), 45f);
            Kit(env, "wagon", "Company Wagon", new Vector3(37f, 0f, -24f), 90f);
            Decor(env, "banner_pole", "Company Banner", new Vector3(23.6f, 0f, -24.6f), 220f);
            PlaceLabel(labels, "Grey Company camp (campfire: rest, swap companions)", new Vector3(28f, 6f, -30f), 1.1f);
            Person(people, "Captain Hale", new Vector3(23f, 0f, -20.5f), "Silverdell_CaptainHale", new Color(0.4f, 0.4f, 0.42f));

            // T-5: Tobs waits by the camp fire if the party left him pinned in M3 (Brunna's crew dug him out).
            var dugOut = Gate(Gate(people, "Tobs (left in M3)", "flag.m3-tobs-left", true), "Tobs (until recruited)", "flag.m3-tobs-joined", false);
            Person(dugOut, "Tobs", new Vector3(25.5f, 0f, -27f), "Silverdell_TobsAtCamp", new Color(0.45f, 0.4f, 0.3f));
            Label(labels, "OUTSKIRTS", new Vector3(10f, 12f, -28f), 2.2f, new Color(0.85f, 0.8f, 0.6f));

            // Districts: the outskirts are everything not inside Old Dell or the Diggings (smaller zones win).
            Area(areas, "area.silverdell-old-dell", new Vector3(-36f, 1f, 11f), new Vector3(48f, 10f, 58f));
            Area(areas, "area.silverdell-diggings", new Vector3(24f, 1f, 11f), new Vector3(72f, 10f, 58f));
            Area(areas, "area.grey-company-camp", new Vector3(28f, 1f, -30f), new Vector3(18f, 6f, 18f));
            Area(areas, "area.silverdell-outskirts", Vector3.zero, Vector3.zero);

            // FF-0: the town's old edge (fences and brush round the town) gives way to the valley's (BuildDellValley).
            SilverdellClutter(env, dressing);
            SilverdellBlenderTown(env, dressing); // AA-2: the Blender sets (GreyboxBuilder.BlenderTown.cs)

            // Last, once everything that blocks is placed: grass, flowers, bushes and stones on the open ground.
            bool OffThePaths(float x, float z) => SilverdellBounds.Contains(new Vector2(x, z)) && PathCoverage(x, z) < 0.15f;
            Scatter(dressing, SilverdellBounds, 6f, 0.35f, new[] { "bush_a", "bush_b", "rock_a", "rock_c" }, OffThePaths, 2.2f);
            Scatter(dressing, SilverdellBounds, 2.6f, 0.4f, new[] { "grass_patch", "grass_patch", "flower_patch" }, OffThePaths, 1f);
            // X-3: the bot's ground cover in the outskirts and the wood's edge (bracken, tall grass, flowers, stones).
            bool Outskirts(float x, float z) => OffThePaths(x, z) && (z < -18f || x < -50f || z > 32f);
            BotScatter(dressing, SilverdellBounds, 3.2f, 0.45f, new[]
            {
                ("world-biomes-expanded", "bracken-cluster-01"), ("world-biomes-expanded", "bracken-cluster-02"),
                ("world-biomes-expanded", "tall-grass-tuft-01"), ("world-biomes-expanded", "tall-grass-dry"),
                ("world-biomes-expanded", "wildflowers-cream-02"), ("world-biomes-expanded", "wildflowers-ochre-01"),
                ("world-biomes-expanded", "pebble-cluster-01"), ("world-nature-foliage", "forest-fern-cluster"),
                ("world-biomes-expanded", "leaf-pile-01"),
            }, Outskirts, 1.2f);
            ChimneySmoke(env, life);
            SilverdellLife(env, life, lights);
            SilverdellHomeRooms(env, lights); // DD-10

            // T-4: the main quest's town beats. Rook's hearing is in the chapel (Chapel_StWendel); back from the Upper
            // Workings (M4), the news and Sir Garrick's visit come wherever the player is in town.
            var story = Root("Story Triggers");
            Trigger(story, "M4_Return", new Vector3(-6f, 1f, 6f), new Vector3(140f, 10f, 110f), "flag.m4-started", "flag.m3-done");
            Trigger(story, "M4_VaneVisit", new Vector3(-6f, 1f, 6f), new Vector3(140f, 10f, 110f), "flag.m4-vane-visited", "flag.m4-started");

            // T-6: M7, the proof. Back from the Breach, the claimants gather on the green before the chapel; Bishop Anselm
            // and Factor Teague wait there (Lady Thorne and Sir Garrick come to the council in the dialogue). Wren waits as
            // a foe only if she turns on the player; Corvin's Night lamps light the green after the last dream.
            Trigger(story, "M7_Return", new Vector3(-6f, 1f, 6f), new Vector3(140f, 10f, 110f), "flag.m7-started", "flag.m6-done");
            Trigger(story, "M7_Council", new Vector3(-24f, 1f, 11f), new Vector3(14f, 4f, 9f), "flag.m7-council", "flag.m7-started");
            Trigger(story, "M7_AfterWren", new Vector3(-6f, 1f, 6f), new Vector3(140f, 10f, 110f), "flag.m7-wren-yielded", "flag.m7-wren-fought");

            // BB-1: the end screen now comes before the epilogue dream. A game loaded from the autosave made at the end
            // screen (or left to the main menu from it) has the story done but the dream unseen: it plays here.
            Trigger(story, "M7_Dream", new Vector3(-6f, 1f, 6f), new Vector3(140f, 10f, 110f), "flag.m7-dream-seen", "flag.m7-done");
            var council = Root("M7 Council");
            council.transform.position = new Vector3(-24f, 0f, 12f);
            council.AddComponent<StageMarker>().Id = "council";
            var claimants = Gate(people, "Claimants (until the story ends)", "flag.m7-done", false);
            LatePerson(claimants, "Bishop Anselm", new Vector3(-28f, 0f, 13f), "M7_Claimant", new Color(0.5f, 0.5f, 0.52f), "flag.m7-started");
            LatePerson(claimants, "Factor Lucan Teague", new Vector3(-20f, 0f, 13f), "M7_Claimant", new Color(0.1f, 0.1f, 0.12f), "flag.m7-started");
            var wren = Encounter("encounter.m7-wren", new Vector3(-24f, 0f, 7f), false, "creature.wren-ashby");
            wren.Parley = true;
            wren.transform.SetParent(Gate(people, "Wren (if she turns)", "flag.m7-wren-turns", true).transform, true);
            // T-7: the companion quests. C1: Captain Harrow by Sir Garrick's lodgings, and his duel. C2: the three families
            // who get their brass tags back, and Nab Fletch at the Lucky Strike once they have.
            var harrow = Gate(Gate(people, "Harrow (until C1 ends)", "flag.c1-done", false), "Harrow (until the duel)", "flag.c1-duel-called", false);
            // 4c: once the proof is given, Harrow goes where Vane goes (arrested, the Church's guest, or gone).
            foreach (var gone in new[] { "flag.m7-vane-arrested", "flag.m7-vane-church-court", "flag.m7-vane-left", "flag.m7-vane-fled" })
            {
                harrow = Gate(harrow, "Harrow (not after " + gone.Replace("flag.", string.Empty) + ")", gone, false);
            }

            LatePerson(harrow, "Captain Edwin Harrow", new Vector3(45.5f, 0f, 24f), "C1_Harrow", new Color(0.12f, 0.12f, 0.16f), "flag.c1-started");
            var duel = Encounter("encounter.c1-harrow", new Vector3(45f, 0f, 19f), false, "creature.edwin-harrow", "creature.blackwood-man-at-arms");
            duel.Parley = true;
            duel.transform.SetParent(Gate(people, "Harrow's duel", "flag.c1-duel-called", true).transform, true);
            Trigger(story, "C1_DuelAfter", new Vector3(-6f, 1f, 6f), new Vector3(140f, 10f, 110f), "flag.c1-duel-after", "flag.c1-harrow-beaten");
            Person(people, "Hester Coombs", new Vector3(-12f, 0f, -5f), "C2_Hester", new Color(0.42f, 0.36f, 0.32f));
            Person(people, "Gerta Stone", new Vector3(-62.2f, 0f, -24.2f), "C2_Gerta", new Color(0.35f, 0.3f, 0.3f)); // by the mill (PT-3 #4: it moved)
            Person(people, "Old Hamm", new Vector3(-28.6f, 0f, 18f), "C2_Hamm", new Color(0.45f, 0.42f, 0.38f));
            LatePerson(Gate(people, "Fletch (until C2 ends)", "flag.c2-done", false), "Nab Fletch", new Vector3(14.5f, 0f, 8f), "C2_Fletch", new Color(0.3f, 0.26f, 0.2f), "flag.c2-doors-done");

            // T-8: the side quests. S1: Pratt at the market's tool stall, Jem Tarrow's pawnshop in the Diggings. S2: Penn's
            // back room. S5: Elsa Reed's hut at Reed's Hollow, just outside the deep woods. S6: the tithe barn between the
            // southern cottages, with its claim nailed up, the steward and the farmers' man. S4: the road south to the Burnt Mill.
            // T-9: Brother Kell by the chapel (his path: the Ashen or Father Tobin).
            Person(people, "Brother Kell", new Vector3(-20f, 0f, 15.5f), "Silverdell_Kell", new Color(0.42f, 0.33f, 0.24f));
            Person(people, "Pratt", new Vector3(MarketKeeperX, 0f, MarketRowZ(0)), "S1_Pratt", new Color(0.4f, 0.37f, 0.3f));
            Kit(env, "lean_to", "Pawnshop", new Vector3(24f, 0f, -12.5f), 200f);
            Person(Gate(people, "Tarrow (until S1 ends)", "flag.s1-done", false), "Jem Tarrow", new Vector3(24.5f, 0f, -9f), "S1_Tarrow", new Color(0.5f, 0.42f, 0.32f));
            ReadSpot(env, "Penn's Back Room", new Vector3(10.5f, 1.4f, 21f), "S2_Desk");
            // QB-4: the barn stands below the green where the millrace turns off (dell-valley.md), beside the old mill
            // site and up the race from the new mill, its cart doors facing west onto the race head. It used to sit on
            // the green itself, where the camera faded it to a ghost box (QB-0).
            TitheBarn(env, labels);
            ReadSpot(env, "Tithe Claim", TitheClaimAt, "S6_Claim", "notice_sheet", 3f);
            FaceWest(env, "Readable Tithe Claim");
            Person(people, "Brother Osgood", OsgoodAt, "S6_Osgood", new Color(0.45f, 0.45f, 0.47f));
            Person(people, "Will Thatcher", new Vector3(-28f, 0f, -6.5f), "S6_Will", new Color(0.5f, 0.44f, 0.3f));
            // FF-0: Reed's Hollow is at the Dellwood's south-western edge now (its hut, spring and screen: BuildDellValley).
            var elsa = Gate(Gate(people, "Elsa (until S5 ends)", "flag.s5-done", false), "Elsa (until hidden)", "flag.s5-elsa-hidden", false);
            LatePerson(elsa, "Elsa Reed", new Vector3(ElsaHideout.x, GroundAt(ElsaHideout.x, ElsaHideout.z), ElsaHideout.z), "S5_Elsa", new Color(0.36f, 0.4f, 0.3f), "flag.s5-offered");
            // FF-0: the Burnt Mill road leaves from the valley's southern edge.
            var millRoad = new Vector3(8f, GroundAt(8f, -93f), -93f);
            RoadEndArt(Exit(Gate(env, "Burnt Mill road (once S4 is given)", "flag.s4-offered", true), "Ravensmoor road south to the Burnt Mill", millRoad + new Vector3(0f, 1f, 0f), new Vector3(4f, 2f, 0.8f), SceneNames.BurntMill, BurntMillRoadSpawn, timber), millRoad + new Vector3(2.8f, 0f, 0.4f), 0f); // DD-1

            var lamps = Gate(Root("Corvin's Night"), "Corvin's Night lamps", "flag.m7-dream-seen", true);
            foreach (var at in new[] { new Vector3(-30f, 1.2f, 8f), new Vector3(-18f, 1.2f, 8f), new Vector3(-30f, 1.2f, 16f), new Vector3(-18f, 1.2f, 16f) })
            {
                Lamp(lamps, "Corvin's Night Lamp", at, new Color(1f, 0.75f, 0.42f), 7f);
            }

            BuildDellValley(env, dressing, labels, spawns, areas);
            SilverdellBooks();
            SilverdellNightBefore(spawns); // BB-2: the night before the council, in Lady Thorne's yard
            SilverdellStory(env, dressing); // QB-4: the old mill site, Gate Street's bunting and walks, the new graves
            // QB-1: the town's ground takes its shape last, and everything placed on it moves onto it.
            ShapeSilverdell(scene, template, env);
            FinishScene(scene, SceneNames.Silverdell, env, ValleyBounds, start);
        }

        /// <summary>The town's colors: grass in two greens with dry patches, and the paths worn into it.</summary>
        private static Color SilverdellGround(float x, float z)
        {
            var lush = Color.Lerp(new Color(0.22f, 0.29f, 0.16f), new Color(0.35f, 0.4f, 0.22f), Mathf.PerlinNoise(x * 0.08f, z * 0.08f));
            var color = Color.Lerp(lush, new Color(0.45f, 0.42f, 0.27f), Mathf.Clamp01((Mathf.PerlinNoise((x * 0.03f) + 40f, z * 0.03f) - 0.55f) * 3f));
            if (new Rect(-42f, -16f, 20f, 12f).Contains(new Vector2(x, z)))
            {
                color = Color.Lerp(color, new Color(0.3f, 0.42f, 0.2f), 0.6f);
            }

            // X-3: drier, yellower grass where feet wear the edge of a path, and mud puddles in the Diggings.
            var near = PathCoverage(x, z);
            color = Color.Lerp(color, new Color(0.46f, 0.43f, 0.27f), near * (1f - near) * 1.6f);
            foreach (var (rect, pathColor, feather) in SilverdellPaths)
            {
                var worn = pathColor * (0.88f + (0.24f * Mathf.PerlinNoise(x * 0.5f, z * 0.5f)));
                color = Color.Lerp(color, worn, Coverage(rect, x, z, feather));
            }

            var diggings = Coverage(new Rect(-8f, -16f, 58f, 22f), x, z, 3f);
            var puddle = Mathf.Clamp01((Mathf.PerlinNoise((x * 0.22f) + 7f, (z * 0.22f) + 3f) - 0.62f) * 6f) * diggings;
            color = Color.Lerp(color, new Color(0.19f, 0.16f, 0.13f), puddle * 0.85f);
            color.a = 1f;
            return color;
        }

        /// <summary>X-3: small rises and dips off the paths, so open ground isn't a table top (at most a hand high).</summary>
        private static float GroundRise(float x, float z, float pathCoverage)
        {
            var rise = Mathf.Clamp01((Mathf.PerlinNoise((x * 0.13f) + 31f, (z * 0.13f) + 17f) - 0.35f) * 1.6f) * 0.09f;
            return rise * (1f - Mathf.Clamp01(pathCoverage * 2.5f));
        }

        private static float PathCoverage(float x, float z)
        {
            var most = 0f;
            foreach (var (rect, _, feather) in SilverdellPaths)
            {
                most = Mathf.Max(most, Coverage(rect, x, z, feather));
            }

            return most;
        }

        /// <summary>The hill the mine is cut into rises behind the gate (the hill box under it does the blocking).</summary>
        private static float MineHillLift(float x, float z)
        {
            var east = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(53.5f, 59f, x));
            var along = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-4f, 6f, z)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(40f, 30f, z));
            return east * along * (7f + (3f * Mathf.PerlinNoise(x * 0.1f, z * 0.1f)));
        }

        /// <summary>A low stone wall: the greybox box still blocks, kit wall sections show along it.</summary>
        // ---- Z-4 (D21): the market ----

        /// <summary>Stalls in each market row.</summary>
        public const int MarketRowLength = 4;

        /// <summary>How far each row stands from the middle of the lane (the Ravensmoor road, x = 0).</summary>
        public const float MarketRowX = 4.2f;

        /// <summary>Where a stall's keeper stands, behind the counter.</summary>
        public const float MarketKeeperX = 5.8f;

        /// <summary>
        /// The stalls of a row, north to south, 3.2 m apart (a stall is 2.6 m wide): from just south of the main street
        /// to the edge of the Diggings' trodden mud, all inside the Diggings district.
        /// </summary>
        public static float MarketRowZ(int index) => -7f - (index * 3.2f);

        /// <summary>The middle of the market lane, for cameras and the shoppers' spot.</summary>
        public static readonly Vector3 MarketLane = new Vector3(0f, 0f, -11.8f);

        // ---- Z-4: the edge of the walkable town ----

        /// <summary>
        /// Z-4 (from Z-1): the painted ground runs on past the level's edge and up into the hills, so open ground at the
        /// edge looked walkable when it wasn't. A visible edge a metre inside the walkable ground: split-rail fences along
        /// the fields to the south and north, brush and rocks along the wood to the west and the hill to the east. Left
        /// open where a road or the mine hill is, and skipped where something already stands (a tree, a building).
        /// </summary>
        private static void SilverdellEdges(GameObject env)
        {
            Physics.SyncTransforms();
            var edges = new GameObject("Edges");
            edges.transform.SetParent(env.transform, false);
            bool Taken(Vector3 at) => Physics.CheckBox(at + new Vector3(0f, 0.9f, 0f), new Vector3(1.2f, 0.5f, 1.2f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);

            // South (z = -39): fence, open for the Ravensmoor road and the Burnt Mill road beside it. North (z = 39): fence.
            for (var x = SilverdellBounds.xMin + 2.5f; x < SilverdellBounds.xMax - 1f; x += 3f)
            {
                foreach (var z in new[] { SilverdellBounds.yMin + 1f, SilverdellBounds.yMax - 1f })
                {
                    var at = new Vector3(x, 0f, z);
                    var road = z < 0f && x > -5f && x < 11.5f;
                    if (!road && !Taken(at))
                    {
                        Kit(edges, "fence_section", "Edge Fence", at, Hash(x, z) * 6f - 3f);
                    }
                }
            }

            // West (x = -59) and east (x = 59): brush and rocks, open for the main street; the mine hill is its own edge.
            var brush = new[] { "bush_b", "bush_a", "bush_b", "rock_b", "bush_b", "boulder" };
            for (var z = SilverdellBounds.yMin + 3f; z < SilverdellBounds.yMax - 2f; z += 2.2f)
            {
                foreach (var x in new[] { SilverdellBounds.xMin + 1f, SilverdellBounds.xMax - 1f })
                {
                    var at = new Vector3(x + ((Hash(z, x) - 0.5f) * 0.8f), 0f, z);
                    var street = x < 0f && Mathf.Abs(z) < 3.5f;
                    var hill = x > 0f && z > 1f && z < 35f;
                    if (!street && !hill && !Taken(at))
                    {
                        var piece = brush[(int)(Hash(x, z) * brush.Length) % brush.Length];
                        Kit(edges, piece, "Edge Brush", at, Hash(z, x) * 360f, piece == "boulder" ? 0.8f : 1.2f + (Hash(x * 3f, z) * 0.5f));
                    }
                }
            }
        }

        private static void StoneWall(GameObject parent, string name, Vector3 center, float length, Material material)
        {
            HideRenderer(Box(parent, name, center + new Vector3(0f, 0.8f, 0f), new Vector3(0.6f, 1.6f, length), material));
            var sections = Mathf.CeilToInt(length / 3f);
            for (var i = 0; i < sections; i++)
            {
                var z = center.z - (length / 2f) + ((i + 0.5f) * length / sections);
                Decor(parent, "stone_wall_section", name + " (art)", new Vector3(center.x, 0f, z), 90f, new Vector3(length / sections / 3f, 1.37f, 1f));
            }
        }

        // ---- People ----

        private static readonly string[] PlainClothes = { "head_01", "hair_01", "beard_01", "cloth_00_body", "cloth_00_legs", "cloth_00_boots", "cloth_00_gauntlets" };
        private static readonly string[] CleanShaven = { "head_01", "hair_20", "cloth_00_body", "cloth_00_legs", "cloth_00_boots", "cloth_00_gauntlets" };
        private static readonly string[] Armored = { "head_01", "hair_01", "beard_01", "01_A_body", "01_A_legs", "01_A_boots", "01_A_gauntlets" };
        private static readonly string[] WomanTravelling = { "head_01", "hair_30", "05_C_body", "05_C_legs", "05_C_boots", "05_C_gauntlets" };

        /// <summary>V-2: an outfit name from portrait data (<c>PortraitFigureData.Outfits</c>) to its parts.</summary>
        public static string[] OutfitParts(string outfit)
        {
            switch (outfit)
            {
                case "clean-shaven": return CleanShaven;
                case "armored": return Armored;
                case "woman-travelling": return WomanTravelling;
                default: return PlainClothes;
            }
        }

        /// <summary>
        /// Named NPCs whose look the world docs settle (pronoun, title or ancestry): they get a figure; the rest keep
        /// the marker capsule until their look is decided. Scale 0.75 is a dwarf.
        /// </summary>
        private static readonly Dictionary<string, (bool female, string[] parts, float scale)> NpcLooks = new Dictionary<string, (bool, string[], float)>
        {
            ["Lady Elinor Thorne"] = (true, WomanTravelling, 1f),
            // X-3 and X-5: the shopkeepers (silverdell-life.md): Nell Hesketh, a brisk widow in dark clothes, and the smith
            // Durgan Ironvein, a dwarf. The chapel's storekeeper and Fennick the alchemist aren't in the doc (invented looks).
            ["Nell Hesketh (Hesketh's Wares)"] = (true, WomanTravelling, 1f),
            ["Ironvein Smithy"] = (false, PlainClothes, 0.78f),
            ["St. Wendel's Stores"] = (true, WomanTravelling, 1f),
            ["Fennick's Alchemicals"] = (false, CleanShaven, 1f),
            ["Brunna Ironvein"] = (true, WomanTravelling, 0.75f),
            ["Father Tobin"] = (false, CleanShaven, 1f),
            ["Foreman Jory Coombs"] = (false, PlainClothes, 1f),
            ["Master Osric Penn"] = (false, CleanShaven, 1f),
            ["Sir Garrick Vane"] = (false, Armored, 1f),
            ["Inquisitor Rook"] = (false, Armored, 1f),
            ["Master Ludo Brack"] = (false, PlainClothes, 1f),
            ["Hettie Larch"] = (true, WomanTravelling, 1f),
            ["Compact Digger"] = (false, PlainClothes, 1f),
            ["Tobs"] = (false, PlainClothes, 0.6f),
            ["Gil Haddow"] = (false, PlainClothes, 1f),
            // T-7 and T-8 townsfolk.
            ["Hester Coombs"] = (true, WomanTravelling, 1f),
            ["Gerta Stone"] = (true, WomanTravelling, 0.75f),
            ["Old Hamm"] = (false, PlainClothes, 1f),
            ["Pratt"] = (false, CleanShaven, 1f),
            ["Jem Tarrow"] = (false, PlainClothes, 1f),
            ["Brother Kell"] = (false, CleanShaven, 1f),
            ["Brother Osgood"] = (false, CleanShaven, 1f),
            ["Will Thatcher"] = (false, PlainClothes, 1f),
            ["Elsa Reed"] = (true, WomanTravelling, 1f),
            ["Goodwife Agna Pike"] = (true, WomanTravelling, 1f),
            ["Sergeant Bea Holloway"] = (true, WomanTravelling, 1f),
            // U-4: the docs settle these three (he/his).
            ["Captain Hale"] = (false, Armored, 1f),
            ["Bishop Anselm"] = (false, CleanShaven, 1f),
            ["Captain Edwin Harrow"] = (false, Armored, 1f),
            ["Magister Aurelian Vance"] = (false, new[] { "head_01", "hair_20", "beard_20", "cloth_00_body", "cloth_00_legs", "cloth_00_boots", "01_A_cape" }, 1f),
        };

        /// <summary>T-9: a shopkeeper: a capsule that opens the merchant's stock when clicked.</summary>
        private static void Shop(GameObject parent, string name, Vector3 at, string merchantId, Color color)
        {
            var keeper = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            TestMovementSceneBuilder.Place(keeper, parent, name, at + new Vector3(0f, 1f, 0f), new Vector3(0.8f, 1f, 0.8f), Mat("Person " + name, color));
            TestMovementSceneBuilder.Interactable(keeper, InteractableKind.Merchant, name, new string[0], merchantId: merchantId);
            Label(keeper, name, at + new Vector3(0f, 2.8f, 0f), 0.7f);
            // X-3: shopkeepers get figures too (no capsules left).
            DressPerson(keeper, name, color);
        }

        /// <summary>T-2: a standing figure in place of an NPC's capsule (the capsule stays, unseen, for clicks and dialogue).</summary>
        /// <summary>
        /// U-4: people whose clothes carry heraldry (heraldry-and-symbols.md): main cloth, trim, and metal. Everyone else
        /// wears their marker color with a darker trim.
        /// </summary>
        private static readonly Dictionary<string, (Color cloth, Color trim, Color metal)> Heraldry = new Dictionary<string, (Color, Color, Color)>
        {
            ["Inquisitor Rook"] = (Hex("6b6b70"), Hex("7a1414"), Hex("8a8a90")),       // grey, bordered in the Ashen Order's red
            ["Lady Elinor Thorne"] = (Hex("2f5233"), Hex("e8e4d8"), Hex("b8923a")),   // Thorne green and white
            ["Sir Garrick Vane"] = (Hex("151515"), Hex("8b1e1e"), Hex("c0c4c8")),     // Blackwood black, red border, silver
            ["Captain Edwin Harrow"] = (Hex("151515"), Hex("8b1e1e"), Hex("c0c4c8")),
            ["Sergeant Bea Holloway"] = (Hex("4b4136"), Hex("7a2e26"), Hex("7a7a80")), // a Hollow Banner's faded coat
            ["Captain Hale"] = (Hex("5e6166"), Hex("3c3f44"), Hex("8a8c90")),          // the Grey Company
            // 4c fix 23: the Church in undyed white with the gold ray.
            ["Bishop Anselm"] = (Hex("e8e2d0"), Hex("b8923a"), Hex("b8923a")),
            ["Brother Osgood"] = (Hex("e8e2d0"), Hex("b8923a"), Hex("8a8a90")),       // the Bishop's steward
        };

        /// <summary>X-3: dwarves without a portrait (a portrait carries its own breadth).</summary>
        private static readonly HashSet<string> ShortAndBroad = new HashSet<string> { "Ironvein Smithy" };

        private static void DressPerson(GameObject capsule, string name, Color color)
        {
            // AA-1: a person with a Meshy model wears it (when it's built on this computer); the rest as before.
            if (DressPersonMeshy(capsule, name))
            {
                return;
            }

            // V-2: people with a portrait are dressed from its data, so they match it. X-2: a portrait is enough on its
            // own, so no named person with one is left a capsule.
            var portrait = PortraitFor(name);
            var breadth = ShortAndBroad.Contains(name) ? 1.25f : 1f;
            if (!NpcLooks.TryGetValue(name, out var look) && portrait == null)
            {
                return;
            }

            if (portrait != null)
            {
                var fromPortrait = LookOf(portrait.Figure);
                look = (fromPortrait.female, fromPortrait.parts, fromPortrait.scale);
                breadth = (float)portrait.Figure.Breadth;
            }

            var colors = new Dictionary<string, Color>
            {
                ["_CLOTH1COLOR"] = color, ["_CLOTH2COLOR"] = color * 0.6f, ["_CLOTH3COLOR"] = new Color(0.45f, 0.38f, 0.28f),
                ["_METAL1COLOR"] = new Color(0.55f, 0.55f, 0.58f), ["_LEATHER1COLOR"] = new Color(0.35f, 0.24f, 0.15f),
                ["_HAIRCOLOR"] = Color.Lerp(new Color(0.1f, 0.08f, 0.06f), new Color(0.45f, 0.3f, 0.15f), Hash(color.r, color.b)),
            };
            if (Heraldry.TryGetValue(name, out var arms))
            {
                colors["_CLOTH1COLOR"] = arms.cloth;
                colors["_CLOTH2COLOR"] = arms.trim;
                colors["_CLOTH3COLOR"] = arms.trim * 0.85f;
                colors["_METAL1COLOR"] = arms.metal;
            }

            if (portrait != null)
            {
                colors = LookOf(portrait.Figure).colors;
            }

            var bottom = capsule.transform.position - new Vector3(0f, 1f, 0f);
            var figure = ArtLookTestBuilder.BuildTownsperson("NPC " + name, look.female, look.parts, colors, bottom, 180f);
            if (figure == null)
            {
                return;
            }

            // A standing NPC doesn't walk: no agent, so the idle plays and the capsule's obstacle does the blocking.
            Object.DestroyImmediate(figure.GetComponent<LookTestWalker>());
            Object.DestroyImmediate(figure.GetComponent<NavMeshAgent>());
            figure.transform.SetParent(capsule.transform, true);
            figure.transform.localScale = Vector3.Scale(
                new Vector3(1f / capsule.transform.localScale.x, 1f / capsule.transform.localScale.y, 1f / capsule.transform.localScale.z) * look.scale,
                new Vector3(breadth, 1f, breadth));
            figure.name = "Figure";
            if (name == "Sergeant Bea Holloway")
            {
                BackBanner(figure);
            }

            Object.DestroyImmediate(capsule.GetComponent<MeshRenderer>());
        }

        /// <summary>
        /// QB-13: the wood south-west of the green (tree_c twice: more conifers than broadleaves). The r3 Dellwood trees
        /// where this computer has them, else the old tree_a, tree_b and tree_c.
        /// </summary>
        public static string[] SilverdellWoodTrees(System.Func<string, bool> has) => R3Trees.PreferAll(has, "tree_a", "tree_b", "tree_c", "tree_c");
    }
}
