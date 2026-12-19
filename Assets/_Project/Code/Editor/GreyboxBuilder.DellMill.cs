using Unity.AI.Navigation;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// PT-3 #4 (owner playtest, 19 Dec): the Dell mill on its own race. FF-0 left the mill on the town's flat floor at
    /// the west end of the main street, with a flat strip of water behind it (a plank bridge across it by the wheel) and
    /// the race's carved end meeting the Silverrun right beside the Dell footbridge, so the mill, its water and two
    /// bridges all sat in one spot. Now the mill stands in the valley below the green, south-west of Old Dell, with its
    /// undershot wheel in a race carved into the ground (the race's line is <see cref="MillRace"/>, its water and
    /// banks are made with the river's in GreyboxBuilder.DellValley.cs). The footbridge stays where the street crosses
    /// the river, 11 m upstream of the race's head and more than 20 m from the mill.
    /// Layout only: Batch 16 QB-2 rebuilds the water's look (the race's water is the "Mill Race Water" ribbon, the
    /// stone lining is "Mill Race Wall").
    /// </summary>
    public static partial class GreyboxBuilder
    {
        /// <summary>The mill's centre. Turned a quarter (yaw 270) so the wheel is on the west side, facing the camera.</summary>
        private static Vector2 MillAt => new Vector2(-67f, -18.5f);

        private const float MillYaw = 270f;

        /// <summary>The wheel: at the mill's hub (the model's +z side, turned to the west), in the race's straight run.</summary>
        private static Vector2 MillWheelAt => new Vector2(-71.6f, -17f);

        /// <summary>Where the street door of the bakehouse is (the south wall, seen from the camera); kept in step with Data/Interiors.</summary>
        private static Vector2 MillDoorAt => new Vector2(-66.5f, -22.8f);

        /// <summary>Where the miller, the baker and the villagers work at the mill (the yard south of it).</summary>
        private static Vector3 MillYardSpot => new Vector3(-65f, 0f, -26f);

        /// <summary>The mill oven's sound, at the bakehouse table by the mill's east wall (Data/Dressing).</summary>
        private static Vector3 MillOvenSound => new Vector3(-61.6f, 1f, -17.5f);

        // ---- For the layout tests (Tests/EditMode/World/DellMillLayoutTests.cs) ----

        public static Vector2 DellMillPosition => MillAt;

        public static Vector2 DellMillWheelPosition => MillWheelAt;

        public static Vector2 DellMillDoorPosition => MillDoorAt;

        public static Vector2 DellFootbridgePosition => Bridges[0].at;

        /// <summary>The Dell footbridge's length, bank to bank (as <see cref="Footbridge"/> builds it).</summary>
        public static float DellFootbridgeSpan => (RiverHalfWidth * 2f) + 5f;

        /// <summary>Which way the Dell footbridge runs (its yaw: 90 runs along x).</summary>
        public static float DellFootbridgeYaw => Bridges[0].yaw;

        public static float SilverrunHalfWidth => RiverHalfWidth;

        public static float MillRaceWidth => MillRaceHalfWidth * 2f;

        public static Vector2[] MillRaceLine => (Vector2[])MillRace.Clone();

        public static float DistanceToSilverrun(Vector2 at) => DistanceTo(Silverrun, at.x, at.y);

        public static float DistanceToMillRace(Vector2 at) => DistanceTo(MillRace, at.x, at.y);

        /// <summary>The valley's ground height at a point (what the walkable ground and the painted ground follow).</summary>
        public static float DellGroundHeight(Vector2 at) => GroundAt(at.x, at.y);

        /// <summary>The race's water level (it never climbs, and stands at the river's level where they meet).</summary>
        public static float MillRaceSurface
        {
            get
            {
                var level = float.MaxValue;
                foreach (var point in MillRace)
                {
                    level = Mathf.Min(level, LandHeight(point.x, point.y) + MillRaceDrop);
                }

                return level;
            }
        }

        /// <summary>The Silverrun's water level at the Dell footbridge (its surface follows the land, a little below the banks).</summary>
        public static float SilverrunSurfaceAtFootbridge => LandHeight(Bridges[0].at.x, Bridges[0].at.y) - RiverDepth + 0.35f;

        /// <summary>The mill, its wheel, the stone lining of the wheel pit, the flour sacks and its name. Called from BuildSilverdell.</summary>
        private static void DellMill(GameObject env, GameObject labels)
        {
            Kit(env, "mill", "Mill", new Vector3(MillAt.x, GroundAt(MillAt.x, MillAt.y), MillAt.y), MillYaw);

            // The wheel turns about its own x axis, so at yaw 0 it rolls along z, the way the race runs past it. Its
            // lowest paddles reach 0.4 m below its base: set it so they dip a hand into the water and clear the bed.
            var surface = MillRaceSurface;
            Kit(env, "mill_wheel", "Mill Wheel", new Vector3(MillWheelAt.x, surface + 0.15f, MillWheelAt.y), MillYaw + 90f);

            // The race's bank under the mill's west wall is a stone lining from the bed up to the yard, so the wall
            // doesn't stand over a hole (the race is cut right up to it).
            var bed = surface - (MillRaceDepth + MillRaceDrop) - 0.1f;
            var top = GroundAt(MillAt.x, MillAt.y) + 0.3f;
            Box(env, "Mill Race Wall", new Vector3(-70.78f, (bed + top) / 2f, MillAt.y), new Vector3(0.35f, top - bed, 7.6f), Mat("Town Stone", new Color(0.5f, 0.48f, 0.45f)));

            Kit(env, "sack_pile", "Flour Sacks", new Vector3(-64.2f, GroundAt(-64.2f, -23.6f), -23.6f), 30f);
            PlaceLabel(labels, "Mill", new Vector3(MillAt.x, 10f, MillAt.y), lockedDoor: true);
        }

        /// <summary>
        /// The race can't be waded (it is cut deeper than the river), like the Silverrun: not walkable along its length.
        /// The mill yard is Old Dell's (the mill was in Old Dell before it moved out of the town's rectangle).
        /// </summary>
        private static void MillRaceBlocks(GameObject env, GameObject areas)
        {
            var blocks = new GameObject("Mill Race (not walkable)");
            blocks.transform.SetParent(env.transform, false);
            for (var i = 0; i < MillRace.Length - 1; i++)
            {
                var a = MillRace[i];
                var b = MillRace[i + 1];
                var pieces = Mathf.CeilToInt(Vector2.Distance(a, b) / 3f);
                for (var p = 0; p < pieces; p++)
                {
                    var from = Vector2.Lerp(a, b, p / (float)pieces);
                    var to = Vector2.Lerp(a, b, (p + 1) / (float)pieces);
                    var mid = (from + to) / 2f;
                    if (DistanceTo(Silverrun, mid.x, mid.y) < RiverHalfWidth)
                    {
                        continue; // the river's own blocks cover it
                    }

                    var go = new GameObject("Mill Race Block");
                    go.transform.SetParent(blocks.transform, false);
                    go.transform.SetPositionAndRotation(new Vector3(mid.x, LandHeight(mid.x, mid.y) - 1f, mid.y),
                        Quaternion.Euler(0f, Mathf.Atan2(to.x - from.x, to.y - from.y) * Mathf.Rad2Deg, 0f));
                    var volume = go.AddComponent<NavMeshModifierVolume>();
                    volume.size = new Vector3((MillRaceHalfWidth + 0.7f) * 2f, 6f, Vector2.Distance(from, to) + 0.6f);
                    volume.area = 1; // Not Walkable
                }
            }

            // Under 400 m² so the soak and perf probes (which visit areas' centres) don't pick it over Old Dell's own.
            Area(areas, "area.silverdell-old-dell", new Vector3(-66.25f, 1f, -22.6f), new Vector3(13.5f, 10f, 14f));
        }
    }
}
