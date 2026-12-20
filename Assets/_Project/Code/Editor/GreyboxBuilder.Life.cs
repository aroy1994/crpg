using System.Collections.Generic;
using System.Linq;
using Crpg.Unity.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Crpg.Editor
{
    /// <summary>
    /// V-1: Silverdell's life. Routine spots, 32 townsfolk on routines (data, <c>routine.*</c>), the light turning with
    /// the clock, lit windows from dusk, swinging signs, washing and banners in the wind, birds and falling leaves, and
    /// overheard barks. The figures need the free Polytope and Kevin Iglesias packs; without them the town is quieter.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        /// <summary>Where routines send people (IDs are what routine data names).</summary>
        private static readonly (string id, Vector3 at, float radius)[] SilverdellSpots =
        {
            // Z-4 (D21): the market is two rows along the Ravensmoor road. Shoppers gather in the lane; the keepers'
            // spots are behind the counters that have no named keeper (Nell, Pratt and Agna Pike have the other three).
            ("silverdell.market", MarketLane, 3f),
            ("silverdell.stall-2", new Vector3(-MarketKeeperX, 0f, MarketRowZ(1)), 0.3f),
            ("silverdell.stall-3", new Vector3(-MarketKeeperX, 0f, MarketRowZ(2)), 0.3f),
            ("silverdell.stall-4", new Vector3(MarketKeeperX, 0f, MarketRowZ(2)), 0.3f),
            ("silverdell.stall-5", new Vector3(-MarketKeeperX, 0f, MarketRowZ(3)), 0.3f),
            ("silverdell.stall-6", new Vector3(MarketKeeperX, 0f, MarketRowZ(3)), 0.3f),
            ("silverdell.main-street-west", new Vector3(-34f, 0f, 0f), 2f),
            ("silverdell.main-street-mid", new Vector3(0f, 0f, 0f), 3f),
            ("silverdell.main-street-east", new Vector3(32f, 0f, 0f), 2.5f),
            ("silverdell.diggings", new Vector3(24f, 0f, -9f), 4f),
            ("silverdell.gate-yard", new Vector3(46f, 0f, 16f), 3f),
            ("silverdell.mine-track", new Vector3(43f, 0f, 7f), 1.5f),
            ("silverdell.assay", new Vector3(32f, 0f, 3.5f), 1.5f),
            ("silverdell.counting-house", new Vector3(6f, 0f, 17.5f), 1.5f),
            ("silverdell.lucky-strike", new Vector3(17f, 0f, 9f), 2.5f),
            ("silverdell.tavern-front", new Vector3(15f, 0f, 3.5f), 2.5f),
            ("silverdell.green", new Vector3(-32f, 0f, -9.5f), 4.5f),
            ("silverdell.well", new Vector3(-28f, 0f, -11f), 1.5f),
            ("silverdell.chapel-steps", new Vector3(-21f, 0f, 16f), 1.5f),
            ("silverdell.fields", new Vector3(-46f, 0f, -17f), 4f),
            ("silverdell.mill", MillYardSpot, 1.5f), // PT-3 #4: the mill moved to its race (GreyboxBuilder.DellMill.cs)
            ("silverdell.laundry-old-dell", new Vector3(-12f, 0f, 12.5f), 1.5f),
            ("silverdell.laundry-diggings", new Vector3(36f, 0f, -15f), 1.5f),
            ("silverdell.road-south", new Vector3(0f, 0f, -22f), 2f),
            ("silverdell.camp", new Vector3(28f, 0f, -26f), 3f),
            ("silverdell.camp-north", new Vector3(28f, 0f, -22.5f), 0.5f),
            ("silverdell.camp-east", new Vector3(35.5f, 0f, -30f), 0.5f),
            ("silverdell.camp-south", new Vector3(28f, 0f, -37.5f), 0.5f),
            ("silverdell.camp-west", new Vector3(20.5f, 0f, -30f), 0.5f),
            ("silverdell.home-old-dell-1", new Vector3(-30f, 0f, 5f), 0.5f),
            ("silverdell.home-old-dell-2", new Vector3(-14f, 0f, 5.5f), 0.5f),
            ("silverdell.home-old-dell-3", new Vector3(-16f, 0f, -6.5f), 0.5f),
            ("silverdell.home-old-dell-4", new Vector3(-52f, 0f, -6.5f), 0.5f),
            ("silverdell.home-diggings-1", new Vector3(30f, 0f, -9.5f), 0.5f),
            ("silverdell.home-diggings-2", new Vector3(36f, 0f, -9.5f), 0.5f),
            ("silverdell.home-diggings-3", new Vector3(42f, 0f, -3.5f), 0.5f),
            ("silverdell.home-tent", new Vector3(18.5f, 0f, -11.5f), 0.5f),
            // DD-9: where the smith's striker works, beside the forge hearth.
            ("silverdell.forge", new Vector3(37.6f, 0f, -6.2f), 0.4f),
            // DD-10: inside two of the enterable homes (rooms built east of the town; FF-1 moved them 80 m further east,
            // off FF-0's Mine Hill).
            ("silverdell.in-coombs", new Vector3(169f, 0f, 30.2f), 0.8f),
            ("silverdell.in-shack", new Vector3(169.5f, 0f, 14.4f), 0.8f),
            // FF-2: the places the townsfolk's days take them in the Dell valley.
            ("silverdell.graveyard", new Vector3(-20.5f, 0f, 43f), 3f),
            ("silverdell.footbridge-north", new Vector3(-30f, 0f, 52f), 1f),
            ("silverdell.washing-place", new Vector3(-88f, 0f, 41f), 1.5f),
            ("silverdell.orchard", new Vector3(-48f, 0f, -79f), 4f),
            ("silverdell.thatcher-farm", new Vector3(-30f, 0f, -76.5f), 1f),
            ("silverdell.hayward", new Vector3(-61.5f, 0f, -84f), 0.8f),
            ("silverdell.yeadon-croft", new Vector3(15.5f, 0f, -82f), 0.8f),
            ("silverdell.brindle", new Vector3(11f, 0f, -62f), 1f),
            ("silverdell.manor", new Vector3(-46f, 0f, 13f), 2f),
            ("silverdell.guildhall", new Vector3(26f, 0f, 20.5f), 1.5f),
            ("silverdell.watch-post", new Vector3(-6f, 0f, 3f), 1f),
            ("silverdell.stables", new Vector3(47f, 0f, -5f), 1.5f),
            ("silverdell.shack-lane", new Vector3(39f, 0f, -12f), 2f),
            ("silverdell.tent-field", new Vector3(14f, 0f, -16f), 2.5f),
            ("silverdell.tithe-barn", new Vector3(-74f, 0f, -6.2f), 1f), // QB-4: on the barn's apron by its cart doors (GreyboxBuilder.Story.cs, TitheBarnSpot)
            ("silverdell.dellwood-edge", new Vector3(-72f, 0f, -30f), 3f),
        };

        /// <summary>
        /// FF-2: an extra built as a named townsperson: their figure stands at their first place of work (their post),
        /// they talk as townsfolk do until they have words of their own, and NamedLife gives them their day.
        /// </summary>
        private static void NamedExtra(GameObject life, int number, Crpg.Data.PersonData named, Crpg.Data.ScheduleData day, bool female,
            string[] parts, Dictionary<string, Color> colors, float scale)
        {
            var work = day.Slots.Concat(day.Days.SelectMany(d => d.Slots)).FirstOrDefault(s => s.Activity == Crpg.Data.ScheduleData.Work)?.Spots.FirstOrDefault();
            var post = SilverdellSpots.FirstOrDefault(s => s.Item1 == work).Item2;
            var name = named.FigureName;
            var person = MeshyExtra(number, name, post, out var modelHeight)
                ?? ArtLookTestBuilder.BuildTownsperson(name, female, parts, colors, post, 0f);
            if (person == null)
            {
                return;
            }

            person.name = name;
            var meshy = modelHeight > 0f;
            var tall = meshy ? modelHeight : 1.8f;
            person.transform.SetParent(life.transform, true);
            person.transform.position = post;
            person.transform.localScale = Vector3.one * (meshy ? Mathf.Clamp(scale, 0.96f, 1.04f) : scale);
            var body = person.AddComponent<CapsuleCollider>();
            body.isTrigger = true;
            body.center = new Vector3(0f, tall * 0.5f, 0f);
            body.height = tall;
            body.radius = 0.4f;
            TestMovementSceneBuilder.Interactable(person, Crpg.Unity.World.InteractableKind.Talk, name, new string[0], "Silverdell_Townsfolk");
            // NamedLife places them and switches the agent on only to walk (an agent left on fights the placing).
            if (person.TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var agent))
            {
                agent.enabled = false;
            }
        }

        /// <summary>Kit buildings whose windows light up from dusk.</summary>
        private static readonly HashSet<string> LitBuildings = new HashSet<string>
        {
            "Cottage", "Lucky Strike", "Fennimore Counting-House", "Compact Guildhall", "Thorne Manor", "Assay House", "Mill",
            "Shack 1", "Shack 2", "Shack 4", "Shack 5",
        };

        /// <summary>DD-9: a loaf basket held before the chest, or a broom held at the side (primitives, no collider).</summary>
        private static GameObject CarriedProp(Transform person, bool basket, float tall)
        {
            var root = new GameObject(basket ? "Loaf Basket" : "Broom");
            root.transform.SetParent(person, false);
            var wood = Mat("Carried Wicker", new Color(0.52f, 0.38f, 0.22f), 0.15f);
            var bread = Mat("Carried Bread", new Color(0.78f, 0.55f, 0.28f), 0.2f);
            GameObject Part(PrimitiveType type, Vector3 at, Vector3 size, Material material, Vector3 euler = default)
            {
                var part = GameObject.CreatePrimitive(type);
                Object.DestroyImmediate(part.GetComponent<Collider>());
                part.transform.SetParent(root.transform, false);
                part.transform.localPosition = at;
                part.transform.localEulerAngles = euler;
                part.transform.localScale = size;
                part.GetComponent<MeshRenderer>().sharedMaterial = material;
                return part;
            }

            var k = tall / 1.8f;
            if (basket)
            {
                Part(PrimitiveType.Cylinder, new Vector3(0f, 1.05f * k, 0.32f), new Vector3(0.46f, 0.09f, 0.32f), wood);
                for (var i = 0; i < 3; i++)
                {
                    Part(PrimitiveType.Capsule, new Vector3(-0.12f + (i * 0.12f), 1.17f * k, 0.32f), new Vector3(0.1f, 0.12f, 0.1f), bread, new Vector3(90f, 0f, 0f));
                }
            }
            else
            {
                Part(PrimitiveType.Cylinder, new Vector3(0.34f, 0.75f * k, 0.2f), new Vector3(0.035f, 0.68f, 0.035f), wood, new Vector3(18f, 0f, 0f));
                Part(PrimitiveType.Cube, new Vector3(0.34f, 0.1f, 0.42f), new Vector3(0.24f, 0.2f, 0.08f), Mat("Carried Straw", new Color(0.7f, 0.6f, 0.36f), 0.1f), new Vector3(18f, 0f, 0f));
            }

            root.SetActive(false);
            return root.gameObject;
        }

        private static void SilverdellLife(GameObject env, GameObject life, GameObject lights)
        {
            var spots = Root("Routine Spots");
            foreach (var (id, at, radius) in SilverdellSpots)
            {
                var spot = new GameObject("Spot " + id).AddComponent<RoutineSpot>();
                spot.transform.SetParent(spots.transform, false);
                spot.transform.position = at;
                spot.Id = id;
                spot.Radius = radius;
            }

            SilverdellExtras(life);

            // Lit windows and night lamps, switched by the time of day.
            var windows = Root("Lit Windows");
            // The kit's glow material, so a window fades with its building when the camera looks through it.
            // CC-3: under the lit look the kit's glow (white base plus a strong glow) clipped to a flat white square.
            // A dark amber pane with a moderate warm glow keeps its colour and still blooms a little.
            var glass = Mat("Lit Window", new Color(0.22f, 0.13f, 0.05f), 0.2f, new Color(1.25f, 0.62f, 0.2f));
            var lit = new List<GameObject> { windows };
            foreach (Transform building in env.transform.Cast<Transform>().ToList())
            {
                if (LitBuildings.Contains(building.name))
                {
                    lit.AddRange(Windows(building, glass));
                }
            }

            foreach (var (name, at) in new[] { ("Lucky Strike Glow", new Vector3(17f, 2f, 5f)), ("Chapel Glow", new Vector3(-22f, 2.2f, 19.5f)), ("Manor Glow", new Vector3(-46f, 2.2f, 18.5f)), ("Cottage Glow", new Vector3(-30f, 1.8f, 5.5f)), ("Guildhall Glow", new Vector3(26f, 2f, 22.5f)) })
            {
                var glow = new GameObject(name).AddComponent<Light>();
                glow.transform.SetParent(windows.transform, false);
                glow.transform.position = at;
                glow.type = LightType.Point;
                glow.color = new Color(1f, 0.68f, 0.38f);
                glow.range = 7f;
                glow.intensity = 1.6f;
                glow.shadows = LightShadows.None;
            }

            var timeOfDay = lights.AddComponent<TimeOfDayLighting>();
            timeOfDay.LampsLit = lit.ToArray();

            // Things moving in the wind.
            // CC-0b: the sign by the Lucky Strike is its own (a pick striking a star) where the Blender 2 props are here;
            // the other two keep the old pick-and-shovel board.
            foreach (var (at, yaw, sign) in new[]
            {
                (new Vector3(13.2f, 0f, 4.3f), 180f, "shop_sign_lucky_strike"), (new Vector3(34.2f, 0f, 4.2f), 180f, OldSignBoard), (new Vector3(-25.6f, 0f, 2.9f), 180f, OldSignBoard),
            })
            {
                HangSign(Kit(env, "hanging_sign_frame", "Hanging Sign", at, yaw), sign);
            }

            // Where the old still washing lines stood (T-2), now with washing that moves.
            foreach (var (at, yaw) in new[] { (new Vector3(-12f, 0f, 14f), 10f), (new Vector3(36f, 0f, -16.5f), 0f) })
            {
                var posts = Decor(env, "washing_posts", "Washing Line", at, yaw);
                var garments = new[] { "washing_shirt", "washing_sheet", "washing_trousers", "washing_cloth_red" };
                for (var i = 0; i < garments.Length; i++)
                {
                    var cloth = Decor(posts, garments[i], "Washing", Vector3.zero);
                    cloth.transform.localPosition = new Vector3(1.7f - (i * 1.15f), 2.05f, 0f);
                    cloth.transform.localRotation = Quaternion.identity;
                    var sway = cloth.AddComponent<Sway>();
                    sway.Axis = Vector3.right;
                    sway.Degrees = 9f + (i * 2f);
                    sway.Speed = 0.3f + (i * 0.07f);
                }
            }

            foreach (Transform piece in env.transform)
            {
                if (piece.name.EndsWith("Banner"))
                {
                    var sway = piece.gameObject.AddComponent<Sway>();
                    sway.Axis = Vector3.up;
                    sway.Degrees = 5f;
                    sway.Speed = 0.2f;
                }
            }

            Particles(life, "Birds", new Vector3(-5f, 18f, 5f), ParticleLook.Birds);
            Particles(life, "Leaves Old Dell", new Vector3(-35f, 4f, -12f), ParticleLook.Leaves);
            Particles(life, "Leaves Woods", new Vector3(-48f, 4f, -30f), ParticleLook.Leaves, 1.6f);
            life.AddComponent<AmbientBarks>();
        }

        /// <summary>Two windows on each long side of a building, at the ground floor, glowing from dusk.</summary>
        private static List<GameObject> Windows(Transform building, Material glass)
        {
            var made = new List<GameObject>();
            var meshes = building.GetComponentsInChildren<MeshFilter>().Where(m => m.sharedMesh != null).ToList();
            if (meshes.Count == 0)
            {
                return made;
            }

            // The building's footprint in its own axes (from each mesh's own box: a world box over-sizes a turned building).
            var lo = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var hi = -lo;
            foreach (var mesh in meshes)
            {
                var b = mesh.sharedMesh.bounds;
                for (var c = 0; c < 8; c++)
                {
                    var corner = new Vector3((c & 1) == 0 ? b.min.x : b.max.x, (c & 2) == 0 ? b.min.y : b.max.y, (c & 4) == 0 ? b.min.z : b.max.z);
                    var local = building.InverseTransformPoint(mesh.transform.TransformPoint(corner));
                    lo = Vector3.Min(lo, local);
                    hi = Vector3.Max(hi, local);
                }
            }

            var width = hi.x - lo.x;
            var depth = hi.z - lo.z;
            var alongX = width >= depth;
            var span = alongX ? width : depth;
            foreach (var side in new[] { -1f, 1f })
            {
                foreach (var along in new[] { -0.3f, 0.3f })
                {
                    var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Object.DestroyImmediate(quad.GetComponent<Collider>());
                    quad.name = building.name + " Window";
                    quad.transform.SetParent(building, false);
                    var center = (lo + hi) * 0.5f;
                    var local = alongX
                        ? new Vector3(center.x + (along * span), 1.5f, side > 0 ? hi.z + 0.03f : lo.z - 0.03f)
                        : new Vector3(side > 0 ? hi.x + 0.03f : lo.x - 0.03f, 1.5f, center.z + (along * span));
                    quad.transform.position = building.TransformPoint(local);
                    var normal = building.TransformDirection(alongX ? new Vector3(0f, 0f, side) : new Vector3(side, 0f, 0f));
                    quad.transform.rotation = Quaternion.LookRotation(-normal);
                    quad.transform.localScale = new Vector3(0.6f, 0.75f, 1f);
                    var renderer = quad.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = glass;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    made.Add(quad);
                }
            }

            return made;
        }

        /// <summary>The town's 35 extras (32 before Z-4): role outfits in faction colors, each on a routine.</summary>
        private const string OldSignBoard = "hanging_sign_board";

        /// <summary>
        /// Hangs a sign board from a hanging-sign frame's arm, swinging a little in the wind. CC-0b: <paramref name="sign"/>
        /// is one of the Blender 2 picture signs (same hinge and size as the old board); the old pick-and-shovel board
        /// hangs there instead wherever that sign isn't on the computer.
        /// </summary>
        private static void HangSign(GameObject frame, string sign)
        {
            var board = Decor(frame, KitLibrary.Has(sign) ? sign : OldSignBoard, "Sign Board", Vector3.zero);
            board.transform.localPosition = new Vector3(-1.15f, 2.37f, 0f);
            board.transform.localRotation = Quaternion.identity;
            var sway = board.AddComponent<Sway>();
            sway.Axis = Vector3.right;
            sway.Degrees = 7f;
            sway.Speed = 0.4f;
        }

        /// <summary>
        /// CC-0b: a shop's picture sign on a post of its own. Only where the sign exists (no old piece stands in for
        /// it), and with no collider: it is dressing, and must not change where anyone can walk.
        /// </summary>
        private static void ShopSign(GameObject env, string sign, string name, Vector3 at, float yaw)
        {
            if (KitLibrary.Has(sign))
            {
                HangSign(Decor(env, "hanging_sign_frame", name, at, yaw), sign);
            }
        }

        private static void SilverdellExtras(GameObject life)
        {
            Color C(float r, float g, float b) => new Color(r, g, b);
            Dictionary<string, Color> Colors(Color cloth1, Color cloth2, Color hair, Color? metal = null)
            {
                var colors = new Dictionary<string, Color> { ["_CLOTH1COLOR"] = cloth1, ["_CLOTH2COLOR"] = cloth2, ["_HAIRCOLOR"] = hair };
                if (metal.HasValue)
                {
                    colors["_METAL1COLOR"] = metal.Value;
                }

                return colors;
            }

            // Compact grey and black on the miners; Thorne green and white on the watch; Grey Company grey.
            var miner = Colors(C(0.33f, 0.32f, 0.3f), C(0.14f, 0.14f, 0.14f), C(0.12f, 0.09f, 0.07f));
            var minerB = Colors(C(0.36f, 0.29f, 0.22f), C(0.2f, 0.2f, 0.19f), C(0.3f, 0.2f, 0.1f));
            var watch = Colors(C(0.18f, 0.32f, 0.2f), C(0.82f, 0.8f, 0.74f), C(0.2f, 0.15f, 0.1f), C(0.5f, 0.5f, 0.52f));
            var company = Colors(C(0.38f, 0.39f, 0.4f), C(0.26f, 0.26f, 0.27f), C(0.18f, 0.13f, 0.09f), C(0.5f, 0.5f, 0.52f));
            var vendor = Colors(C(0.5f, 0.38f, 0.24f), C(0.7f, 0.64f, 0.5f), C(0.32f, 0.2f, 0.1f));
            var villager = Colors(C(0.36f, 0.42f, 0.28f), C(0.42f, 0.33f, 0.24f), C(0.4f, 0.28f, 0.14f));
            var villagerB = Colors(C(0.55f, 0.48f, 0.36f), C(0.3f, 0.26f, 0.22f), C(0.18f, 0.12f, 0.08f));
            var shopper = Colors(C(0.45f, 0.32f, 0.3f), C(0.3f, 0.26f, 0.22f), C(0.3f, 0.18f, 0.08f), C(0.45f, 0.4f, 0.32f));
            var shopperB = Colors(C(0.3f, 0.34f, 0.45f), C(0.62f, 0.58f, 0.5f), C(0.55f, 0.45f, 0.3f));
            var carter = Colors(C(0.42f, 0.3f, 0.2f), C(0.3f, 0.32f, 0.24f), C(0.35f, 0.22f, 0.1f));
            var prospector = Colors(C(0.48f, 0.4f, 0.3f), C(0.26f, 0.22f, 0.18f), C(0.22f, 0.15f, 0.1f), C(0.5f, 0.46f, 0.36f));
            var child = Colors(C(0.55f, 0.42f, 0.3f), C(0.35f, 0.3f, 0.24f), C(0.45f, 0.3f, 0.15f));
            var childB = Colors(C(0.4f, 0.45f, 0.55f), C(0.3f, 0.26f, 0.22f), C(0.2f, 0.13f, 0.08f));
            var laundress = Colors(C(0.62f, 0.58f, 0.5f), C(0.38f, 0.3f, 0.26f), C(0.5f, 0.35f, 0.2f));

            var extras = new (string name, bool female, string[] parts, Dictionary<string, Color> colors, string routine, float scale, bool lantern)[]
            {
                ("Miner", false, PlainClothes, miner, "routine.silverdell-miner", 1f, false),
                ("Miner", false, CleanShaven, minerB, "routine.silverdell-miner", 1f, false),
                ("Miner", false, PlainClothes, minerB, "routine.silverdell-miner", 1.03f, false),
                ("Miner", true, WomanTravelling, miner, "routine.silverdell-miner", 1f, false),
                ("Miner", false, CleanShaven, miner, "routine.silverdell-miner", 0.97f, false),
                ("Stallholder", true, WomanTravelling, vendor, "routine.silverdell-market-vendor", 1f, false),
                ("Stallholder", false, PlainClothes, vendor, "routine.silverdell-market-vendor", 1f, false),
                ("Stallholder", false, CleanShaven, villagerB, "routine.silverdell-market-vendor", 1f, false),
                ("Townsperson", true, WomanTravelling, shopper, "routine.silverdell-shopper", 1f, false),
                ("Townsperson", false, CleanShaven, shopperB, "routine.silverdell-shopper", 1f, false),
                ("Townsperson", true, WomanTravelling, shopperB, "routine.silverdell-shopper", 0.98f, false),
                ("Townsperson", false, PlainClothes, shopper, "routine.silverdell-shopper", 1f, false),
                ("Villager", false, PlainClothes, villager, "routine.silverdell-old-dell-folk", 1f, false),
                ("Villager", true, WomanTravelling, villagerB, "routine.silverdell-old-dell-folk", 1f, false),
                ("Villager", false, CleanShaven, villager, "routine.silverdell-old-dell-folk", 1.02f, false),
                ("Child", false, CleanShaven, child, "routine.silverdell-child", 0.62f, false),
                ("Child", true, WomanTravelling, childB, "routine.silverdell-child", 0.6f, false),
                // Extra 18 became Bess Thatcher (FF-2), a girl of five: recast as a girl (owner, 2026-12-18).
                ("Child", true, WomanTravelling, childB, "routine.silverdell-child", 0.58f, false),
                ("Child", true, WomanTravelling, child, "routine.silverdell-child", 0.64f, false),
                ("Washerwoman", true, WomanTravelling, laundress, "routine.silverdell-laundress", 1f, false),
                ("Town Guard", false, Armored, watch, "routine.silverdell-watch", 1f, true),
                ("Town Guard", false, Armored, watch, "routine.silverdell-watch", 1.02f, true),
                ("Carter", false, CleanShaven, carter, "routine.silverdell-carter", 1f, false),
                ("Carter", false, PlainClothes, carter, "routine.silverdell-carter", 1f, false),
                ("Drinker", false, PlainClothes, minerB, "routine.silverdell-tavern-regular", 1f, false),
                ("Drinker", true, WomanTravelling, shopper, "routine.silverdell-tavern-regular", 1f, false),
                ("Grey Company Soldier", false, Armored, company, "routine.silverdell-company-soldier", 1f, true),
                ("Grey Company Soldier", false, Armored, company, "routine.silverdell-company-soldier", 1f, false),
                ("Grey Company Soldier", true, WomanTravelling, company, "routine.silverdell-company-soldier", 1f, false),
                ("Prospector", false, PlainClothes, prospector, "routine.silverdell-prospector", 1f, false),
                ("Prospector", false, CleanShaven, prospector, "routine.silverdell-prospector", 1f, false),
                ("Prospector", true, WomanTravelling, prospector, "routine.silverdell-prospector", 1f, false),
                // Z-4: added at the end, so nobody already in town changes place (a person's spot comes from their number).
                // R5-24: a second washerwoman, whose number puts her at the Diggings' washing line by day (the first is at
                // Old Dell's). D21: two more stallholders, so each of the five stalls without a named keeper has one.
                ("Washerwoman", true, WomanTravelling, laundress, "routine.silverdell-laundress", 0.98f, false),
                ("Stallholder", false, PlainClothes, villagerB, "routine.silverdell-market-vendor", 1f, false),
                ("Stallholder", true, WomanTravelling, vendor, "routine.silverdell-market-vendor", 0.99f, false),
                // DD-9: townsfolk at their jobs (and two more for the Lucky Strike at night).
                ("Baker", false, PlainClothes, villager, "routine.silverdell-baker", 1f, false),
                ("Lay Sister", true, WomanTravelling, laundress, "routine.silverdell-lay-sister", 0.98f, false),
                ("Smith's Striker", false, PlainClothes, minerB, "routine.silverdell-smith-striker", 1.03f, false),
                ("Drinker", false, CleanShaven, minerB, "routine.silverdell-tavern-regular", 1f, false),
                ("Drinker", true, WomanTravelling, villagerB, "routine.silverdell-tavern-regular", 0.99f, false),
                // DD-10: who lives in the enterable homes.
                ("Pip Coombs", false, CleanShaven, childB, "routine.silverdell-pip-coombs", 0.62f, false),
                ("Shack Miner", false, PlainClothes, minerB, "routine.silverdell-shack-miner", 1f, false),
            };

            var lanternGlass = Mat("Lantern Glow", new Color(0.4f, 0.3f, 0.15f), 0.1f, new Color(2f, 1.2f, 0.5f));
            // FF-2: no nameless clones: each extra is one of the valley's people (person.*, "look": "extra-N"), with a day
            // of their own (NamedLife) in place of a shared routine.
            var registry = Crpg.Data.ContentLoader.LoadFolder(Crpg.Unity.Content.ContentSource.DataRoot).Registry;
            var people = registry.OfType<Crpg.Data.PersonData>().Where(p => !string.IsNullOrEmpty(p.Look)).ToDictionary(p => p.Look);
            var schedules = registry.OfType<Crpg.Data.ScheduleData>().ToDictionary(s => s.Person);
            for (var i = 0; i < extras.Length; i++)
            {
                var (name, female, parts, colors, routine, scale, carriesLantern) = extras[i];
                people.TryGetValue("extra-" + (i + 1), out var named);
                var day = named != null && schedules.TryGetValue(named.FigureName, out var s) ? s : null;
                if (named != null && day != null)
                {
                    NamedExtra(life, i + 1, named, day, female, parts, colors, scale);
                    continue;
                }

                // AA-1: the extra's Meshy model and clothes tint from the cast table; the Polytope outfit above stays
                // for the children (no child model) and for a computer where the models aren't built.
                var person = MeshyExtra(i + 1, $"{name} {i + 1}", new Vector3(i, 0f, -30f), out var modelHeight)
                    ?? ArtLookTestBuilder.BuildTownsperson($"{name} {i + 1}", female, parts, colors, new Vector3(i, 0f, -30f), 0f);
                if (person == null)
                {
                    continue; // neither a model nor the free character pack
                }

                // A model is already its own height: only the small person-to-person variation is kept.
                var meshy = modelHeight > 0f;
                var tall = meshy ? modelHeight : 1.8f;
                person.transform.SetParent(life.transform, true);
                person.transform.localScale = Vector3.one * (meshy ? Mathf.Clamp(scale, 0.96f, 1.04f) : scale);
                var body = person.AddComponent<CapsuleCollider>();
                body.isTrigger = true;
                body.center = new Vector3(0f, tall * 0.5f, 0f);
                body.height = tall;
                body.radius = 0.4f;
                TestMovementSceneBuilder.Interactable(person, Crpg.Unity.World.InteractableKind.Talk, "Townsperson", new string[0], "Silverdell_Townsfolk");
                var walker = person.AddComponent<RoutineWalker>();
                walker.RoutineId = routine;
                walker.Seed = (i * 7) + 3;
                if (carriesLantern)
                {
                    var lantern = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.DestroyImmediate(lantern.GetComponent<Collider>());
                    lantern.name = "Lantern";
                    lantern.transform.SetParent(person.transform, false);
                    lantern.transform.localPosition = new Vector3(0.32f, 0.85f * (tall / 1.8f), 0.18f);
                    lantern.transform.localScale = new Vector3(0.12f, 0.18f, 0.12f);
                    lantern.GetComponent<MeshRenderer>().sharedMaterial = lanternGlass;
                    var light = new GameObject("Lantern Light").AddComponent<Light>();
                    light.transform.SetParent(lantern.transform, false);
                    light.type = LightType.Point;
                    light.color = new Color(1f, 0.7f, 0.4f);
                    light.range = 5f;
                    light.intensity = 1.5f;
                    light.shadows = LightShadows.None;
                    walker.Lantern = lantern;
                    lantern.SetActive(false);
                }

                // DD-9: what a carrier or sweeper holds (a loaf basket, a broom), shown only during that task.
                if (routine == "routine.silverdell-baker" || routine == "routine.silverdell-lay-sister")
                {
                    walker.Carried = CarriedProp(person.transform, routine == "routine.silverdell-baker", tall);
                }
            }
        }
    }
}
