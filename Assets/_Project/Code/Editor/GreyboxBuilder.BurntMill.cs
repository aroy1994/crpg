using Crpg.Unity.Session;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// T-8: the Burnt Mill (S4 Old Soldiers), a short stretch of the Ravensmoor road south of Silverdell with the black
    /// shell of a mill where Bea Holloway's deserters camp. Reached from the Silverdell road once Captain Hale gives the job.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        public const string BurntMillRoadSpawn = "burntmill.road";

        private static readonly Rect BurntMillBounds = new Rect(-20f, -16f, 40f, 32f);

        private static void BuildBurntMill()
        {
            var scene = StartScene(SceneNames.BurntMill);
            // U-3: still dusk, but the sun sits higher and the sky fills more, so the road, the camp and the people read.
            SetLighting(new Color(1f, 0.66f, 0.46f), 1.05f, new Vector3(30f, -40f, 0f),
                new Color(0.5f, 0.5f, 0.6f), new Color(0.38f, 0.35f, 0.36f), new Color(0.18f, 0.16f, 0.14f), new Color(0.34f, 0.32f, 0.34f), 0.006f);
            var env = Root("Environment");
            var labels = Root("Labels");
            var people = Root("People");
            var spawns = Root("Spawn Points");
            var lights = Root("Lights");
            var story = Root("Story Triggers");
            Grade(lights, ArtLookTestBuilder.TownProfilePath);

            var grass = Mat("Road Grass", new Color(0.29f, 0.33f, 0.23f));
            var road = Mat("Road Dirt", new Color(0.36f, 0.3f, 0.23f));
            var charred = Mat("Charred Timber", new Color(0.12f, 0.1f, 0.09f));
            // QB-13: the footing read as a pale untextured slab: the library's sooty stone (dark flat stone without it).
            var footing = Surface("Burnt Mill Floor", new Color(0.17f, 0.15f, 0.13f));
            var water = Mat("Mill Water", new Color(0.18f, 0.24f, 0.28f), 0.7f);

            // X-3: painted ground (worn road with ruts, grass edges, mud, hills past the edges) over the hidden floor.
            HideRenderer(Floor(env, "Ground", BurntMillBounds, grass));
            HideRenderer(Strip(env, "Ravensmoor Road", new Rect(-3f, -16f, 6f, 32f), road, 0.02f));
            var dressing = Root("Dressing");
            PaintedGround(dressing, "Ground-BurntMill", BurntMillBounds, 24f, BurntMillGround, (x, z) => GroundRise(x, z, RoadCoverage(x, z)));
            Strip(env, "Mill Stream", new Rect(12f, -16f, 3f, 32f), water, 0.04f);

            // The mill: a stone footing and the charred stumps of its walls, open to the sky.
            var mill = new Vector3(8f, 0f, 6f);
            Box(env, "Mill Footing", mill + new Vector3(0f, 0.25f, 0f), new Vector3(8f, 0.5f, 7f), footing);
            Box(env, "Mill Wall North", mill + new Vector3(0f, 1.4f, 3.3f), new Vector3(8f, 2.8f, 0.4f), charred);
            Box(env, "Mill Wall East", mill + new Vector3(3.8f, 1f, 0f), new Vector3(0.4f, 2f, 7f), charred);
            Box(env, "Mill Wall West Stub", mill + new Vector3(-3.8f, 0.7f, 2f), new Vector3(0.4f, 1.4f, 3f), charred);
            Box(env, "Fallen Beam", mill + new Vector3(1f, 0.7f, -1f), new Vector3(0.35f, 0.35f, 5f), charred).transform.rotation = Quaternion.Euler(0f, 35f, 8f);
            Kit(env, "mill_wheel", "Burnt Mill Wheel", mill + new Vector3(5f, 0f, 1f), 90f);
            Label(labels, "The Burnt Mill", mill + new Vector3(0f, 7f, 0f), 1.3f);

            // Holloway's camp in the mill yard: a fire, bedrolls, the tolls they take.
            var camp = new Vector3(5f, 0f, -2f);
            Kit(env, "firewood_stack", "Camp Firewood", camp + new Vector3(1.8f, 0f, -1.5f), 30f);
            Kit(env, "tent_canvas", "Bandit Tent", camp + new Vector3(-4.5f, 0f, -3.5f), 200f);
            Kit(env, "crate", "Toll Crate", camp + new Vector3(2.8f, 0f, 1.2f), 15f);
            Kit(env, "cart", "Taken Cart", new Vector3(-6.5f, 0f, -6f), 110f);
            Lamp(lights, "Campfire", camp + new Vector3(0f, -0.6f, 0f), new Color(1f, 0.6f, 0.32f), 10f);
            Glow(lights, "Campfire Spill", camp + new Vector3(0f, 2.5f, 0f), new Color(1f, 0.62f, 0.36f), 16f, 1.2f);
            Glow(lights, "Mill Embers", mill + new Vector3(0f, 1.5f, 0f), new Color(1f, 0.45f, 0.25f), 9f, 1.1f);
            Glow(lights, "Road Dusk", new Vector3(0f, 4f, -10f), new Color(0.75f, 0.78f, 0.95f), 18f, 0.8f);

            var band = Gate(Gate(people, "Holloway (until S4 ends)", "flag.s4-done", false), "Holloway (until the fight)", "flag.s4-fight", false);
            Person(band, "Sergeant Bea Holloway", camp + new Vector3(0f, 0f, 1.4f), "S4_Holloway", new Color(0.33f, 0.3f, 0.26f));
            var fight = Encounter("encounter.s4-burnt-mill", camp + new Vector3(0f, 0f, 1f), false, "creature.hollow-banner-sergeant", "creature.hollow-banner-cutthroat");
            fight.Parley = true;
            fight.transform.SetParent(Gate(people, "The Burnt Mill fight", "flag.s4-fight", true).transform, true);
            Trigger(story, "S4_AfterFight", Vector3.up, new Vector3(40f, 10f, 32f), "flag.s4-after-fight", "flag.s4-beaten");

            foreach (var (x, z) in new[] { (-16f, 12f), (-12f, 14f), (-17f, -4f), (-15f, -12f), (17f, 12f), (18f, -6f), (-10f, 9f) })
            {
                Kit(env, (int)(Hash(x, z) * 3f) % 2 == 0 ? "tree_a" : "tree_b", "Tree", new Vector3(x, 0f, z), Hash(z, x) * 360f, 1f);
            }

            BurntMillBlenderRoad(env, dressing, mill, camp); // AA-2: the Blender sets (GreyboxBuilder.BlenderRoad.cs)
            BurntMillClutter(env, dressing, mill, camp);
            var start = Spawn(spawns, BurntMillRoadSpawn, new Vector3(0f, 0f, -12f), 0f);
            RoadEndArt(Exit(env, "Road north to Silverdell", new Vector3(0f, 1f, -15.4f), new Vector3(5f, 2f, 0.6f), SceneNames.Silverdell, SilverdellBurntMillSpawn, road), new Vector3(3.2f, 0f, -15.2f), 180f); // DD-1
            Area(Root("Areas"), "area.burnt-mill", Vector3.zero, Vector3.zero);
            FinishScene(scene, SceneNames.BurntMill, env, BurntMillBounds, start);
        }

        private static float RoadCoverage(float x, float z)
        {
            return Mathf.Max(Coverage(new Rect(-3f, -40f, 6f, 80f), x, z, 1.6f), Coverage(new Rect(1f, -6f, 9f, 10f), x, z, 2.5f));
        }

        /// <summary>X-3: grass going dry and brown, the road's dirt with two wheel ruts, a trodden camp yard, mud by the stream.</summary>
        private static Color BurntMillGround(float x, float z)
        {
            var color = Color.Lerp(new Color(0.24f, 0.29f, 0.17f), new Color(0.38f, 0.38f, 0.22f), Mathf.PerlinNoise((x * 0.09f) + 5f, z * 0.09f));
            var road = RoadCoverage(x, z);
            color = Color.Lerp(color, new Color(0.46f, 0.43f, 0.27f), road * (1f - road) * 1.6f);
            var dirt = new Color(0.4f, 0.33f, 0.24f) * (0.88f + (0.24f * Mathf.PerlinNoise(x * 0.5f, z * 0.5f)));
            // Wheel ruts a cart's width apart, darker and wetter.
            var rut = Mathf.Max(1f - Mathf.Abs(Mathf.Abs(x + (Mathf.PerlinNoise(z * 0.1f, 2f) - 0.5f)) - 0.85f) / 0.22f, 0f);
            dirt = Color.Lerp(dirt, new Color(0.25f, 0.2f, 0.15f), rut * 0.7f * Coverage(new Rect(-3f, -40f, 6f, 80f), x, z, 1.6f));
            color = Color.Lerp(color, dirt, road);
            var stream = Coverage(new Rect(11f, -40f, 5f, 80f), x, z, 2f);
            color = Color.Lerp(color, new Color(0.22f, 0.19f, 0.14f), stream * 0.8f);
            // Soot where the mill burned.
            color = Color.Lerp(color, new Color(0.13f, 0.11f, 0.1f), Coverage(new Rect(3f, 2f, 10f, 8f), x, z, 3f) * 0.6f);
            color.a = 1f;
            return color;
        }

        /// <summary>X-3: the bot's road, camp, ruin and nature kits along the Ravensmoor road and in Holloway's camp.</summary>
        private static void BurntMillClutter(GameObject env, GameObject dressing, Vector3 mill, Vector3 camp)
        {
            const string Village = "world-village-and-road-clutter";
            const string Camp = "world-camp-ruins-study";
            const string Biomes = "world-biomes-expanded";
            Bot(env, Village, "road-milestone", new Vector3(-3.8f, 0f, -8f), 90f, 1f, true);
            Bot(env, Camp, "road-fence-broken", new Vector3(-5.5f, 0f, 2f), 90f, 1f, true);
            Bot(env, Camp, "road-fence-post-rail", new Vector3(-5.5f, 0f, 6.5f), 90f, 1f, true);
            Bot(env, Camp, "road-barricade", new Vector3(0f, 0f, 9.5f), 5f, 1f, true);
            Bot(dressing, Village, "wooden-cartwheel", new Vector3(-8.4f, 0f, -4.6f), 30f);
            // QB-13: on the footing (its top is 0.5 m; at 0 they were buried in it).
            Bot(dressing, Camp, "ruin-rubble-scatter-beams", mill + new Vector3(-1.5f, 0.5f, -2.2f), 40f);
            Bot(dressing, Camp, "ruin-rubble-scatter-medium", mill + new Vector3(2.5f, 0.5f, 2f), 160f);
            // QB-13: fallen stone along the footing's yard edges (south and west, the ones the camera sees), so its edge
            // is not a straight line. Decoration only: the party still steps up onto the footing anywhere.
            foreach (var (piece, dx, dz, yaw, scale) in new[]
            {
                ("stone-rubble-pile", -2.9f, -3.65f, 20f, 0.7f), ("ruin-rubble-scatter-small", 0.6f, -3.75f, 110f, 1f),
                ("stone-rubble-pile", 3.4f, -3.6f, 250f, 0.6f), ("ruin-rubble-scatter-small", -4.2f, -0.4f, 200f, 1f),
                ("stone-rubble-pile", -4.1f, 2.6f, 75f, 0.65f),
            })
            {
                RemoveColliders(DecorAt(dressing, piece, "Mill Footing Rubble", mill + new Vector3(dx, 0f, dz), yaw, scale));
            }
            Bot(dressing, Camp, "camp-bedroll-unrolled", camp + new Vector3(-2f, 0f, -1f), 70f);
            Bot(dressing, Camp, "camp-bedroll-rolled", camp + new Vector3(-1.2f, 0f, 2.2f), 10f);
            Bot(dressing, Camp, "camp-cooking-pot-tripod", camp + new Vector3(0.9f, 0f, -0.6f), 0f);
            Bot(dressing, Village, "campfire-ring", camp, 0f);
            Bot(env, Village, "travel-chest", camp + new Vector3(3.6f, 0f, 0f), 100f, 1f, true);
            foreach (var (piece, x, z, yaw) in new[]
            {
                ("tree-oak-01", -14f, 4f, 40f), ("tree-birch-02", -18f, 0f, 10f), ("tree-dead-01", 14f, -10f, 0f),
                ("fallen-log-01", -11f, -9f, 70f), ("boulder-mossy-lg", -8.5f, 12.5f, 30f), ("tree-willow-01", 17f, 2f, 200f),
                ("rock-granite-01", 9f, -13f, 120f), ("tree-stump-01", -7.5f, -13.5f, 0f),
            })
            {
                // QB-13 round 2: the Dellwood oak and willow where this computer has them, as kit prefabs (a trunk
                // collider, LODs and fading), else the bot kit's model (whose collider is its whole crown).
                var dell = R3Trees.Prefer(piece);
                if (dell != piece)
                {
                    Kit(env, dell, dell, new Vector3(x, 0f, z), yaw);
                    continue;
                }

                Bot(env, Biomes, piece, new Vector3(x, 0f, z), yaw, 1f, true);
            }

            bool Open(float x, float z) => BurntMillBounds.Contains(new Vector2(x, z)) && RoadCoverage(x, z) < 0.1f && Mathf.Abs(x - 13.5f) > 2.5f;
            BotScatter(dressing, BurntMillBounds, 2.6f, 0.5f, new[]
            {
                ("world-biomes-expanded", "bracken-cluster-01"), ("world-biomes-expanded", "tall-grass-tuft-02"),
                ("world-biomes-expanded", "tall-grass-dry"), ("world-biomes-expanded", "wildflowers-ochre-01"),
                ("world-biomes-expanded", "pebble-cluster-02"), ("world-biomes-expanded", "reeds-cluster-01"),
            }, Open, 1f);
        }
    }
}
