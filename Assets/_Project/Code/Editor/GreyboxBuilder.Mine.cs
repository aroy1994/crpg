using System.Collections.Generic;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// M8a: the Deepdelve mine's three levels, each a run of rooms and corridors (floor rectangles, rock walls
    /// grown around them), unlit except for the lamps placed here. Encounters are fixed at level 1, 2 and 3.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        public const string UpperFromTownSpawn = "upper.from-town";
        public const string UpperFromDeepSpawn = "upper.from-deep";
        public const string DeepFromUpperSpawn = "deep.from-upper";
        public const string DeepFromBreachSpawn = "deep.from-breach";
        public const string BreachFromDeepSpawn = "breach.from-deep";

        private static readonly Color LampWarm = new Color(1f, 0.66f, 0.36f);
        private static readonly Color WardViolet = new Color(0.62f, 0.35f, 1f);

        /// <summary>T-2: the kit's rock chunks that make the mine's walls.</summary>
        private static readonly string[] MineRock = { "rock_wall_a", "rock_wall_b", "rock_wall_c" };

        private static void MineLighting()
        {
            // T-2: a touch more ambient than the greybox had, so the kit's rock and timber read in the dark (the rules'
            // light levels come from the light zones, not from this).
            SetLighting(new Color(0.6f, 0.62f, 0.75f), 0.4f, new Vector3(60f, -40f, 0f),
                new Color(0.2f, 0.21f, 0.27f), new Color(0.14f, 0.13f, 0.15f), new Color(0.08f, 0.07f, 0.07f));
        }

        private static void BuildUpperWorkings()
        {
            var scene = StartScene(SceneNames.MineUpperWorkings);
            MineLighting();
            var env = Root("Environment");
            var floor = Mat("Mine Floor", new Color(0.3f, 0.27f, 0.23f));
            var rock = Mat("Mine Rock", new Color(0.27f, 0.25f, 0.23f));
            var timber = Mat("Mine Timber", new Color(0.36f, 0.26f, 0.17f));
            var dark = Mat("Mine Mouth", new Color(0.04f, 0.04f, 0.05f));
            var daylight = Mat("Daylight", new Color(0.8f, 0.8f, 0.7f), 0.1f, new Color(0.6f, 0.6f, 0.5f));
            var labels = Root("Labels");
            var spawns = Root("Spawn Points");
            var lights = Root("Lights");
            var props = Root("Props");

            var rooms = new List<Rect>
            {
                new Rect(0f, -6f, 14f, 12f),    // entrance gallery
                new Rect(14f, -2f, 20f, 4f),    // tunnel east
                new Rect(34f, -10f, 16f, 20f),  // collapsed tunnels
                new Rect(40f, 10f, 4f, 14f),    // north tunnel
                new Rect(34f, 24f, 18f, 12f),   // trapped miners
                new Rect(40f, -24f, 4f, 14f),   // south tunnel
                new Rect(36f, -34f, 12f, 10f),  // Tobs's hiding place
                new Rect(50f, -2f, 16f, 4f),    // tunnel to the saboteurs
                new Rect(66f, -8f, 14f, 16f),   // saboteurs' working
            };
            for (var i = 0; i < rooms.Count; i++)
            {
                Floor(env, $"Floor {i + 1}", rooms[i], floor);
            }

            WallsAround(env, rooms, rock, MineRock);
            Grade(lights, ArtLookTestBuilder.DungeonProfilePath);

            Exit(env, "Way out to Silverdell", new Vector3(0.8f, 1f, 0f), new Vector3(0.6f, 2f, 4f), SceneNames.Silverdell, SilverdellMineGateSpawn, daylight);
            var start = Spawn(spawns, UpperFromTownSpawn, new Vector3(4f, 0f, 0f), 90f);

            // T-4: M2 ends on entering the mine with two leads in hand.
            var triggers = Root("Story Triggers");
            Trigger(triggers, "M2_EnterMine", new Vector3(6f, 1f, 0f), new Vector3(8f, 4f, 8f), "flag.m2-entered-mine", "flag.m2-leads-done");

            // T-5 (M3): the trapped miners, Tobs, the saboteurs' clues and the end of the level by the shaft.
            Trigger(triggers, "M3_TrappedMiners", new Vector3(44f, 1f, 30f), new Vector3(12f, 4f, 10f), "flag.m3-miners-found");
            Trigger(triggers, "M3_Tobs", new Vector3(42f, 1f, -32f), new Vector3(10f, 4f, 8f), "flag.m3-tobs-found");
            Trigger(triggers, "M3_ShaftDown", new Vector3(75f, 1f, 3f), new Vector3(8f, 4f, 8f), "flag.m3-done", "flag.m3-clues-found");
            ReadSpot(props, "Foreman's Satchel", new Vector3(4f, 0.45f, -5.2f), "M3_CoombsSatchel");
            Lamp(lights, "Entrance Lamp", new Vector3(5f, 0f, 4.5f), LampWarm, 10f);
            Label(labels, "Entrance gallery", new Vector3(7f, 5f, -3f));
            for (var x = 8f; x < 34f; x += 6f)
            {
                var north = Box(props, "Prop Post North", new Vector3(x, 1.5f, x < 14f ? 5.5f : 1.7f), new Vector3(0.4f, 3f, 0.4f), timber);
                var south = Box(props, "Prop Post South", new Vector3(x, 1.5f, x < 14f ? -5.5f : -1.7f), new Vector3(0.4f, 3f, 0.4f), timber);
                if (x >= 14f)
                {
                    // T-2: in the tunnel the two posts become one timber frame across it (the posts still block).
                    Dress(north, "mine_support_frame", new Vector3(x, 0f, 0f), 90f, new Vector3(1.15f, 1.05f, 1f));
                    HideRenderer(south);
                }
            }

            // T-2: the gallery and tunnel dressed as a working mine: track, an ore cart, tools, stores, drifting dust.
            for (var x = 15f; x < 34f; x += 2f)
            {
                Decor(props, "rail_straight", "Track", new Vector3(x, 0f, -0.6f), 90f);
            }

            Kit(props, "ore_cart", "Ore Cart", new Vector3(10.5f, 0f, -4.6f), 90f);
            Kit(props, "barrel", "Barrel", new Vector3(1.6f, 0f, 5f));
            Kit(props, "crate", "Crate", new Vector3(12.8f, 0f, 4.8f), 15f);
            Kit(props, "crate_small", "Crate", new Vector3(11.7f, 0f, 5.2f), 40f);
            Kit(props, "tools_rack", "Tool Rack", new Vector3(7f, 0f, 5.6f), 180f);
            Decor(props, "pickaxe", "Pickaxe", new Vector3(3f, 0f, -5f), 30f);
            Decor(props, "collapse_beams", "Fallen Timbers", new Vector3(38.5f, 0f, -4f), 20f);
            Particles(props, "Dust", new Vector3(7f, 1.5f, 0f), ParticleLook.Dust);
            Particles(props, "Dust", new Vector3(42f, 1.5f, 0f), ParticleLook.Dust);

            Rubble(props, "Fallen Rock", new Vector3(24f, 0f, 1.2f), 4);
            Rubble(props, "Collapse West", new Vector3(37f, 0f, 7f), 6);
            Rubble(props, "Collapse East", new Vector3(48f, 0f, -8f), 5);

            // T-1: loose rubble from the blast is difficult terrain; the worst of the collapse is greater.
            var terrain = Root("Terrain");
            var scree = Mat("Mine Scree", new Color(0.34f, 0.31f, 0.27f));
            Terrain(terrain, "Fallen Rock Scree", new Vector3(24f, 0f, 0f), new Vector2(5f, 4f), false, scree, "rubble", "stone");
            Terrain(terrain, "Collapse West Scree", new Vector3(37.5f, 0f, 5f), new Vector2(6f, 6f), false, scree, "rubble", "stone");
            Terrain(terrain, "Collapse East Heap", new Vector3(47f, 0f, -7f), new Vector2(5f, 5f), true, scree, "rubble", "stone");
            Terrain(terrain, "Rockfall Scree", new Vector3(37f, 0f, 30f), new Vector2(5f, 6f), false, scree, "rubble", "stone");
            Label(labels, "Collapsed tunnels", new Vector3(42f, 6f, 0f), 1.2f);
            Encounter("encounter.mine-vermin-nest", new Vector3(44f, 0f, -5f), false, "creature.giant-rat", "creature.giant-rat", "creature.giant-centipede");
            Encounter("encounter.mine-wandering-vermin", new Vector3(46f, 0f, 6f), true, "creature.giant-rat", "creature.giant-rat");

            Rubble(props, "Rockfall", new Vector3(36f, 0f, 33f), 5);
            Lamp(lights, "Miners' Candle", new Vector3(48f, 0f, 33f), LampWarm, 7f);
            var stillTrapped = Gate(props, "Trapped Miners (until the choice)", "flag.m3-miners-resolved", false);
            stillTrapped.AddComponent<StageMarker>().Id = "trapped-miners";
            stillTrapped.transform.position = new Vector3(44f, 0f, 31f);
            for (var i = 0; i < 4; i++)
            {
                var miner = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                TestMovementSceneBuilder.Place(miner, stillTrapped, $"Trapped Miner {i + 1}", new Vector3(44f + (i * 1.4f), 0.9f, 31f + (i % 2)), new Vector3(0.75f, 0.9f, 0.75f), Mat("Miner", new Color(0.45f, 0.38f, 0.28f)));
            }

            Label(labels, "Trapped miners", new Vector3(44f, 5f, 30f), 1.2f);

            Dress(Box(props, "Crate 1", new Vector3(38f, 0.5f, -32f), new Vector3(1f, 1f, 1f), timber), "crate", new Vector3(38f, 0f, -32f), 0f, Vector3.one * 1.08f);
            Dress(Box(props, "Crate 2", new Vector3(39.2f, 0.4f, -32.4f), new Vector3(0.8f, 0.8f, 0.8f), timber, 20f), "crate_small", new Vector3(39.2f, 0f, -32.4f), 20f, Vector3.one * 1.4f);
            Decor(props, "candle_cluster", "Tobs's Candles", new Vector3(45.5f, 0f, -32.6f));
            Box(props, "Bedroll", new Vector3(44f, 0.08f, -31f), new Vector3(1f, 0.15f, 2f), Mat("Bedroll", new Color(0.4f, 0.32f, 0.22f)));
            Label(labels, "Tobs's hiding place", new Vector3(42f, 5f, -29f), 1.2f);

            // T-5: Tobs, pinned under a prop until freed (talking to him again offers it again).
            var pinned = Gate(props, "Tobs (until freed)", "flag.m3-tobs-joined", false);
            pinned.AddComponent<StageMarker>().Id = "tobs";
            pinned.transform.position = new Vector3(42f, 0f, -32f);
            Person(pinned, "Tobs", new Vector3(42f, 0f, -32f), "M3_Tobs", new Color(0.45f, 0.4f, 0.3f));
            Box(pinned, "Fallen Prop", new Vector3(42f, 0.3f, -31.2f), new Vector3(3f, 0.4f, 0.4f), timber, 25f);

            Lamp(lights, "Saboteurs' Lantern", new Vector3(70f, 0f, 6f), LampWarm, 9f);
            var kegs = Box(props, "Powder Kegs", new Vector3(77f, 0.5f, -6f), new Vector3(1.2f, 1f, 1.2f), Mat("Powder Keg", new Color(0.3f, 0.2f, 0.12f)));
            Dress(kegs, "powder_kegs_stack", new Vector3(77f, 0f, -6f), 0f, Vector3.one);
            Decor(props, "fuse_coil", "Fuse", new Vector3(75.2f, 0f, -5.4f), 160f);
            Kit(props, "crate", "Crate", new Vector3(78.6f, 0f, -3.6f), 10f);
            Decor(props, "winch", "Shaft Winch", new Vector3(78f, 0f, 5f), 90f);
            Label(labels, "Saboteurs' working", new Vector3(73f, 6f, -4f), 1.2f);
            // T-5: if digging out every miner took hours, the saboteurs are gone down the shaft before the party arrives.
            var saboteurs = Encounter("encounter.mine-saboteurs", new Vector3(72f, 0f, -2f), false, "creature.hollow-banner-cutthroat", "creature.hollow-banner-cutthroat");
            saboteurs.transform.SetParent(Gate(props, "Saboteurs (unless fled)", "flag.m3-saboteurs-fled", false).transform, true);
            ReadSpot(props, "Saboteurs' Things", new Vector3(75.5f, 0.45f, -3.2f), "M3_SearchCamp");

            // T-5: the shaft's timbers cracked in the blast; Brunna's crew shores it while the party is in town (M4).
            Exit(Gate(env, "Shaft (shored)", "flag.m4-done", true), "Shaft down to the Deep Works", new Vector3(78f, 0.6f, 5f), new Vector3(2f, 1.2f, 2f), SceneNames.MineDeepWorks, DeepFromUpperSpawn, dark);
            ReadSpot(Gate(env, "Shaft (cracked)", "flag.m4-done", false), "Cracked Shaft", new Vector3(78f, 1.4f, 3.4f), "M3_ShaftShut");
            Spawn(spawns, UpperFromDeepSpawn, new Vector3(74f, 0f, 4f), 270f);

            Area(Root("Areas"), "area.mine-upper-workings", Vector3.zero, Vector3.zero);
            FinishScene(scene, SceneNames.MineUpperWorkings, env, new Rect(-5f, -40f, 90f, 82f), start);
        }

        private static void BuildDeepWorks()
        {
            var scene = StartScene(SceneNames.MineDeepWorks);
            MineLighting();
            var env = Root("Environment");
            var floor = Mat("Deep Floor", new Color(0.24f, 0.24f, 0.24f));
            var rock = Mat("Deep Rock", new Color(0.2f, 0.21f, 0.23f));
            var timber = Mat("Mine Timber", new Color(0.36f, 0.26f, 0.17f));
            var water = Mat("Flood Water", new Color(0.07f, 0.13f, 0.16f), 0.92f);
            var dark = Mat("Mine Mouth", new Color(0.04f, 0.04f, 0.05f));
            var paper = Mat("Paper", new Color(0.8f, 0.76f, 0.65f));
            var labels = Root("Labels");
            var spawns = Root("Spawn Points");
            var lights = Root("Lights");
            var props = Root("Props");

            var rooms = new List<Rect>
            {
                new Rect(0f, -6f, 12f, 12f),    // shaft landing
                new Rect(12f, -3f, 18f, 6f),    // flooded tunnel
                new Rect(30f, -12f, 20f, 24f),  // flooded gallery
                new Rect(50f, -3f, 14f, 6f),    // tunnel to the hideout
                new Rect(64f, -10f, 18f, 20f),  // hideout
                new Rect(70f, 10f, 10f, 10f),   // evidence room
                new Rect(72f, -24f, 4f, 14f),   // south tunnel
                new Rect(68f, -32f, 12f, 8f),   // the crack down
            };
            for (var i = 0; i < rooms.Count; i++)
            {
                Floor(env, $"Floor {i + 1}", rooms[i], floor);
            }

            WallsAround(env, rooms, rock, MineRock);
            Grade(lights, ArtLookTestBuilder.DungeonProfilePath);

            Exit(env, "Shaft up to the Upper Workings", new Vector3(1.2f, 0.6f, 0f), new Vector3(1.6f, 1.2f, 2f), SceneNames.MineUpperWorkings, UpperFromDeepSpawn, dark);
            var start = Spawn(spawns, DeepFromUpperSpawn, new Vector3(4f, 0f, 0f), 90f);
            Lamp(lights, "Landing Lamp", new Vector3(5f, 0f, 4.5f), LampWarm, 9f);

            // T-1: the flooded galleries are difficult terrain (knee-deep water), the sump in the middle greater, and
            // the silt banks by the hideout tunnel are mud.
            var terrain = Root("Terrain");
            var deepWater = Mat("Deep Flood Water", new Color(0.04f, 0.09f, 0.12f), 0.95f);
            var silt = Mat("Mine Silt", new Color(0.22f, 0.19f, 0.15f), 0.55f);
            Terrain(terrain, "Flood Tunnel", new Vector3(22f, 0f, 0f), new Vector2(16f, 6f), false, water, "water");
            Terrain(terrain, "Flood Gallery", new Vector3(39f, 0f, 0f), new Vector2(18f, 24f), false, water, "water");
            Terrain(terrain, "Sump", new Vector3(44f, 0f, 0f), new Vector2(5f, 7f), true, deepWater, "water");
            Terrain(terrain, "Silt Bank", new Vector3(55f, 0f, 0f), new Vector2(6f, 5f), false, silt, "mud");
            for (var z = -8f; z <= 8f; z += 8f)
            {
                var pillar = Box(props, "Gallery Pillar", new Vector3(40f, 2f, z), new Vector3(1.6f, 4f, 1.6f), rock);
                Dress(pillar, "rock_wall_b", new Vector3(40f, 0f, z), z * 20f, new Vector3(0.62f, 1f, 0.62f));
            }

            Label(labels, "Flooded galleries", new Vector3(40f, 6f, 0f), 1.2f);
            Encounter("encounter.mine-flooded-gallery", new Vector3(36f, 0f, -6f), false, "creature.sump-ooze", "creature.giant-centipede", "creature.giant-centipede");
            Encounter("encounter.mine-banner-patrol", new Vector3(36f, 0f, 7f), true, "creature.hollow-banner-cutthroat", "creature.hollow-banner-cutthroat");

            Lamp(lights, "Hideout Lantern", new Vector3(67f, 0f, 7f), LampWarm, 10f);
            for (var i = 0; i < 3; i++)
            {
                Box(props, $"Hideout Bedroll {i + 1}", new Vector3(66.5f + (i * 2f), 0.08f, -8f), new Vector3(1f, 0.15f, 2f), Mat("Bedroll", new Color(0.4f, 0.32f, 0.22f)));
            }

            Dress(Box(props, "Hideout Crates", new Vector3(80f, 0.6f, -8f), new Vector3(1.2f, 1.2f, 1.2f), timber), "crate", new Vector3(80f, 0f, -8f), 0f, Vector3.one * 1.3f);
            Kit(props, "barrel", "Barrel", new Vector3(81f, 0f, -5.6f));
            Kit(props, "sack_pile", "Stores", new Vector3(65.6f, 0f, 5f), 90f);
            Decor(props, "ladder", "Ladder Up", new Vector3(0.7f, 0f, 2.6f), 90f);
            Particles(props, "Dust", new Vector3(20f, 1.5f, 0f), ParticleLook.Dust, 0.7f);
            Label(labels, "Hollow Banner hideout", new Vector3(73f, 6f, -4f), 1.2f);
            // T-5 (M5): Vettel's crew waits to talk (a parley): the story trigger opens it; a peaceful end hides them.
            var hideout = Encounter("encounter.mine-banner-hideout", new Vector3(74f, 0f, 2f), false, "creature.mags-vettel", "creature.hollow-banner-cutthroat");
            hideout.Parley = true;
            Lamp(lights, "Vettel's Lantern", new Vector3(75.5f, 0f, 3.5f), LampWarm, 8f);
            hideout.gameObject.AddComponent<StageMarker>().Id = "vettel";
            hideout.transform.SetParent(Gate(props, "Vettel's Crew (unless stood down)", "flag.m5-vettel-peaceful", false).transform, true);
            var deepTriggers = Root("Story Triggers");
            Trigger(deepTriggers, "M5_Vettel", new Vector3(70f, 1f, 0f), new Vector3(12f, 4f, 16f), "flag.m5-vettel-met");
            Trigger(deepTriggers, "M5_VettelAfter", new Vector3(72f, 1f, 0f), new Vector3(16f, 4f, 18f), "flag.m5-vettel-dealt", "flag.m5-vettel-beaten");

            Dress(Box(props, "Evidence Table", new Vector3(75f, 0.5f, 16f), new Vector3(3f, 1f, 1.6f), timber), "table", new Vector3(75f, 0f, 16f), 0f, new Vector3(1.9f, 1.2f, 1.8f));
            Dress(Box(props, "Orders", new Vector3(74.5f, 1.02f, 16f), new Vector3(0.6f, 0.03f, 0.8f), paper, 15f), "ledger", new Vector3(74.5f, 1f, 16f), 15f, Vector3.one * 1.4f);
            Dress(Box(props, "Letter", new Vector3(75.6f, 1.02f, 15.8f), new Vector3(0.5f, 0.03f, 0.6f), paper, -10f), "letters", new Vector3(75.8f, 1f, 15.8f), -10f, Vector3.one * 1.4f);
            Decor(props, "sealed_order", "Sealed Order", new Vector3(76.6f, 1f, 16.3f), 30f, 1.3f);
            Dress(Box(props, "Silver Chest", new Vector3(78f, 0.4f, 18.5f), new Vector3(1.2f, 0.8f, 0.8f), Mat("Silver Chest", new Color(0.45f, 0.45f, 0.5f), 0.6f)), "silver_chest", new Vector3(78f, 0f, 18.5f), 180f, Vector3.one);
            Kit(props, "strongbox", "Strongbox", new Vector3(71f, 0f, 19f), 70f);
            Lamp(lights, "Evidence Candle", new Vector3(72f, 0f, 18f), LampWarm, 6f);
            Label(labels, "Evidence room", new Vector3(75f, 5f, 15f), 1.2f);
            ReadSpot(props, "Evidence Table", new Vector3(73.2f, 1.3f, 16.9f), "M5_Evidence");

            Rubble(props, "Crack Rubble", new Vector3(70f, 0f, -30f), 4);
            // T-5: the crack only opens once the evidence is found (M5 done).
            Exit(Gate(env, "Crack (open)", "flag.m5-done", true), "Crack down to the Breach", new Vector3(78f, 0.6f, -30f), new Vector3(2f, 1.2f, 2.5f), SceneNames.MineBreach, BreachFromDeepSpawn, Mat("Breach Glow", new Color(0.2f, 0.1f, 0.3f), 0.2f, new Color(0.3f, 0.1f, 0.5f)));
            Spawn(spawns, DeepFromBreachSpawn, new Vector3(74f, 0f, -27f), 0f);

            Area(Root("Areas"), "area.mine-deep-works", Vector3.zero, Vector3.zero);
            FinishScene(scene, SceneNames.MineDeepWorks, env, new Rect(-5f, -38f, 92f, 64f), start);
        }

        private static void BuildBreach()
        {
            var scene = StartScene(SceneNames.MineBreach);
            MineLighting();
            var env = Root("Environment");
            var rough = Mat("Breach Rubble Floor", new Color(0.22f, 0.21f, 0.2f));
            var elder = Mat("Elder Stone", new Color(0.42f, 0.45f, 0.5f), 0.35f);
            var elderWall = Mat("Elder Wall", new Color(0.3f, 0.32f, 0.37f), 0.3f);
            var ward = Mat("Broken Ward", new Color(0.3f, 0.2f, 0.45f), 0.4f, new Color(0.35f, 0.15f, 0.6f));
            var dark = Mat("Mine Mouth", new Color(0.04f, 0.04f, 0.05f));
            var labels = Root("Labels");
            var spawns = Root("Spawn Points");
            var lights = Root("Lights");
            var props = Root("Props");

            var rooms = new List<Rect>
            {
                new Rect(0f, -6f, 12f, 12f),    // the crack in
                new Rect(12f, -14f, 28f, 28f),  // stone halls
                new Rect(40f, -3f, 16f, 6f),    // the broken wards
                new Rect(56f, -14f, 24f, 28f),  // final chamber
            };
            Floor(env, "Floor Crack", rooms[0], rough);
            for (var i = 1; i < rooms.Count; i++)
            {
                Floor(env, $"Floor Elder {i}", rooms[i], elder);
            }

            WallsAround(env, rooms, elderWall, "elder_wall_block");
            Grade(lights, ArtLookTestBuilder.DungeonProfilePath);

            Exit(env, "Crack up to the Deep Works", new Vector3(1.2f, 0.6f, 0f), new Vector3(1.6f, 1.2f, 2.5f), SceneNames.MineDeepWorks, DeepFromBreachSpawn, dark);
            var start = Spawn(spawns, BreachFromDeepSpawn, new Vector3(4f, 0f, 0f), 90f);
            Rubble(props, "Blast Rubble", new Vector3(9f, 0f, -4f), 5);

            // T-1: the blast's spill and the shattered ward ring are difficult terrain.
            var terrain = Root("Terrain");
            var spill = Mat("Breach Spill", new Color(0.27f, 0.25f, 0.24f));
            Terrain(terrain, "Blast Spill", new Vector3(8.5f, 0f, -3f), new Vector2(6f, 5f), false, spill, "rubble", "stone");
            Terrain(terrain, "Shattered Wards", new Vector3(48f, 0f, 0f), new Vector2(10f, 5f), false, spill, "rubble", "stone");
            Lamp(lights, "Crack Glow", new Vector3(6f, 0f, 4f), new Color(0.75f, 0.6f, 1f), 7f);

            for (var x = 18f; x <= 34f; x += 8f)
            {
                foreach (var z in new[] { -8f, 8f })
                {
                    var pillar = Cylinder(props, "Elder Pillar", new Vector3(x, 3f, z), new Vector3(1.6f, 3f, 1.6f), elder);
                    Dress(pillar, "elder_pillar", new Vector3(x, 0f, z), 0f, new Vector3(1.45f, 6f / 5.4f, 1.45f));
                }
            }

            // T-2: Elder Age stonework: arches at both ends of the ward passage, carved panels and fallen pillars.
            Kit(props, "elder_arch", "Elder Arch West", new Vector3(40f, 0f, 0f), 90f);
            Kit(props, "elder_arch", "Elder Arch East", new Vector3(56f, 0f, 0f), 90f);
            foreach (var x in new[] { 20f, 32f })
            {
                Decor(props, "elder_wall_panel", "Carved Panel", new Vector3(x, 0f, 13.7f), 180f);
                Decor(props, "elder_wall_panel", "Carved Panel", new Vector3(x, 0f, -13.7f), 0f);
            }

            Kit(props, "elder_pillar_broken", "Fallen Pillar", new Vector3(14.6f, 0f, 11.4f), 200f);
            Kit(props, "elder_pillar_broken", "Fallen Pillar", new Vector3(37.4f, 0f, -11.4f), 30f);
            Particles(props, "Dust", new Vector3(26f, 1.5f, 0f), ParticleLook.Dust);

            Label(labels, "Elder Age stone halls", new Vector3(26f, 7f, 0f), 1.3f, new Color(0.8f, 0.8f, 1f));
            Encounter("encounter.breach-touched", new Vector3(30f, 0f, 4f), false, "creature.touched-wretch", "creature.touched-hollowling");
            Encounter("encounter.breach-wandering-touched", new Vector3(20f, 0f, -9f), true, "creature.touched-sluggard", "creature.touched-sluggard");

            for (var i = 0; i < 3; i++)
            {
                var stone = Cylinder(props, $"Ward Stone {i + 1}", new Vector3(44f + (i * 4f), 0.7f, i % 2 == 0 ? 2.2f : -2.2f), new Vector3(0.6f, 0.7f, 0.6f), ward);
                stone.transform.rotation = Quaternion.Euler(15f + (i * 10f), i * 40f, 20f);
                Dress(stone, "ward_stone_shattered", new Vector3(stone.transform.position.x, 0f, stone.transform.position.z), i * 40f, Vector3.one);
                Particles(props, $"Ward Sparks {i + 1}", stone.transform.position + new Vector3(0f, 0.6f, 0f), ParticleLook.Embers, 0.6f);
                Lamp(lights, $"Ward Glow {i + 1}", new Vector3(44f + (i * 4f), -1f, i % 2 == 0 ? 2.2f : -2.2f), WardViolet, 6f);
            }

            Label(labels, "Broken wards", new Vector3(48f, 5f, 0f), 1.2f, new Color(0.85f, 0.75f, 1f));

            Cylinder(props, "Dais", new Vector3(68f, 0.15f, 0f), new Vector3(10f, 0.15f, 10f), elder);
            var seal = Box(props, "The Broken Seal", new Vector3(79f, 3f, 0f), new Vector3(1f, 6f, 8f), ward);
            Dress(seal, "elder_sealed_door", new Vector3(79.3f, 0f, 0f), -90f, new Vector3(1.8f, 1.35f, 1f));
            Particles(props, "Seal Sparks", new Vector3(77.5f, 2.5f, 0f), ParticleLook.Embers, 1.5f);
            Lamp(lights, "Seal Glow", new Vector3(76f, 0f, 0f), WardViolet, 14f);
            Label(labels, "Final chamber", new Vector3(68f, 7f, 0f), 1.4f, new Color(0.85f, 0.75f, 1f));
            Encounter("encounter.breach-vigil-final", new Vector3(70f, 0f, 0f), false, "creature.vigil-warden", "creature.vigil-armor", "creature.vigil-armor");

            Area(Root("Areas"), "area.mine-breach", Vector3.zero, Vector3.zero);
            FinishScene(scene, SceneNames.MineBreach, env, new Rect(-5f, -20f, 90f, 40f), start);
        }
    }
}
