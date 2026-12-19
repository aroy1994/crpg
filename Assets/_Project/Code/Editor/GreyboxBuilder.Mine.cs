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
            // U-3: raised again so the floor, the walls and every figure read from the game camera.
            SetLighting(new Color(0.6f, 0.62f, 0.75f), 0.65f, new Vector3(60f, -40f, 0f),
                new Color(0.36f, 0.36f, 0.43f), new Color(0.27f, 0.25f, 0.26f), new Color(0.15f, 0.13f, 0.12f));
        }

        /// <summary>U-3: the Breach is lit by the cold blue-white of the old ward-light, so its fill is cool and stronger.</summary>
        private static void BreachLighting()
        {
            SetLighting(new Color(0.75f, 0.85f, 1f), 0.8f, new Vector3(60f, -40f, 0f),
                new Color(0.38f, 0.42f, 0.56f), new Color(0.26f, 0.27f, 0.36f), new Color(0.14f, 0.12f, 0.18f));
        }

        private static void BuildUpperWorkings()
        {
            var scene = StartScene(SceneNames.MineUpperWorkings);
            var template = TemplateRoots(scene);
            MineLighting();
            var env = Root("Environment");
            var floor = Surface("Mine Floor", new Color(0.3f, 0.27f, 0.23f));
            var rock = Surface("Mine Rock", new Color(0.27f, 0.25f, 0.23f));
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

            var wayOut = Exit(env, "Way out to Silverdell", new Vector3(0.8f, 1f, 0f), new Vector3(0.6f, 2f, 4f), SceneNames.Silverdell, SilverdellMineGateSpawn, daylight);
            MineDoorwayArt(wayOut, lights, new Vector3(0.8f, 0f, 0f), 90f); // DD-1: a timbered doorway, not a pale slab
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
                if (x >= 14f || MineKitReady)
                {
                    // AA-2: the boxes stay as they were; the timber you see (posts in the gallery, a frame across the
                    // tunnel) is the mine kit's, placed in MineKitUpperWorkings.
                    HideRenderer(north);
                    HideRenderer(south);
                }
            }

            // T-2: the gallery and tunnel dressed as a working mine: tools, stores, drifting dust.
            // AA-2: the track, the ore cart and the crates are the mine kit's now (MineKitUpperWorkings).
            Kit(props, "barrel", "Barrel", new Vector3(1.6f, 0f, 5f));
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
            var scree = Surface("Mine Scree", new Color(0.34f, 0.31f, 0.27f));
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
                DressMiner(miner, i % 2 == 1, 180f + (i * 25f));
            }

            Label(labels, "Trapped miners", new Vector3(44f, 5f, 30f), 1.2f);

            MineKitDress(Box(props, "Crate 1", new Vector3(38f, 0.5f, -32f), new Vector3(1f, 1f, 1f), timber), "mine_crate_large", "crate", new Vector3(38f, 0f, -32f), 0f, Vector3.one * 1.08f);
            MineKitDress(Box(props, "Crate 2", new Vector3(39.2f, 0.4f, -32.4f), new Vector3(0.8f, 0.8f, 0.8f), timber, 20f), "mine_crate_small", "crate_small", new Vector3(39.2f, 0f, -32.4f), 20f, Vector3.one * 1.4f);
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
            // AA-2: their crates and the shaft's winch are the mine kit's now (MineKitUpperWorkings).
            Label(labels, "Saboteurs' working", new Vector3(73f, 6f, -4f), 1.2f);
            // T-5: if digging out every miner took hours, the saboteurs are gone down the shaft before the party arrives.
            var saboteurs = Encounter("encounter.mine-saboteurs", new Vector3(72f, 0f, -2f), false, "creature.hollow-banner-cutthroat", "creature.hollow-banner-cutthroat");
            saboteurs.transform.SetParent(Gate(props, "Saboteurs (unless fled)", "flag.m3-saboteurs-fled", false).transform, true);
            ReadSpot(props, "Saboteurs' Things", new Vector3(75.5f, 0.45f, -3.2f), "M3_SearchCamp");

            // T-5: the shaft's timbers cracked in the blast; Brunna's crew shores it while the party is in town (M4).
            Exit(Gate(env, "Shaft (shored)", "flag.m4-done", true), "Shaft down to the Deep Works", new Vector3(78f, 0.6f, 5f), new Vector3(2f, 1.2f, 2f), SceneNames.MineDeepWorks, DeepFromUpperSpawn, dark);
            ReadSpot(Gate(env, "Shaft (cracked)", "flag.m4-done", false), "Cracked Shaft", new Vector3(78f, 1.4f, 3.4f), "M3_ShaftShut");
            Spawn(spawns, UpperFromDeepSpawn, new Vector3(74f, 0f, 4f), 270f);

            MineKitUpperWorkings(props, lights);
            UpperWorkingsClutter(env, props);
            Area(Root("Areas"), "area.mine-upper-workings", Vector3.zero, Vector3.zero);
            UpperWorkingsBooks();
            // QB-1: a rough rock floor (spoil heaped at the walls, hollows that hold water) in place of the flat boxes.
            ShapeMine(scene, template, env, rooms, "Floor ", floor, "upper workings");
            FinishScene(scene, SceneNames.MineUpperWorkings, env, new Rect(-5f, -40f, 90f, 82f), start);
        }

        private static void BuildDeepWorks()
        {
            var scene = StartScene(SceneNames.MineDeepWorks);
            MineLighting();
            var env = Root("Environment");
            var floor = Surface("Deep Floor", new Color(0.24f, 0.24f, 0.24f));
            var rock = Surface("Deep Rock", new Color(0.2f, 0.21f, 0.23f));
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
            var silt = Surface("Mine Silt", new Color(0.22f, 0.19f, 0.15f), 0.55f);
            Terrain(terrain, "Flood Tunnel", new Vector3(22f, 0f, 0f), new Vector2(16f, 6f), false, water, "water");
            Terrain(terrain, "Flood Gallery", new Vector3(39f, 0f, 0f), new Vector2(18f, 24f), false, water, "water");
            Terrain(terrain, "Sump", new Vector3(44f, 0f, 0f), new Vector2(5f, 7f), true, deepWater, "water");
            // U-4: the sump slime, a grey skin that crawls and heaves on the water (a subdivided plane, so it can heave).
            var slime = GameObject.CreatePrimitive(PrimitiveType.Plane);
            slime.name = "Sump Slime Skin";
            slime.transform.SetParent(terrain.transform, false);
            slime.transform.position = new Vector3(44f, 0.13f, 0f);
            slime.transform.localScale = new Vector3(0.5f, 1f, 0.7f);
            Object.DestroyImmediate(slime.GetComponent<Collider>());
            slime.GetComponent<Renderer>().sharedMaterial = SlimeMaterial();
            slime.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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

            MineKitDress(Box(props, "Hideout Crates", new Vector3(80f, 0.6f, -8f), new Vector3(1.2f, 1.2f, 1.2f), timber), "mine_crate_stack", "crate", new Vector3(80f, 0f, -8f), 0f, Vector3.one * 1.3f);
            Kit(props, "barrel", "Barrel", new Vector3(81f, 0f, -5.6f));
            Kit(props, "sack_pile", "Stores", new Vector3(65.6f, 0f, 5f), 90f);
            // AA-2: the ladder up is the mine kit's now, in the shaft's timbers (MineKitDeepWorks).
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
            // CC-0b: once the evidence is found the strongbox stands open (Blender 2's evidence chest, the same size).
            if (KitLibrary.Has("evidence_chest_open"))
            {
                Kit(Gate(props, "Strongbox (shut)", "flag.m5-done", false), "strongbox", "Strongbox", new Vector3(71f, 0f, 19f), 70f);
                Kit(Gate(props, "Strongbox (opened)", "flag.m5-done", true), "evidence_chest_open", "Strongbox", new Vector3(71f, 0f, 19f), 70f);
            }
            else
            {
                Kit(props, "strongbox", "Strongbox", new Vector3(71f, 0f, 19f), 70f);
            }
            Lamp(lights, "Evidence Candle", new Vector3(72f, 0f, 18f), LampWarm, 6f);
            Label(labels, "Evidence room", new Vector3(75f, 5f, 15f), 1.2f);
            ReadSpot(props, "Evidence Table", new Vector3(73.2f, 1.3f, 16.9f), "M5_Evidence");

            Rubble(props, "Crack Rubble", new Vector3(70f, 0f, -30f), 4);
            // T-5: the crack only opens once the evidence is found (M5 done).
            Exit(Gate(env, "Crack (open)", "flag.m5-done", true), "Crack down to the Breach", new Vector3(78f, 0.6f, -30f), new Vector3(2f, 1.2f, 2.5f), SceneNames.MineBreach, BreachFromDeepSpawn, Mat("Breach Glow", new Color(0.2f, 0.1f, 0.3f), 0.2f, new Color(0.3f, 0.1f, 0.5f)));
            Spawn(spawns, DeepFromBreachSpawn, new Vector3(74f, 0f, -27f), 0f);

            MineKitDeepWorks(props, lights);
            Area(Root("Areas"), "area.mine-deep-works", Vector3.zero, Vector3.zero);
            DeepWorksBooks();
            FinishScene(scene, SceneNames.MineDeepWorks, env, new Rect(-5f, -38f, 92f, 64f), start);
        }

        private static void BuildBreach()
        {
            var scene = StartScene(SceneNames.MineBreach);
            BreachLighting();
            var env = Root("Environment");
            var rough = Surface("Breach Rubble Floor", new Color(0.22f, 0.21f, 0.2f));

            // T-6: the Elder look (docs/world/elder-age-look.md): seamless dark green-black stone (#1E2622) with a pearly
            // sheen, cold blue-white ward-light (#BFD8FF), violet (#7A4FB0) where the Prisoner passed. Elder kit only.
            var elder = Surface("Elder Stone", new Color(0.118f, 0.149f, 0.133f), 0.75f);
            var elderWall = Surface("Elder Wall", new Color(0.1f, 0.13f, 0.115f), 0.7f); // DD-1: the Elder stone, not a flat block
            var ward = Mat("Broken Ward", new Color(0.3f, 0.2f, 0.45f), 0.4f, new Color(0.35f, 0.15f, 0.6f));
            var dark = Mat("Mine Mouth", new Color(0.04f, 0.04f, 0.05f));
            var wardLight = new Color(0.75f, 0.85f, 1f);
            var labels = Root("Labels");
            var spawns = Root("Spawn Points");
            var lights = Root("Lights");
            var props = Root("Props");
            var triggers = Root("Story Triggers");
            var reads = Root("Inscriptions");

            var rooms = new List<Rect>
            {
                new Rect(0f, -6f, 12f, 12f),    // the crack in
                new Rect(12f, -14f, 28f, 28f),  // stone halls
                new Rect(40f, -3f, 16f, 6f),    // the ward passage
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
            var spill = Surface("Breach Spill", new Color(0.27f, 0.25f, 0.24f));
            Terrain(terrain, "Blast Spill", new Vector3(8.5f, 0f, -3f), new Vector2(6f, 5f), false, spill, "rubble", "stone");
            Terrain(terrain, "Shattered Wards", new Vector3(48f, 0f, 0f), new Vector2(10f, 5f), false, spill, "rubble", "stone");
            Lamp(lights, "Crack Glow", new Vector3(6f, 0f, 4f), new Color(0.75f, 0.6f, 1f), 7f);

            // The breach edge: rough mine rock meeting smooth Elder stone (the most important shot in the slice).
            Kit(props, "breach_edge", "Breach Edge North", new Vector3(11.4f, 0f, 4.6f), 90f);
            Kit(props, "breach_edge", "Breach Edge South", new Vector3(11.4f, 0f, -4.6f), 90f);
            ReadSpot(reads, "Scratched Rings", new Vector3(10.6f, 1.4f, 2.4f), "M6_Inscription_Edge");
            Trigger(triggers, "M6_Arrive", new Vector3(9f, 1f, 0f), new Vector3(6f, 4f, 10f), "flag.m6-entered");

            // The halls: smooth pillars with spiral ward channels, ring floors, scraped cartouches, script bands, alcoves.
            for (var x = 18f; x <= 34f; x += 8f)
            {
                foreach (var z in new[] { -8f, 8f })
                {
                    var pillar = Cylinder(props, "Elder Pillar", new Vector3(x, 3f, z), new Vector3(1f, 3f, 1f), elder);
                    Dress(pillar, "elder_pillar", new Vector3(x, 0f, z), x * 9f, new Vector3(1f, 6f / 5.4f, 1f));
                }
            }

            Decor(props, "elder_floor_rings", "Ring Floor", new Vector3(20f, 0f, 0f));
            Decor(props, "elder_floor_rings_cracked", "Cracked Ring Floor", new Vector3(26f, 0f, 0f), 15f);
            Decor(props, "elder_floor_rings", "Ring Floor", new Vector3(34f, 0f, 0f));
            Decor(props, "elder_wall_cartouche", "Scraped Cartouche", new Vector3(20f, 0f, 13.7f), 180f);
            Decor(props, "elder_wall_script", "Script Band", new Vector3(28f, 0f, 13.7f), 180f);
            Decor(props, "elder_wall_script", "Script Band", new Vector3(20f, 0f, -13.7f), 0f);
            Decor(props, "elder_wall_cartouche", "Scraped Cartouche", new Vector3(32f, 0f, -13.7f), 0f);
            Kit(props, "warden_alcove", "Warden Alcove", new Vector3(14.2f, 0f, 13.2f), 180f);
            Kit(props, "warden_alcove", "Warden Alcove", new Vector3(14.2f, 0f, -13.2f), 0f);
            Kit(props, "dark_well", "Dark Well", new Vector3(22f, 0f, -3.5f));
            Lamp(lights, "Well Shimmer", new Vector3(22f, 0.6f, -3.5f), wardLight, 4f);
            ReadSpot(reads, "Scraped Panel", new Vector3(22.2f, 1.4f, 13.1f), "M6_Inscription_Panel");
            ReadSpot(reads, "Warden's Mask", new Vector3(16f, 1.4f, 12.4f), "M6_Inscription_Alcove");
            Kit(props, "elder_pillar_broken", "Fallen Pillar", new Vector3(37.4f, 0f, -11.4f), 30f);

            // The cracked ward stone where Vance wants a fragment (he waits here alone if the player refused him in M4).
            Kit(props, "ward_stone_cracked", "Cracked Ward Stone", new Vector3(30f, 0f, 11f));
            ReadSpot(reads, "Ward Stone Rings", new Vector3(31.6f, 1.3f, 11.2f), "M6_Inscription_Stone");
            Trigger(triggers, "M6_Fragment", new Vector3(30f, 1f, 9f), new Vector3(6f, 4f, 5f), "flag.m6-fragment-offered");
            LatePerson(props, "Magister Aurelian Vance", new Vector3(28.4f, 0f, 10.2f), "M6_Fragment", new Color(0.2f, 0.22f, 0.45f), "flag.vance-refused");

            Label(labels, "Elder Age stone halls", new Vector3(26f, 7f, 0f), 1.3f, new Color(0.8f, 0.85f, 1f));
            Encounter("encounter.breach-touched", new Vector3(30f, 0f, 4f), false, "creature.touched-wretch", "creature.touched-hollowling", "creature.touched-rat", "creature.touched-rat");
            Encounter("encounter.breach-wandering-touched", new Vector3(20f, 0f, -9f), true, "creature.touched-sluggard", "creature.touched-sluggard");

            // The ward passage: ring arches at both ends, cracked ward stones, the Vigil's wardens (they wait to be understood).
            Kit(props, "elder_arch", "Ring Arch West", new Vector3(40f, 0f, 0f), 90f);
            Kit(props, "elder_arch", "Ring Arch East", new Vector3(56f, 0f, 0f), 90f);
            Kit(props, "ward_stone_cracked", "Cracked Ward Stone", new Vector3(44f, 0f, 2.2f));
            Kit(props, "ward_stone_cracked", "Cracked Ward Stone", new Vector3(52f, 0f, -2.2f), 140f);
            Label(labels, "The ward passage", new Vector3(48f, 5f, 0f), 1.2f, new Color(0.8f, 0.88f, 1f));
            var wardens = Encounter("encounter.breach-vigil-final", new Vector3(49f, 0f, 0f), false, "creature.vigil-warden", "creature.vigil-armor", "creature.vigil-armor");
            wardens.Parley = true;
            wardens.gameObject.AddComponent<StageMarker>().Id = "wardens";
            wardens.transform.SetParent(Gate(props, "Wardens (unless understood)", "flag.m6-vigil-reasoned", false).transform, true);
            Lamp(lights, "Warden Light", new Vector3(49f, 0.5f, 0f), wardLight, 8f);
            Trigger(triggers, "M6_Vigil", new Vector3(42f, 1f, 0f), new Vector3(3f, 4f, 6f), "flag.m6-vigil-met");
            Trigger(triggers, "M6_VigilAfter", new Vector3(48f, 1f, 0f), new Vector3(16f, 4f, 6f), "flag.m6-vigil-passed", "flag.m6-vigil-fought");

            // The final chamber: the broken ward stone on its dais (mended after M6 if the player closes it), the Touched
            // horror and its ward-wraiths, and the round door the Prisoner went out through, cracked open.
            Cylinder(props, "Dais", new Vector3(68f, 0.15f, 0f), new Vector3(10f, 0.15f, 10f), elder);
            var broken = Gate(props, "Ward Stone (broken)", "flag.m6-ward-mended", false);
            var stone = Kit(broken, "ward_stone_hero_broken", "Broken Ward Stone", new Vector3(68f, 0.3f, 0f));
            stone.AddComponent<StageMarker>().Id = "horror";
            Particles(broken, "Ward Sparks", new Vector3(68f, 1.2f, 0f), ParticleLook.Embers, 1.2f);
            Lamp(broken, "Violet Frost", new Vector3(68f, 0.4f, 0f), WardViolet, 12f);
            Kit(Gate(props, "Ward Stone (mended)", "flag.m6-ward-mended", true), KitLibrary.Has("ward_stone_hero_mended") ? "ward_stone_hero_mended" : "ward_stone_hero", "Mended Ward Stone", new Vector3(68f, 0.3f, 0f));
            Kit(props, "elder_door_open", "The Opened Door", new Vector3(79.2f, 0f, 0f), -90f, 1.2f);
            Lamp(lights, "Door Glow", new Vector3(76f, 0f, 0f), WardViolet, 10f);
            ReadSpot(reads, "Rings over the Door", new Vector3(77.6f, 1.4f, 3.6f), "M6_Inscription_Door");
            Decor(props, "elder_floor_rings_cracked", "Cracked Ring Floor", new Vector3(62f, 0f, 8f), 200f);
            Decor(props, "elder_floor_rings_cracked", "Cracked Ring Floor", new Vector3(74f, 0f, -8f), 40f);
            foreach (var z in new[] { -11f, 11f })
            {
                var pillar = Cylinder(props, "Elder Pillar", new Vector3(62f, 3f, z), new Vector3(1f, 3f, 1f), elder);
                Dress(pillar, "elder_pillar", new Vector3(62f, 0f, z), z * 7f, new Vector3(1f, 6f / 5.4f, 1f));
            }

            Label(labels, "Final chamber", new Vector3(68f, 7f, 0f), 1.4f, new Color(0.85f, 0.75f, 1f));
            // It feeds and doesn't notice the party until the beat at the last arch (a parley in name only: it ends in <<fight>>).
            var horror = Encounter("encounter.breach-touched-horror", new Vector3(66f, 0f, 0f), false, "creature.touched-horror", "creature.ward-wraith", "creature.ward-wraith");
            horror.Parley = true;
            horror.transform.SetParent(Gate(props, "The Touched horror (until beaten)", "flag.m6-horror-beaten", false).transform, true);
            Trigger(triggers, "M6_Horror", new Vector3(55f, 1f, 0f), new Vector3(3f, 4f, 6f), "flag.m6-horror-seen");
            Trigger(triggers, "M6_WardChoice", new Vector3(66f, 1f, 0f), new Vector3(18f, 4f, 24f), "flag.m6-ward-chosen", "flag.m6-horror-beaten");

            // U-3: readable from the game camera. The cold blue-white ward-light and the violet where the Prisoner passed
            // are the light sources: soft glows for the eye only (the rules still call the Breach dark).
            foreach (var (x, z) in new[] { (6f, 0f), (18f, 8f), (18f, -8f), (30f, 7f), (30f, -7f), (44f, 0f), (52f, 0f), (68f, 9f), (68f, -9f) })
            {
                Glow(lights, "Ward-Light", new Vector3(x, 3.5f, z), wardLight, 13f, 1.5f);
            }

            foreach (var (x, z) in new[] { (24f, 0f), (36f, -10f), (60f, 6f), (62f, -7f), (74f, 6f), (75f, -6f) })
            {
                Glow(lights, "Violet Trace", new Vector3(x, 0.8f, z), WardViolet, 7f, 1.3f);
            }

            MineKitBreach(props);
            Area(Root("Areas"), "area.mine-breach", Vector3.zero, Vector3.zero);
            BreachBooks();
            FinishScene(scene, SceneNames.MineBreach, env, new Rect(-5f, -20f, 90f, 40f), start);
        }
    }
}
