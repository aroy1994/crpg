using System.Linq;
using Crpg.Unity.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Crpg.Editor
{
    /// <summary>
    /// AA-2 (town): Silverdell dressed with the hand-built Blender sets Y-1 imported (Art/Generated/Blender/&lt;set&gt;).
    /// The pieces are placed straight from their FBX models, so they keep Y-1's baked materials (a kit prefab would
    /// swap those for the kit's vertex paint). Y-1 gave them no colliders: what should block gets one box here and
    /// goes under the environment (so the NavMesh bake goes round it); small clutter gets none and goes under the
    /// dressing. Every piece's name starts with <see cref="TownPrefix"/>, which is how the tests find them.
    /// Layout, routes, doors, people and routine spots are left as they were.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        /// <summary>The name every Blender-set piece (and group of pieces) starts with. The tests look for it.</summary>
        private const string TownPrefix = "BM ";

        private const string TownClutter = "clutter";
        private const string TownFences = "fences";
        private const string TownHouseKit = "house-interior";
        private const string TownMineKit = "mine-kit";
        private const string TownSun = "sun-shrine-and-guild-sign";
        private const string TownGuild = "guild-interior";
        private const string TownBridges = "bridges";
        private const string TownDocks = "docks";

        // ---- Colour (AA-2 rule 4): one small change, here only. Set TownColourPass to false to get the old look. ----

        private static readonly bool TownColourPass = true;

        /// <summary>The dusk sun the scene is built with. Was (1, 0.72, 0.5): orange. Now a late golden sun.</summary>
        private static readonly Color TownDuskSun = new Color(1f, 0.8f, 0.6f);

        /// <summary>The grade's colour filter. Preset_TownDusk has (1, 0.94, 0.85); this lets more blue and green back.</summary>
        private static readonly Color TownColourFilter = new Color(1f, 0.97f, 0.92f);

        /// <summary>The grade's highlight tone. Preset_TownDusk has (0.85, 0.62, 0.42): orange. This is ochre.</summary>
        private static readonly Color TownHighlightTone = new Color(0.8f, 0.68f, 0.52f);

        private const string TownGradePath = "Assets/_Project/Art/Lighting/Preset_SilverdellAA2.asset";

        private static int _townMissing;

        private static void SilverdellBlenderTown(GameObject env, GameObject dressing)
        {
            TownSilverdellColour(dressing);
            if (TownModel(TownFences, "fence_post") == null || TownModel(TownClutter, "barrel") == null)
            {
                // The FBX files are laptop-only (git-ignored). Without them the town keeps its T-2 and X-3 pieces.
                Debug.LogWarning("AA-2: the Blender models aren't in this checkout (Art/Generated/Blender): Silverdell keeps its old dressing.");
                return;
            }

            _townMissing = 0;
            TownOldDell(env, dressing);
            TownMarket(env, dressing);
            TownForge(env, dressing);
            TownLuckyStrike(dressing);
            TownGuildhall(env, dressing);
            TownDiggings(env, dressing);
            TownMineGate(env, dressing);
            if (_townMissing > 0)
            {
                Debug.LogWarning($"AA-2: {_townMissing} Blender pieces were not found in Silverdell (see the names in GreyboxBuilder.BlenderTown.cs).");
            }
        }

        // ---- Old Dell: plaster, oak and slate ----

        private static void TownOldDell(GameObject env, GameObject dressing)
        {
            // Three timber-framed houses from the house kit, on empty lots. The T-2 cottages stay as they are.
            TownHouse(env, "House Old Dell East", new Vector3(-7f, 0f, 12f), 180f,
                new[] { "house_wall_plain", "house_wall_brick" }, new[] { "house_wall_window", "house_wall_plain" });
            TownHouse(env, "House Old Dell North", new Vector3(-31f, 0f, 26f), 180f,
                new[] { "house_wall_wattle", "house_wall_plain", "house_wall_plain" }, new[] { "house_wall_plain", "house_wall_window", "house_wall_brick" });
            TownHouse(env, "House Old Dell West", new Vector3(-44.5f, 0f, -10.5f), 0f,
                new[] { "house_wall_plain", "house_wall_window" }, new[] { "house_wall_brick", "house_wall_plain" });

            // Yard fences: the six T-2 split-rail sections make way for picket runs on the same lines.
            TownRemove(env, "Fence");
            // Stops a metre short of where Bishop Anselm stands at the council (the old run went through his spot).
            var yard = TownFence(env, "Old Dell north yard", new Vector3(-35f, 0f, 13f), new Vector3(-29f, 0f, 13f), "fence_picket_panel", "fence_post");
            // MQ-12: the yard's gate is r3's wicket with its posts, against the manor wall (the fence gives up 1 m for it).
            R3Placer.OldDellWicket(yard.transform, env.transform, null);
            TownFence(env, "Old Dell south yard", new Vector3(-21f, 0f, -14.5f), new Vector3(-11f, 0f, -14.5f), "fence_picket_panel", "fence_post");
            TownFence(env, "Old Dell south yard west", new Vector3(-21f, 0f, -14.5f), new Vector3(-21f, 0f, -10.5f), "fence_picket_panel", "fence_post", firstPost: false);
            TownFence(env, "Old Dell south yard east", new Vector3(-11f, 0f, -14.5f), new Vector3(-11f, 0f, -10.5f), "fence_picket_panel", "fence_post", firstPost: false);
            // A hurdle-fenced garden behind the east house, open on its east side.
            TownFence(env, "Garden west", new Vector3(-9.5f, 0f, 14.4f), new Vector3(-9.5f, 0f, 18.4f), "fence_wattle_panel", "fence_post_round");
            TownFence(env, "Garden north", new Vector3(-9.5f, 0f, 18.4f), new Vector3(-3.5f, 0f, 18.4f), "fence_wattle_panel", "fence_post_round", firstPost: false);

            // The mill race under the manor drive: a plank footbridge two decks wide (the drive is 3 m), a rail each side.
            // The decks lie a hand above the ground; nobody's path changes (no collider).
            foreach (var x in new[] { -46.65f, -45.35f })
            {
                TownPiece(dressing, TownBridges, "bridge_foot_deck", new Vector3(x, 0.06f, 5f), 90f);
            }

            TownPiece(dressing, TownBridges, "bridge_foot_rail", new Vector3(-45.35f, 0.06f, 5f), 90f);
            TownPiece(dressing, TownBridges, "bridge_foot_rail", new Vector3(-46.65f, 0.06f, 5f), 270f);

            // The chapel's surroundings: a Sun shrine at the east side of the forecourt (facing it), a Sun plaque where
            // the chapel path leaves the street, and the Sun on the gable over the door.
            TownBlock(env, TownSun, "sun_shrine_large", new Vector3(-15.8f, 0f, 17.6f), 270f);
            TownBlock(env, TownSun, "sun_plaque_post", new Vector3(-19.7f, 0f, 3.4f), 180f);
            if (TownWallOf(env, "Chapel of St. Wendel", new Vector3(-22f, 3f, 10f), Vector3.forward, out var gable))
            {
                TownPiece(dressing, TownSun, "sun_emblem", new Vector3(-22f, 5.6f, gable.z - 0.05f), 180f);
            }

            TownLoose(dressing, TownClutter,
                // By the cottages' doors (beside them, never in front).
                ("barrel", -32.7f, 0f, 5.05f, 10f), ("bucket", -32.2f, 0f, 4.85f, 40f), ("basket_lidded", -27.5f, 0f, 5.1f, 0f), ("sack_tied", -27.05f, 0f, 5.2f, 25f),
                ("crate_small", -16.3f, 0f, 5.55f, 12f), ("jug_clay", -16.3f, 0.36f, 5.55f, 0f), ("basket_open", -11.7f, 0f, 5.6f, 0f), ("cabbage", -11.7f, 0.08f, 5.6f, 0f),
                ("bucket", -18.6f, 0f, -6.4f, 0f), ("hoe", -13.3f, 0f, -6.55f, 95f), ("sack_slumped", -13.7f, 0f, -6.5f, 30f),
                // The tithe barn's front, the chapel stores.
                ("hay_bale", -35.55f, 0.37f, -7.95f, 3f), ("pitchfork", -34.4f, 0f, -7.8f, 80f),
                ("basket_lidded", -28.9f, 0f, 15.8f, 0f), ("sack_seeds", -28.55f, 0f, 15.55f, 20f), ("jar_clay_tall", -29.25f, 0f, 16.3f, 0f),
                // The new houses' doorsteps and the garden.
                ("barrel", -8.3f, 0f, 9.6f, 0f), ("crate_small", -4.9f, 0f, 9.6f, 20f),
                ("basket_open", -7.6f, 0f, 15.6f, 0f), ("cabbage", -7.6f, 0.08f, 15.6f, 0f), ("cabbage", -6.6f, 0f, 16.4f, 0f), ("cabbage", -6.1f, 0f, 16.5f, 40f),
                ("cabbage", -5.6f, 0f, 16.4f, 80f), ("hoe", -8.6f, 0f, 16.2f, 10f), ("bucket", -8.8f, 0f, 14.9f, 0f), ("carrots_bunch", -7f, 0f, 17.2f, 0f),
                ("sack_tied", -32.3f, 0f, 22.6f, 0f), ("crate_large", -28.9f, 0f, 22.6f, 10f), ("bucket", -29.6f, 0f, 22.55f, 0f),
                ("barrel", -43.1f, 0f, -8.1f, 0f), ("basket_open", -43.65f, 0f, -8f, 0f), ("pitchfork", -46.9f, 0f, -8.3f, 90f));
            TownBlock(env, TownClutter, "hay_bale", new Vector3(-36f, 0f, -7.95f), 0f);
            TownBlock(env, TownClutter, "hay_bale", new Vector3(-35.1f, 0f, -7.9f), 6f);
        }

        // ---- The market: Z-4's two rows stay; goods go on the counters, between the stalls and at the rows' ends ----

        private static void TownMarket(GameObject env, GameObject dressing)
        {
            // The lane between the counters (|x| under 3.65) is left as it is. Counter tops are 0.9 m.
            float Z(int stall) => MarketRowZ(stall);
            TownLoose(dressing, TownClutter,
                ("coin_box", -4.6f, 0.9f, Z(0) + 1.05f, 90f), ("balance_scale", -4.55f, 0.9f, Z(1) - 1.05f, 90f), ("coin_box", -4.6f, 0.9f, Z(2) + 1.05f, 90f),
                ("balance_scale", 4.55f, 0.9f, Z(0) + 1.05f, 270f), ("coin_box", 4.6f, 0.9f, Z(1) - 1.05f, 270f), ("coin_box", 4.6f, 0.9f, Z(3) - 1.05f, 270f),
                // In the gaps between stalls, behind the counters' line.
                ("basket_open", -4.5f, 0f, -8.6f, 0f), ("apples_three", -4.5f, 0.1f, -8.6f, 0f), ("jar_clay_tall", -4.6f, 0f, -11.8f, 0f), ("basket_lidded", -4.5f, 0f, -15f, 30f),
                ("sack_tied", 4.55f, 0f, -8.6f, 0f), ("basket_open", 4.5f, 0f, -11.8f, 0f), ("cabbage", 4.5f, 0.08f, -11.8f, 0f), ("pot_clay_lidded", 4.55f, 0f, -15f, 0f),
                // The south ends of the rows.
                ("crate_small", -4.6f, 0.41f, -18.45f, 25f), ("basket_open", -5.25f, 0f, -18.3f, 0f), ("jar_clay_tall", -4f, 0f, -18.85f, 0f), ("jug_stoneware", -5.2f, 0f, -18.8f, 60f),
                ("cheese_wheel", 4.6f, 0.41f, -18.5f, 0f), ("sack_tied", 5.25f, 0f, -18.35f, 0f), ("sack_slumped", 5.1f, 0f, -18.95f, 40f), ("barrel", 4f, 0f, -18.9f, 0f),
                // Stock behind the keepers.
                ("jar_clay_tall", -7.5f, 0f, -15.7f, 0f), ("jug_clay", -7.9f, 0f, -16.05f, 0f), ("pot_glazed", -7.45f, 0f, -16.2f, 0f), ("pot_clay_lidded", -8f, 0f, -15.6f, 50f),
                ("basket_open", 7.4f, 0f, -12.5f, 0f), ("apples_three", 7.4f, 0.1f, -12.5f, 0f), ("basket_lidded", 7.85f, 0f, -12.95f, 0f), ("crate_open", 7.5f, 0f, -15.3f, 15f),
                ("cabbage", 7.5f, 0.05f, -15.3f, 0f));
            TownBlock(env, TownClutter, "crate_large", new Vector3(-4.6f, 0f, -18.45f), 8f);
            TownBlock(env, TownClutter, "crate_large", new Vector3(4.6f, 0f, -18.5f), -10f);

            // Fennick's Alchemicals: a work table and shelves behind him, glass on the table (its top is 0.85 m).
            TownBlock(env, TownClutter, "work_table", new Vector3(12.2f, 0f, -8.4f), 0f);
            TownBlock(env, TownClutter, "shelf_unit", new Vector3(13.5f, 0f, -8.45f), 0f);
            TownLoose(dressing, TownClutter,
                ("alembic", 11.85f, 0.85f, -8.4f, 0f), ("retort_glass", 12.2f, 0.85f, -8.35f, 20f), ("mortar_pestle", 12.55f, 0.85f, -8.45f, 0f),
                ("potion_round_red", 12.4f, 0.85f, -8.2f, 0f), ("potion_stout_green", 12.05f, 0.85f, -8.2f, 0f), ("jar_herbs_glass", 12.65f, 0.85f, -8.25f, 0f),
                ("cauldron_small", 11.3f, 0f, -8.2f, 0f));
        }

        // ---- The forge: the X-3 stand-ins make way for the smithy set ----

        private static void TownForge(GameObject env, GameObject dressing)
        {
            foreach (var old in new[] { "stone-forge-hearth", "blacksmith-anvil", "quench-trough" })
            {
                TownRemove(env, old);
            }

            TownRemove(dressing, "forge-bellows");
            // Between the smith's shack and the lean-to, south of where Durgan stands (38, -3). The hearth's mouth faces him.
            TownBlock(env, TownClutter, "forge_hearth", new Vector3(39.6f, 0f, -6.3f), 0f);
            TownBlock(env, TownClutter, "anvil_on_stump", new Vector3(39.2f, 0f, -4.5f), 20f);
            TownBlock(env, TownClutter, "quench_trough", new Vector3(40.9f, 0f, -4.9f), 0f);
            TownBlock(env, TownClutter, "grindstone", new Vector3(36.7f, 0f, -3.9f), 80f);
            TownLoose(dressing, TownClutter,
                ("bellows", 40.6f, 0f, -6.4f, 90f), ("coal_heap", 38.75f, 0f, -6.6f, 0f), ("coal_heap", 38.6f, 0f, -6.2f, 50f), ("bar_stock", 38.5f, 0f, -5.3f, 70f),
                ("ingot_stack", 40.3f, 0f, -5.5f, 0f), ("sledge", 38.4f, 0f, -4.2f, 30f), ("tongs_smith", 39.9f, 0f, -4.3f, -20f), ("hammer_smith", 39.2f, 0.75f, -4.5f, 40f),
                ("bucket", 40.3f, 0f, -4.4f, 0f), ("horseshoes_pair", 38.9f, 0f, -5.1f, 0f));
        }

        // ---- The Lucky Strike: the taproom is open at the front; mugs and jugs on the bar and the tables ----

        private static void TownLuckyStrike(GameObject dressing)
        {
            // The bar is the tavern prefab's counter (x 14 to 20, z 13.4, a metre high); the kit tables are 0.83 m.
            TownLoose(dressing, TownClutter,
                ("mug_pewter", 14.6f, 1.02f, 13.4f, 0f), ("tankard_wood", 15.3f, 1.02f, 13.35f, 40f), ("jug_stoneware", 16.2f, 1.02f, 13.45f, 0f), ("bottle_wine_green", 17f, 1.02f, 13.5f, 0f),
                ("bottle_wicker", 17.3f, 1.02f, 13.45f, 0f), ("mug_pewter", 18.1f, 1.02f, 13.35f, 90f), ("plate_pewter", 18.9f, 1.02f, 13.4f, 0f), ("tankard_wood", 19.5f, 1.02f, 13.4f, 200f),
                ("tankard_wood", 14.1f, 0.83f, 9.1f, 0f), ("mug_pewter", 14.9f, 0.83f, 8.85f, 60f), ("plate_wood", 14.5f, 0.83f, 9.15f, 0f), ("loaf_round", 14.5f, 0.85f, 9.15f, 0f),
                ("candlestick_iron", 14.5f, 0.83f, 8.8f, 0f),
                ("jug_clay", 19.5f, 0.83f, 8.5f, 0f), ("mug_pewter", 19.1f, 0.83f, 8.65f, 0f), ("tankard_wood", 19.95f, 0.83f, 8.35f, 120f), ("bowl_wood", 19.2f, 0.83f, 8.3f, 0f),
                ("cheese_wedge", 19.85f, 0.83f, 8.7f, 0f),
                // Kegs and stores at the ends of the bar, stools at the bar and the tables' ends.
                ("barrel", 13f, 0f, 13.3f, 0f), ("barrel", 13.45f, 0f, 13.55f, 30f), ("crate_large", 21f, 0f, 13.4f, 5f), ("sack_tied", 20.6f, 0f, 12.9f, 0f),
                ("stool", 13.3f, 0f, 9f, 0f), ("stool", 20.7f, 0f, 8.5f, 0f), ("stool", 16f, 0f, 12.3f, 0f), ("stool", 18f, 0f, 12.3f, 0f));
        }

        // ---- The Compact's guildhall: no interior in this layout, so the signs and two benches outside ----

        private static void TownGuildhall(GameObject env, GameObject dressing)
        {
            // The post sign stands west of the hall's path with its arm over the path's edge.
            TownBlock(env, TownSun, "guild_sign_post", new Vector3(23.4f, 0f, 21.3f), 180f);
            // On the hall's front wall, found from the building's own collider (the wall's depth isn't in any doc).
            if (TownWallOf(env, "Compact Guildhall", new Vector3(29.4f, 2.5f, 15f), Vector3.forward, out var right))
            {
                TownPiece(dressing, TownSun, "guild_sign_wall", new Vector3(29.4f, 3.4f, right.z - 0.02f), 270f);
            }

            if (TownWallOf(env, "Compact Guildhall", new Vector3(22.8f, 2.5f, 15f), Vector3.forward, out var left))
            {
                TownPiece(dressing, TownSun, "guild_emblem_plate", new Vector3(22.8f, 2.1f, left.z - 0.02f), 180f);
                TownBlock(env, TownGuild, "guild_bench", new Vector3(22.2f, 0f, left.z - 0.35f), 180f);
                TownBlock(env, TownGuild, "guild_bench", new Vector3(29.8f, 0f, left.z - 0.35f), 180f);
            }
        }

        // ---- The Diggings: raw timber, canvas and mud ----

        private static void TownDiggings(GameObject env, GameObject dressing)
        {
            TownLoose(dressing, TownClutter,
                // The prospector's tent.
                ("bedroll", 20.7f, 0f, -14.7f, 80f), ("backpack", 16.5f, 0f, -14.2f, 30f), ("pan_iron", 17.3f, 0f, -12.4f, 0f), ("pot_iron", 16.9f, 0f, -12.7f, 0f),
                ("pickaxe", 21f, 0f, -14f, 40f), ("bucket", 16.5f, 0f, -13.2f, 0f),
                // Behind the shacks.
                ("crate_large", 29.2f, 0f, -15.6f, 12f), ("rope_coil", 31f, 0f, -15.4f, 0f), ("shovel", 32.4f, 0f, -15.3f, 70f), ("bucket", 33.6f, 0f, -15.5f, 0f),
                // Stores at the store tent's west wall (a dead end between the shacks).
                ("barrel", 44.4f, 0f, -9.75f, 0f), ("barrel", 44f, 0f, -9.45f, 0f), ("barrel", 44.45f, 0f, -9.15f, 20f), ("sack_tied", 44.45f, 0f, -11.45f, 0f),
                ("sack_tied", 44.3f, 0f, -11.95f, 60f), ("lantern_iron", 44.3f, 0.6f, -10.6f, 0f));
            TownBlock(env, TownMineKit, "mine_crate_large", new Vector3(44.3f, 0f, -10.6f), 8f);
        }

        // ---- The mine gate: rails, carts, crates and fences from the mine kit ----

        private static void TownMineGate(GameObject env, GameObject dressing)
        {
            // The T-2 track pieces make way for the mine kit's rails on the same line (2 m each), with a buffer at the
            // yard end. Rails are walked over: no collider.
            TownRemove(env, "Track");
            for (var z = 3f; z < 18f; z += 2f)
            {
                TownPiece(dressing, TownMineKit, "mine_rail_straight", new Vector3(43f, 0f, z));
            }

            TownPiece(dressing, TownMineKit, "mine_rail_end_stop", new Vector3(43f, 0f, 18.6f));
            // Two carts on the rails (rail tops are 0.12 m), north of the mine-track routine spot.
            TownBlock(env, TownMineKit, "mine_cart_loaded", new Vector3(43f, 0.12f, 10.9f), 0f);
            TownBlock(env, TownMineKit, "mine_cart_empty", new Vector3(43f, 0.12f, 12.4f), 0f);
            TownBlock(env, TownMineKit, "mine_hand_cart", new Vector3(41f, 0f, 15.6f), 25f);
            TownBlock(env, TownMineKit, "mine_windlass", new Vector3(42f, 0f, 28.4f), 30f);

            // The two T-2 crates by the gate make way for the mine kit's.
            TownRemove(env, "Crate");
            TownBlock(env, TownMineKit, "mine_crate_stack", new Vector3(50.4f, 0f, 22.7f), 8f);
            TownBlock(env, TownMineKit, "mine_crate_small", new Vector3(48.9f, 0f, 22.9f), 35f);
            TownBlock(env, TownMineKit, "mine_lantern_post", new Vector3(47.6f, 0f, 23.2f), 180f, new Vector3(0.3f, 2.4f, 0.3f));
            // Shoring against the hill either side of the mouth (the hill's box is right behind them).
            TownPiece(dressing, TownMineKit, "mine_shoring_panel", new Vector3(53.85f, 0f, 13.4f), 270f);
            TownPiece(dressing, TownMineKit, "mine_shoring_panel", new Vector3(53.85f, 0f, 22.6f), 270f);
            // Rail fences close the yard's sides, from the hill out; the way to the gate and the track stay open.
            TownFence(env, "Gate yard south", new Vector3(48f, 0f, 11.8f), new Vector3(54f, 0f, 11.8f), "fence_rail_panel", "fence_post_round");
            TownFence(env, "Gate yard north", new Vector3(48f, 0f, 24.4f), new Vector3(54f, 0f, 24.4f), "fence_rail_panel", "fence_post_round");

            TownLoose(dressing, TownClutter,
                ("pickaxe", 49.3f, 0f, 21.7f, 40f), ("shovel", 51.2f, 0f, 21.6f, 100f), ("rope_coil", 48.5f, 0f, 22.2f, 0f), ("bucket", 49.9f, 0f, 21.8f, 0f),
                ("lantern_iron", 50.4f, 1.6f, 22.7f, 0f), ("sledge", 44.9f, 0f, 12.6f, 60f), ("pickaxe", 41.6f, 0f, 14.4f, 10f));
        }

        // ---- Colour ----

        /// <summary>
        /// AA-2 rule 4: Y-1 found everything warm and orange under Silverdell's light. Two causes: the dusk sun the scene
        /// is built with, and the town grade (Preset_TownDusk: a warm filter and orange highlights, all day). The
        /// textures and the shared preset are left alone. Silverdell gets a golden dusk sun and a second, stronger grade
        /// of its own that overrides only the filter and the highlight tone, so plaster reads ochre, slate grey-blue and
        /// moss green again. The Burnt Mill keeps the old look.
        /// </summary>
        private static void TownSilverdellColour(GameObject parent)
        {
            if (!TownColourPass)
            {
                return;
            }

            var sun = Object.FindObjectsByType<Light>(FindObjectsInactive.Include).First(l => l.type == LightType.Directional);
            sun.color = TownDuskSun;

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(TownGradePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, TownGradePath);
            }

            foreach (var component in profile.components.ToList())
            {
                Object.DestroyImmediate(component, true);
            }

            profile.components.Clear();
            profile.Add<ColorAdjustments>(false).colorFilter.Override(TownColourFilter);
            profile.Add<SplitToning>(false).highlights.Override(TownHighlightTone);
            foreach (var component in profile.components)
            {
                component.name = component.GetType().Name;
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }

            EditorUtility.SetDirty(profile);
            var volume = new GameObject("Grade AA-2 (Silverdell colour)").AddComponent<Volume>();
            volume.transform.SetParent(parent.transform, false);
            volume.isGlobal = true;
            // Above the town preset's volume (priority 0), so these two values win and everything else passes through.
            volume.priority = 1f;
            volume.sharedProfile = profile;
        }

        // ---- Helpers ----

        /// <summary>A piece's model, or null on a machine without the FBX files (they are laptop-only).</summary>
        private static GameObject TownModel(string set, string piece)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>($"{BlenderModelsImporter.TargetRoot}/{set}/Models/{piece}.fbx");
        }

        /// <summary>
        /// Places one piece as decoration (no collider). <paramref name="at"/> is the pivot: the ground under the middle
        /// of most pieces (see each set's README). The front of a piece faces +Z at yaw 0. With <paramref name="local"/>
        /// the place and turn are inside the parent (a house or a fence run).
        /// </summary>
        private static GameObject TownPiece(GameObject parent, string set, string piece, Vector3 at, float yaw = 0f, bool local = false)
        {
            var model = TownModel(set, piece);
            if (model == null)
            {
                _townMissing++;
                return null;
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(model, parent.transform);
            go.name = TownPrefix + piece;
            // Keep the FBX root's own import rotation and scale, and turn it about the vertical (as the bot kits do).
            var turn = Quaternion.Euler(0f, yaw, 0f) * model.transform.localRotation;
            if (local)
            {
                go.transform.localPosition = at;
                go.transform.localRotation = turn;
            }
            else
            {
                go.transform.SetPositionAndRotation(at, turn);
            }

            go.transform.localScale = model.transform.localScale;
            if (go.GetComponentInParent<Fadeable>() != null)
            {
                return go; // part of a house or a ruin, which fades as one
            }

            if (TownBounds(go).max.y >= FadeableHeight)
            {
                // Tall enough to hide someone: it fades like the kit's walls (Y-1's materials are on the painted shader).
                go.AddComponent<Fadeable>();
            }
            else
            {
                // Nothing moves or fades it: let it batch.
                foreach (var part in go.GetComponentsInChildren<Transform>())
                {
                    GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic);
                }
            }

            return go;
        }

        /// <summary>
        /// Places one piece that blocks: a box collider round it (or a smaller box of <paramref name="trunk"/> size at its
        /// pivot, for a post with an arm). It must go under the environment so the NavMesh bake goes round it.
        /// </summary>
        private static GameObject TownBlock(GameObject env, string set, string piece, Vector3 at, float yaw, Vector3? trunk = null)
        {
            var go = TownPiece(env, set, piece, at, yaw);
            if (go == null)
            {
                return null;
            }

            var bounds = TownBounds(go);
            var box = go.AddComponent<BoxCollider>();
            if (trunk.HasValue)
            {
                box.center = new Vector3(0f, trunk.Value.y / 2f, 0f);
                box.size = trunk.Value;
            }
            else
            {
                box.center = bounds.center;
                box.size = Vector3.Max(bounds.size, new Vector3(0.2f, 0.2f, 0.2f));
            }

            return go;
        }

        /// <summary>Small things with no collider, as (piece, x, y, z, yaw). y is the top of whatever they stand on.</summary>
        private static void TownLoose(GameObject dressing, string set, params (string piece, float x, float y, float z, float yaw)[] items)
        {
            foreach (var (piece, x, y, z, yaw) in items)
            {
                TownPiece(dressing, set, piece, new Vector3(x, y, z), yaw);
            }
        }

        /// <summary>The piece's box in its own axes, from its full-detail meshes (a world box over-sizes a turned piece).</summary>
        private static Bounds TownBounds(GameObject go)
        {
            var group = go.GetComponentInChildren<LODGroup>();
            var renderers = group != null && group.lodCount > 0 ? group.GetLODs()[0].renderers : go.GetComponentsInChildren<Renderer>();
            var lo = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var hi = -lo;
            foreach (var renderer in renderers)
            {
                var filter = renderer != null ? renderer.GetComponent<MeshFilter>() : null;
                if (filter == null || filter.sharedMesh == null)
                {
                    continue;
                }

                var b = filter.sharedMesh.bounds;
                for (var c = 0; c < 8; c++)
                {
                    var corner = new Vector3((c & 1) == 0 ? b.min.x : b.max.x, (c & 2) == 0 ? b.min.y : b.max.y, (c & 4) == 0 ? b.min.z : b.max.z);
                    var point = go.transform.InverseTransformPoint(filter.transform.TransformPoint(corner));
                    lo = Vector3.Min(lo, point);
                    hi = Vector3.Max(hi, point);
                }
            }

            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            if (lo.x <= hi.x)
            {
                bounds.SetMinMax(lo, hi);
            }

            return bounds;
        }

        /// <summary>An empty parent for pieces that belong together (a house, a fence run). With <paramref name="fade"/> they fade as one.</summary>
        private static GameObject TownGroup(GameObject parent, string name, Vector3 at, float yaw, bool fade)
        {
            var group = new GameObject(TownPrefix + name);
            group.transform.SetParent(parent.transform, false);
            group.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            if (fade)
            {
                group.AddComponent<Fadeable>();
            }

            return group;
        }

        /// <summary>Takes out the old pieces with this name directly under a root (their Blender replacements follow).</summary>
        private static void TownRemove(GameObject parent, string name)
        {
            foreach (var child in parent.transform.Cast<Transform>().Where(t => t.name == name).ToList())
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }

        /// <summary>
        /// A straight fence between two points a whole number of 2 m panels apart: a panel between every pair of posts,
        /// a post at every 2 m point (the panels carry none), and one thin box collider for the run.
        /// </summary>
        private static GameObject TownFence(GameObject env, string name, Vector3 from, Vector3 to, string panel, string post, bool firstPost = true)
        {
            var along = to - from;
            var count = Mathf.Max(1, Mathf.RoundToInt(along.magnitude / 2f));
            // A panel runs along its own x: turn x onto the line.
            var yaw = Mathf.Atan2(-along.z, along.x) * Mathf.Rad2Deg;
            var run = TownGroup(env, "Fence " + name, (from + to) / 2f, yaw, false);
            for (var i = 0; i < count; i++)
            {
                TownPiece(run, TownFences, panel, new Vector3(-count + 1f + (i * 2f), 0f, 0f), 0f, true);
            }

            for (var i = firstPost ? 0 : 1; i <= count; i++)
            {
                TownPiece(run, TownFences, post, new Vector3(-count + (i * 2f), 0f, 0f), 0f, true);
            }

            var box = run.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.55f, 0f);
            box.size = new Vector3((count * 2f) + 0.2f, 1.1f, 0.2f);
            return run;
        }

        /// <summary>
        /// A timber-framed house shell from the house kit: 4 m wide, one 2 m bay deep per entry in <paramref name="left"/>
        /// and <paramref name="right"/> (side walls, front to back). The door and a window face the house's own +z; the
        /// ridge runs front to back under a slate roof, with a gable at each end and a chimney. One collider for the
        /// shell (the door doesn't open: no interior yet), and the whole house fades as one when it hides the party.
        /// </summary>
        private static GameObject TownHouse(GameObject env, string name, Vector3 at, float yaw, string[] left, string[] right)
        {
            var bays = left.Length;
            var half = bays; // half the depth in metres (2 m a bay)
            var house = TownGroup(env, name, at, yaw, true);
            GameObject Part(string piece, float x, float y, float z, float turn) => TownPiece(house, TownHouseKit, piece, new Vector3(x, y, z), turn, true);

            Part("house_wall_doorway", -1f, 0f, half, 0f);
            Part("house_wall_window", 1f, 0f, half, 0f);
            // The leaf hangs from its hinge edge and runs toward the house's -x: closed, it fills the doorway.
            Part("house_door_leaf", -0.5f, 0f, half, 0f);
            Part("house_wall_plain_4m", 0f, 0f, -half, 180f);
            for (var bay = 0; bay < bays; bay++)
            {
                var z = half - 1f - (bay * 2f);
                Part(right[bay], 2f, 0f, z, 90f);
                Part(left[bay], -2f, 0f, z, 270f);
                if (right[bay] == "house_wall_window")
                {
                    Part("house_shutters", 2.2f, 1f, z, 90f);
                }

                // Flagstones a little sunk, so the floor shows when the house fades.
                Part("house_floor_flagstone", -1f, -0.06f, z, 0f);
                Part("house_floor_flagstone", 1f, -0.06f, z, 0f);
                // The roof sits on the wall top (3 m); a 45 degree pitch over 4 m puts the ridge 2 m higher.
                Part("house_roof_gable", 0f, 3f, z, 0f);
                Part("house_roof_ridge", 0f, 5f, z, 0f);
            }

            foreach (var x in new[] { -2f, 2f })
            {
                Part("house_corner_post", x, 0f, half, 0f);
                Part("house_corner_post", x, 0f, -half, 0f);
            }

            Part("house_gable_end", 0f, 3f, half, 0f);
            Part("house_gable_end", 0f, 3f, -half, 180f);
            Part("house_chimney", 1f, 3.75f, -half + 1.2f, 0f);
            // ChimneySmoke (run after this) puts smoke on every "Smoke Point".
            var smoke = new GameObject(KitLibrary.SmokePoint).transform;
            smoke.SetParent(house.transform, false);
            smoke.localPosition = new Vector3(1f, 5.4f, -half + 1.2f);

            var box = house.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1.5f, 0f);
            box.size = new Vector3(4.4f, 3f, (bays * 2f) + 0.4f);
            return house;
        }

        /// <summary>
        /// Where a level ray first meets a named building's own collider: its wall, give or take the roof's overhang.
        /// Used to hang things on a kit building whose wall depth no doc gives.
        /// </summary>
        private static bool TownWallOf(GameObject env, string building, Vector3 from, Vector3 direction, out Vector3 point)
        {
            Physics.SyncTransforms();
            point = default;
            var found = false;
            var nearest = float.MaxValue;
            foreach (var child in env.transform.Cast<Transform>().Where(t => t.name == building))
            {
                foreach (var collider in child.GetComponents<Collider>())
                {
                    if (collider.Raycast(new Ray(from, direction), out var hit, 40f) && hit.distance < nearest)
                    {
                        nearest = hit.distance;
                        point = hit.point;
                        found = true;
                    }
                }
            }

            return found;
        }
    }
}
