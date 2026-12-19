using System;

namespace Crpg.Game.Animation
{
    /// <summary>QB-7: how a walker turns (degrees, degrees a second).</summary>
    public sealed class TurnSettings
    {
        /// <summary>A new way further round than this is turned to on the spot before setting off.</summary>
        public float TurnInPlaceAbove { get; set; } = 60f;

        /// <summary>How fast a turn on the spot goes (a person steps round; they don't spin).</summary>
        public float InPlaceRate { get; set; } = 220f;

        /// <summary>How fast the body follows a bend in the path while walking.</summary>
        public float WalkingRate { get; set; } = 260f;

        /// <summary>Turning on the spot, the legs step as if walking this fast (m/s), so the feet move with the turn.</summary>
        public float StepSpeed { get; set; } = 0.6f;

        /// <summary>At the edge of a turn on the spot the walker goes at (1 - this) of their pace; less the straighter the path.</summary>
        public float BendSlowdown { get; set; } = 0.5f;

        /// <summary>Townsfolk: an unhurried turn before they set off.</summary>
        public static TurnSettings Townsfolk => new TurnSettings();

        /// <summary>The party answers the player's click: a quick turn, and only a sharp one first.</summary>
        public static TurnSettings Party => new TurnSettings { TurnInPlaceAbove = 100f, InPlaceRate = 600f, WalkingRate = 540f, StepSpeed = 0.8f, BendSlowdown = 0f };
    }

    /// <summary>QB-7: one frame of a turn: the new facing, how much of their pace the walker may use, and whether they're turning on the spot.</summary>
    public readonly struct TurnStep
    {
        public TurnStep(float yaw, float speedScale, bool inPlace)
        {
            Yaw = yaw;
            SpeedScale = speedScale;
            InPlace = inPlace;
        }

        public float Yaw { get; }

        /// <summary>0 (stand and turn first) to 1 (full pace).</summary>
        public float SpeedScale { get; }

        public bool InPlace { get; }
    }

    /// <summary>
    /// QB-7: turning like a person. A walker whose path sets off well behind them turns on the spot first, at a stepping
    /// pace, then walks; a bend in the path is followed while walking, a little slower in the sharp part; nothing ever
    /// spins round in a frame. Plain maths, tested without Unity.
    /// </summary>
    public static class TurnPlanner
    {
        public static TurnStep Step(float facing, float desired, float seconds, TurnSettings settings = null)
        {
            settings ??= TurnSettings.Townsfolk;
            var delta = DialogueFraming.Delta(facing, desired);
            var off = Math.Abs(delta);
            var inPlace = off > settings.TurnInPlaceAbove;
            var rate = inPlace ? settings.InPlaceRate : settings.WalkingRate;
            var most = Math.Max(0f, rate * seconds);
            var turn = Math.Max(-most, Math.Min(most, delta));
            // Full pace when lined up, half at the edge of a turn on the spot, none while turning on it.
            var scale = inPlace ? 0f : 1f - (settings.BendSlowdown * off / Math.Max(1f, settings.TurnInPlaceAbove));
            return new TurnStep(Normalize(facing + turn), scale, inPlace);
        }

        /// <summary>Seconds to come round by this many degrees from standing (for tests and tuning).</summary>
        public static float SecondsToTurn(float degrees, TurnSettings settings = null)
        {
            settings ??= TurnSettings.Townsfolk;
            var off = Math.Abs(degrees);
            var inPlace = Math.Max(0f, off - settings.TurnInPlaceAbove);
            return (inPlace / settings.InPlaceRate) + ((off - inPlace) / settings.WalkingRate);
        }

        private static float Normalize(float yaw)
        {
            yaw %= 360f;
            return yaw < 0f ? yaw + 360f : yaw;
        }
    }
}
