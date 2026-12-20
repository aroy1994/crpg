using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// QB-4 (Batch 16): set dressing with a story for Silverdell, by docs/world/dell-valley.md. Every piece here says who
    /// lives or works somewhere, or what happened there:
    ///  - the tithe barn moves off the green to the race head below it (dell-valley.md: the barn and mill stand "below the
    ///    green where the Silverrun's millrace turns off"), with Brother Osgood and his claim at its doors;
    ///  - the old mill site (the mill moved to its race in PT-3) keeps its footing, its split runner stone, nettles, and
    ///    Old Dell's firewood stacked on the old floor;
    ///  - Gate Street reads as a boomtown: plank walks, fresh-sawn timber, and the Wendel's Day bunting a month on,
    ///    sodden and torn, one span pulled down into the mud;
    ///  - the six new graves get their mounds of fresh earth with Dorcas's black ribbons on the markers;
    ///  - the market stalls stop being copies (no two neighbours or facing stalls alike, each set a little askew).
    /// Small props, wear and the mines' story are data (Data/Dressing) placed by Dressing/DressingPlacer.cs; the wear on
    /// buildings (mud splashes, moss, soot, mended patches, mourning cloth) is Dressing/BuildingWear.cs.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        // ---- The tithe barn ----

        /// <summary>The barn's middle: between the race head and the old mill site, north of the mill.</summary>
        public static Vector2 TitheBarnAt => new Vector2(-64f, -6.6f);

        /// <summary>
        /// The Blender model has its cart doors on its own +x gable as Unity sees it (Blender's -x; the FBX export mirrors
        /// x), so a half turn puts them on the west gable, facing the camera and the race head.
        /// </summary>
        public const float TitheBarnYaw = 180f;

        /// <summary>
        /// A little under full size (the model is 16.6 x 8.8 m with its thatch): it still dwarfs the cottages, and it
        /// keeps 2.5 m from the race bank and clear of the street.
        /// </summary>
        public const float TitheBarnScale = 0.85f;

        /// <summary>The barn's footprint on the ground, thatch included (x and z).</summary>
        public static Rect TitheBarnFootprint
        {
            get
            {
                var size = new Vector2(16.6f, 8.8f) * TitheBarnScale;
                return new Rect(TitheBarnAt - (size / 2f), size);
            }
        }

        /// <summary>The middle of the cart doors, on the west gable's face (its stone face is 8 m out at full size).</summary>
        public static Vector2 TitheBarnDoors => TitheBarnAt + new Vector2(-8f * TitheBarnScale, 0f);

        /// <summary>The claim is nailed up beside the cart doors (dell-valley.md: "nailed to the door"), at eye height.</summary>
        private static Vector3 TitheClaimAt => new Vector3(TitheBarnDoors.x - 0.22f, GroundAt(TitheBarnDoors.x, TitheBarnDoors.y + 2.1f) + 1.4f, TitheBarnDoors.y + 2.1f);

        /// <summary>Brother Osgood keeps the barn door: he stands on its apron, south of the doors, watching the street.</summary>
        private static Vector3 OsgoodAt => new Vector3(TitheBarnDoors.x - 2.4f, GroundAt(TitheBarnDoors.x - 2.4f, TitheBarnDoors.y - 1.8f), TitheBarnDoors.y - 1.8f);

        /// <summary>Where the barn's routine spot (silverdell.tithe-barn: Osgood's days, the wedding feast) now is.</summary>
        public static Vector3 TitheBarnSpot => new Vector3(-74f, 0f, -6.2f);

        private static void TitheBarn(GameObject env, GameObject labels)
        {
            var kit = KitLibrary.Has("tithe_barn") ? "tithe_barn" : "house_long";
            // It stands half in the valley (the ground rises a little outside the town): set it on the lowest corner
            // so no end floats; the high end's footing goes a hand into the ground.
            var foot = TitheBarnFootprint;
            var corners = new[] { foot.min, foot.max, new Vector2(foot.xMin, foot.yMax), new Vector2(foot.xMax, foot.yMin), foot.center };
            var y = corners.Min(c => GroundAt(c.x, c.y));
            var scale = kit == "tithe_barn" ? Vector3.one * TitheBarnScale : Vector3.one;
            Kit(env, kit, "Tithe Barn", new Vector3(TitheBarnAt.x, y, TitheBarnAt.y), TitheBarnYaw, scale);
            PlaceLabel(labels, "Tithe barn", new Vector3(TitheBarnAt.x, y + 8f, TitheBarnAt.y), lockedDoor: true);
        }

        /// <summary>
        /// Turns a readable notice to face west, as on a wall that faces west. A notice is read from its -z side (that
        /// side faces the camera unturned, and the reader stands 1.5 m behind its forward), so a west face is a
        /// quarter turn: forward +x, into the barn's wall, and the reader on the apron.
        /// </summary>
        private static void FaceWest(GameObject env, string name)
        {
            var notice = env.transform.Find(name);
            if (notice != null)
            {
                notice.rotation = Quaternion.Euler(0f, NoticeFacingWestYaw, 0f);
            }
        }

        /// <summary>The yaw that puts a notice's read side (-z) to the west.</summary>
        public const float NoticeFacingWestYaw = 90f;

        // ---- The market ----

        /// <summary>One market stall: its kit, where it stands, its turn and its footprint stretch (never its height).</summary>
        public readonly struct StallPlan
        {
            public StallPlan(string kit, Vector3 at, float yaw, Vector2 stretch)
            {
                Kit = kit;
                At = at;
                Yaw = yaw;
                Stretch = stretch;
            }

            public string Kit { get; }

            public Vector3 At { get; }

            public float Yaw { get; }

            public Vector2 Stretch { get; }
        }

        /// <summary>
        /// The Market Rows (Z-4): two facing rows of four. QB-0 found the rows read as copies. Now no stall matches its
        /// neighbour in the row or the stall facing it across the lane, and each is set a little off true (a few
        /// degrees, a hand back from the lane, a few percent wider or narrower) as stalls put up by different people
        /// are. Their counters stay 0.9 m high (the goods on them are placed at that height), and no stall moves
        /// toward the lane.
        /// </summary>
        public static IReadOnlyList<StallPlan> MarketStalls()
        {
            var west = new[] { "stall_cloth", "stall_pottery", "stall_produce", "stall_tools" };
            var east = new[] { "stall_produce", "stall_tools", "stall_cloth", "stall_pottery" };
            var plans = new List<StallPlan>();
            for (var side = 0; side < 2; side++)
            {
                for (var i = 0; i < MarketRowLength; i++)
                {
                    var sign = side == 0 ? -1f : 1f;
                    var x = sign * (MarketRowX + (Hash(i * 3.1f, side + 7f) * 0.12f));
                    var z = MarketRowZ(i) + ((Hash(side + 2.3f, i * 1.7f) - 0.5f) * 0.3f);
                    var yaw = (side == 0 ? 270f : 90f) + ((Hash(i + 11.3f, side * 5.1f) - 0.5f) * 6f);
                    var stretch = new Vector2(0.96f + (Hash(i * 2.9f, side + 1.1f) * 0.08f), 0.96f + (Hash(side * 3.3f, i + 4.7f) * 0.08f));
                    plans.Add(new StallPlan(side == 0 ? west[i] : east[i], new Vector3(x, 0f, z), yaw, stretch));
                }
            }

            return plans;
        }

        private static void MarketRows(GameObject env)
        {
            var plans = MarketStalls();
            for (var n = 0; n < plans.Count; n++)
            {
                // The names keep Z-4's order: 1-4 the west row, 5-8 the east row.
                var plan = plans[n];
                var stall = Kit(env, plan.Kit, $"Market Stall {n + 1}", plan.At, plan.Yaw, new Vector3(plan.Stretch.x, 1f, plan.Stretch.y));
                Dressing.DressingPlacer.TintVariant(stall, n % 3);
            }
        }

        // ---- The rest of the story, after the valley is built and before the ground takes its shape ----

        private const string QbCamp = "world-camp-ruins-study";
        private const string QbCraft = "world-town-tavern-craft";

        /// <summary>Called from BuildSilverdell after BuildDellValley (the graves must exist) and before ShapeSilverdell.</summary>
        private static void SilverdellStory(GameObject env, GameObject dressing)
        {
            var story = new GameObject("Story (QB-4)");
            story.transform.SetParent(dressing.transform, false);
            OldMillSite(story);
            GateStreetBoomtown(story);
            NewGraves(env, story);
        }

        /// <summary>
        /// The old mill stood here at the street's west end until PT-3 moved it out to its race (the old race ran along
        /// z 4-6). What is left: its footing, two courses high with gaps where stone was taken for the new mill, a
        /// cracked floor, the split runner stone nobody could shift, nettles; and, because a dry stone floor is too good
        /// to waste, Old Dell's firewood stacked on it under a scrap of thatch.
        /// </summary>
        public static readonly Rect OldMillFooting = new Rect(-62.4f, 3.8f, 5.6f, 6.2f);

        private static void OldMillSite(GameObject story)
        {
            var site = new GameObject("Old Mill Site");
            site.transform.SetParent(story.transform, false);
            var f = OldMillFooting;
            Vector3 On(float x, float z, float lift = 0f) => new Vector3(x, GroundAt(x, z) + lift, z);
            // The footing: a corner still standing at the south-west (seen first from the camera), stubs along the west
            // and south, a low run along the north, the east side robbed out entirely.
            DecorAt(site, "ruin-wall-corner", "Old Mill Footing (corner)", On(f.xMin + 0.4f, f.yMin + 0.4f), 0f, 0.8f);
            DecorAt(site, "ruin-wall-stub", "Old Mill Footing", On(f.xMin + 0.3f, f.yMin + 3.1f), 90f, new Vector3(0.85f, 0.7f, 0.85f));
            DecorAt(site, "ruin-wall-stub", "Old Mill Footing", On(f.xMin + 3.0f, f.yMin + 0.25f), 4f, new Vector3(0.9f, 0.55f, 0.9f));
            DecorAt(site, "stone-wall-low-segment", "Old Mill Footing", On(f.xMin + 2.2f, f.yMax - 0.3f), 182f, new Vector3(1.1f, 0.8f, 1f));
            // The floor: cracked flags, some lifted.
            DecorAt(site, "ruin-flagstone-cracked-a", "Old Mill Floor", On(f.xMin + 1.9f, f.yMin + 2.2f, 0.02f), 12f, 1.1f);
            DecorAt(site, "ruin-flagstone-cracked-b", "Old Mill Floor", On(f.xMin + 3.6f, f.yMin + 3.4f, 0.02f), 97f, 1.05f);
            DecorAt(site, "ruin-flagstone-mossy", "Old Mill Floor", On(f.xMin + 2.0f, f.yMin + 4.6f, 0.02f), 203f, 1f);
            // The wheel's old bearing block where the race ran, and the runner stone, split, by the south wall.
            DecorAt(site, "ruin-column-drum-short", "Old Mill Bearing Block", On(f.xMin + 4.9f, f.yMin + 1.0f), 30f, 0.7f);
            if (KitLibrary.Has("millstone_broken"))
            {
                Decor(site, "millstone_broken", "Old Mill Runner Stone", On(f.xMin - 1.2f, f.yMin + 1.8f), 205f);
            }

            DecorAt(site, "ruin-rubble-scatter-small", "Old Mill Rubble", On(f.xMax - 0.4f, f.yMin + 2.8f), 140f, 1f);
            DecorAt(site, "stone-rubble-pile", "Old Mill Rubble", On(f.xMax - 0.6f, f.yMax - 0.6f), 63f, 0.6f);
            // Nettles and bracken where people don't walk: the corners and the robbed-out east side.
            DecorAt(site, "bracken-cluster-01", "Nettles", On(f.xMin - 0.3f, f.yMax - 0.2f), 20f, 0.9f);
            DecorAt(site, "bracken-cluster-02", "Nettles", On(f.xMax + 0.5f, f.yMin + 0.6f), 160f, 0.8f);
            DecorAt(site, "bracken-cluster-01", "Nettles", On(f.xMin + 0.9f, f.yMin - 0.5f), 250f, 0.7f);
            // The reused yard: Old Dell's winter wood on the dry floor, a chopping block and the axe left in it.
            DecorAt(site, "firewood-stack", "Old Dell Firewood", On(f.xMin + 3.0f, f.yMax - 1.3f), 2f, 1.15f);
            DecorAt(site, "firewood-stack", "Old Dell Firewood", On(f.xMin + 1.1f, f.yMax - 1.4f), 356f, 1.05f);
            if (KitLibrary.Has("stump"))
            {
                Decor(site, "stump", "Chopping Block", On(f.xMin + 4.0f, f.yMin + 2.4f), 70f, 0.8f);
            }
        }

        /// <summary>
        /// Gate Street through the Diggings (focus about (30, 1)): the bunting from Wendel's Day (20 Reaping) still up a
        /// month on. Two spans across the street on poles; a third pulled down, its pole left with a torn end; a
        /// string trodden into the mud. Plank walks in front of the Lucky Strike, the Assay House and the shacks, laid
        /// in lengths with gaps; fresh-sawn timber stacked by the Assay House, where the next front is going up.
        /// </summary>
        public static readonly (Vector2 north, Vector2 south)[] BuntingSpans =
        {
            (new Vector2(12.6f, 4.0f), new Vector2(12.9f, -4.0f)),
            (new Vector2(27.6f, 4.3f), new Vector2(27.3f, -3.7f)),
        };

        /// <summary>Plank walks along the street fronts: the middle of each 3 m length and its turn.</summary>
        public static readonly (Vector2 at, float yaw)[] PlankWalks =
        {
            (new Vector2(15.6f, 3.1f), 1f), (new Vector2(18.7f, 3.15f), 179f),
            (new Vector2(27.9f, 3.55f), 358f), (new Vector2(33.4f, 3.7f), 182f),
            (new Vector2(31.4f, -4.9f), 3f), (new Vector2(25.2f, -5.0f), 177f),
        };

        private static void GateStreetBoomtown(GameObject story)
        {
            var street = new GameObject("Gate Street (boomtown)");
            street.transform.SetParent(story.transform, false);
            Vector3 On(float x, float z, float lift = 0f) => new Vector3(x, GroundAt(x, z) + lift, z);
            var bunting = KitLibrary.Has("bunting_span") && KitLibrary.Has("bunting_pole");
            if (bunting)
            {
                foreach (var (north, south) in BuntingSpans)
                {
                    Decor(street, "bunting_pole", "Bunting Pole", On(north.x, north.y), Hash(north.x, 3f) * 360f);
                    Decor(street, "bunting_pole", "Bunting Pole", On(south.x, south.y), Hash(south.x, 5f) * 360f);
                    // The span's cord runs along its local x, 8 m between its ends; stretch it to the poles' gap.
                    var gap = Vector2.Distance(north, south);
                    var mid = (north + south) / 2f;
                    var yaw = Mathf.Atan2(-(north.y - south.y), north.x - south.x) * Mathf.Rad2Deg;
                    Decor(street, "bunting_span", "Wendel's Day Bunting", On(mid.x, mid.y, 3.4f), yaw, new Vector3(gap / 8f, 1f, 1f));
                }

                // The third span came down: its north pole still stands by the smithy with the torn end hanging.
                Decor(street, "bunting_pole", "Bunting Pole", On(36.6f, 3.9f), 180f); // its nail on the street side
                if (KitLibrary.Has("bunting_tatter"))
                {
                    Decor(street, "bunting_tatter", "Torn Bunting", On(36.6f, 3.82f, 3.4f), 180f);
                    Decor(street, "bunting_tatter", "Torn Bunting", On(30.0f, 3.25f, 2.5f), 200f);
                    // The rest of that span, trodden into the mud of the street: laid flat, face up.
                    var fallen = Decor(street, "bunting_tatter", "Bunting in the Mud", On(35.4f, -0.6f, 0.03f), 75f);
                    fallen.transform.rotation = Quaternion.Euler(0f, 75f, 0f) * Quaternion.Euler(-90f, 0f, 0f);
                }
            }

            if (KitLibrary.Has("plank_walk"))
            {
                foreach (var (at, yaw) in PlankWalks)
                {
                    Decor(street, "plank_walk", "Plank Walk", On(at.x, at.y, -0.04f), yaw);
                }
            }

            if (KitLibrary.Has("timber_stack"))
            {
                Decor(street, "timber_stack", "Fresh-sawn Timber", On(37.4f, 8.3f), 92f);
            }
        }

        /// <summary>
        /// The new row in the graveyard (DellValley.cs: six "Fresh Grave" boxes with fence-post markers): the MQ-8 mound
        /// of fresh earth with its own oak marker in place of each box and post, and one of Dorcas's black ribbons tied
        /// on each marker (dell-valley.md, examine.fresh-graves).
        /// </summary>
        private static void NewGraves(GameObject env, GameObject story)
        {
            if (!KitLibrary.Has("grave_mound_fresh"))
            {
                return;
            }

            var graves = env.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Fresh Grave").ToList();
            var markers = env.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Grave Marker").ToList();
            var row = new GameObject("New Graves (QB-4)");
            row.transform.SetParent(story.transform, false);
            for (var i = 0; i < graves.Count; i++)
            {
                var grave = graves[i];
                var at = new Vector3(grave.position.x, GroundAt(grave.position.x, grave.position.z), grave.position.z);
                // The box stays (its place is what the town states' candles and flowers are set by); its mesh goes.
                HideRenderer(grave.gameObject);
                Decor(row, "grave_mound_fresh", "Fresh Grave (mound)", at, (Hash(at.x, at.z) - 0.5f) * 6f);
                if (KitLibrary.Has("black_ribbon"))
                {
                    // On the marker's camera side, near its top (the marker is at the mound's north end, 0.6 m high).
                    Decor(row, "black_ribbon", "Black Ribbon", at + new Vector3(0.02f, 0.5f, 0.8f), 180f + ((Hash(at.z, at.x) - 0.5f) * 20f));
                }
            }

            // The mound has its own marker; the stand-in posts go.
            foreach (var marker in markers)
            {
                foreach (var renderer in marker.GetComponentsInChildren<Renderer>())
                {
                    renderer.enabled = false;
                }
            }
        }
    }
}
