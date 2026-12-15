using Crpg.Unity.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Crpg.Editor
{
    /// <summary>
    /// AA-2: the hand-built Blender mine kit (Art/Generated/Blender/mine-kit, imported by Y-1) placed in the mine
    /// scenes: timber frames and posts, shoring panels, rails with carts and end stops, lantern posts under the lamps
    /// the scenes already had, crates, the windlass and ladders, plus miners' tools and camp things from the clutter set.
    /// The rooms, routes, exits, quest objects, lore books and encounters are untouched: this only changes what stands
    /// in them.
    ///
    /// How the pieces behave:
    /// - Y-1 imported the models with no colliders. A "solid" piece gets a box collider and a carving NavMesh obstacle,
    ///   so the party walks round it. The baked NavMesh itself is unchanged. Everything else is dressing with no
    ///   collider (rails are flat and walkable; frames and posts stand at the walls).
    /// - A piece 1.8 m or taller gets a Fadeable, like every other tall thing, so it never hides the party.
    /// - No lights are added. A lamp's light moves onto the new lantern; its light zone stays where it was.
    /// - The models are laptop-only files (see .gitignore). Where one is missing, the old kit prop is used instead, or
    ///   the piece is skipped if it was new dressing.
    ///
    /// Axes: a piece's front is Unity +Z, and Blender's +X is Unity -X (the FBX import turns it half a circle).
    /// </summary>
    public static partial class GreyboxBuilder
    {
        private const string MineKitFolder = KitLibrary.GeneratedFolder + "/Blender";
        private const string MineKitSet = "mine-kit";
        private const string MineKitClutterSet = "clutter";

        /// <summary>Every mine-kit piece's name starts with this (MineKitSceneTests finds them by it).</summary>
        public const string MineKitPrefix = "Mine Kit: ";

        /// <summary>Every miners' clutter piece's name starts with this.</summary>
        public const string MineKitClutterPrefix = "Mine Clutter: ";

        /// <summary>
        /// The Breach's line (x, in Mine_Breach): east of it is Elder Age stone, where nothing of the mine may stand
        /// (docs/world/elder-age-look.md). It is where the two breach-edge pieces sit.
        /// </summary>
        public const float MineKitBreachLine = 11.4f;

        /// <summary>The kit's frame is 3.0 m wide and 2.8 m tall; our tunnels are 4 m wide with 3 m walls.</summary>
        private static readonly Vector3 MineKitFrameFit = new Vector3(1.25f, 1.07f, 1f);

        /// <summary>Posts (2.3 m) and ladders (3.0 m) stretched to reach the roof.</summary>
        private static readonly Vector3 MineKitTall = new Vector3(1f, 1.3f, 1f);

        private static bool MineKitReady => MineKitModel(MineKitSet, "mine_timber_frame") != null;

        private static GameObject MineKitModel(string set, string piece)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>($"{MineKitFolder}/{set}/Models/{piece}.fbx");
        }

        // ---- Placing one piece ----

        /// <summary>
        /// Places one Blender piece by its model, keeping its own baked material. Returns null when the model file isn't
        /// on this computer. <paramref name="solid"/> makes the party walk round it.
        /// </summary>
        private static GameObject MineKitPiece(GameObject parent, string piece, string name, Vector3 at, float yaw = 0f, bool solid = false, Vector3? scale = null, string set = MineKitSet)
        {
            var model = MineKitModel(set, piece);
            if (model == null)
            {
                return null;
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(model, parent.transform);
            go.name = (set == MineKitSet ? MineKitPrefix : MineKitClutterPrefix) + name;

            // Measured before it is turned, so the box fits the piece rather than its turned outline.
            go.transform.SetPositionAndRotation(at, model.transform.localRotation);
            go.transform.localScale = Vector3.Scale(model.transform.localScale, scale ?? Vector3.one);
            var bounds = MineKitBounds(go);
            var center = go.transform.InverseTransformPoint(bounds.center);
            var size = go.transform.InverseTransformVector(bounds.size);
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * model.transform.localRotation;

            if (solid)
            {
                var box = go.AddComponent<BoxCollider>();
                box.center = center;
                box.size = size;

                // The baked NavMesh doesn't know this piece (it may stand outside Environment): the obstacle cuts it out.
                var obstacle = go.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.center = center;
                obstacle.size = size;
                obstacle.carving = true;
                obstacle.carveOnlyStationary = true;
            }

            if (bounds.max.y - at.y >= FadeableHeight)
            {
                go.AddComponent<Fadeable>();
            }
            else
            {
                // Low pieces never fade, so they can be batched.
                foreach (var part in go.GetComponentsInChildren<Transform>())
                {
                    GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic);
                }
            }

            return go;
        }

        /// <summary>A small thing from the clutter set (tools, bottles, sacks): dressing only, never solid.</summary>
        private static GameObject MineKitClutter(GameObject parent, string piece, Vector3 at, float yaw = 0f)
        {
            return MineKitPiece(parent, piece, piece, at, yaw, false, null, MineKitClutterSet);
        }

        private static Bounds MineKitBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            var bounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds(go.transform.position, Vector3.zero);
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }

            return bounds;
        }

        /// <summary>A timber frame across a 4 m tunnel. Yaw 90 for a tunnel that runs east-west, 0 for north-south.</summary>
        private static GameObject MineKitFrame(GameObject parent, string name, Vector3 at, float yaw)
        {
            return MineKitPiece(parent, "mine_timber_frame", name, at, yaw, false, MineKitFrameFit)
                ?? Decor(parent, "mine_support_frame", name, at, yaw, new Vector3(1.15f, 1.05f, 1f));
        }

        /// <summary>A single post standing at a wall.</summary>
        private static GameObject MineKitPost(GameObject parent, Vector3 at, float yaw = 0f)
        {
            return MineKitPiece(parent, "mine_timber_post", "Timber Post", at, yaw, false, MineKitTall);
        }

        /// <summary>
        /// A plank shoring panel on a wall face. Yaw 180 on a north wall (it faces south, into the room), 270 on an
        /// east wall. Those are the two walls the camera looks at; the south and west walls are the ones that fade.
        /// </summary>
        private static GameObject MineKitShoring(GameObject parent, Vector3 at, float yaw)
        {
            return MineKitPiece(parent, "mine_shoring_panel", "Shoring", at, yaw);
        }

        /// <summary>Track along the x axis from <paramref name="fromX"/> to <paramref name="toX"/> (2 m pieces).</summary>
        private static void MineKitRails(GameObject parent, float fromX, float toX, float z)
        {
            for (var x = fromX + 1f; x < toX; x += 2f)
            {
                var at = new Vector3(x, 0f, z);
                if (MineKitPiece(parent, "mine_rail_straight", "Track", at, 90f) == null)
                {
                    Decor(parent, "rail_straight", "Track", at, 90f);
                }
            }
        }

        /// <summary>
        /// Like Dress, with a Blender piece: the greybox box keeps its collider, name and place and loses its renderer;
        /// the model stands where it was. Falls back to the old kit model.
        /// </summary>
        private static GameObject MineKitDress(GameObject host, string piece, string oldKit, Vector3 at, float yaw, Vector3 oldScale)
        {
            var art = MineKitPiece(host.transform.parent.gameObject, piece, host.name, at, yaw);
            if (art == null)
            {
                return Dress(host, oldKit, at, yaw, oldScale);
            }

            HideRenderer(host);
            return art;
        }

        /// <summary>
        /// Swaps the post Lamp() stood under a light for the mine kit's lantern post, and moves the lamp's light into
        /// the lantern's glass. No light is added, and the light zone (what the rules see) stays where it was.
        /// With yaw 0 the arm points west; 90 north, 180 east, 270 south.
        /// </summary>
        private static void MineKitLantern(GameObject lights, string lampName, float yaw)
        {
            var old = lights.transform.Find(lampName);
            var light = lights.transform.Find(lampName + " Light");
            if (old == null || light == null)
            {
                return;
            }

            var at = old.position;
            var post = MineKitPiece(lights, "mine_lantern_post", lampName, at, yaw);
            if (post == null)
            {
                return;
            }

            Object.DestroyImmediate(old.gameObject);
            foreach (var renderer in post.GetComponentsInChildren<Renderer>())
            {
                // The light sits inside the lantern: its cage and roof would throw a great shadow over the floor.
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // The lantern hangs 0.62 m out along the arm, 1.69 m up. The arm's side is read from the model's own
            // outline (the post stands on the pivot), so this holds whichever way the import turned it.
            var toArm = MineKitBounds(post).center - at;
            toArm.y = 0f;
            if (toArm.sqrMagnitude > 0.0001f)
            {
                light.position = at + (toArm.normalized * 0.62f) + new Vector3(0f, 1.69f, 0f);
            }
        }

        // ---- Opening_Deepdelve ----

        /// <summary>
        /// The opening: the gate and the track outside; inside, the deep gallery as a working face (track in from the
        /// tunnel with a cart at its end stop, shoring either side of the carvings, tools dropped where the miners ran),
        /// timber frames down the tunnels, and the ladder up.
        /// </summary>
        private static void MineKitOpening(GameObject env, GameObject props, GameObject lights)
        {
            // Outside. The gate is two frames deep, stretched to the 5 m mouth; the track runs out of it as before.
            if (MineKitPiece(env, "mine_timber_double_frame", "Mine Gate", new Vector3(-11.3f, 0f, 0f), 90f, false, new Vector3(1.6f, 1.5f, 1f)) == null)
            {
                Kit(env, "mine_support_frame", "Mine Gate", new Vector3(-10.8f, 0f, 0f), 90f, new Vector3(2f, 1.7f, 1.4f));
            }

            MineKitRails(env, -21f, -11f, 0f);
            if (MineKitPiece(env, "mine_crate_stack", "Crates", new Vector3(-16.4f, 0f, -7.5f), 10f, true) == null)
            {
                Kit(env, "crate", "Crate", new Vector3(-16f, 0f, -7.5f), 10f);
                Kit(env, "crate_small", "Crate", new Vector3(-17.2f, 0f, -7.2f), 40f);
            }

            MineKitLantern(lights, "Gate Lantern", 90f);

            // The deep gallery. The track comes in from the tunnel along its south side and stops short of where the
            // player lands (67, -3), so nothing solid stands between the player, the carvings and the way out.
            MineKitRails(props, 46f, 64f, -0.9f);
            MineKitPiece(props, "mine_rail_end_stop", "End Stop", new Vector3(64.5f, 0f, -0.9f), 270f, true);
            MineKitPiece(props, "mine_cart_empty", "Ore Cart", new Vector3(63.2f, 0.12f, -0.9f), 90f, true);
            if (MineKitPiece(props, "mine_cart_wrecked", "Overturned Cart", new Vector3(72.5f, 0f, -5f), 30f, true) == null)
            {
                Kit(props, "ore_cart", "Overturned Cart", new Vector3(72.5f, 0f, -5f), 30f);
            }

            MineKitPiece(props, "mine_crate_stack", "Crates", new Vector3(61.3f, 0f, -7.3f), 0f, true);
            MineKitShoring(props, new Vector3(62.5f, 0f, 7.72f), 180f);
            MineKitShoring(props, new Vector3(73.5f, 0f, 7.72f), 180f);
            MineKitShoring(props, new Vector3(75.72f, 0f, -1f), 270f);
            MineKitShoring(props, new Vector3(75.72f, 0f, -3.1f), 270f);
            MineKitPost(props, new Vector3(64.4f, 0f, 7.5f));
            MineKitPost(props, new Vector3(71.6f, 0f, 7.5f));
            if (MineKitPiece(props, "pickaxe", "Dropped Pick", new Vector3(65f, 0f, 2f), 40f, false, null, MineKitClutterSet) == null)
            {
                Kit(props, "pickaxe", "Dropped Pick", new Vector3(65f, 0f, 2f), 40f);
            }

            MineKitClutter(props, "sledge", new Vector3(66.3f, 0f, 6.4f), 100f);
            MineKitClutter(props, "chisel", new Vector3(67.2f, 0f, 6.6f), 30f);
            MineKitClutter(props, "shovel", new Vector3(70.6f, 0f, 6.3f), 20f);
            MineKitClutter(props, "bucket", new Vector3(71.6f, 0f, 6.9f));
            MineKitLantern(lights, "Gallery Lamp (guttering)", 90f);

            // The tunnel west, the old working, the low tunnel and the ladder room.
            for (var x = 47f; x < 60f; x += 5f)
            {
                MineKitFrame(props, "Tunnel Frame", new Vector3(x, 0f, 0f), 90f);
            }

            MineKitLantern(lights, "Tunnel Lantern", 270f);
            MineKitFrame(props, "Tunnel Frame", new Vector3(43.8f, 0f, 0f), 90f);
            MineKitFrame(props, "Tunnel Frame", new Vector3(31f, 0f, 0f), 90f);
            MineKitFrame(props, "Tunnel Frame", new Vector3(25f, 0f, 0f), 90f);
            if (MineKitPiece(props, "mine_crate_large", "Crate", new Vector3(42.8f, 0f, 6f), 20f, true) == null)
            {
                Kit(props, "crate", "Crate", new Vector3(42.8f, 0f, 6f), 20f);
            }

            MineKitPiece(props, "mine_crate_small", "Crate", new Vector3(42.75f, 0.6f, 6f), 55f);
            MineKitShoring(props, new Vector3(38f, 0f, 6.72f), 180f);
            MineKitShoring(props, new Vector3(40.1f, 0f, 6.72f), 180f);
            MineKitPost(props, new Vector3(36.8f, 0f, 6.6f));
            MineKitPost(props, new Vector3(41.3f, 0f, 6.6f));
            MineKitLantern(lights, "Old Working Lamp", 90f);
            MineKitShoring(props, new Vector3(21f, 0f, 4.72f), 180f);

            // The ladder up stands flat against the west wall and is still the thing the player clicks to climb out.
            var ladder = MineKitPiece(props, "mine_ladder", "Ladder Up", new Vector3(18.4f, 0f, -3.5f), 90f, false, MineKitTall)
                ?? Decor(props, "ladder", "Ladder Up", new Vector3(18.7f, 0f, -3.5f), 90f);
            ClickableLadder(ladder, new Vector3(19f, 0f, -3.5f));
        }

        // ---- Mine_UpperWorkings ----

        /// <summary>
        /// The Upper Workings: the haulage line from the entrance gallery (a siding with a loaded cart at its end stop)
        /// down the tunnel to the collapse, where a cart lies wrecked; frames in every 4 m tunnel; shoring and tools where
        /// the miners are trapped; the shaft's timbers and windlass in the saboteurs' working.
        /// </summary>
        private static void MineKitUpperWorkings(GameObject props, GameObject lights)
        {
            // Entrance gallery: the posts the greybox boxes stood for, the siding, stores.
            MineKitPost(props, new Vector3(8f, 0f, 5.6f));
            MineKitPost(props, new Vector3(8f, 0f, -5.6f));
            MineKitRails(props, 12f, 38f, -0.9f);
            // The curve takes the line from the tunnel (east) round to the south wall: its two ends are at (12, -0.9)
            // and (10, -2.9).
            MineKitPiece(props, "mine_rail_curve", "Track Curve", new Vector3(10f, 0f, -0.9f), 180f);
            MineKitPiece(props, "mine_rail_straight", "Track", new Vector3(10f, 0f, -3.9f));
            MineKitPiece(props, "mine_rail_end_stop", "End Stop", new Vector3(10f, 0f, -5.4f), 0f, true);
            if (MineKitPiece(props, "mine_cart_loaded", "Ore Cart", new Vector3(10f, 0.12f, -3.9f), 0f, true) == null)
            {
                Kit(props, "ore_cart", "Ore Cart", new Vector3(10.5f, 0f, -4.6f), 90f);
            }

            if (MineKitPiece(props, "mine_crate_stack", "Crates", new Vector3(12.3f, 0f, 5.1f), 180f, true) == null)
            {
                Kit(props, "crate", "Crate", new Vector3(12.8f, 0f, 4.8f), 15f);
                Kit(props, "crate_small", "Crate", new Vector3(11.7f, 0f, 5.2f), 40f);
            }

            MineKitPiece(props, "mine_hand_cart", "Hand Cart", new Vector3(10.2f, 0f, 3.9f), 100f, true);
            MineKitShoring(props, new Vector3(4f, 0f, 5.72f), 180f);
            MineKitShoring(props, new Vector3(9.6f, 0f, 5.72f), 180f);
            MineKitShoring(props, new Vector3(13.72f, 0f, 4f), 270f);
            MineKitShoring(props, new Vector3(13.72f, 0f, -4f), 270f);
            MineKitLantern(lights, "Entrance Lamp", 270f);

            // The tunnel east: a frame every 6 m, as the greybox posts stood, and shoring between them.
            foreach (var x in new[] { 14.2f, 20f, 26f, 32f })
            {
                MineKitFrame(props, "Tunnel Frame", new Vector3(x, 0f, 0f), 90f);
            }

            MineKitShoring(props, new Vector3(17f, 0f, 1.72f), 180f);
            MineKitShoring(props, new Vector3(29f, 0f, 1.72f), 180f);

            // The collapse: the line ends under a cart thrown off it by the blast, clear of the vermin's nest.
            MineKitPiece(props, "mine_cart_wrecked", "Wrecked Cart", new Vector3(39f, 0f, -1.8f), 20f, true);
            MineKitFrame(props, "Tunnel Frame", new Vector3(42f, 0f, 10.2f), 0f);
            MineKitFrame(props, "Tunnel Frame", new Vector3(42f, 0f, 17f), 0f);
            MineKitFrame(props, "Tunnel Frame", new Vector3(42f, 0f, 23.8f), 0f);
            MineKitFrame(props, "Tunnel Frame", new Vector3(42f, 0f, -10.2f), 0f);
            MineKitFrame(props, "Tunnel Frame", new Vector3(42f, 0f, -17f), 0f);
            MineKitFrame(props, "Tunnel Frame", new Vector3(42f, 0f, -23.8f), 0f);
            MineKitFrame(props, "Tunnel Frame", new Vector3(50.2f, 0f, 0f), 90f);
            MineKitFrame(props, "Tunnel Frame", new Vector3(58f, 0f, 0f), 90f);
            MineKitFrame(props, "Tunnel Frame", new Vector3(65.8f, 0f, 0f), 90f);

            // The trapped miners: the wall they shored against the fall, and the tools they dug with.
            MineKitShoring(props, new Vector3(40f, 0f, 35.72f), 180f);
            MineKitShoring(props, new Vector3(42.1f, 0f, 35.72f), 180f);
            MineKitPost(props, new Vector3(38.7f, 0f, 35.5f));
            MineKitPost(props, new Vector3(43.4f, 0f, 35.5f));
            MineKitClutter(props, "pickaxe", new Vector3(38.2f, 0f, 31.5f), 40f);
            MineKitClutter(props, "shovel", new Vector3(38.9f, 0f, 33.4f), 110f);
            MineKitClutter(props, "bucket", new Vector3(40.2f, 0f, 34.6f));
            MineKitClutter(props, "waterskin", new Vector3(46.2f, 0f, 29.8f), 30f);
            MineKitLantern(lights, "Miners' Candle", 0f);

            // Tobs's hiding place (his crates are dressed where they are built, in BuildUpperWorkings).
            MineKitClutter(props, "bottle_wicker", new Vector3(45.1f, 0f, -32.1f));
            MineKitClutter(props, "sack_tied", new Vector3(37.2f, 0f, -33.2f), 70f);

            // The saboteurs' working: timbers round the shaft with the windlass over it (neither blocks the way down),
            // their stores and their bottles.
            MineKitPiece(props, "mine_timber_box", "Shaft Timbers", new Vector3(78f, 0f, 5f), 90f);
            if (MineKitPiece(props, "mine_windlass", "Shaft Winch", new Vector3(78f, 0f, 5f)) == null)
            {
                Decor(props, "winch", "Shaft Winch", new Vector3(78f, 0f, 5f), 90f);
            }

            if (MineKitPiece(props, "mine_crate_stack", "Crates", new Vector3(78.9f, 0f, -3.2f), 270f, true) == null)
            {
                Kit(props, "crate", "Crate", new Vector3(78.6f, 0f, -3.6f), 10f);
            }

            MineKitPiece(props, "mine_hand_cart", "Hand Cart", new Vector3(72.6f, 0f, -6.6f), 80f, true);
            MineKitShoring(props, new Vector3(72f, 0f, 7.72f), 180f);
            MineKitShoring(props, new Vector3(74.1f, 0f, 7.72f), 180f);
            MineKitShoring(props, new Vector3(79.72f, 0f, 1.6f), 270f);
            MineKitClutter(props, "bottle_wine_green", new Vector3(69.4f, 0f, 6.3f));
            MineKitClutter(props, "bottle_wicker", new Vector3(69.7f, 0f, 6f));
            MineKitClutter(props, "tankard_wood", new Vector3(69.2f, 0f, 5f), 50f);
            MineKitClutter(props, "rope_coil", new Vector3(76.6f, 0f, 6.6f));
            MineKitLantern(lights, "Saboteurs' Lantern", 270f);
        }

        // ---- Mine_DeepWorks ----

        /// <summary>
        /// The Deep Works: timbers and a ladder at the foot of the shaft, the old haulage line running into the flood
        /// (a cart left on it, another off it in the gallery), posts and shoring along the 6 m flooded tunnels (too wide
        /// for a frame), and the Hollow Banner camp: crates, bedrolls, bottles, a crate for a table.
        /// </summary>
        private static void MineKitDeepWorks(GameObject props, GameObject lights)
        {
            // Shaft landing. The ladder stands in the shaft's timbers, in front of the way up (which is still the exit).
            MineKitPiece(props, "mine_timber_box", "Shaft Timbers", new Vector3(1.2f, 0f, 0f), 90f);
            if (MineKitPiece(props, "mine_ladder", "Ladder Up", new Vector3(0.3f, 0f, 0f), 90f, false, MineKitTall) == null)
            {
                Decor(props, "ladder", "Ladder Up", new Vector3(0.7f, 0f, 2.6f), 90f);
            }

            // The line starts east of where the party lands (4, 0) and runs along the south side into the flooded tunnel.
            MineKitPiece(props, "mine_rail_end_stop", "End Stop", new Vector3(6.5f, 0f, -2.1f), 90f, true);
            MineKitRails(props, 7f, 29f, -2.1f);
            MineKitPiece(props, "mine_cart_empty", "Ore Cart", new Vector3(10f, 0.12f, -2.1f), 90f, true);
            MineKitPiece(props, "mine_cart_wrecked", "Wrecked Cart", new Vector3(32.2f, 0f, -2.3f), 15f, true);
            MineKitPiece(props, "mine_hand_cart", "Hand Cart", new Vector3(9.5f, 0f, -4.8f), 100f, true);
            MineKitPiece(props, "mine_crate_stack", "Crates", new Vector3(10.6f, 0f, 4.9f), 180f, true);
            MineKitShoring(props, new Vector3(3f, 0f, 5.72f), 180f);
            MineKitShoring(props, new Vector3(8.4f, 0f, 5.72f), 180f);
            MineKitLantern(lights, "Landing Lamp", 270f);

            // The flooded tunnel and the tunnel to the hideout: posts against both walls.
            foreach (var x in new[] { 15f, 21f, 27f, 53f, 59f })
            {
                MineKitPost(props, new Vector3(x, 0f, 2.75f));
                MineKitPost(props, new Vector3(x, 0f, -2.85f));
            }

            MineKitShoring(props, new Vector3(18f, 0f, 2.72f), 180f);
            MineKitShoring(props, new Vector3(24f, 0f, 2.72f), 180f);

            // The flooded gallery.
            MineKitShoring(props, new Vector3(34f, 0f, 11.72f), 180f);
            MineKitShoring(props, new Vector3(36.1f, 0f, 11.72f), 180f);
            MineKitShoring(props, new Vector3(46f, 0f, 11.72f), 180f);
            MineKitShoring(props, new Vector3(49.72f, 0f, 7f), 270f);
            MineKitShoring(props, new Vector3(49.72f, 0f, -7f), 270f);

            // The Hollow Banner camp (its crates are dressed where they are built, in BuildDeepWorks).
            MineKitShoring(props, new Vector3(66f, 0f, 9.72f), 180f);
            MineKitShoring(props, new Vector3(81.72f, 0f, 4.1f), 270f);
            MineKitShoring(props, new Vector3(81.72f, 0f, 2f), 270f);
            MineKitShoring(props, new Vector3(81.72f, 0f, -2.2f), 270f);
            MineKitPost(props, new Vector3(70.3f, 0f, 9.8f));
            MineKitPost(props, new Vector3(79.7f, 0f, 9.8f));
            MineKitLantern(lights, "Hideout Lantern", 270f);
            MineKitLantern(lights, "Vettel's Lantern", 0f);

            // A crate for a table, with their supper on it; packs and bottles by the bedrolls. All clear of the letter
            // in the middle bedroll (68.5, -7.3).
            MineKitPiece(props, "mine_crate_small", "Crate Table", new Vector3(68.7f, 0f, -5.3f), 12f, true);
            MineKitClutter(props, "plate_wood", new Vector3(68.7f, 0.5f, -5.3f));
            MineKitClutter(props, "loaf_round", new Vector3(68.72f, 0.53f, -5.28f), 40f);
            MineKitClutter(props, "bottle_wine_green", new Vector3(68.52f, 0.5f, -5.15f));
            MineKitClutter(props, "mug_pewter", new Vector3(68.9f, 0.5f, -5.45f), 200f);
            MineKitClutter(props, "stool", new Vector3(67.8f, 0f, -5.4f));
            MineKitClutter(props, "stool", new Vector3(69.6f, 0f, -5.6f), 30f);
            MineKitClutter(props, "backpack", new Vector3(65.7f, 0f, -8.8f), 30f);
            MineKitClutter(props, "bedroll", new Vector3(65.6f, 0f, -7.2f), 80f);
            MineKitClutter(props, "bottle_wine_green", new Vector3(67.5f, 0f, -7.4f));
            MineKitClutter(props, "bottle_wicker", new Vector3(67.4f, 0f, -7.9f));
            MineKitClutter(props, "tankard_wood", new Vector3(67.6f, 0f, -8.3f), 120f);
            MineKitClutter(props, "bottle_clear", new Vector3(69.5f, 0f, -8.6f));
            MineKitClutter(props, "mug_pewter", new Vector3(69.4f, 0f, -8.2f), 60f);
            MineKitClutter(props, "waterskin", new Vector3(71.4f, 0f, -7.6f), 60f);
            MineKitClutter(props, "backpack", new Vector3(71.6f, 0f, -8.8f), 200f);
            MineKitClutter(props, "bedroll", new Vector3(71.5f, 0f, -6.8f), 10f);
            MineKitClutter(props, "sack_tied", new Vector3(79f, 0f, -8.9f), 20f);
            MineKitClutter(props, "sack_slumped", new Vector3(78.6f, 0f, -8.1f), 150f);
            MineKitClutter(props, "rope_coil", new Vector3(79.2f, 0f, -6.6f));

            // The south tunnel is 4 m wide: frames.
            MineKitFrame(props, "Tunnel Frame", new Vector3(74f, 0f, -10.2f), 0f);
            MineKitFrame(props, "Tunnel Frame", new Vector3(74f, 0f, -17f), 0f);
            MineKitFrame(props, "Tunnel Frame", new Vector3(74f, 0f, -23.8f), 0f);

            // The evidence room: the paymaster's things on the table (its top is 1 m up), by the papers already there.
            MineKitClutter(props, "candlestick_iron", new Vector3(76.2f, 1f, 15.6f));
            MineKitClutter(props, "inkpot_quill", new Vector3(73.8f, 1f, 15.7f), 30f);
            MineKitClutter(props, "coin_box", new Vector3(75.1f, 1f, 16.45f), 10f);
            MineKitLantern(lights, "Evidence Candle", 180f);

            // By the crack: what the crew used to open it.
            MineKitClutter(props, "rope_coil", new Vector3(76.4f, 0f, -29f));
            MineKitClutter(props, "pickaxe", new Vector3(76.9f, 0f, -31.2f), 60f);
        }

        // ---- Mine_Breach ----

        /// <summary>
        /// The Breach is Elder Age stone only (story rule). The one mine-side part is the crack the party climbs down,
        /// west of the breach line: a ladder at the crack, a rope and a dropped pick. Nothing is placed east of
        /// <see cref="MineKitBreachLine"/>, and nothing Elder is touched. No brood eggs: the docs put no brood here.
        /// </summary>
        private static void MineKitBreach(GameObject props)
        {
            MineKitPiece(props, "mine_ladder", "Ladder Up", new Vector3(0.3f, 0f, 0.9f), 90f, false, MineKitTall);
            MineKitClutter(props, "rope_coil", new Vector3(2.3f, 0f, -1.9f), 30f);
            MineKitClutter(props, "pickaxe", new Vector3(7.6f, 0f, 3.2f), 70f);
        }
    }
}
