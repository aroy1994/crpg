using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Creatures;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Combat.Actions
{
    /// <summary>
    /// Throwing an alchemical bomb: a ranged Strike with a martial thrown weapon (20-foot increment, 30 with Strong Arm)
    /// and the bomb's item bonus. Like a potion it costs 2 actions in combat: Interact to draw it, then the Strike.
    /// Splash (Player Core): no Strength to damage; the target takes the splash on a failure, success or critical
    /// success (added to the hit's damage, not doubled), other creatures within 5 feet on a success or critical success.
    /// A hit also brings persistent damage (doubled on a critical) and the bomb's effect.
    /// </summary>
    public class BombStrikeAction : StrikeAction
    {
        public const string StrongArmFeatId = "feat.strong-arm";
        public const int StrongArmExtraFeet = 10;
        public const float SplashRadiusFeet = 5f;
        public const string BleedDamageType = DamageTypes.Bleed;

        public BombStrikeAction(ConsumableData item, Combatant thrower)
            : base(WeaponFor(item, thrower))
        {
            Item = item;
        }

        public ConsumableData Item { get; }

        private BombData Bomb => Item.Bomb;

        public override string Id => "action.bomb:" + Item.Id;

        public override string Name => $"Throw {Item.Name}";

        /// <summary>Draw (Interact) and Strike.</summary>
        protected override int AttackActions => 2;

        public static CombatWeapon WeaponFor(ConsumableData item, Combatant thrower)
        {
            var bomb = item.Bomb;
            var dice = bomb.Damage != null ? DiceExpression.Parse(bomb.Damage) : new DiceExpression(0, 0);
            // Alchemical bombs are martial weapons; alchemists are trained in them by their own proficiency (Player Core 2).
            var key = thrower?.Creature is Character c && c.Proficiencies[ProficiencyKeys.AlchemicalBombs] > c.Proficiencies[ProficiencyKeys.MartialWeapons]
                ? ProficiencyKeys.AlchemicalBombs : ProficiencyKeys.MartialWeapons;
            var profile = new WeaponProfile(item.Name, key, isRanged: true, itemBonus: bomb.AttackBonus, damageDice: dice, damageType: bomb.DamageType ?? DamageTypes.Bludgeoning)
                .WithIdentity(item.Id, item.Traits);
            var range = bomb.RangeIncrementFeet + (thrower != null && thrower.Feats.Contains(StrongArmFeatId) ? StrongArmExtraFeet : 0);
            return new CombatWeapon(item.Id, profile, range);
        }

        /// <summary>The Strike's own checks, for variants that replace the item check (a versatile vial).</summary>
        protected string BaseWhyNot(Encounter encounter, Combatant actor, ActionTarget target) => base.WhyNot(encounter, actor, target);

        public override string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            return actor.Pack.Count(Item.Id) <= 0 ? $"No {Item.Name} left." : base.WhyNot(encounter, actor, target);
        }

        protected override void OnUse(Combatant actor)
        {
            actor.Pack.Use(Item.Id);
        }

        protected override DamageRollResult AdjustDamage(DamageRollResult damage, Combatant actor, Combatant foe)
        {
            if (!Harms(foe))
            {
                return new DamageRollResult(damage.Amounts.Select(a => new DamageAmount(a.Type, 0, 0)).ToList(), damage.Rolls, damage.Modifiers, damage.Critical);
            }

            var amounts = damage.Amounts.Select(a => Bomb.Damage == null ? new DamageAmount(a.Type, 0, 0) : a).ToList();
            if (Bomb.Splash > 0)
            {
                amounts.Add(new DamageAmount(Bomb.DamageType, Bomb.Splash, Bomb.Splash));
            }

            return new DamageRollResult(amounts, damage.Rolls, damage.Modifiers, damage.Critical);
        }

        protected override void AfterStrike(Encounter encounter, Combatant actor, Combatant foe, StrikeResult result)
        {
            if (result.Degree == DegreeOfSuccess.Failure)
            {
                Splash(encounter, foe);
                return;
            }

            if (!result.Degree.IsSuccess())
            {
                return;
            }

            foreach (var other in encounter.Combatants.Where(c => c != foe && !c.IsRemoved && CombatGeometry.InReach(foe, c, SplashRadiusFeet)).ToList())
            {
                Splash(encounter, other);
            }

            if (foe.IsRemoved || foe.Creature.IsDead)
            {
                return;
            }

            var critical = result.Degree == DegreeOfSuccess.CriticalSuccess;
            if (Bomb.Persistent != null)
            {
                var persistent = DiceExpression.Parse(Bomb.Persistent);
                var dice = critical ? new DiceExpression(persistent.Count * 2, persistent.Sides, persistent.Modifier * 2) : persistent;
                foe.Creature.Conditions.AddPersistentDamage(dice, Bomb.PersistentType ?? Bomb.DamageType);
                encounter.Log.Add($"{foe.Name} takes {dice} persistent {Bomb.PersistentType ?? Bomb.DamageType} damage.");
            }

            ApplyEffect(encounter, actor, foe, critical, result.Taken?.Amount ?? 0);
        }

        /// <summary>Holy water hurts only unholy creatures (and unholy water only holy ones).</summary>
        private bool Harms(Combatant creature)
        {
            return Bomb.OnlyHarmsTrait == null || (creature.StatBlock?.Traits.Contains(Bomb.OnlyHarmsTrait) ?? false);
        }

        private void Splash(Encounter encounter, Combatant creature)
        {
            if (Bomb.Splash <= 0 || !Harms(creature))
            {
                return;
            }

            var damage = new DamageRollResult(new[] { new DamageAmount(Bomb.DamageType, Bomb.Splash, Bomb.Splash) }, new List<DiceRollResult>(), ModifierBreakdown.Empty, false);
            var taken = creature.Creature.TakeDamage(damage);
            encounter.Log.Add($"{creature.Name} takes {taken.Amount} {Bomb.DamageType} splash damage.");
        }

        private void ApplyEffect(Encounter encounter, Combatant actor, Combatant foe, bool critical, int damageTaken)
        {
            var effect = Bomb.Effect;
            switch (effect?.Kind)
            {
                case "slow":
                    encounter.AddEffect(foe, new CombatEffect(Item.Name, CombatEffectKind.SpeedPenalty, actor, effect.Value).UntilEndOfTurn(encounter, foe, next: true));
                    encounter.Log.Add($"{foe.Name} is slowed by {effect.Value} ft.");
                    break;
                case "glue":
                    encounter.AddEffect(foe, new CombatEffect(Item.Name, CombatEffectKind.SpeedPenalty, actor, effect.Value).ForRounds(foe, CombatEffect.RoundsPerMinute));
                    encounter.Log.Add($"{foe.Name} is stuck: −{effect.Value} ft Speed for a minute.");
                    break;
                case "offGuard":
                    encounter.AddEffect(foe, new CombatEffect(Item.Name, CombatEffectKind.OffGuard, actor).UntilStartOfNextTurn(actor));
                    encounter.Log.Add($"{foe.Name} is off-guard until {actor.Name}'s next turn.");
                    break;
                case "frightened":
                    DemoralizeAction.Frighten(foe, critical && effect.CriticalValue > 0 ? effect.CriticalValue : effect.Value);
                    encounter.Log.Add($"{foe.Name} is frightened.");
                    break;
                case "enfeebled":
                    // Only a primary target that takes damage (a ghost charge does nothing to the living).
                    if (damageTaken > 0)
                    {
                        encounter.AddEffect(foe, new CombatEffect(Item.Name, CombatEffectKind.Condition, actor, effect.Value) { ConditionId = ConditionCatalog.Enfeebled }.UntilStartOfNextTurn(actor));
                        encounter.Log.Add($"{foe.Name} is enfeebled {effect.Value}.");
                    }

                    break;
                case "bleedSlow":
                    encounter.AddEffect(foe, new CombatEffect(Item.Name, CombatEffectKind.SpeedPenalty, actor, effect.Value)
                    {
                        StillApplies = owner => owner.Creature.Conditions.PersistentDamage.Any(p => p.DamageType == BleedDamageType),
                    }.ForRounds(foe, CombatEffect.RoundsPerMinute));
                    break;
                case "deafen":
                    // Deafened has nothing to act on yet (no hearing-based checks in combat), so it isn't rolled.
                    break;
            }
        }
    }
}
