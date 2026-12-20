using Crpg.Game.Animation;
using UnityEngine;

namespace Crpg.Unity.Art
{
    /// <summary>
    /// Z-6: the names in the shared humanoid Animator Controller (Art/Generated/Characters/Humanoid.controller), in one
    /// place so the editor script that builds it and the scripts that drive it can't drift apart.
    /// </summary>
    public static class HumanoidAnimatorParameters
    {
        /// <summary>Ground speed in meters a second (kept from the first idle-walk controllers).</summary>
        public const string Speed = "Speed";

        /// <summary>The locomotion blend: 0 idle, 1 walk, 2 run.</summary>
        public const string Gait = "Gait";

        /// <summary>Playback speed of the locomotion clips only, so the feet keep pace and other clips play as made.</summary>
        public const string MoveRate = "MoveRate";

        public const string Combat = "Combat";
        public const string Talk = "Talk";
        public const string Dead = "Dead";
        public const string DeathVariant = "DeathVariant";
        public const string Kneel = "Kneel";
        public const string Pray = "Pray";

        /// <summary>FF-A: a party member walking while the party sneaks (GG-1) plays the crouched sneak walk.</summary>
        public const string Sneak = "Sneak";

        public const string AttackSlash = "AttackSlash";
        public const string AttackStab = "AttackStab";
        public const string AttackGreat = "AttackGreat";
        public const string Bow = "Bow";
        public const string Throw = "Throw";
        public const string Cast = "Cast";
        public const string HitA = "HitA";
        public const string HitB = "HitB";
        public const string Block = "Block";
        public const string Dodge = "Dodge";

        /// <summary>QB-10: knocked back by a critical hit.</summary>
        public const string Stagger = "Stagger";

        /// <summary>Every trigger, in the order of <see cref="AnimationCue"/> (after None).</summary>
        public static readonly string[] Triggers = { AttackSlash, AttackStab, AttackGreat, Bow, Throw, Cast, HitA, HitB, Block, Dodge, Stagger };

        // State names (the builder makes them; tests and the driver look them up).
        public const string LocomotionState = "Locomotion";
        public const string CombatIdleState = "Combat_Idle";
        public const string TalkState = "Talk";
        public const string StandUpState = "Stand_Up";
        public const string KneelDownState = "Kneel_Down";
        public const string KneelIdleState = "Kneel_Idle";
        public const string PrayState = "Pray_Kneeling";
        public const string SneakState = "Sneak_Walk";

        /// <summary>
        /// FF-A: the life clips (sit, sleep, lean, work, carry ...) are states named "Life_…", one per clip, entered by
        /// cross-fading from code (<see cref="LifeClipPlayer"/>); data names them (settings.world-life.json, animation.clips).
        /// </summary>
        public const string LifeStatePrefix = "Life_";

        /// <summary>The death states, by <see cref="DeathVariant"/>.</summary>
        public static readonly string[] DeathStates = { "Death_Dying", "Death_FallBack" };

        public static readonly int SpeedHash = Animator.StringToHash(Speed);
        public static readonly int GaitHash = Animator.StringToHash(Gait);
        public static readonly int MoveRateHash = Animator.StringToHash(MoveRate);
        public static readonly int CombatHash = Animator.StringToHash(Combat);
        public static readonly int TalkHash = Animator.StringToHash(Talk);
        public static readonly int DeadHash = Animator.StringToHash(Dead);
        public static readonly int DeathVariantHash = Animator.StringToHash(DeathVariant);
        public static readonly int KneelHash = Animator.StringToHash(Kneel);
        public static readonly int PrayHash = Animator.StringToHash(Pray);
        public static readonly int SneakHash = Animator.StringToHash(Sneak);

        /// <summary>The trigger for a cue, or null for <see cref="AnimationCue.None"/>.</summary>
        public static string TriggerFor(AnimationCue cue)
        {
            switch (cue)
            {
                case AnimationCue.AttackSlash: return AttackSlash;
                case AnimationCue.AttackStab: return AttackStab;
                case AnimationCue.AttackGreat: return AttackGreat;
                case AnimationCue.Bow: return Bow;
                case AnimationCue.Throw: return Throw;
                case AnimationCue.Cast: return Cast;
                case AnimationCue.HitA: return HitA;
                case AnimationCue.HitB: return HitB;
                case AnimationCue.Block: return Block;
                case AnimationCue.Dodge: return Dodge;
                case AnimationCue.Stagger: return Stagger;
                default: return null;
            }
        }

        /// <summary>True when the animator's controller has a parameter of this name (a missing one would log a warning on every set).</summary>
        public static bool Has(Animator animator, string parameter)
        {
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                return false;
            }

            foreach (var p in animator.parameters)
            {
                if (p.name == parameter)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
