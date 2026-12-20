using System;

namespace Crpg.Game.Animation
{
    /// <summary>
    /// QB-10 (a QB-7 leftover): a seated body always has a seat under it. Playtest QB-1, the Lucky Strike at dusk: a few
    /// drinkers sat on nothing, in mid-air beside a table or a pace in front of a stool. They sat down wherever their walk
    /// ended (anywhere within a step of the seat, or wherever a crowd's jostling or a neighbour's blocked path left them),
    /// and the seated clips put the hips where Mixamo's sit-down ends, which needn't be over this stool. Now the body
    /// slides onto the seat's stand point while it turns to sit, its hips are drawn over the seat itself while seated, and
    /// one who ends up too far from the seat stands instead of sitting on air.
    /// </summary>
    public static class SeatPlacement
    {
        /// <summary>A walk that ended further than this from the seat's stand point (meters) doesn't sit down there.</summary>
        public const float MaxArrivalGap = 1.0f;

        /// <summary>The hips are drawn at most this far (meters) to sit over the seat; more means the data is wrong.</summary>
        public const float MaxHipShift = 0.6f;

        /// <summary>A seat further than this from its stand point (meters) is somebody else's furniture: stand instead.</summary>
        public const float MaxSeatReach = 1.2f;

        /// <summary>How fast the hips are drawn onto the seat (meters a second), so the correction never shows as a jump.</summary>
        public const float ShiftRate = 1.2f;

        /// <summary>
        /// Where on a wide seat the hips go: this far (meters) in from its front edge, so a broad stump or a deep log is
        /// sat on at its edge, as a person would, and not in its middle.
        /// </summary>
        public const float SeatInset = 0.2f;

        /// <summary>
        /// A seat's stand point is this far (meters) in front of the seat place. Well inside <see cref="MaxHipShift"/>,
        /// so the hips always reach the seat (Run C: stand points a metre off, from the NavMesh's nearest point, left
        /// the hips short of the bench).
        /// </summary>
        public const float StandOff = 0.35f;

        /// <summary>The walk to a seat ends on the NavMesh at most this far (meters) from its stand point; the last step is a slide.</summary>
        public const float MaxWalkGap = 0.7f;

        /// <summary>How far from the seat's middle line, toward the side sat from, the seat place is, for a seat this deep (meters).</summary>
        public static float SeatDepthOffset(float depth) => Math.Max(0f, (depth * 0.5f) - SeatInset);

        /// <summary>The stand point in front of a seat place, out along the unit direction (x, z) toward the side sat from.</summary>
        public static (float x, float z) StandPoint(float seatX, float seatZ, float outX, float outZ) => (seatX + (outX * StandOff), seatZ + (outZ * StandOff));

        /// <summary>Whether a walk ending at this NavMesh point is near enough the stand point to slide onto it.</summary>
        public static bool WalkEndsNear(float standX, float standZ, float walkX, float walkZ) => Distance(standX, standZ, walkX, walkZ) <= MaxWalkGap;

        /// <summary>Whether a body whose walk ended here may sit on a seat whose stand point is there.</summary>
        public static bool CanSit(float standX, float standZ, float arrivedX, float arrivedZ, float? seatX = null, float? seatZ = null)
        {
            if (Distance(standX, standZ, arrivedX, arrivedZ) > MaxArrivalGap)
            {
                return false;
            }

            return seatX == null || seatZ == null || SeatInReach(standX, standZ, seatX.Value, seatZ.Value);
        }

        /// <summary>Whether a seat is near enough its stand point to be sat on from there.</summary>
        public static bool SeatInReach(float standX, float standZ, float seatX, float seatZ) => Distance(standX, standZ, seatX, seatZ) <= MaxSeatReach;

        /// <summary>
        /// The shift (x, z, meters) that puts the hips over the seat, scaled by how far into sitting the body is (0
        /// standing, 1 seated) and capped at <see cref="MaxHipShift"/>.
        /// </summary>
        public static (float x, float z) HipShift(float hipsX, float hipsZ, float seatX, float seatZ, float sitWeight)
        {
            var dx = seatX - hipsX;
            var dz = seatZ - hipsZ;
            var length = (float)Math.Sqrt((dx * dx) + (dz * dz));
            if (length > MaxHipShift)
            {
                dx *= MaxHipShift / length;
                dz *= MaxHipShift / length;
            }

            var w = Math.Min(1f, Math.Max(0f, sitWeight));
            return (dx * w, dz * w);
        }

        /// <summary>
        /// How far into sitting a body is from its Animator state: the sit-down clip by its progress, the seated idle as
        /// fully seated, the getting-up clip by what's left of it, anything else standing.
        /// </summary>
        public static float SitWeight(bool inEnter, bool inIdle, bool inExit, float normalizedTime)
        {
            var t = Math.Min(1f, Math.Max(0f, normalizedTime));
            if (inIdle)
            {
                return 1f;
            }

            if (inEnter)
            {
                return t;
            }

            return inExit ? 1f - t : 0f;
        }

        private static float Distance(float ax, float az, float bx, float bz)
        {
            var dx = ax - bx;
            var dz = az - bz;
            return (float)Math.Sqrt((dx * dx) + (dz * dz));
        }
    }
}
