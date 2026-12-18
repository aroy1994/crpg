using System;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Game.Movement;
using Crpg.Game.World;

namespace Crpg.Game.Sneaking
{
    /// <summary>How a figure is moving, for how far its steps carry.</summary>
    public enum Gait
    {
        Still,
        Walk,
        Run,

        /// <summary>Sneaking (GG-1): slow, crouched and quiet.</summary>
        Sneak,
    }

    /// <summary>What a watcher picks up of one figure this moment.</summary>
    public enum Sensed
    {
        Nothing,

        /// <summary>It heard steps (it knows roughly where, not who).</summary>
        Heard,

        /// <summary>It could see the figure if it looks: in its view, in range and line of sight.</summary>
        Seen,
    }

    /// <summary>One watcher looking at one figure: where both are and what's around them.</summary>
    public struct SenseInput
    {
        public GroundPoint Watcher;

        /// <summary>Which way the watcher faces on the ground (need not be unit length).</summary>
        public float FacingX;

        public float FacingZ;

        /// <summary>Searching or alert watchers look about (a wider view).</summary>
        public bool Wary;

        public Vision Vision;

        public GroundPoint Figure;

        /// <summary>The light where the figure stands.</summary>
        public LightLevel FigureLight;

        public bool LineOfSight;

        /// <summary>The ground under the figure (a footstep surface).</summary>
        public string Surface;

        public Gait Gait;

        /// <summary>How loud the figure's steps are for its size and armour (Batch 12's footstep scale; 1 for most).</summary>
        public float StepScale;

        public WeatherKind Weather;

        /// <summary>The weather doesn't reach this place (the mine, a room).</summary>
        public bool Sheltered;
    }

    /// <summary>
    /// GG-0: what a watcher can sense of a figure, outside a fight. Sight needs line of sight, the figure inside the
    /// watcher's view (a cone, wider when wary) and within sight range (shorter in dim light, rain and fog); in
    /// darkness a watcher without darkvision sees nothing (Player Core: the figure is hidden from it). Hearing carries
    /// by the ground underfoot, the gait and the rain. Anyone very close who isn't sneaking is noticed either way.
    /// Whether the watcher then notices someone sneaking is a Stealth check (see <see cref="StealthChecks"/>).
    /// </summary>
    public static class Senses
    {
        public static Sensed Sense(in SenseInput input, StealthSettingsData settings)
        {
            var distance = GroundPoint.Distance(input.Watcher, input.Figure);
            if (distance <= settings.CloseFeet && input.Gait != Gait.Sneak)
            {
                return Sensed.Seen;
            }

            if (input.LineOfSight && InView(input, settings) && distance <= SightRange(input, settings))
            {
                return Sensed.Seen;
            }

            return distance <= HearingRange(input, settings) ? Sensed.Heard : Sensed.Nothing;
        }

        /// <summary>The figure is inside the watcher's view cone (by angle only).</summary>
        public static bool InView(in SenseInput input, StealthSettingsData settings)
        {
            var dx = input.Figure.X - input.Watcher.X;
            var dz = input.Figure.Z - input.Watcher.Z;
            var facing = Math.Sqrt((input.FacingX * input.FacingX) + (input.FacingZ * input.FacingZ));
            var toward = Math.Sqrt((dx * dx) + (dz * dz));
            if (facing < 1e-4 || toward < 1e-4)
            {
                return true;
            }

            var cos = ((input.FacingX * dx) + (input.FacingZ * dz)) / (facing * toward);
            var angle = Math.Acos(Math.Max(-1, Math.Min(1, cos))) * 180.0 / Math.PI;
            return angle <= (input.Wary ? settings.AlertViewHalfAngle : settings.ViewHalfAngle);
        }

        /// <summary>How far the watcher can see a figure in its light, under this weather (0 when it can't see at all).</summary>
        public static double SightRange(in SenseInput input, StealthSettingsData settings)
        {
            var range = settings.SightFeet;
            switch (Lighting.Perceive(input.Vision, input.FigureLight))
            {
                case Visibility.Hidden:
                    return 0;
                case Visibility.Concealed:
                    range *= settings.DimSightScale;
                    break;
            }

            if (!input.Sheltered)
            {
                if (input.Weather == WeatherKind.Fog)
                {
                    range *= settings.FogSightScale;
                }
                else if (input.Weather == WeatherKind.Rain)
                {
                    range *= settings.RainSightScale;
                }
            }

            return range;
        }

        /// <summary>How far the figure's steps carry (0 when it stands still).</summary>
        public static double HearingRange(in SenseInput input, StealthSettingsData settings)
        {
            if (input.Gait == Gait.Still)
            {
                return 0;
            }

            var range = settings.HearingFeet(input.Surface) * (input.StepScale > 0 ? input.StepScale : 1f);
            if (input.Gait == Gait.Sneak)
            {
                range *= settings.SneakHearingScale;
            }
            else if (input.Gait == Gait.Run)
            {
                range *= settings.RunHearingScale;
            }

            if (!input.Sheltered && input.Weather == WeatherKind.Rain)
            {
                range *= settings.RainHearingScale;
            }

            return range;
        }
    }
}
