using System.Collections.Generic;
using Crpg.Unity.Art;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using Crpg.Unity.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Crpg.Editor
{
    /// <summary>
    /// T-3: the opening (M1) and the chapel.
    /// Opening_Deepdelve: Foreman Coombs's camp by the mine mouth (outdoors, west); PT-2: through the mouth (a fade and
    /// a walk in, <see cref="StoryPassage"/>), the adit down to the working face, where the blast throws the runner down
    /// the new incline; and, well east of the ridge and never joined to either, the deep gallery and the broken tunnels
    /// the player climbs out through: the carvings, a collapse, two vermin fights, the injured miner, and a ladder up.
    /// Chapel_StWendel: the chapel's nave full of cots, where the player wakes; its door opens onto Old Dell.
    /// The scripted beats are Yarn nodes (Dialogue/Opening) started by story triggers; staged props are StageMarkers.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        public const string OpeningTrackSpawn = "opening.track";
        public const string OpeningGallerySpawn = "opening.gallery";
        public const string OpeningCoombsSpawn = "opening.coombs";
        public const string OpeningAditSpawn = "opening.adit";
        public const string OpeningFaceSpawn = "opening.face";
        public const string ChapelCotSpawn = "chapel.cot";
        public const string ChapelDoorSpawn = "chapel.door";
        public const string SilverdellChapelSpawn = "silverdell.chapel";

        private static readonly Rect OpeningYard = new Rect(-44f, -14f, 34f, 28f);

        /// <summary>QA 0.1.10 H-11: where Dace lies in the ladder room (his middle, on the floor), in the game camera's view.</summary>
        public static readonly Vector3 OpeningDaceAt = new Vector3(22.6f, 0f, 2.4f);

        /// <summary>
        /// QA 0.1.10 H-13: the wake-up pallet in the chapel, under where the hero lies. The leader stands 0.6 m to the
        /// left of the spawn (PartyController.PlaceAtSpawn) and falls on their back, so the body runs from there back
        /// along the spawn's facing; the pallet is laid along it.
        /// </summary>
        public const float ChapelWakeYaw = 325f;

        public static readonly Vector3 ChapelWakeAt = new Vector3(0.3f, 0f, -5.4f);

        /// <summary>The pallet's name (QaHandsSceneTests finds it by name).</summary>
        public const string ChapelWakePalletName = "Pallet (wool blanket)";

        /// <summary>The pallet's size: as wide as a body, longer than one, and thin (a folded blanket).</summary>
        public static readonly Vector3 ChapelWakePalletSize = new Vector3(0.95f, 0.03f, 2.3f);

        /// <summary>Where the leader lies down and gets up (PartyController.PlaceAtSpawn puts the leader 0.6 m to the spawn's left).</summary>
        public static Vector3 ChapelWakeLeaderAt() => ChapelWakeAt + (Quaternion.Euler(0f, ChapelWakeYaw, 0f) * Vector3.left * 0.6f);

        /// <summary>The pallet's middle: from the leader's feet back along the spawn's facing, where the body lies.</summary>
        public static Vector3 ChapelWakePalletCentre() => ChapelWakeLeaderAt() + (Quaternion.Euler(0f, ChapelWakeYaw, 0f) * Vector3.back * 0.75f);

        private static void BuildOpening()
        {
            var scene = StartScene(SceneNames.Opening);
            var template = TemplateRoots(scene);
            // U-3 (owner): dusk keeps its mood through color (cool sky, warm sun and lamps), not darkness.
            // P-4 fix 24: a lower, redder, weaker sun: the last of the light, matching the narration and the 18:40 clock.
            SetLighting(new Color(1f, 0.6f, 0.4f), 0.85f, new Vector3(16f, -60f, 0f),
                new Color(0.52f, 0.54f, 0.66f), new Color(0.4f, 0.37f, 0.38f), new Color(0.2f, 0.18f, 0.16f), new Color(0.36f, 0.34f, 0.37f), 0.005f);
            var env = Root("Environment");
            var dressing = Root("Dressing");
            var labels = Root("Labels");
            var people = Root("People");
            var spawns = Root("Spawn Points");
            var lights = Root("Lights");
            var props = Root("Props");
            var staging = Root("Staging");
            var story = Root("Story Triggers");
            var areas = Root("Areas");
            Grade(lights, ArtLookTestBuilder.TownProfilePath);

            var grass = Mat("Town Grass", new Color(0.3f, 0.35f, 0.24f));
            var rock = Mat("Hill Rock", new Color(0.36f, 0.35f, 0.34f));
            var floor = Surface("Mine Floor", new Color(0.3f, 0.27f, 0.23f));
            var dark = Mat("Mine Mouth", new Color(0.04f, 0.04f, 0.05f));

            // ---- Outside: the track and Coombs's camp ----
            HideRenderer(Floor(env, "Yard", OpeningYard, grass));
            PaintedGround(dressing, "Ground-Opening", OpeningYard, 26f, OpeningGround, MineFaceLift);
            OpeningWorldEdges(env); // QB-3: forest, foothills and edge mist round the camp (GreyboxBuilder.Edges.cs)
            HideRenderer(Box(env, "Hill", new Vector3(-7f, 5f, 0f), new Vector3(6f, 10f, 40f), rock));
            Box(env, "Mine Mouth", new Vector3(-10.2f, 2f, 0f), new Vector3(0.6f, 4f, 5f), dark);
            // AA-2: the gate's timbers, the track, the crates by the powder and (inside) the tunnel frames, the carts,
            // the dropped pick and the ladder are the mine kit's now: all placed in MineKitOpening.
            Kit(env, "headframe", "Headframe", new Vector3(-14f, 0f, 9f), 0f);
            foreach (var (kitName, x, z, scale) in new[] { ("rock_wall_c", -9f, -5f, 1.7f), ("rock_wall_a", -9f, 5.5f, 1.6f), ("rock_wall_b", -8.5f, -11f, 1.6f), ("boulder", -9f, 12.5f, 1.1f) })
            {
                Decor(env, kitName, "Hill Rock", new Vector3(x, 0f, z), x * z, scale);
            }

            KeepOut(Kit(env, "tent_canvas", "Camp Tent", new Vector3(-24f, 0f, 8f), 170f));
            KeepOut(Kit(env, "tent_large", "Mess Tent", new Vector3(-30f, 0f, 9f), 180f));
            Kit(env, "wagon", "Ore Wagon", new Vector3(-27f, 0f, -9f), 80f);
            Kit(env, "powder_kegs_stack", "Powder", new Vector3(-14f, 0f, -6f), 20f);
            Kit(env, "barrel", "Water Barrel", new Vector3(-20.5f, 0f, 6.5f));
            Kit(env, "tools_rack", "Tool Rack", new Vector3(-18f, 0f, 9.5f), 180f);
            // PT-1 (owner playtest 0.1.9): a fire that looks lit (flames, sparks, smoke, a breathing light), not a glowing disk.
            CampFire(props, lights, "Camp Fire", new Vector3(-22f, 0f, 2f));
            Lamp(lights, "Gate Lantern", new Vector3(-12.5f, 0f, -3.6f), new Color(1f, 0.68f, 0.38f), 9f, "bright");
            Label(labels, "The Deepdelve mine", new Vector3(-12f, 9f, 0f), 1.4f, new Color(0.85f, 0.8f, 0.6f));

            // PT-2 (item 9): Coombs waits at the mine mouth, by the camp fire, and walks in ahead of the runner.
            var coombs = Person(people, "Foreman Jory Coombs", new Vector3(-13.6f, 0f, 1.6f), "Opening_CoombsAgain", new Color(0.4f, 0.32f, 0.22f));
            coombs.AddComponent<StageMarker>().Id = "coombs";
            var coombsPath = new GameObject("Coombs's Path (into the mine)");
            coombsPath.transform.SetParent(staging.transform, false);
            coombsPath.transform.position = new Vector3(-11.6f, 0f, 0.6f);
            coombsPath.AddComponent<StageMarker>().Id = "coombs-path";
            foreach (var point in new[] { new Vector3(-12.4f, 0f, 0.8f), new Vector3(-11.2f, 0f, 0.3f), new Vector3(-10.4f, 0f, 0f) })
            {
                var step = new GameObject("Point");
                step.transform.SetParent(coombsPath.transform, false);
                step.transform.position = point;
            }

            StandingFigure(people, "Miner at the Gate", false, PlainClothes, new Color(0.33f, 0.29f, 0.24f), new Vector3(-13f, 0f, 4.5f), 250f);
            StandingFigure(people, "Miner by the Fire", false, CleanShaven, new Color(0.3f, 0.3f, 0.26f), new Vector3(-23.5f, 0f, 3.2f), 120f);

            // PT-2: the runner starts by the camp, a short walk from Coombs at the mouth (was the foot of the track).
            var start = Spawn(spawns, OpeningTrackSpawn, new Vector3(-25f, 0f, -1.2f), 90f);
            // P-4 fix 25: where the party stands for Coombs's scene (beside him, facing him, never inside him).
            Spawn(spawns, OpeningCoombsSpawn, new Vector3(-16.3f, 0f, 0.6f), 70f);
            Trigger(story, "Opening_Start", new Vector3(-25f, 1f, -1.2f), new Vector3(6f, 4f, 8f), "flag.m1-start");
            Trigger(story, "Opening_Arrival", new Vector3(-17f, 1f, 1f), new Vector3(5f, 4f, 14f), "flag.m1-arrived", "flag.m1-start");

            // PT-2: into the mine, once Coombs has led the way: the mouth fades through to the top of the adit.
            var wayIn = Gate(story, "Into the Mine (after Coombs)", "flag.m1-arrived", true);
            var mouth = new GameObject("Into the Mine");
            mouth.transform.SetParent(wayIn.transform, false);
            mouth.transform.position = new Vector3(-11.2f, 1.75f, 0f);
            var mouthBox = mouth.AddComponent<BoxCollider>();
            mouthBox.isTrigger = true;
            mouthBox.size = new Vector3(1.6f, 3.5f, 4.4f);
            mouth.AddComponent<Interactable>().MakeWalk("Into the mine", new Vector3(-0.1f, -1.75f, 0f));
            var passage = mouth.AddComponent<StoryPassage>();
            passage.TargetSpawn = OpeningAditSpawn;
            passage.Size = new Vector3(2.4f, 5f, 4.6f);

            // ---- Inside: the deep gallery and the way out ----
            var rooms = new List<Rect>
            {
                new Rect(60f, -8f, 16f, 16f),   // the deep gallery
                new Rect(44f, -2f, 16f, 4f),    // the tunnel west
                new Rect(32f, -7f, 12f, 14f),   // the old working (the first rat)
                new Rect(24f, -2f, 8f, 4f),      // the low tunnel (a second rat)
                new Rect(18f, -5f, 6f, 10f),    // the ladder room
            };
            for (var i = 0; i < rooms.Count; i++)
            {
                Floor(env, $"Tunnel Floor {i + 1}", rooms[i], floor);
            }

            WallsAround(env, rooms, rock, MineRock);
            // Z-4 (R5-25): the mine's first level sat on the yard's dusk-grey backdrop, which showed pale past its rock
            // walls. Solid dark under and around the tunnels instead (it starts under the yard's painted ground).
            DarkGround(env, "Mine Dark", new Rect(14f, -48f, 110f, 96f));
            Spawn(spawns, OpeningGallerySpawn, new Vector3(67f, 0f, -3f), 0f);
            Label(labels, "The deep gallery", new Vector3(68f, 6f, -2f), 1.2f, new Color(0.85f, 0.8f, 1f));

            var carvings = Kit(staging, "elder_wall_panel", "Carvings", new Vector3(68f, 0f, 7.4f), 180f, new Vector3(1.6f, 1f, 1f));
            carvings.AddComponent<StageMarker>().Id = "carvings";
            var split = Kit(staging, "elder_sealed_door", "Carvings Split", new Vector3(68f, 0f, 7.6f), 180f, new Vector3(1.5f, 1f, 1f));
            split.AddComponent<StageMarker>().Id = "carvings-split";
            var splitGlow = new GameObject("Split Glow").AddComponent<Light>();
            splitGlow.transform.SetParent(split.transform, false);
            splitGlow.transform.localPosition = new Vector3(0f, 2f, 1.2f);
            splitGlow.type = LightType.Point;
            splitGlow.color = WardViolet;
            splitGlow.range = 12f;
            splitGlow.intensity = 2.2f;
            splitGlow.gameObject.AddComponent<LightFlicker>();
            split.SetActive(false);
            var rush = new GameObject("Cold Rush");
            rush.transform.SetParent(staging.transform, false);
            rush.transform.position = new Vector3(68f, 2f, 5f);
            rush.AddComponent<StageMarker>().Id = "cold-rush";
            OneShot(Particles(rush, "Cold Rush Sparks", new Vector3(68f, 2f, 5f), ParticleLook.Embers, 1.2f), 50);
            Lamp(lights, "Gallery Lamp (guttering)", new Vector3(63f, 0f, -6f), LampWarm, 8f);
            Decor(props, "collapse_beams", "Fallen Timbers", new Vector3(73f, 0f, 3f), 200f);
            WayBackShut(props, new Vector3(74.3f, 0f, -2f));
            Particles(props, "Dust", new Vector3(66f, 1.5f, 0f), ParticleLook.Dust, 0.8f);
            Trigger(story, "Opening_Collapse", new Vector3(51f, 1f, 0f), new Vector3(3f, 4f, 4f), "flag.m1-collapse", "flag.m1-marked");
            var fall = Decor(staging, "collapse_pile", "Tunnel Collapse", new Vector3(57.5f, 0f, 0f), 90f, 0.9f);
            fall.AddComponent<StageMarker>().Id = "collapse";
            fall.SetActive(false);
            var fallDust = new GameObject("Collapse Dust");
            fallDust.transform.SetParent(staging.transform, false);
            fallDust.transform.position = new Vector3(56f, 1.5f, 0f);
            fallDust.AddComponent<StageMarker>().Id = "collapse-dust";
            OneShot(Particles(fallDust, "Collapse Smoke", new Vector3(56f, 1.5f, 0f), ParticleLook.Smoke, 1.6f), 30);

            Lamp(lights, "Tunnel Lantern", new Vector3(48f, 0f, 1.4f), LampWarm, 8f);
            Lamp(lights, "Old Working Lamp", new Vector3(34f, 0f, -5.5f), LampWarm, 9f);
            Kit(props, "barrel", "Barrel", new Vector3(33f, 0f, 6f));
            Decor(props, "rubble_small", "Loose Rock", new Vector3(40f, 0f, -5.6f));
            // P-2 fix 13: the first rat sits in a little light, so the player sees it before the tutorial fight starts.
            Lamp(lights, "Rat Nest Glow", new Vector3(37.5f, -1f, 4f), LampWarm, 5f);
            Encounter("encounter.opening-rat", new Vector3(36f, 0f, 3f), false, "creature.giant-rat");
            Encounter("encounter.opening-rat-tunnel", new Vector3(27f, 0f, 0f), false, "creature.giant-rat");

            // The ladder room: the injured miner, and grey daylight down the shaft.
            // P-4 fix 29: once he's saved, Dace leaves his spot (on the runner's back, or hobbling behind).
            var daceGate = Gate(people, "Dace (until saved)", "flag.m1-miner-saved", false);
            // QA 0.1.10 H-11: he lay at (20.5, 3), 2.5 m in from the west wall, whose rocks stood between him and the
            // game camera (only his "!" showed). Out by the low tunnel's mouth, nothing but open floor lies between.
            var miner = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            TestMovementSceneBuilder.Place(miner, daceGate, "Dace Hollin", OpeningDaceAt + new Vector3(0f, 0.35f, 0f), new Vector3(0.7f, 0.9f, 0.7f), Mat("Person Dace", new Color(0.42f, 0.36f, 0.26f)));
            miner.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            TestMovementSceneBuilder.Interactable(miner, InteractableKind.Talk, "Dace Hollin", new string[0], "Opening_InjuredMiner");
            // X-3: Dace lies on his back under the fallen prop, a figure in place of the capsule.
            DressLying(miner, "Dace Hollin", OpeningDaceAt + new Vector3(0.9f, 0f, 0f), 90f);
            Label(daceGate, "Dace Hollin", OpeningDaceAt + new Vector3(0f, 1.8f, 0f), 0.7f);
            Decor(props, "collapse_beams", "Fallen Prop", OpeningDaceAt + new Vector3(0.5f, 0f, 0.2f), 10f, 0.6f);
            Lamp(lights, "Daylight", new Vector3(19f, 2f, -3.5f), new Color(0.75f, 0.8f, 0.9f), 8f, "dim");
            Trigger(story, "Opening_InjuredMiner", new Vector3(23f, 1f, 0f), new Vector3(2f, 4f, 10f), "flag.m1-miner-found", "flag.m1-collapse");
            Trigger(story, "Opening_Daylight", new Vector3(19f, 1f, -3.5f), new Vector3(2.4f, 4f, 2.4f), "flag.m1-escaped", "flag.m1-miner-found");
            Label(labels, "Daylight above", new Vector3(19f, 4.5f, -3.5f), 0.9f, new Color(0.9f, 0.9f, 0.85f));

            MineKitOpening(env, props, lights);
            OpeningAdit(env, props, lights, people, spawns, staging, story, floor, rock, dark);
            Area(areas, "area.deepdelve-deep-gallery", new Vector3(47f, 1f, 0f), new Vector3(64f, 10f, 24f));
            // PT-2: the adit belongs with the mine, not the camp outside (dim, mine music).
            Area(areas, "area.deepdelve-deep-gallery", new Vector3(46f, 1f, 38f), new Vector3(40f, 10f, 16f));
            Area(areas, "area.deepdelve-approach", Vector3.zero, Vector3.zero);
            // QB-1: the camp's ground rises toward the mine mouth; the tunnels and the adit get rough rock floors.
            ShapeOpeningYard(scene, template, env);
            ShapeMine(scene, template, env, rooms, "Tunnel Floor ", floor, "tunnels");
            ShapeMine(scene, template, env, OpeningAditRooms, "Adit Floor ", floor, "adit");
            FinishScene(scene, SceneNames.Opening, env, new Rect(-46f, -16f, 126f, 62f), start);
        }

        private static void BuildChapel()
        {
            var scene = StartScene(SceneNames.Chapel);
            // U-3 (owner): night outside, candles within; enough fill that the floor and the cots read.
            SetLighting(new Color(0.9f, 0.75f, 0.6f), 0.45f, new Vector3(40f, -30f, 0f),
                new Color(0.36f, 0.36f, 0.42f), new Color(0.3f, 0.27f, 0.25f), new Color(0.15f, 0.13f, 0.12f));
            var env = Root("Environment");
            var labels = Root("Labels");
            var people = Root("People");
            var spawns = Root("Spawn Points");
            var lights = Root("Lights");
            var props = Root("Props");
            var story = Root("Story Triggers");
            Grade(lights, ArtLookTestBuilder.TownProfilePath);

            var stone = Mat("Town Stone", new Color(0.5f, 0.48f, 0.45f));
            var flags = Surface("Chapel Flagstones", new Color(0.42f, 0.4f, 0.37f));
            var timber = Mat("Timber", new Color(0.4f, 0.29f, 0.2f));
            var glass = Mat("Chapel Window", new Color(0.9f, 0.75f, 0.45f), 0.1f, new Color(0.7f, 0.5f, 0.25f));

            var nave = new Rect(-4f, -9f, 8f, 18f);
            Floor(env, "Nave Floor", nave, flags);
            Box(env, "West Wall", new Vector3(-4.3f, 2.5f, 0f), new Vector3(0.6f, 5f, 19.2f), stone);
            Box(env, "East Wall", new Vector3(4.3f, 2.5f, 0f), new Vector3(0.6f, 5f, 19.2f), stone);
            Box(env, "North Wall", new Vector3(0f, 2.5f, 9.3f), new Vector3(9.2f, 5f, 0.6f), stone);
            Box(env, "South Wall West", new Vector3(-2.6f, 2.5f, -9.3f), new Vector3(3.4f, 5f, 0.6f), stone);
            Box(env, "South Wall East", new Vector3(2.6f, 2.5f, -9.3f), new Vector3(3.4f, 5f, 0.6f), stone);
            foreach (var z in new[] { -5f, 0f, 5f })
            {
                Box(env, "Window", new Vector3(-4f, 2.6f, z), new Vector3(0.1f, 1.6f, 0.7f), glass);
                Box(env, "Window", new Vector3(4f, 2.6f, z), new Vector3(0.1f, 1.6f, 0.7f), glass);
            }

            // The altar end: a table with candles and the saint's pick on the wall.
            Kit(props, "table", "Altar", new Vector3(0f, 0f, 7.6f), 0f, new Vector3(1.3f, 1.2f, 1f));
            Decor(props, "candle_cluster", "Altar Candles", new Vector3(-0.5f, 1f, 7.6f));
            Decor(props, "candle_cluster", "Altar Candles", new Vector3(0.6f, 1f, 7.5f), 60f);
            Decor(props, "pickaxe", "St. Wendel's Pick", new Vector3(0f, 2.6f, 8.9f), 0f, 1.6f);
            Lamp(lights, "Altar Candles Glow", new Vector3(0f, -0.6f, 7f), new Color(1f, 0.75f, 0.45f), 9f);

            // The wounded fill the nave: cots in two rows, candles between them.
            var cots = new List<Vector3>();
            for (var i = 0; i < 4; i++)
            {
                cots.Add(new Vector3(-2.7f, 0f, -6f + (i * 3.4f)));
                cots.Add(new Vector3(2.7f, 0f, -6f + (i * 3.4f)));
            }

            for (var i = 0; i < cots.Count; i++)
            {
                Kit(props, "chapel_cot", "Cot", cots[i], 90f);
            }

            foreach (var at in new[] { new Vector3(-3.5f, 0f, -4.3f), new Vector3(3.5f, 0f, 2.5f), new Vector3(-3.5f, 0f, 4f) })
            {
                Decor(props, "candle_cluster", "Candles", at);
            }

            Lamp(lights, "Nave Candles", new Vector3(0f, -0.6f, -2f), new Color(1f, 0.72f, 0.42f), 12f);
            Kit(props, "bench", "Bench", new Vector3(0f, 0f, 4.6f), 0f);
            Kit(props, "firewood_stack", "Firewood", new Vector3(3.2f, 0f, -8.2f), 0f, 0.7f);

            Person(people, "Father Tobin", new Vector3(-1.2f, 0f, -3.2f), "Chapel_FatherTobin", new Color(0.3f, 0.28f, 0.24f));
            StandingFigure(people, "A Miner's Wife", true, WomanTravelling, new Color(0.42f, 0.32f, 0.3f), new Vector3(1.6f, 0f, 2.6f), 260f);

            // Z-4 (R5-25): the hero wakes standing in the aisle, turned to Father Tobin, clear of the cots and the wall
            // (was beside the first cot, with the party pressed against the west wall).
            var start = Spawn(spawns, ChapelCotSpawn, ChapelWakeAt, ChapelWakeYaw);
            // PT-2 (item 8): arriving here is waking: the scene opens on black with the runner lying on a pallet.
            start.Arrival = Crpg.Game.Travel.PassageKind.Wake;
            // QA 0.1.10 H-13: the pallet was centred on the spawn and laid across the body, so the hero lay on the bare
            // floor beside it. Now it runs along the body, from the leader's feet back past their head, and is thin
            // enough that the body lies on it and getting up doesn't push through it (no collider: nothing to clip on).
            var palletAt = ChapelWakePalletCentre();
            var pallet = Box(props, ChapelWakePalletName, new Vector3(palletAt.x, ChapelWakePalletSize.y / 2f, palletAt.z), ChapelWakePalletSize, Mat("Wool Blanket", new Color(0.42f, 0.36f, 0.3f)), ChapelWakeYaw);
            UnityEngine.Object.DestroyImmediate(pallet.GetComponent<Collider>());
            Spawn(spawns, ChapelDoorSpawn, new Vector3(0f, 0f, -7.6f), 0f);
            Trigger(story, "Chapel_Waking", new Vector3(0f, 1f, -5f), new Vector3(8f, 4f, 8f), "flag.m1-woke");

            // T-4 review: Rook hears every survivor here (M2's first suspicion check), from the day after the blast.
            LatePerson(people, "Inquisitor Rook", new Vector3(2f, 0f, -0.6f), "Chapel_Rook", new Color(0.15f, 0.12f, 0.12f), "flag.rook-arrived");
            Trigger(story, "M2_RookQuestions", new Vector3(0f, 1f, -4f), new Vector3(8f, 4f, 10f), "flag.m2-rook-questioned", "flag.rook-arrived");
            ReadSpot(props, "Miners' Prayer", new Vector3(-3.9f, 1.6f, 6.6f), "Read_WendelPlaque");
            DoorArt(Exit(env, "Door to Old Dell", new Vector3(0f, 1.2f, -9.3f), new Vector3(1.8f, 2.4f, 0.5f), SceneNames.Silverdell, SilverdellChapelSpawn, timber), 0f); // DD-1
            Label(labels, "Chapel of St. Wendel", new Vector3(0f, 6f, 0f), 1.1f);

            Area(Root("Areas"), "area.chapel-st-wendel", Vector3.zero, Vector3.zero);
            ChapelBooks();
            ChapelBlenderKit(env, props);
            FinishScene(scene, SceneNames.Chapel, env, new Rect(-6f, -11f, 12f, 22f), start);
        }

        /// <summary>
        /// PT-2 (item 9): the adit from the mine mouth down to the working face, north of the deep level and never
        /// joined to it (the mouth outside fades through to its top). Coombs waits at the face; the blast comes up the
        /// new incline in the face's east wall and throws the runner down it toward the deep gallery, and the adit
        /// comes down behind them (staged: "blast", "incline", "cold-up", "adit-collapse", "adit-dust").
        /// </summary>
        private static readonly Rect[] OpeningAditRooms =
        {
            new Rect(28f, 36f, 22f, 4f),    // the adit, running east from the mouth
            new Rect(50f, 32f, 12f, 12f),   // the working face
            new Rect(62f, 36.5f, 2f, 3f),   // the head of the new incline, down to the deep gallery
        };

        private static void OpeningAdit(GameObject env, GameObject props, GameObject lights, GameObject people, GameObject spawns,
            GameObject staging, GameObject story, Material floor, Material rock, Material dark)
        {
            var rooms = OpeningAditRooms;
            for (var i = 0; i < rooms.Length; i++)
            {
                Floor(env, $"Adit Floor {i + 1}", rooms[i], floor);
            }

            WallsAround(env, rooms, rock, MineRock);
            Spawn(spawns, OpeningAditSpawn, new Vector3(31f, 0f, 38f), 90f);
            Spawn(spawns, OpeningFaceSpawn, new Vector3(55.2f, 0f, 37.6f), 80f);
            Label(Root("Labels (adit)"), "The adit", new Vector3(38f, 5f, 38f), 1f, new Color(0.85f, 0.8f, 0.6f));

            // The mouth behind: grey evening light where the runner came in.
            Box(env, "Adit Mouth (dusk)", new Vector3(27.8f, 1.6f, 38f), new Vector3(0.4f, 3.2f, 4f), Mat("Adit Dusk", new Color(0.32f, 0.34f, 0.4f), 0.1f, new Color(0.12f, 0.13f, 0.17f)));
            Lamp(lights, "Adit Mouth Light", new Vector3(29f, 1.5f, 38f), new Color(0.6f, 0.65f, 0.8f), 6f);
            Lamp(lights, "Adit Lamp", new Vector3(37f, 0f, 36.6f), LampWarm, 8f);
            Lamp(lights, "Adit Lamp", new Vector3(45f, 0f, 39.4f), LampWarm, 8f);
            Lamp(lights, "Face Lamp", new Vector3(52.5f, 0f, 33f), LampWarm, 9f);
            Lamp(lights, "Face Lamp", new Vector3(59f, 0f, 42.8f), LampWarm, 9f);
            foreach (var x in new[] { 33f, 39f, 45f })
            {
                MineKitPost(props, new Vector3(x, 0f, 36.3f));
                MineKitPost(props, new Vector3(x, 0f, 39.7f));
            }

            MineKitRails(props, 30f, 56f, 37.1f);
            Kit(props, "tools_rack", "Tool Rack", new Vector3(51f, 0f, 43.4f), 180f);
            Kit(props, "barrel", "Barrel", new Vector3(60.8f, 0f, 33f));
            Decor(props, "rubble_small", "Spoil", new Vector3(57f, 0f, 33.2f), 20f);
            Decor(props, "pickaxe", "Pick", new Vector3(53f, 0f, 42.6f), 70f);

            // The new incline: a black drop in the east wall, framed, with a cold that isn't the draught's.
            Box(env, "The New Incline (dark)", new Vector3(64.2f, 1.6f, 38f), new Vector3(0.4f, 3.2f, 3f), dark);
            MineKitPost(props, new Vector3(62.2f, 0f, 36.4f));
            MineKitPost(props, new Vector3(62.2f, 0f, 39.6f));
            var incline = new GameObject("Incline");
            incline.transform.SetParent(staging.transform, false);
            incline.transform.position = new Vector3(63.6f, 0f, 38f);
            incline.AddComponent<StageMarker>().Id = "incline";

            // Coombs, already down here once he has walked in ahead of the runner.
            var coombsGate = Gate(people, "Coombs at the face (after the mouth)", "flag.m1-arrived", true);
            var coombs = Person(coombsGate, "Foreman Jory Coombs", new Vector3(58f, 0f, 38.6f), "Opening_CoombsFace", new Color(0.4f, 0.32f, 0.22f));
            coombs.transform.rotation = Quaternion.Euler(0f, 260f, 0f);
            coombs.AddComponent<StageMarker>().Id = "coombs-face";
            // QA 0.1.10 H-7: the blast throws him down too (npc_thrown), and a game loaded after it finds him lying there.
            coombs.AddComponent<StoryCasualty>().DownFlag = "flag.m1-blast";
            Trigger(story, "Opening_Face", new Vector3(54.5f, 1f, 38f), new Vector3(3f, 4f, 12f), "flag.m1-face", "flag.m1-arrived");

            // The blast, coming up the incline into the face (PT-1's smoke, flame, dust and falling rock, re-staged).
            var blast = new GameObject("Blast");
            blast.transform.SetParent(staging.transform, false);
            blast.transform.position = new Vector3(61.5f, 1.5f, 38f);
            blast.AddComponent<StageMarker>().Id = "blast";
            for (var i = 0; i < 3; i++)
            {
                var puff = Particles(blast, $"Blast Smoke {i}", new Vector3(61.5f - i, 1.5f + (i * 0.6f), 38f + ((i - 1) * 1.5f)), ParticleLook.Smoke, 2.5f);
                OneShot(puff, 40);
            }

            OneShot(Particles(blast, "Blast Flame", new Vector3(62.5f, 1.5f, 38f), ParticleLook.Fire, 3f), 60);
            BlastDust(blast, new Vector3(61f, 0.6f, 38f));
            FallingRock(blast, "Blast Falling Rock", new Vector3(56f, 6f, 38f), new Vector3(10f, 1f, 10f), 90, 2.5f);

            // The Mark: cold coming up the incline as the runner goes down it.
            var cold = new GameObject("Cold Coming Up");
            cold.transform.SetParent(staging.transform, false);
            cold.transform.position = new Vector3(62.8f, 1.2f, 38f);
            cold.AddComponent<StageMarker>().Id = "cold-up";
            OneShot(Particles(cold, "Cold Up Sparks", new Vector3(62.8f, 1.2f, 38f), ParticleLook.Embers, 1.2f), 50);
            var coldGlow = new GameObject("Cold Glow").AddComponent<Light>();
            coldGlow.transform.SetParent(cold.transform, false);
            coldGlow.transform.localPosition = new Vector3(0.6f, 0.4f, 0f);
            coldGlow.type = LightType.Point;
            coldGlow.color = WardViolet;
            coldGlow.range = 9f;
            coldGlow.intensity = 1.8f;
            coldGlow.gameObject.AddComponent<LightFlicker>();
            cold.SetActive(false);

            // The adit coming down behind (shown in the dark, after the throw: it is never seen from outside).
            var fall = Decor(staging, "collapse_pile", "Adit Collapse", new Vector3(46f, 0f, 38f), 90f, 1.1f);
            fall.AddComponent<StageMarker>().Id = "adit-collapse";
            fall.SetActive(false);
            var fallDust = new GameObject("Adit Collapse Dust");
            fallDust.transform.SetParent(staging.transform, false);
            fallDust.transform.position = new Vector3(46f, 1.5f, 38f);
            fallDust.AddComponent<StageMarker>().Id = "adit-dust";
            OneShot(Particles(fallDust, "Adit Collapse Smoke", new Vector3(46f, 1.5f, 38f), ParticleLook.Smoke, 1.6f), 30);
        }

        // ---- Helpers ----

        /// <summary>T-4: a FlagGate holder: its children show only while the flag has the given value.</summary>
        private static GameObject Gate(GameObject parent, string name, string flagId, bool showWhen)
        {
            var gate = new GameObject(name).AddComponent<FlagGate>();
            gate.transform.SetParent(parent.transform, false);
            gate.FlagId = flagId;
            gate.ShowWhen = showWhen;
            return gate.gameObject;
        }

        /// <summary>T-4: something to read in the world (a notice, a plaque): a paper panel that opens a Yarn node
        /// running <c>read</c>.</summary>
        /// <remarks>CC-0b: <paramref name="prop"/> is a Blender 2 piece to show in place of the paper panel (a pinned
        /// notice, a board's sheets), <paramref name="propScale"/> its size; the panel stays as the thing clicked.</remarks>
        private static void ReadSpot(GameObject parent, string name, Vector3 at, string yarnNode, string prop = null, float propScale = 1f)
        {
            var panel = Box(parent, "Readable " + name, at, new Vector3(0.7f, 0.9f, 0.08f), Mat("Notice Paper", new Color(0.82f, 0.76f, 0.6f)));
            if (prop != null)
            {
                PropFor(panel, prop, at - new Vector3(0f, 0.45f, 0f), 0f, propScale);
            }

            TestMovementSceneBuilder.Interactable(panel, InteractableKind.Talk, name, new string[0], yarnNode);
            Label(panel, name, at + new Vector3(0f, 1f, 0f), 0.5f);
        }

        /// <summary>
        /// P-1 (playtest fix 1): the ladder up lights under the pointer and, clicked, walks the party to the foot of it,
        /// where the daylight trigger waits. The collider is a trigger, so it adds nothing to the NavMesh.
        /// </summary>
        private static void ClickableLadder(GameObject ladder, Vector3 foot)
        {
            var bounds = new Bounds(ladder.transform.position + new Vector3(0f, 1.5f, 0f), new Vector3(1.2f, 3f, 1.2f));
            foreach (var renderer in ladder.GetComponentsInChildren<Renderer>())
            {
                bounds.Encapsulate(renderer.bounds);
            }

            var box = ladder.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = ladder.transform.InverseTransformPoint(bounds.center);
            box.size = Quaternion.Inverse(ladder.transform.rotation) * bounds.size;
            box.size = new Vector3(Mathf.Abs(box.size.x), Mathf.Abs(box.size.y), Mathf.Abs(box.size.z));
            ladder.AddComponent<Interactable>().MakeWalk("Ladder up", foot - ladder.transform.position);
            EditorUtility.SetDirty(ladder);
        }

        private static void Trigger(GameObject parent, string node, Vector3 at, Vector3 size, string onceFlag, string requiresFlag = null)
        {
            var trigger = new GameObject("Trigger " + node).AddComponent<StoryTrigger>();
            trigger.transform.SetParent(parent.transform, false);
            trigger.transform.position = at;
            trigger.Node = node;
            trigger.Size = size;
            trigger.OnceFlag = onceFlag;
            trigger.RequiresFlag = requiresFlag;
            EditorUtility.SetDirty(trigger);
        }

        /// <summary>A particle effect that plays once when burst (not looping, not on awake).</summary>
        private static void OneShot(ParticleSystem system, int count)
        {
            var main = system.main;
            main.loop = false;
            main.prewarm = false;
            main.playOnAwake = false;
            main.duration = 1.5f;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        }

        /// <summary>PT-1: the blast's dust: a low brown-grey cloud that rolls out along the ground and hangs (one burst).</summary>
        private static void BlastDust(GameObject parent, Vector3 at)
        {
            var dust = Particles(parent, "Blast Dust", at, ParticleLook.Smoke, 2.2f);
            OneShot(dust, 45);
            var main = dust.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5f);
            main.startColor = new Color(0.5f, 0.45f, 0.38f, 1f);
            main.gravityModifier = 0f;
            var shape = dust.shape;
            // Out of the gate (which faces west, -x) and spreading along the ground.
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 55f;
            shape.radius = 1.5f;
            shape.rotation = new Vector3(0f, -90f, 0f);
            var drag = dust.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.drag = 1.5f;
            drag.limit = 0.6f;
            drag.dampen = 0.15f;
            var colour = dust.colorOverLifetime;
            colour.color = Fade(new Color(0.52f, 0.47f, 0.4f), 0.55f);
        }

        /// <summary>
        /// PT-1: stone and grit falling from a roof or a hillside: small dark chunks dropping out of a box and bouncing
        /// off the ground (one burst over <paramref name="seconds"/>).
        /// </summary>
        private static ParticleSystem FallingRock(GameObject parent, string name, Vector3 at, Vector3 area, int count, float seconds)
        {
            var rock = Particles(parent, name, at, ParticleLook.Smoke);
            OneShot(rock, count);
            var main = rock.main;
            main.duration = seconds;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.22f, 0.2f, 0.18f, 1f), new Color(0.38f, 0.35f, 0.31f, 1f));
            main.gravityModifier = 1f;
            var emission = rock.emission;
            // Spread over the time, most at first, rather than all at once.
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0f, (short)(count / 2)),
                new ParticleSystem.Burst(seconds * 0.3f, (short)(count / 3)),
                new ParticleSystem.Burst(seconds * 0.7f, (short)(count / 6)),
            });
            var shape = rock.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = area;
            shape.rotation = Vector3.zero;
            var noise = rock.noise;
            noise.enabled = false;
            var size = rock.sizeOverLifetime;
            size.enabled = false;
            var colour = rock.colorOverLifetime;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            colour.color = new ParticleSystem.MinMaxGradient(gradient);
            var collision = rock.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.Planes;
            var ground = new GameObject(name + " Ground");
            ground.transform.SetParent(rock.transform, false);
            ground.transform.position = new Vector3(at.x, 0f, at.z);
            collision.SetPlane(0, ground.transform);
            collision.bounce = 0.3f;
            collision.dampen = 0.5f;
            collision.lifetimeLoss = 0.1f;
            rock.GetComponent<ParticleSystemRenderer>().sharedMaterial = ParticleMaterial("Kit Grit", additive: false);
            return rock;
        }

        /// <summary>
        /// PT-1 (owner playtest item 3): inside the deep gallery, where the runner fell in, the way back up is a choked
        /// rockfall: the collapse pile and broken rock against the east drift's shoring, a haze of dust that hasn't
        /// settled, and grit still trickling from the roof. The camera looks at it ("way-back") when the runner wakes.
        /// </summary>
        private static void WayBackShut(GameObject props, Vector3 at)
        {
            var pile = Decor(props, "collapse_pile", "Way Back (rockfall)", at, 270f, 1.3f);
            pile.AddComponent<StageMarker>().Id = "way-back";
            Rubble(props, "Way Back Rubble", at + new Vector3(0.6f, 0f, 1.4f), 5);
            Rubble(props, "Way Back Rubble", at + new Vector3(0.4f, 0f, -1.5f), 3);
            Decor(props, "collapse_beams", "Way Back Timbers", at + new Vector3(-0.8f, 0f, 0.4f), 120f, 0.8f);
            Decor(props, "rubble_small", "Way Back Stones", at + new Vector3(-1.8f, 0f, -0.6f), 40f);
            Particles(props, "Way Back Dust", at + new Vector3(-1f, 1.2f, 0f), ParticleLook.Dust, 0.35f);
            // Grit trickling down: a thin, endless fall (the burst version, looping slowly).
            var trickle = FallingRock(props, "Way Back Trickle", at + new Vector3(-0.3f, 3f, 0f), new Vector3(1.2f, 0.2f, 1.6f), 6, 2f);
            var main = trickle.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
            var emission = trickle.emission;
            emission.SetBursts(new ParticleSystem.Burst[0]);
            emission.rateOverTime = 3f;
        }

        /// <summary>A figure who stands about (no dialogue): background people for a scene.</summary>
        private static void StandingFigure(GameObject parent, string name, bool female, string[] parts, Color cloth, Vector3 at, float yaw)
        {
            var colors = new Dictionary<string, Color>
            {
                ["_CLOTH1COLOR"] = cloth, ["_CLOTH2COLOR"] = cloth * 0.7f, ["_HAIRCOLOR"] = new Color(0.2f, 0.14f, 0.09f),
                ["_LEATHER1COLOR"] = new Color(0.35f, 0.24f, 0.15f),
            };
            var figure = ArtLookTestBuilder.BuildTownsperson(name, female, parts, colors, at, yaw);
            if (figure == null)
            {
                return;
            }

            UnityEngine.Object.DestroyImmediate(figure.GetComponent<LookTestWalker>());
            UnityEngine.Object.DestroyImmediate(figure.GetComponent<NavMeshAgent>());
            figure.transform.SetParent(parent.transform, true);
        }

        private static Color OpeningGround(float x, float z)
        {
            var color = Color.Lerp(new Color(0.27f, 0.31f, 0.19f), new Color(0.38f, 0.38f, 0.24f), Mathf.PerlinNoise(x * 0.09f, z * 0.09f));
            var track = new Rect(-44f, -3.5f, 33f, 5f);
            var camp = new Rect(-30f, -6f, 18f, 14f);
            color = Color.Lerp(color, new Color(0.38f, 0.31f, 0.23f) * (0.9f + (0.2f * Mathf.PerlinNoise(x * 0.5f, z * 0.5f))), Mathf.Max(Coverage(track, x, z, 1.5f), Coverage(camp, x, z, 3f) * 0.85f));
            color.a = 1f;
            return color;
        }

        /// <summary>
        /// The mountainside the mine is cut into rises steeply east of the gate, then the ground drops away out of sight,
        /// so it never hides the tunnels (which lie well east of the ridge, inside the mountain).
        /// </summary>
        private static float MineFaceLift(float x, float z)
        {
            var rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-10.5f, -5f, x)) * (8f + (3f * Mathf.PerlinNoise(x * 0.12f, z * 0.12f)));
            return x > -3f ? -60f : rise;
        }
    }
}
