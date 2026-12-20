using System;

namespace Crpg.Game.World
{
    /// <summary>
    /// QB-2: what a stretch of water looks like, as numbers the water shader reads from each vertex: how grey (silt from
    /// the mine), how fast it runs, how much foam and how much crust. The Silverrun runs clear above the mine and grey
    /// below it; the Clearspring comes in clean and holds a clear tongue along its own bank for a way before the grey
    /// takes it, so the meeting shows as a line. The race is grey with a crust at its edges; ponds are still.
    /// </summary>
    public static class WaterLook
    {
        /// <summary>Flow speed the shader's 1.0 stands for (m/s).</summary>
        public const float FullSpeed = 1.6f;

        /// <summary>How far below the mine's outflow the grey takes the whole width of the river (m).</summary>
        public const float GreyMixLength = 14f;

        /// <summary>How far below the Clearspring's mouth its clear tongue still shows (m).</summary>
        public const float ClearTongueLength = 26f;

        /// <summary>
        /// How grey the Silverrun is (0 clear, 1 grey), <paramref name="belowOutflow"/> metres below where the tailings
        /// seep in (negative: above it), at <paramref name="fromOutflowBank"/> (0 on the bank the seep comes from, 1 on
        /// the far bank). The grey comes in from its own bank first, so a line runs down the river while it mixes.
        /// </summary>
        public static float Silt(float belowOutflow, float fromOutflowBank)
        {
            if (belowOutflow <= 0f)
            {
                return 0f;
            }

            // The grey's edge moves across the river as it mixes: at the outflow it hugs its bank, a mix length on it
            // has crossed it all.
            var reach = Clamp01(belowOutflow / GreyMixLength) * 1.25f;
            var across = Clamp01(fromOutflowBank);
            return across <= reach - 0.25f ? 1f : across >= reach ? 0f : (reach - across) / 0.25f;
        }

        /// <summary>
        /// How much of the clear tongue shows (0..1) <paramref name="belowMouth"/> metres below the Clearspring's mouth:
        /// whole at the mouth, gone a tongue length on (negative: above the mouth, none).
        /// </summary>
        public static float ClearTongue(float belowMouth)
        {
            if (belowMouth < 0f || belowMouth >= ClearTongueLength)
            {
                return 0f;
            }

            var t = belowMouth / ClearTongueLength;
            return 1f - (t * t);
        }

        /// <summary>
        /// The grey after the clear tongue: on the tongue's side of the line (<paramref name="fromTongueBank"/> under the
        /// line's place, which narrows as the tongue fades) the clean water holds the grey back.
        /// </summary>
        public static float SiltWithTongue(float silt, float tongue, float fromTongueBank)
        {
            if (tongue <= 0f)
            {
                return silt;
            }

            var line = 0.5f * tongue;
            return fromTongueBank < line ? silt * 0.15f : silt;
        }

        /// <summary>
        /// How fast water runs (0..1 of <see cref="FullSpeed"/>): a river ambles, a race runs quick and quickest at its
        /// wheel, a brook runs quick and shallow; a narrowing or a riffle speeds any of them a little. Ponds don't move.
        /// </summary>
        public static float Flow(WaterKind kind, float riffle)
        {
            var speed = kind switch
            {
                WaterKind.River => 0.42f,
                WaterKind.Race => 0.7f,
                WaterKind.Brook => 0.55f,
                _ => 0f,
            };

            return speed <= 0f ? 0f : Clamp01(speed + (0.3f * Clamp01(riffle)));
        }

        /// <summary>
        /// How much foam (0..1) a point carries: it builds at a stone or a riffle (<paramref name="nearStone"/>, 0 far, 1
        /// on it) and where the wheel churns, more in quick water; still water never foams.
        /// </summary>
        public static float Foam(float flow, float nearStone, float churn)
        {
            if (flow <= 0f)
            {
                return 0f;
            }

            return Clamp01((Clamp01(nearStone) * (0.45f + (0.55f * flow))) + Clamp01(churn));
        }

        /// <summary>
        /// The grey crust (0..1) that floats on mine water where it slows: thick on the race and the ponds, a trace on the
        /// grey river, none on clean water.
        /// </summary>
        public static float Crust(WaterKind kind, float silt)
        {
            var most = kind switch
            {
                WaterKind.Race => 0.85f,
                WaterKind.Pond => 0.7f,
                WaterKind.River => 0.18f,
                _ => 0f,
            };

            return most * Clamp01(silt);
        }

        /// <summary>
        /// Round 3: the share of the sky running water mirrors at its least (the shader's floor). Low, so from the game's
        /// 50 degrees the river shows its own colour and its bed with only a sheen of sky (run C's 0.3 read as a mirror).
        /// </summary>
        public const float FlowingReflection = 0.13f;

        /// <summary>The still tailings ponds keep a milky sheen of sky: they show nothing below.</summary>
        public const float StillReflection = 0.3f;

        /// <summary>
        /// How much of the sky the water mirrors (0..1), as the shader works it out for flat water: the floor (less on
        /// silty water) plus Schlick's Fresnel for a view <paramref name="viewDownDegrees"/> below the horizon.
        /// </summary>
        public static float Reflectance(float floor, float silt, float viewDownDegrees)
        {
            var nv = Math.Sin(viewDownDegrees * Math.PI / 180.0);
            var fresnel = Math.Pow(1.0 - nv, 5.0);
            return Clamp01((float)((floor * (1.0 - (0.6 * Clamp01(silt)))) + ((1.0 - floor) * fresnel)));
        }

        private static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));
    }

    /// <summary>QB-2: the kinds of water in the valley (each runs and looks its own way).</summary>
    public enum WaterKind
    {
        River,
        Race,
        Brook,
        Pond,
    }
}
