using System.Collections.Generic;
using Crpg.Rules.Checks;
using Crpg.Rules.Damage;
using Crpg.Rules.Modifiers;

namespace Crpg.Game.Combat.Reactions
{
    public enum ReactionTriggerKind
    {
        /// <summary>A creature starts a move action (Stride) or leaves a square during one.</summary>
        Move,

        /// <summary>A creature uses a manipulate action (First Aid, drinking a potion, reloading...).</summary>
        Manipulate,

        /// <summary>A creature makes a ranged attack.</summary>
        RangedAttack,

        /// <summary>A creature targets the reactor with an attack, before the roll (Nimble Dodge).</summary>
        Targeted,

        /// <summary>A melee Strike hits the reactor (Reactive Shield).</summary>
        HitByMelee,

        /// <summary>The reactor is about to take physical damage from an attack (Shield Block).</summary>
        PhysicalDamage,

        /// <summary>The reactor reduced an enemy to 0 HP (You're Next).</summary>
        ReducedFoeToZero,

        /// <summary>A creature's Strike damaged the target (Wing Thrash answers when it's the reactor).</summary>
        DamagedBy,

        /// <summary>U-1: a Strike is about to damage the target (any damage type); Damage can be lowered (Stand Behind Me).</summary>
        StrikeDamage,

        /// <summary>A creature is about to drop to 0 HP (Responsive Recovery answers for allies); Target is the one falling.</summary>
        AllyFalling,

        /// <summary>BB-7: the target is about to take damage from a Strike or a spell (any type); Damage can be lowered (Protector's Sacrifice).</summary>
        Damage,

        /// <summary>BB-7: the target critically failed a save against the actor's effect (Schadenfreude).</summary>
        CriticalFailedSave,
    }

    /// <summary>
    /// Something that happened that reactions may answer. Reactions change it (more AC against this attack, less
    /// damage, a disrupted action) and the action that raised it reads the result.
    /// </summary>
    public sealed class ReactionTrigger
    {
        public ReactionTrigger(ReactionTriggerKind kind, Combatant actor, Combatant target = null)
        {
            Kind = kind;
            Actor = actor;
            Target = target;
        }

        public ReactionTriggerKind Kind { get; }

        /// <summary>The creature doing the triggering thing (the mover, the attacker...).</summary>
        public Combatant Actor { get; }

        /// <summary>The creature it's aimed at (the attack's target, the downed foe), if any.</summary>
        public Combatant Target { get; }

        /// <summary>For hits: the attack roll as it stands.</summary>
        public CheckResult Attack { get; set; }

        /// <summary>For physical damage: the damage about to be taken (Shield Block lowers it).</summary>
        public DamageRollResult Damage { get; set; }

        /// <summary>Extra AC modifiers for this one attack (Nimble Dodge, Reactive Shield).</summary>
        public List<Modifier> ArmorClassModifiers { get; } = new List<Modifier>();

        /// <summary>A manipulate action was disrupted: its actions are spent and it does nothing.</summary>
        public bool Disrupted { get; set; }

        /// <summary>The triggering creature can't go on (dropped by a Reactive Strike...).</summary>
        public bool ActorStopped => Actor != null && !Actor.CanFight;
    }

    /// <summary>A reaction a combatant can use when its trigger happens (1 per round, refreshed on its turn).</summary>
    public interface IReaction
    {
        /// <summary>Stable key, e.g. "reaction.shield-block" (also used for the player's on/off toggles).</summary>
        string Id { get; }

        string Name { get; }

        /// <summary>The kinds of trigger it answers.</summary>
        IReadOnlyCollection<ReactionTriggerKind> Kinds { get; }

        /// <summary>Whether this reactor can answer this trigger now (range, requirements). Reactions left are checked separately.</summary>
        bool CanReact(Encounter encounter, Combatant reactor, ReactionTrigger trigger);

        void React(Encounter encounter, Combatant reactor, ReactionTrigger trigger);
    }
}
