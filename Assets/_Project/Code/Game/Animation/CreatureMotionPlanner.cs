using System;
using System.Collections.Generic;
using System.Linq;

namespace Crpg.Game.Animation
{
    /// <summary>BB-4: how a creature without a humanoid rig carries itself (its whole body is moved by code).</summary>
    public enum CreatureGait
    {
        /// <summary>Upright things and anything unknown: a small sway, a step forward to strike.</summary>
        Lurch,

        /// <summary>Animals and vermin on legs: quick breath, a wiggling run, a hop at the throat.</summary>
        Scuttle,

        /// <summary>Things on wings: they hang in the air, bob, and swoop.</summary>
        Flutter,

        /// <summary>Ghosts and spirits: a slow surge, a flicker when hurt, and they fade rather than fall.</summary>
        Drift,

        /// <summary>Constructs: stiff, no breath, a shudder when struck, and they come apart.</summary>
        Rigid,

        /// <summary>Slimes: they pulse, stretch to strike and spread flat when they die.</summary>
        Ooze,
    }

    /// <summary>BB-4: what a creature's body does when it dies (Teen: no wounds, nothing torn).</summary>
    public enum DeathStyle
    {
        /// <summary>Tips over and settles (the combatant's own slump; also what a humanoid without clips does).</summary>
        Slump,

        /// <summary>Folds flat where it stood.</summary>
        Collapse,

        /// <summary>Thins, rises a little and is gone.</summary>
        Fade,

        /// <summary>Drops into a heap of its own parts.</summary>
        FallApart,

        /// <summary>Spreads into a puddle.</summary>
        Melt,
    }

    /// <summary>BB-4: a moment of a creature's motion, for sounds and tests.</summary>
    public enum CreatureMoment
    {
        Attack,
        Cast,
        Hit,
        Death,
    }

    /// <summary>BB-4: the numbers one creature moves by. Meters, seconds and degrees, already scaled to its size.</summary>
    public sealed class CreatureMotionProfile
    {
        public CreatureGait Gait { get; set; }

        public DeathStyle Death { get; set; }

        /// <summary>The Touched hold too still, then move too quickly.</summary>
        public bool Still { get; set; }

        public float IdleBob { get; set; }

        public float IdleSeconds { get; set; } = 3f;

        public float IdleSway { get; set; }

        /// <summary>Squash and stretch while idle (0.05 = five percent), for things with no bones at all.</summary>
        public float IdlePulse { get; set; }

        /// <summary>How high a flier hangs above where its body would stand.</summary>
        public float Hover { get; set; }

        public float MoveBob { get; set; }

        /// <summary>Bobs (steps) for each meter travelled, so the motion matches the ground speed.</summary>
        public float StepsPerMeter { get; set; } = 1f;

        public float MoveWiggle { get; set; }

        public float MoveLean { get; set; }

        public float MovePulse { get; set; }

        public float Lunge { get; set; }

        public float LungeSeconds { get; set; } = 0.35f;

        /// <summary>Up (a hop) or down (a swoop) at the far end of the lunge.</summary>
        public float LungeRise { get; set; }

        public float Flinch { get; set; }

        public float FlinchSeconds { get; set; } = 0.3f;

        /// <summary>How much of itself a ghost loses for a moment when hurt (0 to 1).</summary>
        public float FlinchFade { get; set; }

        public float DeathSeconds { get; set; } = 0.7f;

        /// <summary>Seconds between a still creature's twitches (0 for none).</summary>
        public float TwitchEvery { get; set; }
    }

    /// <summary>
    /// BB-4: picks how a creature moves from its data (traits, size, whether it flies, or the stat block's own "motion"
    /// field), never from a list of creature IDs, so a new creature moves without code.
    /// </summary>
    public static class CreatureMotionPlanner
    {
        public const string IncorporealTrait = "trait.incorporeal";
        public const string SpiritTrait = "trait.spirit";
        public const string GhostTrait = "trait.ghost";
        public const string ConstructTrait = "trait.construct";
        public const string OozeTrait = "trait.ooze";
        public const string TouchedTrait = "trait.touched";
        public const string FlySpeed = "fly";

        /// <summary>Traits of things that go on all fours, many legs or their bellies.</summary>
        public static readonly IReadOnlyCollection<string> BeastTraits = new HashSet<string>
        {
            "trait.animal", "trait.beast", "trait.aberration", "trait.fiend", "trait.vermin", "trait.fungus", "trait.plant",
        };

        /// <summary>The gait for these traits; <paramref name="named"/> (the stat block's "motion") wins when it's a gait's name.</summary>
        public static CreatureGait GaitFor(IEnumerable<string> traits, bool flies, string named = null)
        {
            if (!string.IsNullOrEmpty(named) && Enum.TryParse(named, true, out CreatureGait chosen) && Enum.IsDefined(typeof(CreatureGait), chosen))
            {
                return chosen;
            }

            var set = new HashSet<string>(traits ?? Enumerable.Empty<string>());
            if (set.Contains(IncorporealTrait) || set.Contains(SpiritTrait) || set.Contains(GhostTrait))
            {
                return CreatureGait.Drift;
            }

            if (set.Contains(ConstructTrait))
            {
                return CreatureGait.Rigid;
            }

            if (set.Contains(OozeTrait))
            {
                return CreatureGait.Ooze;
            }

            if (!set.Overlaps(BeastTraits))
            {
                return CreatureGait.Lurch;
            }

            return flies ? CreatureGait.Flutter : CreatureGait.Scuttle;
        }

        /// <summary>How much bigger or smaller the motion is for a creature of this size (medium is 1).</summary>
        public static float SizeScale(string size)
        {
            switch (size)
            {
                case "tiny": return 0.5f;
                case "small": return 0.7f;
                case "large": return 1.4f;
                case "huge": return 1.8f;
                case "gargantuan": return 2.2f;
                default: return 1f;
            }
        }

        public static CreatureMotionProfile For(IEnumerable<string> traits, string size, bool flies, string named = null)
        {
            var list = (traits ?? Enumerable.Empty<string>()).ToList();
            var profile = ForGait(GaitFor(list, flies, named));
            Scale(profile, SizeScale(size));
            if (list.Contains(TouchedTrait))
            {
                // Frost and stillness: it barely breathes, twitches now and then, and strikes faster than it should.
                profile.Still = true;
                profile.IdleBob *= 0.15f;
                profile.IdleSway *= 0.15f;
                profile.IdlePulse *= 0.3f;
                profile.TwitchEvery = 4.5f;
                profile.LungeSeconds *= 0.75f;
            }

            return profile;
        }

        /// <summary>The unscaled numbers for a gait (a medium creature).</summary>
        public static CreatureMotionProfile ForGait(CreatureGait gait)
        {
            switch (gait)
            {
                case CreatureGait.Scuttle:
                    return new CreatureMotionProfile
                    {
                        Gait = gait, Death = DeathStyle.Collapse, IdleBob = 0.015f, IdleSeconds = 1.1f, IdleSway = 1.5f,
                        MoveBob = 0.035f, StepsPerMeter = 2.2f, MoveWiggle = 9f,
                        Lunge = 0.45f, LungeSeconds = 0.3f, LungeRise = 0.12f, Flinch = 16f, FlinchSeconds = 0.25f, DeathSeconds = 0.5f,
                    };
                case CreatureGait.Flutter:
                    return new CreatureMotionProfile
                    {
                        Gait = gait, Death = DeathStyle.Collapse, Hover = 0.5f, IdleBob = 0.09f, IdleSeconds = 0.55f, IdleSway = 3f,
                        MoveBob = 0.06f, StepsPerMeter = 1.2f, MoveLean = 14f,
                        Lunge = 0.6f, LungeSeconds = 0.34f, LungeRise = -0.25f, Flinch = 22f, FlinchSeconds = 0.3f, DeathSeconds = 0.6f,
                    };
                case CreatureGait.Drift:
                    return new CreatureMotionProfile
                    {
                        Gait = gait, Death = DeathStyle.Fade, IdleBob = 0.04f, IdleSeconds = 3.4f, IdleSway = 1f,
                        MoveLean = 8f, Lunge = 0.5f, LungeSeconds = 0.5f, LungeRise = 0.1f,
                        Flinch = 6f, FlinchSeconds = 0.4f, FlinchFade = 0.6f, DeathSeconds = 1.2f,
                    };
                case CreatureGait.Rigid:
                    return new CreatureMotionProfile
                    {
                        Gait = gait, Death = DeathStyle.FallApart, MoveBob = 0.02f, StepsPerMeter = 1f, MoveLean = 3f,
                        Lunge = 0.35f, LungeSeconds = 0.4f, Flinch = 4f, FlinchSeconds = 0.3f, DeathSeconds = 0.8f,
                    };
                case CreatureGait.Ooze:
                    return new CreatureMotionProfile
                    {
                        Gait = gait, Death = DeathStyle.Melt, IdlePulse = 0.06f, IdleSeconds = 2f,
                        MovePulse = 0.15f, StepsPerMeter = 0.8f, Lunge = 0.4f, LungeSeconds = 0.45f,
                        Flinch = 0f, FlinchSeconds = 0.35f, DeathSeconds = 1f,
                    };
                default:
                    return new CreatureMotionProfile
                    {
                        Gait = CreatureGait.Lurch, Death = DeathStyle.Slump, IdleBob = 0.012f, IdleSeconds = 3.2f, IdleSway = 0.8f,
                        MoveBob = 0.03f, StepsPerMeter = 0.7f, MoveWiggle = 2f, MoveLean = 4f,
                        Lunge = 0.3f, LungeSeconds = 0.36f, Flinch = 10f, FlinchSeconds = 0.3f, DeathSeconds = 0.45f,
                    };
            }
        }

        private static void Scale(CreatureMotionProfile profile, float scale)
        {
            profile.IdleBob *= scale;
            profile.Hover *= scale;
            profile.MoveBob *= scale;
            profile.Lunge *= scale;
            profile.LungeRise *= scale;
            // Short legs take more steps to cover a meter.
            profile.StepsPerMeter /= scale;
        }
    }

    /// <summary>
    /// BB-4: where a body is, relative to standing still. Offsets are meters in the creature's own space (forward is
    /// the way it faces), angles are degrees, scales multiply its size, and <see cref="Alpha"/> is how solid it looks.
    /// </summary>
    public struct MotionPose
    {
        public float Forward;
        public float Up;
        public float Side;
        public float Pitch;
        public float Yaw;
        public float Roll;
        public float ScaleY;
        public float ScaleXZ;
        public float Alpha;

        public static MotionPose Rest => new MotionPose { ScaleY = 1f, ScaleXZ = 1f, Alpha = 1f };

        /// <summary>Two motions at once: offsets and angles add, scales and solidity multiply.</summary>
        public MotionPose Plus(MotionPose other) => new MotionPose
        {
            Forward = Forward + other.Forward,
            Up = Up + other.Up,
            Side = Side + other.Side,
            Pitch = Pitch + other.Pitch,
            Yaw = Yaw + other.Yaw,
            Roll = Roll + other.Roll,
            ScaleY = ScaleY * other.ScaleY,
            ScaleXZ = ScaleXZ * other.ScaleXZ,
            Alpha = Alpha * other.Alpha,
        };

        /// <summary>This motion at part strength (0 is standing still, 1 is all of it).</summary>
        public MotionPose Times(float weight) => new MotionPose
        {
            Forward = Forward * weight,
            Up = Up * weight,
            Side = Side * weight,
            Pitch = Pitch * weight,
            Yaw = Yaw * weight,
            Roll = Roll * weight,
            ScaleY = 1f + ((ScaleY - 1f) * weight),
            ScaleXZ = 1f + ((ScaleXZ - 1f) * weight),
            Alpha = 1f + ((Alpha - 1f) * weight),
        };
    }

    /// <summary>BB-4: the curves behind code-driven creatures. Pure maths: no clock and no engine, so tests can check it.</summary>
    public static class CreatureMotionMath
    {
        private const float Tau = 6.2831853f;

        /// <summary>0 at both ends and 1 in the middle, quick out and slower back: a strike and its recovery.</summary>
        public static float OutAndBack(float t)
        {
            t = Clamp01(t);
            const float peak = 0.35f;
            if (t < peak)
            {
                var a = t / peak;
                return 1f - ((1f - a) * (1f - a));
            }

            var b = (t - peak) / (1f - peak);
            return 0.5f + (0.5f * (float)Math.Cos(b * Math.PI));
        }

        /// <summary>Smooth 0 to 1.</summary>
        public static float Ease(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - (2f * t));
        }

        /// <summary>Breathing, hovering or pulsing in place. <paramref name="phase"/> keeps a pack from moving as one.</summary>
        public static MotionPose Idle(CreatureMotionProfile profile, float time, float phase)
        {
            var pose = MotionPose.Rest;
            var t = ((time / Math.Max(0.05f, profile.IdleSeconds)) * Tau) + phase;
            pose.Up = profile.Hover + ((float)Math.Sin(t) * profile.IdleBob);
            pose.Roll = (float)Math.Sin(t * 0.5f) * profile.IdleSway;
            pose.Pitch = (float)Math.Cos(t * 0.7f) * profile.IdleSway * 0.6f;
            if (profile.IdlePulse > 0f)
            {
                var pulse = (float)Math.Sin(t) * profile.IdlePulse;
                pose.ScaleY = 1f + pulse;
                pose.ScaleXZ = 1f - (pulse * 0.5f);
            }

            if (profile.TwitchEvery > 0f)
            {
                pose.Yaw += Twitch(time + (phase * profile.TwitchEvery / Tau), profile.TwitchEvery) * 7f;
            }

            return pose;
        }

        /// <summary>A short jerk once every <paramref name="every"/> seconds: -1 to 1, zero the rest of the time.</summary>
        public static float Twitch(float time, float every)
        {
            const float length = 0.14f;
            if (every <= length)
            {
                return 0f;
            }

            var into = time % every;
            if (into < 0f)
            {
                into += every;
            }

            return into >= length ? 0f : (float)Math.Sin((into / length) * Tau);
        }

        /// <summary>
        /// Travelling: <paramref name="distance"/> is how far it has gone (meters), so the steps match the ground;
        /// <paramref name="weight"/> is 0 standing to 1 at full speed.
        /// </summary>
        public static MotionPose Move(CreatureMotionProfile profile, float distance, float weight)
        {
            var step = distance * profile.StepsPerMeter * Tau;
            var pose = MotionPose.Rest;
            pose.Up = Math.Abs((float)Math.Sin(step)) * profile.MoveBob;
            pose.Yaw = (float)Math.Sin(step) * profile.MoveWiggle;
            pose.Pitch = profile.MoveLean;
            if (profile.MovePulse > 0f)
            {
                var pulse = (float)Math.Sin(step) * profile.MovePulse;
                pose.ScaleY = 1f - pulse;
                pose.ScaleXZ = 1f + (pulse * 0.5f);
            }

            return pose.Times(Clamp01(weight));
        }

        /// <summary>A strike: out toward the target and back. <paramref name="t"/> runs 0 to 1 over the lunge.</summary>
        public static MotionPose Lunge(CreatureMotionProfile profile, float t)
        {
            var reach = OutAndBack(t);
            var pose = MotionPose.Rest;
            pose.Forward = profile.Lunge * reach;
            pose.Up = profile.LungeRise * (float)Math.Sin(Clamp01(t) * Math.PI);
            switch (profile.Gait)
            {
                case CreatureGait.Ooze:
                    pose.ScaleY = 1f - (0.25f * reach);
                    pose.ScaleXZ = 1f + (0.2f * reach);
                    break;
                case CreatureGait.Rigid:
                    pose.Pitch = 6f * reach;
                    break;
                default:
                    pose.Pitch = 14f * reach;
                    break;
            }

            return pose;
        }

        /// <summary>Casting or calling on a power: it rears up and settles.</summary>
        public static MotionPose Cast(CreatureMotionProfile profile, float t)
        {
            var lift = (float)Math.Sin(Clamp01(t) * Math.PI);
            var pose = MotionPose.Rest;
            pose.Pitch = -12f * lift;
            pose.Up = Math.Abs(profile.Lunge) * 0.25f * lift;
            pose.ScaleY = 1f + (0.06f * lift);
            return pose;
        }

        /// <summary>Hurt: thrown back for a moment. <paramref name="t"/> runs 0 to 1 over the flinch.</summary>
        public static MotionPose Flinch(CreatureMotionProfile profile, float t)
        {
            t = Clamp01(t);
            var jolt = (1f - t) * (1f - t) * (float)Math.Sin(Math.Min(1f, t * 4f) * Math.PI * 0.5f);
            var pose = MotionPose.Rest;
            pose.Pitch = -profile.Flinch * jolt;
            pose.Alpha = 1f - (profile.FlinchFade * jolt);
            switch (profile.Gait)
            {
                case CreatureGait.Ooze:
                    pose.ScaleY = 1f - (0.22f * jolt);
                    pose.ScaleXZ = 1f + (0.14f * jolt);
                    break;
                case CreatureGait.Rigid:
                    // Struck metal and stone ring rather than recoil: a fast, dying shudder.
                    pose.Yaw = (float)Math.Sin(t * Tau * 5f) * 5f * (1f - t);
                    break;
                default:
                    pose.ScaleY = 1f - (0.08f * jolt);
                    break;
            }

            return pose;
        }

        /// <summary>
        /// Dying: <paramref name="t"/> runs 0 to 1 and stays at 1. <see cref="DeathStyle.Slump"/> is left to the
        /// combatant's own tip-over, so it's the resting pose here.
        /// </summary>
        public static MotionPose Death(CreatureMotionProfile profile, float t)
        {
            var e = Ease(t);
            var pose = MotionPose.Rest;
            switch (profile.Death)
            {
                case DeathStyle.Collapse:
                    pose.ScaleY = 1f - (0.65f * e);
                    pose.ScaleXZ = 1f + (0.15f * e);
                    pose.Roll = 22f * e;
                    pose.Pitch = 8f * e;
                    break;
                case DeathStyle.Fade:
                    pose.Alpha = 1f - e;
                    pose.Up = 0.35f * e;
                    pose.ScaleXZ = 1f - (0.4f * e);
                    pose.ScaleY = 1f + (0.15f * e);
                    break;
                case DeathStyle.FallApart:
                    pose.ScaleY = 1f - (0.86f * e);
                    pose.ScaleXZ = 1f + (0.1f * e);
                    pose.Roll = 5f * e;
                    break;
                case DeathStyle.Melt:
                    pose.ScaleY = 1f - (0.85f * e);
                    pose.ScaleXZ = 1f + (0.5f * e);
                    break;
            }

            return pose;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
