using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Combat.Actions;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Damage;
using Crpg.Rules.Modifiers;

namespace Crpg.Game.Combat.Reactions
{
    /// <summary>The reactions a combatant has, from its class features and feats.</summary>
    public static class CombatReactions
    {
        public static readonly ReactiveStrikeReaction ReactiveStrike = new ReactiveStrikeReaction();
        public static readonly ShieldBlockReaction ShieldBlock = new ShieldBlockReaction();
        public static readonly NimbleDodgeReaction NimbleDodge = new NimbleDodgeReaction();
        public static readonly ReactiveShieldReaction ReactiveShield = new ReactiveShieldReaction();
        public static readonly YoureNextReaction YoureNext = new YoureNextReaction();
        public static readonly StandBehindMeReaction StandBehindMe = new StandBehindMeReaction();
        public static readonly GotYouReaction GotYou = new GotYouReaction();

        private static readonly IReaction[] All = { ReactiveStrike, ShieldBlock, NimbleDodge, ReactiveShield, YoureNext, StandBehindMe, GotYou };

        public static IEnumerable<IReaction> For(Combatant combatant)
        {
            return For(combatant.Feats, combatant.Features).Concat(combatant.DataReactions).Concat(CreatureReactions.For(combatant)).Concat(SpellReactions.For(combatant));
        }

        /// <summary>The reactions granted by these feats and class features (also used outside a fight, for the toggles).</summary>
        public static IEnumerable<IReaction> For(IEnumerable<string> feats, IEnumerable<string> features)
        {
            var has = new HashSet<string>(feats.Concat(features));
            return All.Where(r => has.Contains(SourceOf(r)));
        }

        private static string SourceOf(IReaction reaction)
        {
            switch (reaction)
            {
                case ReactiveStrikeReaction _:
                    return ReactiveStrikeReaction.FeatureId;
                case ShieldBlockReaction _:
                    return ShieldBlockReaction.FeatId;
                case NimbleDodgeReaction _:
                    return NimbleDodgeReaction.FeatId;
                case ReactiveShieldReaction _:
                    return ReactiveShieldReaction.FeatId;
                case YoureNextReaction _:
                    return YoureNextReaction.FeatId;
                case StandBehindMeReaction _:
                    return DevotedMoves.StandBehindMeFeatId;
                case GotYouReaction _:
                    return DevotedMoves.GotYouFeatId;
                default:
                    return null;
            }
        }
    }

    /// <summary>
    /// Reactive Strike (fighter, Player Core): a creature within reach uses a manipulate or move action, makes a ranged
    /// attack, or leaves a square while moving. Make a melee Strike that ignores and doesn't add to the multiple attack
    /// penalty; a critical hit disrupts a manipulate action.
    /// </summary>
    public sealed class ReactiveStrikeReaction : IReaction
    {
        public const string FeatureId = "feature.fighter.reactive-strike";

        private static readonly ReactionTriggerKind[] TriggerKinds = { ReactionTriggerKind.Move, ReactionTriggerKind.Manipulate, ReactionTriggerKind.RangedAttack };

        public string Id => "reaction.reactive-strike";

        public string Name => "Reactive Strike";

        public IReadOnlyCollection<ReactionTriggerKind> Kinds => TriggerKinds;

        public bool CanReact(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            var weapon = reactor.MeleeWeapon;
            return weapon != null && reactor.IsFoeOf(trigger.Actor) && !trigger.Actor.IsRemoved && CombatGeometry.InReach(reactor, trigger.Actor, weapon);
        }

        public void React(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            encounter.Log.Float(reactor, Name);
            var outcome = new ReactiveStrikeAttack(reactor.MeleeWeapon).Execute(encounter, reactor, ActionTarget.For(trigger.Actor));
            if (trigger.Kind == ReactionTriggerKind.Manipulate && outcome.Strike?.Degree == DegreeOfSuccess.CriticalSuccess)
            {
                trigger.Disrupted = true;
                encounter.Log.Add($"{trigger.Actor.Name}'s action is disrupted!");
                encounter.Log.Float(trigger.Actor, "Disrupted!");
            }
        }
    }

    /// <summary>The Strike made by Reactive Strike: outside the turn, so the multiple attack penalty doesn't touch it.</summary>
    public sealed class ReactiveStrikeAttack : StrikeAction
    {
        public ReactiveStrikeAttack(CombatWeapon weapon)
            : base(weapon)
        {
        }

        public override string Id => "action.reactive-strike:" + Weapon.Id;

        public override string Name => "Reactive Strike";

        protected override bool UsesMultipleAttackPenalty => false;
    }

    /// <summary>
    /// Shield Block (Player Core): with the shield raised, when an attack would deal physical damage, the shield stops up
    /// to its Hardness; you and the shield each take the rest, which can break or destroy it.
    /// </summary>
    public sealed class ShieldBlockReaction : IReaction
    {
        public const string FeatId = "feat.shield-block";

        private static readonly ReactionTriggerKind[] TriggerKinds = { ReactionTriggerKind.PhysicalDamage };

        public string Id => "reaction.shield-block";

        public string Name => "Shield Block";

        public IReadOnlyCollection<ReactionTriggerKind> Kinds => TriggerKinds;

        public static bool IsPhysical(string type) => type == DamageTypes.Bludgeoning || type == DamageTypes.Piercing || type == DamageTypes.Slashing;

        public bool CanReact(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            return reactor == trigger.Target && reactor.ShieldRaised && reactor.Shield != null && !reactor.Shield.IsBroken
                && trigger.Damage != null && trigger.Damage.Amounts.Any(a => IsPhysical(a.Type) && a.Amount > 0);
        }

        public void React(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            var shield = reactor.Shield;
            var physical = trigger.Damage.Amounts.Where(a => IsPhysical(a.Type)).Sum(a => a.Amount);
            var blocked = System.Math.Min(shield.Hardness, physical);
            var rest = physical - blocked;
            shield.TakeDamage(rest);

            var toRemove = blocked;
            var amounts = new List<DamageAmount>();
            foreach (var amount in trigger.Damage.Amounts)
            {
                var cut = IsPhysical(amount.Type) ? System.Math.Min(toRemove, amount.Amount) : 0;
                toRemove -= cut;
                amounts.Add(new DamageAmount(amount.Type, amount.BeforeCritical, amount.Amount - cut));
            }

            trigger.Damage = new DamageRollResult(amounts, trigger.Damage.Rolls, trigger.Damage.Modifiers, trigger.Damage.Critical);
            var state = shield.IsDestroyed ? " The shield is destroyed!" : shield.IsBroken ? " The shield breaks!" : string.Empty;
            if (shield.IsDestroyed)
            {
                reactor.ShieldRaised = false;
            }

            encounter.Log.Add($"{reactor.Name} blocks with the {shield.Name}: {blocked} damage stopped.{state}", $"Hardness {shield.Hardness}; the shield takes {rest} ({shield.HitPoints}/{shield.MaxHitPoints} HP, broken at {shield.BreakThreshold}).");
            encounter.Log.Float(reactor, shield.IsBroken ? "Shield broken!" : $"Blocked {blocked}");
            encounter.Log.Fx(new CombatFx(CombatFxKind.ShieldBlock, trigger.Actor, reactor) { Amount = blocked });
        }
    }

    /// <summary>Nimble Dodge (rogue, Player Core): targeted by an attack while not encumbered: +2 circumstance AC against it.</summary>
    public sealed class NimbleDodgeReaction : IReaction
    {
        public const string FeatId = "feat.nimble-dodge";
        public const int Bonus = 2;

        private static readonly ReactionTriggerKind[] TriggerKinds = { ReactionTriggerKind.Targeted };

        public string Id => "reaction.nimble-dodge";

        public string Name => "Nimble Dodge";

        public IReadOnlyCollection<ReactionTriggerKind> Kinds => TriggerKinds;

        public bool CanReact(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            return reactor == trigger.Target && !reactor.Creature.Conditions.Has(ConditionCatalog.Encumbered);
        }

        public void React(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            trigger.ArmorClassModifiers.Add(new Modifier(Name, Bonus, ModifierType.Circumstance));
            encounter.Log.Float(reactor, Name);
        }
    }

    /// <summary>
    /// Reactive Shield (fighter, Player Core): hit by a melee Strike while wielding a shield: Raise a Shield, and its
    /// bonus counts against that attack. Used only when it would turn the hit into a miss (or a critical into a hit).
    /// </summary>
    public sealed class ReactiveShieldReaction : IReaction
    {
        public const string FeatId = "feat.reactive-shield";

        private static readonly ReactionTriggerKind[] TriggerKinds = { ReactionTriggerKind.HitByMelee };

        public string Id => "reaction.reactive-shield";

        public string Name => "Reactive Shield";

        public IReadOnlyCollection<ReactionTriggerKind> Kinds => TriggerKinds;

        public bool CanReact(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            if (reactor != trigger.Target || reactor.ShieldRaised || reactor.ShieldBonus <= 0 || trigger.Attack == null)
            {
                return false;
            }

            var raised = Check.Resolve(trigger.Attack.NaturalRoll, trigger.Attack.Modifiers, trigger.Attack.Dc + reactor.ShieldBonus);
            return raised.Degree < trigger.Attack.Degree;
        }

        public void React(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            reactor.ShieldRaised = true;
            encounter.Log.Add($"{reactor.Name} snaps the shield up (Reactive Shield).");
            encounter.Log.Float(reactor, Name);
        }
    }

    /// <summary>
    /// You're Next (rogue, Player Core): after reducing an enemy to 0 HP, Demoralize another creature (Demoralize's own
    /// 30 feet) with a +2 circumstance bonus. Picks the nearest enemy that can still be Demoralized. (With legendary
    /// Intimidation it becomes a free action; that's level 15+ and not modeled yet.)
    /// </summary>
    public sealed class YoureNextReaction : IReaction
    {
        public const string FeatId = "feat.youre-next";

        private static readonly ReactionTriggerKind[] TriggerKinds = { ReactionTriggerKind.ReducedFoeToZero };

        public string Id => "reaction.youre-next";

        public string Name => "You're Next";

        public IReadOnlyCollection<ReactionTriggerKind> Kinds => TriggerKinds;

        public bool CanReact(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            return reactor == trigger.Actor && Target(encounter, reactor) != null;
        }

        public void React(Encounter encounter, Combatant reactor, ReactionTrigger trigger)
        {
            var bonus = new[] { new Modifier(Name, 2, ModifierType.Circumstance) };
            DemoralizeAction.Attempt(encounter, reactor, Target(encounter, reactor), bonus, Name);
        }

        private static Combatant Target(Encounter encounter, Combatant reactor)
        {
            return encounter.FoesOf(reactor)
                .Where(f => f.CanFight && DemoralizeAction.WhyNot(reactor, f, DemoralizeAction.RangeFeet) == null)
                .OrderBy(f => CombatGeometry.Distance(reactor, f))
                .FirstOrDefault();
        }
    }
}
