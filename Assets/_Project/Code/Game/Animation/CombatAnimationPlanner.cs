using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Rules.Conditions;

namespace Crpg.Game.Animation
{
    /// <summary>Z-6: a one-off movement a figure plays (the animator has one trigger for each).</summary>
    public enum AnimationCue
    {
        None,
        AttackSlash,
        AttackStab,
        AttackGreat,
        Bow,
        Throw,
        Cast,
        HitA,
        HitB,
        Block,
        Dodge,

        /// <summary>QB-10: knocked back by a critical hit (or a critically failed save that hurt), then recovering.</summary>
        Stagger,
    }

    /// <summary>Z-6: poses a story scene can ask for.</summary>
    public enum StoryPose
    {
        Standing,
        Kneeling,
        Praying,
    }

    /// <summary>
    /// Z-6: turns what happened in a fight into what a figure should play. It reads only data the rules already carry
    /// (a weapon's hands, range, group, traits and damage type), never item IDs, so new weapons animate without code.
    /// </summary>
    public static class CombatAnimationPlanner
    {
        public const string ThrownTraitPrefix = "trait.thrown";
        public const string BombTrait = "trait.bomb";
        public const string PiercingDamage = "piercing";

        /// <summary>Ranged weapon groups that leave the hand rather than a string.</summary>
        public static readonly IReadOnlyCollection<string> ThrownGroups = new HashSet<string> { "dart", "sling", "bomb" };

        /// <summary>How many death clips the controller has to pick from.</summary>
        public const int DeathVariants = 2;

        /// <summary>
        /// Seconds between an attacker starting to swing and the target reacting (flinching, ducking, falling), so the
        /// reaction meets the blow instead of coming before it.
        /// </summary>
        public const float ReactionDelaySeconds = 0.35f;

        /// <summary>The swing, thrust, shot or throw for a Strike with this weapon.</summary>
        public static AnimationCue ForAttack(CombatWeapon weapon)
        {
            if (weapon == null)
            {
                return AnimationCue.AttackSlash;
            }

            // A stat-block Strike keeps its traits on the Strike; an item's are on its profile.
            var traits = (weapon.Profile?.Traits ?? Array.Empty<string>()).Concat(weapon.Strike?.Traits ?? Enumerable.Empty<string>()).ToList();
            var group = weapon.Profile?.Group;
            if (weapon.IsRanged)
            {
                var thrown = traits.Any(t => t.StartsWith(ThrownTraitPrefix, StringComparison.Ordinal) || t == BombTrait) || (group != null && ThrownGroups.Contains(group));
                return thrown ? AnimationCue.Throw : AnimationCue.Bow;
            }

            if (weapon.Hands >= 2)
            {
                return AnimationCue.AttackGreat;
            }

            return weapon.Profile?.DamageType == PiercingDamage ? AnimationCue.AttackStab : AnimationCue.AttackSlash;
        }

        /// <summary>Hit reactions alternate between the two clips so a creature hit twice doesn't repeat itself.</summary>
        public static AnimationCue ForHit(int hitsSoFar) => hitsSoFar % 2 == 0 ? AnimationCue.HitA : AnimationCue.HitB;

        /// <summary>
        /// What <paramref name="self"/> plays for one visual beat of the fight: the attacker swings or casts; the target
        /// flinches when hurt (QB-10: staggers on a critical hit), and ducks (or lifts a raised shield) when missed. Nothing for a creature that's down.
        /// </summary>
        public static AnimationCue CueFor(CombatFx fx, Combatant self, int hitsSoFar)
        {
            if (fx == null || self == null || IsDown(self))
            {
                return AnimationCue.None;
            }

            if (fx.Source == self)
            {
                switch (fx.Kind)
                {
                    case CombatFxKind.Strike:
                        return fx.Weapon != null ? ForAttack(fx.Weapon) : fx.Ranged ? AnimationCue.Bow : AnimationCue.AttackSlash;
                    case CombatFxKind.SpellCast:
                        return AnimationCue.Cast;
                    default:
                        return AnimationCue.None;
                }
            }

            if (fx.Target != self)
            {
                return AnimationCue.None;
            }

            switch (fx.Kind)
            {
                case CombatFxKind.ShieldBlock:
                    return AnimationCue.Block;
                case CombatFxKind.Strike:
                    if (fx.IsHit)
                    {
                        return fx.Amount > 0 ? (fx.IsHeavy ? AnimationCue.Stagger : ForHit(hitsSoFar)) : AnimationCue.None;
                    }

                    return self.ShieldRaised ? AnimationCue.Block : AnimationCue.Dodge;
                case CombatFxKind.SpellHit:
                    return fx.Amount > 0 && !fx.Healing ? (fx.IsHeavy ? AnimationCue.Stagger : ForHit(hitsSoFar)) : AnimationCue.None;
                default:
                    return AnimationCue.None;
            }
        }

        /// <summary>True when the cue is the target's answer to someone else's move (so it waits for the blow).</summary>
        public static bool IsReaction(AnimationCue cue) =>
            cue == AnimationCue.HitA || cue == AnimationCue.HitB || cue == AnimationCue.Stagger || cue == AnimationCue.Dodge || cue == AnimationCue.Block;

        /// <summary>QB-10: a cue that means the body was hurt (it leans away from the blow).</summary>
        public static bool IsHurt(AnimationCue cue) => cue == AnimationCue.HitA || cue == AnimationCue.HitB || cue == AnimationCue.Stagger;

        /// <summary>On the ground: dead, or dying and unconscious. A stunned creature still stands.</summary>
        public static bool IsDown(Combatant combatant)
        {
            var creature = combatant?.Creature;
            return creature != null && (creature.IsDead || creature.Conditions.IsAffectedBy(ConditionCatalog.Unconscious));
        }

        /// <summary>
        /// Which death clip a creature uses: always the same one for the same creature (its ID decides), so a body
        /// doesn't change how it fell after a reload. Not string.GetHashCode, which differs between runs.
        /// </summary>
        public static int DeathVariant(string combatantId, int variants = DeathVariants)
        {
            if (variants <= 1 || string.IsNullOrEmpty(combatantId))
            {
                return 0;
            }

            unchecked
            {
                var hash = 2166136261u; // FNV-1a
                foreach (var c in combatantId)
                {
                    hash = (hash ^ c) * 16777619u;
                }

                return (int)(hash % (uint)variants);
            }
        }

        /// <summary>The animator's two story switches for a pose: praying is done on the knees.</summary>
        public static (bool kneel, bool pray) ForPose(StoryPose pose) => (pose != StoryPose.Standing, pose == StoryPose.Praying);
    }
}
