using Crpg.Unity.Session;
using Crpg.Unity.World;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// M8a: Silverdell as one scene (120 x 80 units, 1 unit = 5 ft). Old Dell to the west, the Diggings to the east
    /// with the mine gate against the hill, and the outskirts along the south: the road to Ravensmoor, the edge of
    /// the deep woods and the Grey Company camp.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        public const string SilverdellRoadSpawn = "silverdell.road";
        public const string SilverdellMineGateSpawn = "silverdell.mine-gate";

        public const string OutfitterId = "merchant.silverdell-outfitter";

        private static void BuildSilverdell()
        {
            var scene = StartScene(SceneNames.Silverdell);
            SetLighting(new Color(1f, 0.74f, 0.52f), 0.9f, new Vector3(30f, -55f, 0f),
                new Color(0.42f, 0.45f, 0.55f), new Color(0.3f, 0.3f, 0.32f), new Color(0.16f, 0.15f, 0.14f));

            var env = Root("Environment");
            var grass = Mat("Town Grass", new Color(0.3f, 0.35f, 0.24f));
            var mud = Mat("Town Mud", new Color(0.33f, 0.27f, 0.2f));
            var green = Mat("Village Green", new Color(0.36f, 0.45f, 0.27f));
            var stone = Mat("Town Stone", new Color(0.5f, 0.48f, 0.45f));
            var timber = Mat("Timber", new Color(0.4f, 0.29f, 0.2f));
            var plaster = Mat("Plaster", new Color(0.62f, 0.58f, 0.5f));
            var roof = Mat("Roof", new Color(0.3f, 0.17f, 0.14f));
            var canvas = Mat("Canvas", new Color(0.6f, 0.55f, 0.42f));
            var leaves = Mat("Leaves", new Color(0.16f, 0.24f, 0.14f));
            var rock = Mat("Hill Rock", new Color(0.36f, 0.35f, 0.34f));
            var dark = Mat("Mine Mouth", new Color(0.04f, 0.04f, 0.05f));
            var water = Mat("Water", new Color(0.12f, 0.2f, 0.25f), 0.9f);

            Floor(env, "Ground", new Rect(-60f, -40f, 120f, 80f), grass);
            var labels = Root("Labels");
            var people = Root("People");
            var spawns = Root("Spawn Points");
            var areas = Root("Areas");
            var lights = Root("Lights");

            // Roads: the main street east-west, the Ravensmoor road south, and the track to the mine gate.
            Strip(env, "Main Street", new Rect(-60f, -2.5f, 112f, 5f), mud);
            Strip(env, "Ravensmoor Road", new Rect(-3f, -40f, 6f, 42f), mud);
            Strip(env, "Mine Track", new Rect(40f, 2f, 6f, 16f), mud);
            Strip(env, "Gate Yard", new Rect(40f, 13f, 12f, 10f), mud);
            Strip(env, "Diggings Mud", new Rect(-8f, -16f, 58f, 12f), mud, 0.015f);

            // ---- Old Dell ----
            Strip(env, "Village Green", new Rect(-42f, -16f, 20f, 12f), green, 0.03f);
            Tree(env, new Vector3(-32f, 0f, -10f), 1.4f, timber, leaves);
            Label(labels, "Village green", new Vector3(-32f, 7f, -10f));
            LatePerson(people, "Inquisitor Rook", new Vector3(-28f, 0f, -7f), "Silverdell_Rook", new Color(0.15f, 0.12f, 0.12f), "flag.rook-arrived");

            Box(env, "Thorne Manor", new Vector3(-46f, 3f, 24f), new Vector3(14f, 6f, 9f), plaster);
            Box(env, "Thorne Manor Roof", new Vector3(-46f, 6.6f, 24f), new Vector3(14.4f, 1.2f, 9.4f), roof);
            Cylinder(env, "Thorne Manor Tower", new Vector3(-38f, 4.5f, 28f), new Vector3(4f, 4.5f, 4f), stone);
            Box(env, "Manor Wall West", new Vector3(-54f, 0.8f, 14f), new Vector3(0.6f, 1.6f, 12f), stone);
            Box(env, "Manor Wall East", new Vector3(-36f, 0.8f, 12f), new Vector3(0.6f, 1.6f, 8f), stone);
            Label(labels, "Thorne Manor", new Vector3(-46f, 10f, 24f), 1.3f);
            Person(people, "Lady Elinor Thorne", new Vector3(-46f, 0f, 16.5f), "Silverdell_LadyThorne", new Color(0.35f, 0.18f, 0.32f));

            Box(env, "Chapel of St. Wendel", new Vector3(-22f, 2.5f, 26f), new Vector3(6f, 5f, 11f), stone);
            Box(env, "Chapel Roof", new Vector3(-22f, 5.5f, 26f), new Vector3(6.4f, 1f, 11.4f), roof);
            Cylinder(env, "Chapel Steeple", new Vector3(-22f, 5f, 33f), new Vector3(2.2f, 5f, 2.2f), stone);
            Label(labels, "Chapel of St. Wendel", new Vector3(-22f, 11.5f, 26f), 1.2f);
            Person(people, "Father Tobin", new Vector3(-22f, 0f, 18.5f), "Silverdell_FatherTobin", new Color(0.3f, 0.28f, 0.24f));

            Box(env, "Mill", new Vector3(-52f, 2f, 0f), new Vector3(6f, 4f, 6f), timber);
            Box(env, "Mill Roof", new Vector3(-52f, 4.5f, 0f), new Vector3(6.4f, 1f, 6.4f), roof);
            var wheel = Cylinder(env, "Mill Wheel", new Vector3(-52f, 2f, 3.6f), new Vector3(4f, 0.3f, 4f), timber);
            wheel.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Strip(env, "Mill Race", new Rect(-60f, 4f, 16f, 2f), water, 0.04f);
            Label(labels, "Mill", new Vector3(-52f, 7f, 0f));
            Label(labels, "OLD DELL", new Vector3(-36f, 14f, 6f), 2.2f, new Color(0.85f, 0.8f, 0.6f));

            // ---- The Diggings ----
            // The Lucky Strike is open at the front so the party can walk in and rest.
            Box(env, "Lucky Strike Back Wall", new Vector3(17f, 2f, 14.2f), new Vector3(10.4f, 4f, 0.4f), timber);
            Box(env, "Lucky Strike West Wall", new Vector3(12f, 2f, 10f), new Vector3(0.4f, 4f, 8.4f), timber);
            Box(env, "Lucky Strike East Wall", new Vector3(22f, 2f, 10f), new Vector3(0.4f, 4f, 8.4f), timber);
            Box(env, "Lucky Strike Bar", new Vector3(17f, 0.6f, 12.6f), new Vector3(6f, 1.2f, 0.8f), timber);
            Box(env, "Table 1", new Vector3(14.5f, 0.45f, 9f), new Vector3(1.4f, 0.9f, 1.4f), timber);
            Box(env, "Table 2", new Vector3(19.5f, 0.45f, 8.5f), new Vector3(1.4f, 0.9f, 1.4f), timber);
            Label(labels, "The Lucky Strike (rest here)", new Vector3(17f, 7f, 10f), 1.2f);
            Area(areas, "area.lucky-strike", new Vector3(17f, 1f, 10f), new Vector3(10f, 6f, 8f));
            Lamp(lights, "Lucky Strike Lamp", new Vector3(17f, 0f, 6.5f), new Color(1f, 0.7f, 0.4f), 10f, "bright");
            LatePerson(people, "Magister Aurelian Vance", new Vector3(24f, 0f, 5f), "Silverdell_Vance", new Color(0.2f, 0.22f, 0.45f), "flag.vance-arrived");

            Box(env, "Assay House", new Vector3(32f, 2f, 9f), new Vector3(6f, 4f, 6f), stone);
            Label(labels, "Assay house", new Vector3(32f, 6.5f, 9f));

            Box(env, "Fennimore Counting-House", new Vector3(6f, 3f, 25f), new Vector3(9f, 6f, 7f), plaster);
            Box(env, "Counting-House Roof", new Vector3(6f, 6.4f, 25f), new Vector3(9.4f, 0.8f, 7.4f), roof);
            Label(labels, "House Fennimore counting-house", new Vector3(6f, 9.5f, 25f), 1.1f);
            Person(people, "Master Osric Penn", new Vector3(6f, 0f, 19.5f), "Silverdell_OsricPenn", new Color(0.55f, 0.45f, 0.2f));

            Box(env, "Compact Guildhall", new Vector3(26f, 3f, 27f), new Vector3(11f, 6f, 8f), stone);
            Box(env, "Guildhall Roof", new Vector3(26f, 6.5f, 27f), new Vector3(11.4f, 1f, 8.4f), roof);
            Label(labels, "Deepdelve Compact guildhall", new Vector3(26f, 10f, 27f), 1.1f);
            Person(people, "Brunna Ironvein", new Vector3(26f, 0f, 21.5f), "Silverdell_Brunna", new Color(0.45f, 0.3f, 0.2f));

            for (var i = 0; i < 4; i++)
            {
                var x = -4f + (i * 3.5f);
                Box(env, $"Market Stall {i + 1}", new Vector3(x, 0.5f, -10f), new Vector3(2.4f, 1f, 1.4f), timber);
                Box(env, $"Market Awning {i + 1}", new Vector3(x, 2.1f, -10f), new Vector3(2.8f, 0.15f, 2f), canvas);
            }

            Label(labels, "Market", new Vector3(1f, 5f, -10f));

            // B-7: an outfitter at the first stall sells clothes that hide the Mark and replacement picks (merchant data).
            var outfitter = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            TestMovementSceneBuilder.Place(outfitter, people, "Maren (outfitter)", new Vector3(-4f, 1f, -11.4f), new Vector3(0.8f, 1f, 0.8f), Mat("Person Maren", new Color(0.5f, 0.35f, 0.45f)));
            TestMovementSceneBuilder.Interactable(outfitter, InteractableKind.Merchant, "Maren's Outfitters", new string[0], merchantId: OutfitterId);
            Label(outfitter, "Maren's Outfitters", new Vector3(-4f, 2.8f, -11.4f), 0.7f);
            for (var i = 0; i < 6; i++)
            {
                var x = 30f + ((i % 3) * 6f);
                var z = -13f + ((i / 3) * 6f);
                Box(env, $"Shack {i + 1}", new Vector3(x, 1.2f, z), new Vector3(3.6f, 2.4f, 3f), i % 2 == 0 ? timber : canvas, i * 17f);
            }

            Label(labels, "THE DIGGINGS", new Vector3(20f, 14f, 0f), 2.2f, new Color(0.85f, 0.8f, 0.6f));

            // The mine gate, cut into the hill at the east edge.
            Box(env, "Hill", new Vector3(58f, 5f, 18f), new Vector3(8f, 10f, 30f), rock);
            Box(env, "Mine Mouth", new Vector3(53.6f, 2f, 18f), new Vector3(1f, 4f, 5f), dark);
            Cylinder(env, "Gate Post North", new Vector3(52f, 2.5f, 21.5f), new Vector3(0.8f, 2.5f, 0.8f), timber);
            Cylinder(env, "Gate Post South", new Vector3(52f, 2.5f, 14.5f), new Vector3(0.8f, 2.5f, 0.8f), timber);
            Box(env, "Gate Lintel", new Vector3(52f, 5.2f, 18f), new Vector3(0.8f, 0.6f, 8f), timber);
            Exit(env, "Mine gate to the Upper Workings", new Vector3(51.5f, 1f, 18f), new Vector3(1.2f, 2f, 5f), SceneNames.MineUpperWorkings, UpperFromTownSpawn, dark);
            Spawn(spawns, SilverdellMineGateSpawn, new Vector3(46f, 0f, 18f), 270f);
            Lamp(lights, "Mine Gate Lantern", new Vector3(49f, 0f, 13f), new Color(1f, 0.68f, 0.38f), 9f, "bright");
            Person(people, "Sir Garrick Vane", new Vector3(43f, 0f, 24f), "Silverdell_GarrickVane", new Color(0.12f, 0.12f, 0.16f));

            // ---- The outskirts ----
            Label(labels, "Road to Ravensmoor", new Vector3(0f, 4f, -37f), 1.1f);
            Box(env, "Signpost", new Vector3(4f, 1.2f, -34f), new Vector3(0.25f, 2.4f, 0.25f), timber);
            Box(env, "Signpost Arm", new Vector3(4f, 2.1f, -34.6f), new Vector3(0.15f, 0.4f, 1.4f), timber);
            var start = Spawn(spawns, SilverdellRoadSpawn, new Vector3(0f, 0f, -30f), 0f);

            for (var i = 0; i < 26; i++)
            {
                var x = -58f + ((i % 7) * 3.6f) + Mathf.PerlinNoise(i * 0.7f, 1f) * 2.5f;
                var z = -38f + ((i / 7) * 5.5f) + Mathf.PerlinNoise(1f, i * 0.7f) * 2.5f;
                Tree(env, new Vector3(x, 0f, z), 0.9f + (Mathf.PerlinNoise(i, i) * 0.6f), timber, leaves);
            }

            Label(labels, "Edge of the deep woods", new Vector3(-46f, 9f, -28f), 1.2f);

            for (var i = 0; i < 4; i++)
            {
                var angle = (i * 90f) + 45f;
                var at = new Vector3(28f, 0f, -30f) + (Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, 6f));
                Box(env, $"Company Tent {i + 1}", at + new Vector3(0f, 1f, 0f), new Vector3(3f, 2f, 4f), canvas, angle);
            }

            var fire = Cylinder(env, "Campfire", new Vector3(28f, 0.15f, -30f), new Vector3(1.4f, 0.15f, 1.4f), Mat("Campfire", new Color(0.55f, 0.24f, 0.08f), 0.1f, new Color(0.6f, 0.2f, 0.05f)));
            TestMovementSceneBuilder.Interactable(fire, InteractableKind.Camp, "Campfire", new string[0]);
            Lamp(lights, "Camp Fire Glow", new Vector3(28f, -1f, -30f), new Color(1f, 0.55f, 0.25f), 10f, "bright");
            Label(labels, "Grey Company camp (campfire: rest, swap companions)", new Vector3(28f, 6f, -30f), 1.1f);
            Person(people, "Captain Hale", new Vector3(23f, 0f, -20.5f), "Silverdell_CaptainHale", new Color(0.4f, 0.4f, 0.42f));
            Label(labels, "OUTSKIRTS", new Vector3(10f, 12f, -28f), 2.2f, new Color(0.85f, 0.8f, 0.6f));

            // Districts: the outskirts are everything not inside Old Dell or the Diggings (smaller zones win).
            Area(areas, "area.silverdell-old-dell", new Vector3(-36f, 1f, 11f), new Vector3(48f, 10f, 58f));
            Area(areas, "area.silverdell-diggings", new Vector3(24f, 1f, 11f), new Vector3(72f, 10f, 58f));
            Area(areas, "area.grey-company-camp", new Vector3(28f, 1f, -30f), new Vector3(18f, 6f, 18f));
            Area(areas, "area.silverdell-outskirts", Vector3.zero, Vector3.zero);

            FinishScene(scene, SceneNames.Silverdell, env, new Rect(-60f, -40f, 120f, 80f), start);
        }

        private static void Tree(GameObject parent, Vector3 at, float scale, Material trunk, Material leaves)
        {
            Cylinder(parent, "Tree Trunk", at + new Vector3(0f, 1.5f * scale, 0f), new Vector3(0.5f * scale, 1.5f * scale, 0.5f * scale), trunk);
            var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            TestMovementSceneBuilder.Place(crown, parent, "Tree Crown", at + new Vector3(0f, 3.6f * scale, 0f), new Vector3(3f, 2.6f, 3f) * scale, leaves);
            Object.DestroyImmediate(crown.GetComponent<Collider>());
        }
    }
}
