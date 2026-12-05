using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Combat.Reactions;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Creatures;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Combat.Actions
{
    /// <summary>The numbers for a Strike before the die is rolled (used by the Strike itself, the hover preview and the AI).</summary>
    public sealed class StrikePreview
    {
        public StrikePreview(StatisticValue attack, StatisticValue armorClass, bool flanked, CoverLevel cover, int rangeIncrement)
        {
            Attack = attack;
            ArmorClass = armorClass;
            Flanked = flanked;
            Cover = cover;
            RangeIncrement = rangeIncrement;
        }

        public StatisticValue Attack { get; }

        public StatisticValue ArmorClass { get; }

        public bool Flanked { get; }

        public CoverLevel Cover { get; }

        public int RangeIncrement { get; }

        /// <summary>Chance to hit or crit (a natural 20 always improves, a natural 1 always worsens).</summary>
        public float HitChance
        {
            get
            {
                var hits = 0;
                for (var die = 1; die <= Check.DieSides; die++)
                {
                    if (Check.Resolve(die, Attack.Breakdown.Applied, ArmorClass.Dc).Degree.IsSuccess())
                    {
                        hits++;
                    }
                }

                return hits / (float)Check.DieSides;
            }
        }
    }

    /// <summary>Everything rolled for one Strike, for the log and floating text.</summary>
    public sealed class StrikeResult
    {
        public StrikeResult(CheckResult attack, DamageRollResult damage, int deadlyRoll, DamageTaken taken)
        {
            Attack = attack;
            Damage = damage;
            DeadlyRoll = deadlyRoll;
            Taken = taken;
        }

        public CheckResult Attack { get; }

        public DegreeOfSuccess Degree => Attack.Degree;

        /// <summary>Null on a miss.</summary>
        public DamageRollResult Damage { get; }

        public int DeadlyRoll { get; }

        public DamageTaken Taken { get; }
    }

    /// <summary>
    /// Strike: an attack roll with a weapon against AC. Applies the multiple attack penalty (agile aware), range
    /// increments, flanking, cover and a raised shield; on a hit rolls damage, doubled on a critical, with deadly and
    /// sneak attack dice. Vicious Swing is the same Strike with an extra weapon die, counting as two attacks.
    /// </summary>
    public class StrikeAction : ICombatAction
    {
        public const string FlankedSource = "off-guard (flanked)";

        public StrikeAction(CombatWeapon weapon)
        {
            Weapon = weapon ?? throw new ArgumentNullException(nameof(weapon));
        }

        public CombatWeapon Weapon { get; }

        public virtual string Id => "action.strike:" + Weapon.Id;

        public virtual string Name => $"Strike ({Weapon.Name})";

        public ActionTargetKind TargetKind => ActionTargetKind.Enemy;

        /// <summary>Actions the attack itself takes (1, or 2 for Vicious Swing).</summary>
        protected virtual int AttackActions => 1;

        /// <summary>How many attacks this counts as for the multiple attack penalty.</summary>
        protected virtual int CountsAsAttacks => 1;

        protected virtual int ExtraWeaponDice(Combatant actor) => 0;

        /// <summary>False for Strikes outside the turn's attack sequence (Reactive Strike).</summary>
        protected virtual bool UsesMultipleAttackPenalty => true;

        /// <summary>Hook for variants that set state when used (a flourish).</summary>
        protected virtual void OnUse(Combatant actor)
        {
        }

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target)
        {
            return AttackActions + (Weapon.Loaded ? 0 : Weapon.Reload);
        }

        public virtual string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var foe = target.Creature;
            if (foe == null || !actor.IsFoeOf(foe))
            {
                return "Pick an enemy to attack.";
            }

            if (foe.IsRemoved)
            {
                return $"{foe.Name} is out of the fight.";
            }

            if (Weapon.IsRanged)
            {
                if (!encounter.Terrain.HasLineOfSight(actor.Position, foe.Position))
                {
                    return "No line of sight.";
                }

                if (CombatGeometry.RangePenalty(CombatGeometry.Distance(actor, foe), Weapon) == null)
                {
                    return "Out of range.";
                }
            }
            else if (!CombatGeometry.InReach(actor, foe, Weapon))
            {
                return "Not in reach.";
            }

            return null;
        }

        public StrikePreview Preview(Encounter encounter, Combatant actor, Combatant target, IEnumerable<Modifier> extraArmorClass = null)
        {
            var attackModifiers = new List<Modifier>();
            var penalty = UsesMultipleAttackPenalty ? actor.Creature.Turn.NextAttackPenalty(Weapon.IsAgile) : null;
            if (penalty != null)
            {
                attackModifiers.Add(penalty);
            }

            var increment = CombatGeometry.RangeIncrement(CombatGeometry.Distance(actor, target), Weapon);
            var rangePenalty = CombatGeometry.RangePenalty(CombatGeometry.Distance(actor, target), Weapon) ?? 0;
            if (rangePenalty != 0)
            {
                attackModifiers.Add(new Modifier($"range increment {increment}", rangePenalty, ModifierType.Circumstance));
            }

            var acModifiers = new List<Modifier>();
            var flanked = !Weapon.IsRanged && CombatGeometry.IsFlanked(target, actor, encounter.Combatants);
            if (flanked)
            {
                acModifiers.Add(new Modifier(FlankedSource, -2, ModifierType.Circumstance));
            }

            var cover = CombatGeometry.CoverAgainst(actor, target, encounter.Combatants, encounter.Terrain);
            if (cover != CoverLevel.None)
            {
                acModifiers.Add(new Modifier($"{cover.ToString().ToLowerInvariant()} cover", CombatGeometry.CoverBonus(cover), ModifierType.Circumstance));
            }

            if (target.ShieldRaised && target.ShieldBonus > 0)
            {
                acModifiers.Add(new Modifier("raised shield", target.ShieldBonus, ModifierType.Circumstance));
            }

            acModifiers.AddRange(extraArmorClass ?? Enumerable.Empty<Modifier>());

            return new StrikePreview(actor.Creature.AttackRoll(Weapon.Profile, attackModifiers), target.Creature.ArmorClass(acModifiers), flanked, cover, increment);
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            OnUse(actor);
            var foe = target.Creature;
            var details = new List<string>();
            if (!Weapon.Loaded)
            {
                details.Add($"Reloads the {Weapon.Name} ({Weapon.Reload} action).");
                Weapon.Loaded = true;
            }

            // A ranged attack (and the reload before it) can draw a Reactive Strike that drops the attacker first.
            if (Weapon.IsRanged && encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.RangedAttack, actor, foe)).ActorStopped)
            {
                var stopped = $"{actor.Name} is cut down before the shot.";
                encounter.Log.Add(stopped);
                return new ActionOutcome(stopped);
            }

            var targeted = encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.Targeted, actor, foe));
            var preview = Preview(encounter, actor, foe, targeted.ArmorClassModifiers);
            var check = preview.Attack.Roll(encounter.Roller, preview.ArmorClass.Dc);
            if (!Weapon.IsRanged && check.Degree.IsSuccess())
            {
                // Reactive Shield: the shield's bonus may still turn the hit aside.
                var hit = encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.HitByMelee, actor, foe) { Attack = check });
                if (foe.ShieldRaised != preview.ArmorClass.Breakdown.Applied.Any(m => m.Source == "raised shield") || hit.ArmorClassModifiers.Count > 0)
                {
                    preview = Preview(encounter, actor, foe, targeted.ArmorClassModifiers.Concat(hit.ArmorClassModifiers));
                    check = Check.Resolve(check.NaturalRoll, check.Modifiers, preview.ArmorClass.Dc);
                }
            }

            if (UsesMultipleAttackPenalty)
            {
                actor.Creature.Turn.RecordAttack(CountsAsAttacks);
            }
            actor.TakingCover = false;
            if (Weapon.Reload > 0)
            {
                Weapon.Loaded = false;
            }

            details.Add("Attack: " + CombatLog.DescribeCheck(check, "AC"));
            details.Add(CombatLog.DescribeDc("Target", preview.ArmorClass));
            DamageRollResult damage = null;
            DamageTaken taken = null;
            var deadly = 0;
            var downedFoe = false;
            if (check.Degree.IsSuccess())
            {
                var critical = check.Degree == DegreeOfSuccess.CriticalSuccess;
                var offGuard = preview.Flanked || foe.Creature.Conditions.IsAffectedBy(ConditionCatalog.OffGuard);
                var parts = new List<DamagePart>();
                var extraDice = ExtraWeaponDice(actor);
                if (extraDice > 0)
                {
                    parts.Add(new DamagePart(new DiceExpression(extraDice, Weapon.WeaponDieSides), Weapon.Profile.DamageType));
                }

                if (offGuard && actor.PrecisionDiceVsOffGuard != null && Weapon.AllowsSneakAttack)
                {
                    parts.Add(new DamagePart(actor.PrecisionDiceVsOffGuard, Weapon.Profile.DamageType));
                    details.Add($"Sneak attack: +{actor.PrecisionDiceVsOffGuard} precision (target is off-guard).");
                }

                damage = actor.Creature.WeaponDamage(Weapon.Profile, null, parts).Roll(encounter.Roller, critical);
                if (critical && Weapon.DeadlyDieSides > 0)
                {
                    deadly = new DiceExpression(1, Weapon.DeadlyDieSides).Roll(encounter.Roller).Total;
                    damage = AddDeadly(damage, deadly);
                }

                if (damage.Amounts.Any(a => ShieldBlockReaction.IsPhysical(a.Type) && a.Amount > 0))
                {
                    damage = encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.PhysicalDamage, actor, foe) { Damage = damage }).Damage;
                }

                var hadHitPoints = foe.Creature.HitPoints > 0;
                taken = foe.Creature.TakeDamage(damage);
                if (hadHitPoints && foe.Creature.HitPoints == 0)
                {
                    downedFoe = true;
                }
                details.Add(CombatLog.DescribeDamage(damage, deadly, taken));
                if (foe.Creature.IsDead)
                {
                    details.Add($"{foe.Name} is killed.");
                }
                else if (foe.Creature.IsDying)
                {
                    details.Add($"{foe.Name} falls, dying {foe.Creature.Conditions.ValueOf(ConditionCatalog.Dying)}.");
                }
            }

            var result = new StrikeResult(check, damage, deadly, taken);
            var summary = Summarize(actor, foe, result);
            encounter.Log.Add(summary, details.ToArray());
            encounter.Log.Float(foe, FloatingFor(result), KindFor(result));
            if (downedFoe)
            {
                encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.ReducedFoeToZero, actor, foe));
            }

            return new ActionOutcome(summary, strike: result);
        }

        private string Summarize(Combatant actor, Combatant foe, StrikeResult result)
        {
            var verb = Name.StartsWith("Strike") ? $"strikes at {foe.Name} with the {Weapon.Name}" : $"uses {Name} on {foe.Name}";
            var outcome = result.Degree == DegreeOfSuccess.CriticalSuccess ? "critical hit" : result.Degree.IsSuccess() ? "hit" : result.Degree == DegreeOfSuccess.CriticalFailure ? "critical miss" : "miss";
            var damage = result.Taken != null ? $", {result.Taken.Amount} damage" : string.Empty;
            return $"{actor.Name} {verb}: {outcome}{damage}.";
        }

        private static string FloatingFor(StrikeResult result)
        {
            if (!result.Degree.IsSuccess())
            {
                return "Miss";
            }

            var type = result.Damage.Amounts.FirstOrDefault()?.Type ?? string.Empty;
            var prefix = result.Degree == DegreeOfSuccess.CriticalSuccess ? "Critical hit!" : "Hit!";
            return $"{prefix} {result.Taken.Amount} {type}".TrimEnd();
        }

        private static FloatingTextKind KindFor(StrikeResult result)
        {
            return result.Degree == DegreeOfSuccess.CriticalSuccess ? FloatingTextKind.CriticalHit : result.Degree.IsSuccess() ? FloatingTextKind.Hit : FloatingTextKind.Miss;
        }

        /// <summary>Deadly adds its die after the damage is doubled, so it goes onto the first damage type here.</summary>
        private static DamageRollResult AddDeadly(DamageRollResult damage, int deadly)
        {
            var amounts = damage.Amounts
                .Select((a, i) => i == 0 ? new DamageAmount(a.Type, a.BeforeCritical, a.Amount + deadly) : a)
                .ToList();
            return new DamageRollResult(amounts, damage.Rolls, damage.Modifiers, damage.Critical);
        }
    }

    /// <summary>
    /// Vicious Swing (fighter feat, level 1, flourish): a 2-action melee Strike that deals an extra weapon damage die
    /// and counts as two attacks for the multiple attack penalty. Two extra dice from 10th level, three from 18th.
    /// </summary>
    public sealed class ViciousSwingAction : StrikeAction
    {
        public const string FeatId = "feat.power-attack";

        public ViciousSwingAction(CombatWeapon weapon)
            : base(weapon)
        {
        }

        public override string Id => "action.vicious-swing:" + Weapon.Id;

        public override string Name => "Vicious Swing";

        protected override int AttackActions => 2;

        protected override int CountsAsAttacks => 2;

        protected override int ExtraWeaponDice(Combatant actor) => actor.Creature.Level >= 18 ? 3 : actor.Creature.Level >= 10 ? 2 : 1;

        public override string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (Weapon.IsRanged)
            {
                return "Vicious Swing needs a melee weapon.";
            }

            return actor.UsedFlourish ? "Only one flourish per turn." : base.WhyNot(encounter, actor, target);
        }

        protected override void OnUse(Combatant actor)
        {
            actor.UsedFlourish = true;
        }
    }
}
