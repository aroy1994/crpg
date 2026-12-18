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
        public StrikePreview(StatisticValue attack, StatisticValue armorClass, bool flanked, CoverLevel cover, int rangeIncrement, bool offGuard = false)
        {
            OffGuard = offGuard || flanked;
            Attack = attack;
            ArmorClass = armorClass;
            Flanked = flanked;
            Cover = cover;
            RangeIncrement = rangeIncrement;
        }

        public StatisticValue Attack { get; }

        public StatisticValue ArmorClass { get; }

        public bool Flanked { get; }

        /// <summary>The target is off-guard to this attack (flanked, Feinted...), which lets sneak attack in.</summary>
        public bool OffGuard { get; }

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

        public const string NonlethalTrait = "trait.nonlethal";
        public const string NonlethalAttacksImmunity = "nonlethal-attacks";

        /// <summary>The target can't see the attacker (it's hidden or undetected).</summary>
        public const string UnseenSource = "off-guard (unseen attacker)";
        public const string VolleyTraitPrefix = "trait.volley-";
        public const string PointBlankStanceFeatId = "feat.point-blank-stance";
        public const string UnbalancingBlowFeatId = "feat.unbalancing-blow";
        public const string BrutalBeatingFeatId = "feat.brutal-beating";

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

        /// <summary>HH-4: a swashbuckler's finisher (precise strike's dice instead of its flat damage).</summary>
        public virtual bool IsFinisher => false;

        /// <summary>Extra reach for this Strike (Lunge).</summary>
        protected virtual float ReachBonusFeet => 0f;

        /// <summary>Whether this result adds to the multiple attack penalty (Exacting Strike's failure doesn't).</summary>
        protected virtual bool CountsTowardPenalty(DegreeOfSuccess degree) => true;

        /// <summary>Extra attack modifiers (Double Slice's −2 on a non-agile second weapon).</summary>
        protected virtual IEnumerable<Modifier> ExtraAttackModifiers(Combatant actor, Combatant target) => Enumerable.Empty<Modifier>();

        /// <summary>Extra AC modifiers (Twin Feint's second attack: off-guard).</summary>
        protected virtual IEnumerable<Modifier> ExtraArmorClassModifiers(Combatant actor, Combatant target) => Enumerable.Empty<Modifier>();

        /// <summary>HH-5: damage bonuses of a Strike variant (the 2-action Elemental Blast's Constitution).</summary>
        protected virtual IEnumerable<Modifier> ExtraDamageModifiers(Combatant actor, Combatant foe) => Enumerable.Empty<Modifier>();

        /// <summary>Hook to change the rolled damage after doubling (a bomb's splash, which isn't doubled).</summary>
        protected virtual DamageRollResult AdjustDamage(DamageRollResult damage, Combatant actor, Combatant foe) => damage;

        /// <summary>Changes the cover the target counts as having (Careful Aim ignores lesser and standard cover).</summary>
        protected virtual CoverLevel AdjustCover(CoverLevel cover) => cover;

        /// <summary>Hook for variants with an effect after the Strike resolves (Intimidating Strike, Snagging Strike).</summary>
        protected virtual void AfterStrike(Encounter encounter, Combatant actor, Combatant foe, StrikeResult result)
        {
        }

        private bool NeedsAmmunition(Combatant actor) => actor.TracksAmmunition && Weapon.AmmunitionId != null;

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

            if (actor.TurnUses.Contains(ClassMoves.FinishedThisTurn))
            {
                return "No more attacks after a finisher this turn.";
            }

            // P-1: the fist is always listed; like a free-hand weapon it needs a hand that isn't holding anything.
            if (Weapon.Id == CombatantFactory.FistId && !actor.HasFreeHand)
            {
                return "Both hands are full: a fist needs a free hand.";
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

                if (NeedsAmmunition(actor) && actor.Pack.Count(Weapon.AmmunitionId) <= 0)
                {
                    return "No ammunition left.";
                }
            }
            else if (!CombatGeometry.InReach(actor, foe, Weapon, ReachBonusFeet))
            {
                return "Not in reach.";
            }

            return null;
        }

        public StrikePreview Preview(Encounter encounter, Combatant actor, Combatant target, IEnumerable<Modifier> extraArmorClass = null)
        {
            var attackModifiers = new List<Modifier>();
            var penalty = UsesMultipleAttackPenalty ? HuntPrey.AdjustPenalty(actor, target, actor.Creature.Turn.NextAttackPenalty(Weapon.IsAgile), Weapon.IsAgile) : null;
            if (penalty != null)
            {
                attackModifiers.Add(penalty);
            }

            attackModifiers.AddRange(ExtraAttackModifiers(actor, target));
            if (ClassMoves.HasStratagemAgainst(encounter, actor, target) && ClassMoves.StratagemWeapon(Weapon) && ClassMoves.IntelligenceInstead(actor, Weapon) is Modifier smart)
            {
                attackModifiers.Add(smart);
            }

            // HH-1 (G6), sweep: +1 circumstance once this weapon already attacked a different target this turn.
            if (Weapon.HasTrait(CombatWeapon.SweepTrait) && actor.TurnStrikes.Any(s => s.WeaponId == Weapon.Id && s.Target != target))
            {
                attackModifiers.Add(new Modifier("sweep", 1, ModifierType.Circumstance));
            }
            attackModifiers.AddRange(CombatEffects.AttackModifiers(actor, target));
            attackModifiers.AddRange(CombatEffects.WeaponAttackModifiers(actor, Weapon));
            var volley = VolleyFeet(Weapon);
            if (volley > 0 && actor.Stance != PointBlankStanceFeatId && CombatGeometry.Distance(actor, target) <= volley + CombatGeometry.ToleranceFeet)
            {
                attackModifiers.Add(new Modifier($"volley {volley} ft", -2, ModifierType.Untyped));
            }

            // FF-16: strong wind spoils physical ranged attacks.
            if (encounter?.Weather?.RangedPenalty(Weapon) is Modifier wind)
            {
                attackModifiers.Add(wind);
            }

            var increment = CombatGeometry.RangeIncrement(CombatGeometry.Distance(actor, target), Weapon);
            var rangePenalty = CombatGeometry.RangePenalty(CombatGeometry.Distance(actor, target), Weapon) ?? 0;
            if (rangePenalty != 0 && !HuntPrey.IgnoresRangePenalty(actor, target, increment))
            {
                attackModifiers.Add(new Modifier($"range increment {increment}", rangePenalty, ModifierType.Circumstance));
            }

            var acModifiers = new List<Modifier>();
            var flanked = !Weapon.IsRanged && CombatGeometry.IsFlanked(target, actor, encounter.Combatants);
            if (flanked)
            {
                acModifiers.Add(new Modifier(FlankedSource, -2, ModifierType.Circumstance));
            }

            var cover = AdjustCover(CombatGeometry.CoverAgainst(actor, target, encounter.Combatants, encounter.Terrain));
            if (cover != CoverLevel.None)
            {
                acModifiers.Add(new Modifier($"{cover.ToString().ToLowerInvariant()} cover", CombatGeometry.CoverBonus(cover), ModifierType.Circumstance));
            }

            if (target.ShieldRaised && target.ShieldBonus > 0)
            {
                acModifiers.Add(new Modifier("raised shield", target.ShieldBonus, ModifierType.Circumstance));
            }

            acModifiers.AddRange(extraArmorClass ?? Enumerable.Empty<Modifier>());
            acModifiers.AddRange(ExtraArmorClassModifiers(actor, target));
            if (HuntPrey.OutwitArmorClass(actor, target) is Modifier outwit)
            {
                acModifiers.Add(outwit);
            }
            acModifiers.AddRange(CombatEffects.ArmorClassModifiers(target, actor, !Weapon.IsRanged));
            if (encounter.IsUnseenBy(actor, target))
            {
                // A creature you're hidden from or undetected by is off-guard to you.
                acModifiers.Add(new Modifier(UnseenSource, -2, ModifierType.Circumstance));
            }

            var offGuard = acModifiers.Any(m => m.Source.StartsWith("off-guard"));
            return new StrikePreview(actor.Creature.AttackRoll(Weapon.Profile, attackModifiers), target.Creature.ArmorClass(acModifiers), flanked, cover, increment, offGuard);
        }

        /// <summary>The volley distance in feet (longbows: attacks this close take −2), or 0.</summary>
        public static int VolleyFeet(CombatWeapon weapon)
        {
            var trait = weapon.Profile.Traits?.FirstOrDefault(t => t.StartsWith(VolleyTraitPrefix));
            return trait != null && int.TryParse(trait.Substring(VolleyTraitPrefix.Length), out var feet) ? feet : 0;
        }

        /// <summary>Point Blank Stance: +2 circumstance damage with a non-volley ranged weapon in its first range increment.</summary>
        private IEnumerable<Modifier> DamageModifiers(Combatant actor, StrikePreview preview, Combatant foe = null, int priorAttacks = 0, bool offGuard = false)
        {
            // HH-1 (G6), Player Core weapon traits.
            if (Weapon.HasTrait(CombatWeapon.ForcefulTrait) && priorAttacks > 0)
            {
                var dice = Weapon.Profile.DamageDice.Count * (priorAttacks >= 2 ? 2 : 1);
                yield return new Modifier("forceful", dice, ModifierType.Circumstance);
            }

            if (Weapon.HasTrait(CombatWeapon.BackstabberTrait) && offGuard && foe != null && !foe.Creature.Defenses.IsImmuneToPrecision)
            {
                yield return new Modifier("backstabber (precision)", Weapon.Profile.ItemBonus >= 3 ? 2 : 1, ModifierType.Untyped);
            }

            if (Weapon.IsRanged && Weapon.HasTrait(CombatWeapon.PropulsiveTrait))
            {
                var strength = actor.Creature.AttributeModifier(Rules.Statistics.CoreAttribute.Strength);
                var added = strength > 0 ? strength / 2 : strength;
                if (added != 0)
                {
                    yield return new Modifier("propulsive", added, ModifierType.Untyped);
                }
            }

            if (actor.Stance == PointBlankStanceFeatId && Weapon.IsRanged && VolleyFeet(Weapon) == 0 && preview.RangeIncrement <= 1)
            {
                yield return new Modifier("Point Blank Stance", 2, ModifierType.Circumstance);
            }

            // HH-5: class bonuses (Implement's Empowerment, a personal antithesis) and the variant's own.
            foreach (var modifier in ExtraDamageModifiers(actor, foe).Concat(ClassMovesHH5.StrikeDamageModifiers(actor, Weapon, foe)))
            {
                yield return modifier;
            }

            // HH-1: flat extra damage held by a state (Rage's +2 to melee Strikes).
            foreach (var effect in actor.Effects.Where(e => e.Kind == CombatEffectKind.StrikeDamage && e.Dice == null && e.Value != 0 && (!e.MeleeOnly || !Weapon.IsRanged) && e.Holds(actor)))
            {
                yield return new Modifier(effect.Name, effect.Value, effect.ModifierType);
            }
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var priorAttacks = actor.Creature.Turn.AttacksThisTurn;
            OnUse(actor);
            if (NeedsAmmunition(actor))
            {
                // A shot spends its arrow (or bolt...) whether it hits or not.
                actor.Pack.Use(Weapon.AmmunitionId);
            }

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
            // HH-4: Devise a Stratagem's d20 stands in for the first Strike's roll against that foe this round.
            var stratagem = ClassMoves.HasStratagemAgainst(encounter, actor, foe);
            var strategicInt = stratagem && ClassMoves.StratagemWeapon(Weapon) && ClassMoves.IntelligenceInstead(actor, Weapon) != null;
            var check = stratagem
                ? preview.Attack.Roll(new ScriptedDiceRoller(actor.StratagemRoll), preview.ArmorClass.Dc)
                : CombatEffects.Roll(encounter, actor, preview.Attack, preview.ArmorClass.Dc, CombatEffects.AttackRoll);
            if (stratagem)
            {
                details.Add($"Uses the stratagem's roll of {actor.StratagemRoll}.");
                actor.StratagemRoll = 0;
            }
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

            CombatEffects.UseUpAfterAttack(actor, foe, !Weapon.IsRanged);
            actor.TurnStrikes.Add((Weapon.Id, foe));
            if (UsesMultipleAttackPenalty && CountsTowardPenalty(check.Degree))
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
            // A Strike that deals no damage (a web) only does what its rider says.
            if (check.Degree.IsSuccess() && Weapon.Strike?.NoDamage != true)
            {
                var critical = check.Degree == DegreeOfSuccess.CriticalSuccess;
                var offGuard = preview.OffGuard || foe.Creature.Conditions.IsAffectedBy(ConditionCatalog.OffGuard);
                var parts = new List<DamagePart>();
                if (HuntPrey.PrecisionDice(encounter, actor, foe) is DiceExpression edge)
                {
                    actor.PreyPrecisionRound = encounter.Round;
                    if (!foe.Creature.Defenses.IsImmuneToPrecision)
                    {
                        parts.Add(new DamagePart(edge, Weapon.Profile.DamageType));
                        details.Add($"Precision edge: +{edge} precision (hunted prey).");
                    }
                }

                // HH-4: precise strike (swashbuckler, with panache) and Strategic Strike (investigator, with Intelligence).
                var preciseFlat = ClassMoves.PreciseStrikeFlat(actor, Weapon, IsFinisher);
                var preciseDice = IsFinisher && actor.Features.Contains(ClassMoves.PreciseStrike) ? ClassMoves.PreciseStrikeAmount(actor.Creature.Level) : 0;
                var strategicDice = strategicInt && actor.Features.Contains(ClassMoves.StrategicStrike) ? ClassMoves.StrategicStrikeDice(actor.Creature.Level) : 0;
                if (!foe.Creature.Defenses.IsImmuneToPrecision)
                {
                    if (preciseFlat > 0)
                    {
                        parts.Add(new DamagePart(new DiceExpression(0, 0, preciseFlat), Weapon.Profile.DamageType));
                        details.Add($"Precise strike: +{preciseFlat} precision.");
                    }

                    foreach (var (dice, label) in new[] { (preciseDice, "Precise strike"), (strategicDice, "Strategic Strike") }.Where(d => d.Item1 > 0))
                    {
                        parts.Add(new DamagePart(new DiceExpression(dice, 6), Weapon.Profile.DamageType));
                        details.Add($"{label}: +{dice}d6 precision.");
                    }
                }

                // Runic Weapon / Runic Body: striking means at least two weapon damage dice.
                var striking = CombatEffects.Striking(actor, Weapon) != null ? Math.Max(0, 2 - Weapon.Profile.DamageDice.Count) : 0;
                var extraDice = ExtraWeaponDice(actor) + striking;
                if (extraDice > 0)
                {
                    parts.Add(new DamagePart(new DiceExpression(extraDice, Weapon.WeaponDieSides), Weapon.Profile.DamageType));
                }

                parts.AddRange(StrikeRiders.ExtraParts(Weapon));
                parts.AddRange(ClassMovesHH5.StrikeExtraParts(actor, Weapon));
                parts.AddRange(actor.Effects.Where(e => e.Kind == CombatEffectKind.StrikeDamage && e.Dice != null).Select(e => new DamagePart(e.Dice, e.DamageType)));

                // Precision Edge: extra precision damage the first time each round it hits its hunted prey.
                var hunter = actor.Abilities;
                if (hunter?.PreyPrecision != null && hunter.Prey == foe && hunter.PreyHitRound != encounter.Round && !foe.Creature.Defenses.IsImmuneToPrecision)
                {
                    hunter.PreyHitRound = encounter.Round;
                    parts.Add(new DamagePart(hunter.PreyPrecision, Weapon.Profile.DamageType));
                    details.Add($"Precision Edge: +{hunter.PreyPrecision} precision against its prey.");
                }

                var precisionImmune = foe.Creature.Defenses.IsImmuneToPrecision;
                if (offGuard && actor.PrecisionDiceVsOffGuard != null && Weapon.AllowsSneakAttack && precisionImmune)
                {
                    details.Add($"{foe.Name} is immune to precision damage (no sneak attack).");
                }
                else if (offGuard && actor.PrecisionDiceVsOffGuard != null && Weapon.AllowsSneakAttack)
                {
                    parts.Add(new DamagePart(actor.PrecisionDiceVsOffGuard, Weapon.Profile.DamageType));
                    details.Add($"Sneak attack: +{actor.PrecisionDiceVsOffGuard} precision (target is off-guard).");
                }

                var surge = encounter.ColdSurge?.Offer(actor, foe);
                if (surge != null)
                {
                    parts.Add(surge);
                    details.Add(ColdSurge.IsHarmless(foe) ? $"Cold Surge: +{ColdSurge.Dice} void (it doesn't harm {foe.Name})." : $"Cold Surge: +{ColdSurge.Dice} void.");
                }

                // HH-1 (G6), fatal: on a critical hit the weapon's dice become the fatal size, and one more die of it is added after doubling.
                var fatal = critical ? Weapon.FatalDieSides : 0;
                var profile = fatal > 0 ? Weapon.Profile.WithDamageDice(new DiceExpression(Weapon.Profile.DamageDice.Count, fatal, Weapon.Profile.DamageDice.Modifier)) : Weapon.Profile;
                damage = actor.Creature.WeaponDamage(profile, DamageModifiers(actor, preview, foe, priorAttacks, offGuard).ToList(), parts).Roll(encounter.Roller, critical);
                if (critical && Weapon.DeadlyDieSides > 0)
                {
                    deadly = new DiceExpression(1, Weapon.DeadlyDieSides).Roll(encounter.Roller).Total;
                    damage = AddDeadly(damage, deadly);
                }

                if (fatal > 0)
                {
                    var extra = new DiceExpression(1, fatal).Roll(encounter.Roller).Total;
                    damage = AddDeadly(damage, extra);
                    details.Add($"Fatal: d{fatal} dice and +1d{fatal} ({extra}).");
                }

                damage = AdjustDamage(damage, actor, foe);
                damage = StrikeRiders.WithBestDamageType(damage, Weapon, foe);
                damage.NonMagical = Weapon.IsNonMagical;
                if (Weapon.Profile.Traits.Contains(NonlethalTrait) && foe.Creature.Defenses.IsImmuneToTrait(NonlethalAttacksImmunity))
                {
                    details.Add($"{foe.Name} is immune to nonlethal attacks.");
                    damage = new DamageRollResult(damage.Amounts.Select(a => new DamageAmount(a.Type, 0, 0)).ToList(), damage.Rolls, damage.Modifiers, damage.Critical);
                }

                if (damage.Amounts.Any(a => a.Amount > 0))
                {
                    damage = encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.StrikeDamage, actor, foe) { Damage = damage }).Damage;
                }

                if (damage.Amounts.Any(a => a.Amount > 0))
                {
                    damage = encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.Damage, actor, foe) { Damage = damage }).Damage;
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

            details.AddRange(StrikeRiders.AfterStrike(encounter, actor, Weapon, foe, check.Degree).ToList());
            if (actor.Abilities != null && check.Degree.IsSuccess())
            {
                actor.Abilities.LastHit = (foe, Weapon.Name, encounter.Round, actor.Creature.Turn.ActionsRemaining);
            }
            var result = new StrikeResult(check, damage, deadly, taken);

            // P-2 fix 14: the hit is logged before what it leads to (a disease save, a reaction).
            var summary = Summarize(actor, foe, result);
            encounter.Log.Add(summary, details.ToArray());
            encounter.Log.Float(foe, FloatingFor(result), KindFor(result));
            StrikeAfflictions.AfterStrike(encounter, Weapon, foe, check.Degree, damage);
            if (taken != null && taken.Amount > 0 && !foe.IsRemoved)
            {
                encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.DamagedBy, actor, foe) { Damage = damage });
            }

            encounter.Log.Fx(new CombatFx(CombatFxKind.Strike, actor, foe)
            {
                Degree = check.Degree,
                DamageType = damage?.Amounts.OrderByDescending(a => a.Amount).Select(a => a.Type).FirstOrDefault() ?? Weapon.Profile.DamageType,
                Amount = taken?.Amount ?? 0,
                Ranged = Weapon.IsRanged,
                Weapon = Weapon,
            });
            CriticalFeats(encounter, actor, foe, result);
            AfterStrike(encounter, actor, foe, result);
            if (downedFoe)
            {
                encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.ReducedFoeToZero, actor, foe));
            }

            return new ActionOutcome(summary, strike: result);
        }

        /// <summary>
        /// Rogue racket feats on a critical hit that deals damage: Unbalancing Blow (off-guard to your attacks until the
        /// end of your next turn) and Brutal Beating (frightened 1).
        /// </summary>
        private static void CriticalFeats(Encounter encounter, Combatant actor, Combatant foe, StrikeResult result)
        {
            if (result.Degree != DegreeOfSuccess.CriticalSuccess || result.Taken == null || result.Taken.Amount <= 0 || foe.IsRemoved)
            {
                return;
            }

            if (actor.Feats.Contains(UnbalancingBlowFeatId))
            {
                encounter.AddEffect(foe, new CombatEffect("Unbalancing Blow", CombatEffectKind.OffGuardToSource, actor).UntilEndOfTurn(encounter, actor, next: true));
                encounter.Log.Add($"{foe.Name} is off-guard to {actor.Name}'s attacks (Unbalancing Blow).");
            }

            if (actor.Feats.Contains(BrutalBeatingFeatId))
            {
                DemoralizeAction.Frighten(foe, 1);
                encounter.Log.Add($"{foe.Name} is frightened (Brutal Beating).");
            }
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

            var prefix = result.Degree == DegreeOfSuccess.CriticalSuccess ? "Critical hit!" : "Hit!";
            if (result.Taken == null)
            {
                // A hit that dealt no damage (none rolled, or a reaction took it all), as Summarize already allows.
                return prefix;
            }

            var type = result.Damage?.Amounts.FirstOrDefault()?.Type ?? string.Empty;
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
