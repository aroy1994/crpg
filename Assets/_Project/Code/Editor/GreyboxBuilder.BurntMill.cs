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
            var stone = Mat("Mill Stone", new Color(0.4f, 0.38f, 0.36f));
            var water = Mat("Mill Water", new Color(0.18f, 0.24f, 0.28f), 0.7f);

            Floor(env, "Ground", BurntMillBounds, grass);
            Strip(env, "Ravensmoor Road", new Rect(-3f, -16f, 6f, 32f), road, 0.02f);
            Strip(env, "Mill Stream", new Rect(12f, -16f, 3f, 32f), water, 0.04f);

            // The mill: a stone footing and the charred stumps of its walls, open to the sky.
            var mill = new Vector3(8f, 0f, 6f);
            Box(env, "Mill Footing", mill + new Vector3(0f, 0.25f, 0f), new Vector3(8f, 0.5f, 7f), stone);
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

            var start = Spawn(spawns, BurntMillRoadSpawn, new Vector3(0f, 0f, -12f), 0f);
            Exit(env, "Road north to Silverdell", new Vector3(0f, 1f, -15.4f), new Vector3(5f, 2f, 0.6f), SceneNames.Silverdell, SilverdellRoadSpawn, road);
            Area(Root("Areas"), "area.burnt-mill", Vector3.zero, Vector3.zero);
            FinishScene(scene, SceneNames.BurntMill, env, BurntMillBounds, start);
        }
    }
}
