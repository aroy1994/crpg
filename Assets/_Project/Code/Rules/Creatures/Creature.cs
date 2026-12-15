using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Actions;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Rules.Creatures
{
    /// <summary>
    /// Anything that takes part in the rules: player characters and companions (<see cref="Character"/>) and
    /// stat-block creatures (<see cref="StatBlockCreature"/>). Holds the shared logic that turns base numbers plus
    /// situational modifiers into statistics.
    /// </summary>
    public abstract class Creature
    {
        protected Creature(string name, int level)
        {
            Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("A creature needs a name.", nameof(name)) : name;
            Level = level;
            Afflictions = new Crpg.Rules.Afflictions.AfflictionSet(this);
            Conditions.Blocks = Defenses.IsImmuneToCondition;
            Conditions.AdjustGained = (id, value) => id == ConditionCatalog.Frightened ? value - FrightenedReduction : value;
        }

        public string Name { get; }

        public int Level { get; protected set; }

        /// <summary>Land Speed in feet.</summary>
        public int Speed
        {
            // Penalties (encumbered...) can't drop a Speed below 5 feet.
            get
            {
                var penalty = Math.Max(0, Conditions.SpeedPenalty + StatusSpeedPenalty - SpeedPenaltyReduction);
                var speed = BaseSpeed + StatusSpeedBonus;
                return penalty == 0 ? speed : Math.Max(Math.Min(5, speed), speed - penalty);
            }
            set => BaseSpeed = value;
        }

        /// <summary>Fly Speed in feet (0 for none). Combat movement uses the better of it and the land Speed.</summary>
        public int FlySpeed { get; set; }

        /// <summary>The Speed a Stride uses: the better of land and fly Speed, with the same penalties (they apply to all Speeds).</summary>
        public int MoveSpeed
        {
            get
            {
                if (FlySpeed <= BaseSpeed)
                {
                    return Speed;
                }

                var penalty = Math.Max(0, Conditions.SpeedPenalty + StatusSpeedPenalty - SpeedPenaltyReduction);
                var speed = FlySpeed + StatusSpeedBonus;
                return penalty == 0 ? speed : Math.Max(Math.Min(5, speed), speed - penalty);
            }
        }

        /// <summary>
        /// A-4, Fast Recovery: a success against an ongoing poison or disease lowers its stage by 2 (1 if virulent), a
        /// critical success by 3 (2 if virulent).
        /// </summary>
        public bool FastAfflictionRecovery { get; set; }

        /// <summary>A-4: extra modifiers to saves against an affliction of this kind (Antidote: +2 item against poisons).</summary>
        public Func<Afflictions.AfflictionKind, IEnumerable<Modifier>> AfflictionSaveModifiers { get; set; }

        /// <summary>Called when damage is about to drop it to 0 HP, before it falls or dies (it may heal it).</summary>
        public Action<Creature> BeforeFalling { get; set; }

        /// <summary>
        /// BB-2: a creature the story needs alive isn't killed outright by massive damage: the hit drops it to 0 like
        /// any other, so <see cref="BeforeFalling"/> still gets its say.
        /// </summary>
        public bool NeverKilledOutright { get; set; }

        /// <summary>Damage taken is reduced by this much (a construct's armor, like an object's Hardness).</summary>
        public int Hardness { get; set; }

        /// <summary>
        /// Construct armor (Monster Core): the Hardness is lost once the creature drops below half its HP or takes damage
        /// from a critical hit.
        /// </summary>
        public bool HardnessBreaks { get; set; }

        /// <summary>The construct armor broke (no more Hardness; a lower AC).</summary>
        public bool ArmorBroken { get; private set; }

        /// <summary>Frightened gained is this much lower (Bravery: 1).</summary>
        public int FrightenedReduction { get; set; }

        /// <summary>Size category: sets the space it fills in combat and which maneuvers can target it.</summary>
        public CreatureSize Size { get; set; } = CreatureSize.Medium;

        /// <summary>Speed before condition penalties. Setting <see cref="Speed"/> sets this.</summary>
        public int BaseSpeed { get; set; } = 25;

        /// <summary>A status bonus to Speed (cheetah's elixir), in feet.</summary>
        public int StatusSpeedBonus { get; set; }

        /// <summary>A status penalty to Speed from effects that aren't conditions (a frost vial), in feet.</summary>
        public int StatusSpeedPenalty { get; set; }

        /// <summary>Feet taken off the Speed penalty from conditions (Unburdened Iron: 5).</summary>
        public int SpeedPenaltyReduction { get; set; }

        /// <summary>Added to the death threshold (Diehard: +1, so dying 5 kills instead of dying 4).</summary>
        public int DeathThresholdBonus { get; set; }

        /// <summary>Added to recovery check DCs (Toughness: -1). Administer First Aid's DC follows it.</summary>
        public int RecoveryCheckDcAdjustment { get; set; }

        /// <summary>How much frightened drops at the end of each turn (Dwarven Doughtiness: 2).</summary>
        public int FrightenedDecreasePerTurn { get; set; } = 1;

        /// <summary>Max HP before conditions (from ancestry/class/level, or the stat block).</summary>
        public abstract int BaseMaxHitPoints { get; }

        /// <summary>Max HP after conditions that lower it (drained).</summary>
        public int MaxHitPoints => Math.Max(0, BaseMaxHitPoints - Conditions.MaxHitPointReduction(Level));

        public ConditionSet Conditions { get; } = new ConditionSet();

        /// <summary>Poisons, diseases and curses at work on this creature.</summary>
        public Crpg.Rules.Afflictions.AfflictionSet Afflictions { get; }

        public TurnState Turn { get; } = new TurnState();

        public DamageDefenses Defenses { get; } = new DamageDefenses();

        /// <summary>Current Hit Points. Starts at max; never above the current max.</summary>
        public int HitPoints
        {
            get => Math.Min(_hitPoints ?? MaxHitPoints, MaxHitPoints);
            private set => _hitPoints = Math.Max(0, Math.Min(value, MaxHitPoints));
        }

        /// <summary>Sets current HP directly (kept within 0 and max), e.g. to carry damage over when a character is rebuilt.</summary>
        public void SetHitPoints(int value)
        {
            HitPoints = value;
        }

        /// <summary>Temporary HP: lost first, and don't stack (a new amount replaces a lower one).</summary>
        public int TemporaryHitPoints { get; private set; }

        /// <summary>
        /// Whether reaching 0 HP makes this creature dying (characters) or kills it outright (most stat-block
        /// foes, as is usual in play).
        /// </summary>
        public virtual bool UsesDyingRules => true;

        private int? _hitPoints;

        /// <summary>Adds a condition. Drained also costs current HP equal to the max HP it removes.</summary>
        public void AddCondition(string id, int value = 1)
        {
            var maxBefore = MaxHitPoints;
            var hpBefore = HitPoints;
            Conditions.Add(id, value);
            var maxLost = maxBefore - MaxHitPoints;
            if (maxLost > 0)
            {
                HitPoints = hpBefore - maxLost;
            }
        }

        public void GainTemporaryHitPoints(int amount)
        {
            TemporaryHitPoints = Math.Max(TemporaryHitPoints, amount);
        }

        public void RemoveTemporaryHitPoints()
        {
            TemporaryHitPoints = 0;
        }

        /// <summary>
        /// Vitality damage harms only undead and creatures with void healing (Player Core); everyone else ignores it.
        /// </summary>
        public bool HarmedByVitality { get; set; }

        /// <summary>Applies rolled damage: defenses per type, then <see cref="TakeDamage(int, bool)"/>.</summary>
        public DamageTaken TakeDamage(DamageRollResult damage)
        {
            // Void damage is the mirror: it harms only the living, never undead or creatures with void healing (4c-2).
            var ignored = HarmedByVitality ? DamageTypes.Void : DamageTypes.Vitality;
            if (damage.Amounts.Any(a => a.Type == ignored))
            {
                var amounts = damage.Amounts.Select(a => a.Type == ignored ? new DamageAmount(a.Type, a.BeforeCritical, 0) : a).ToList();
                damage = new DamageRollResult(amounts, damage.Rolls, damage.Modifiers, damage.Critical) { NonMagical = damage.NonMagical };
            }

            var outcomes = DamageCalculator.ApplyDefenses(damage, Defenses);
            var total = outcomes.Sum(o => o.Final);
            var hardness = Math.Min(Hardness, total);
            var result = TakeDamage(total - hardness, damage.Critical);
            result.ByType = outcomes;
            result.Hardness = hardness;
            if (HardnessBreaks && !ArmorBroken && (damage.Critical && total > 0 || HitPoints * 2 < MaxHitPoints))
            {
                ArmorBroken = true;
                Hardness = 0;
                result.ArmorBroke = true;
            }

            return result;
        }

        /// <summary>
        /// Takes damage that has already been through defenses. Temporary HP absorb it first. Dropping to 0 HP
        /// (or taking damage at 0 HP) means dying 1, or 2 from a critical hit; a hit dealing at least twice max HP
        /// kills outright.
        /// </summary>
        public DamageTaken TakeDamage(int amount, bool critical = false)
        {
            var result = new DamageTaken(amount);
            if (IsDead || amount <= 0)
            {
                return result;
            }

            if (!NeverKilledOutright && amount >= DyingRules.MassiveDamageMultiplier * MaxHitPoints)
            {
                HitPoints = 0;
                Die();
                result.Killed = true;
                return result;
            }

            var absorbed = Math.Min(TemporaryHitPoints, amount);
            TemporaryHitPoints -= absorbed;
            result.AbsorbedByTemporaryHitPoints = absorbed;

            var toHitPoints = amount - absorbed;
            if (toHitPoints <= 0)
            {
                return result;
            }

            var wasAtZero = HitPoints == 0;
            var before = HitPoints;
            HitPoints = before - toHitPoints;
            result.HitPointsLost = before - HitPoints;

            // Something may step in before it falls (an ally's Responsive Recovery heals it back up).
            if (HitPoints == 0 && !wasAtZero && BeforeFalling != null)
            {
                BeforeFalling(this);
                if (HitPoints > 0)
                {
                    result.Saved = true;
                    return result;
                }
            }

            if (HitPoints == 0)
            {
                if (!UsesDyingRules)
                {
                    Die();
                }
                else
                {
                    if (!wasAtZero)
                    {
                        Conditions.Add(ConditionCatalog.Prone);
                    }

                    GainDying(critical ? 2 : 1);
                }

                result.Killed = IsDead;
            }

            return result;
        }

        /// <summary>
        /// Loses HP as a transfer, not damage (Spirit Link): no defenses or temporary HP, and never below 1, so the link
        /// stops rather than knock the giver out. Returns HP lost.
        /// </summary>
        public int LoseHitPoints(int amount)
        {
            var lost = Math.Max(0, Math.Min(amount, HitPoints - 1));
            HitPoints -= lost;
            return lost;
        }

        /// <summary>
        /// Restores HP up to max. A creature healed above 0 HP stops dying (gaining wounded) and wakes up.
        /// Returns HP actually restored.
        /// </summary>
        public int Heal(int amount)
        {
            if (IsDead || amount <= 0)
            {
                return 0;
            }

            var before = HitPoints;
            HitPoints = before + amount;
            if (before == 0 && HitPoints > 0)
            {
                LoseDying();
                Conditions.Remove(ConditionCatalog.Unconscious);
            }

            return HitPoints - before;
        }

        /// <summary>When max HP goes up (e.g. a level gained), current HP rises by the same amount.</summary>
        protected void RaiseHitPointsWithMax(int amount)
        {
            if (_hitPoints.HasValue && amount > 0 && !IsDead && _hitPoints.Value > 0)
            {
                _hitPoints = _hitPoints.Value + amount;
            }
        }

        /// <summary>Back to full HP (e.g. after rest). Doesn't clear conditions.</summary>
        public void RestoreToFullHitPoints()
        {
            Heal(MaxHitPoints);
        }

        public bool IsDead { get; private set; }

        /// <summary>Unconscious, stunned and dead creatures can't act, including reactions.</summary>
        public bool CanAct => !IsDead && !Conditions.IsAffectedBy(ConditionCatalog.Unconscious) && Conditions.ValueOf(ConditionCatalog.Stunned) == 0;

        public bool IsDying => Conditions.ValueOf(ConditionCatalog.Dying) > 0;

        /// <summary>The dying value at which the creature dies: 4 (plus feats like Diehard), lowered by doomed.</summary>
        public int DeathThreshold => Math.Max(1, DyingRules.BaseDeathThreshold + DeathThresholdBonus - Conditions.ValueOf(ConditionCatalog.Doomed));

        /// <summary>DC of this creature's recovery check right now: 10 + dying, adjusted by feats.</summary>
        public int RecoveryCheckDc => DyingRules.RecoveryCheckBaseDc + Conditions.ValueOf(ConditionCatalog.Dying) + RecoveryCheckDcAdjustment;

        /// <summary>
        /// Starts this creature's turn: a recovery check if dying, then actions refreshed with conditions
        /// applied (stunned, slowed, quickened, unconscious).
        /// </summary>
        public TurnStartReport StartTurn(IDiceRoller roller)
        {
            CheckResult recovery = null;
            if (!IsDead && IsDying)
            {
                recovery = RecoveryCheck(roller);
            }

            var adjustment = IsDead
                ? new ActionAdjustment(TurnState.ActionsPerTurn, 0)
                : Conditions.AdjustActionsAtTurnStart();
            Turn.StartTurn(adjustment.ActionsLost, adjustment.ExtraActions);
            return new TurnStartReport(recovery, adjustment.ActionsLost, adjustment.ExtraActions);
        }

        /// <summary>Ends this creature's turn: persistent damage and its flat checks, then fading conditions.</summary>
        public TurnEndReport EndTurn(IDiceRoller roller) => EndTurn(roller, persistentDamage: true);

        /// <summary>
        /// The end of the creature's turn. A-3: <paramref name="persistentDamage"/> is false at the end of a turn
        /// taken after Delaying, because the persistent damage already happened when the creature Delayed.
        /// </summary>
        public TurnEndReport EndTurn(IDiceRoller roller, bool persistentDamage)
        {
            var ticks = persistentDamage ? PersistentDamageNow(roller) : new List<PersistentDamageTick>();
            Conditions.DecreaseAtEndOfTurn();
            var frightened = Conditions.ValueOf(ConditionCatalog.Frightened);
            if (FrightenedDecreasePerTurn > 1 && frightened > 0)
            {
                Conditions.SetValue(ConditionCatalog.Frightened, Math.Max(0, frightened - (FrightenedDecreasePerTurn - 1)));
            }

            return new TurnEndReport(ticks);
        }

        /// <summary>A-3: persistent damage and its flat checks, on their own (Delay makes them happen at once).</summary>
        public TurnEndReport PersistentDamageOnly(IDiceRoller roller) => new TurnEndReport(PersistentDamageNow(roller));

        private List<PersistentDamageTick> PersistentDamageNow(IDiceRoller roller)
        {
            var ticks = new List<PersistentDamageTick>();
            foreach (var persistent in Conditions.PersistentDamage.ToList())
            {
                var damage = persistent.PersistentDamage.Roll(roller);
                var damageTaken = TakePersistentDamage(damage.Total, persistent.DamageType);
                var flatCheck = Check.Flat(roller, DyingRules.PersistentDamageFlatCheckDc, this, "the flat check to end persistent damage");
                var ended = flatCheck.Degree.IsSuccess();
                if (ended)
                {
                    Conditions.RemovePersistentDamage(persistent.DamageType);
                }

                ticks.Add(new PersistentDamageTick(persistent.DamageType, damage, damageTaken, flatCheck, ended));
            }

            return ticks;
        }

        /// <summary>Spends actions or a reaction if the creature can act and has them left.</summary>
        public bool TryUse(ActionCost cost)
        {
            return CanAct && Turn.TryUse(cost);
        }

        /// <summary>Feet the creature could still move this turn; 0 if immobilized.</summary>
        public int MaxMovementFeet => Conditions.IsImmobilized || !CanAct ? 0 : Turn.MaxMovementFeet(MoveSpeed);

        /// <summary>
        /// Starts or worsens dying. A creature not yet dying gains the amount plus its wounded value; one
        /// already dying adds just the amount.
        /// </summary>
        public void GainDying(int amount)
        {
            if (amount < 1 || IsDead)
            {
                return;
            }

            var current = Conditions.ValueOf(ConditionCatalog.Dying);
            var value = current > 0 ? current + amount : amount + Conditions.ValueOf(ConditionCatalog.Wounded);
            Conditions.Add(ConditionCatalog.Unconscious);
            SetDying(value);
        }

        /// <summary>Stops dying: dying is removed and wounded goes up by 1. The creature stays unconscious.</summary>
        public void LoseDying()
        {
            if (!Conditions.Remove(ConditionCatalog.Dying))
            {
                return;
            }

            Conditions.SetValue(ConditionCatalog.Wounded, Conditions.ValueOf(ConditionCatalog.Wounded) + 1);
        }

        /// <summary>What a recovery check is called when a reviewer (a hero point prompt) is told about it.</summary>
        public const string RecoveryCheckName = "the recovery check";

        /// <summary>Flat check against 10 + dying: crit success -2, success -1, failure +1, crit failure +2.</summary>
        public CheckResult RecoveryCheck(IDiceRoller roller)
        {
            var dying = Conditions.ValueOf(ConditionCatalog.Dying);
            var result = Check.Flat(roller, RecoveryCheckDc, this, RecoveryCheckName);
            SetDying(dying + DyingRules.RecoveryChange(result.Degree));
            return result;
        }

        /// <summary>Marks the creature dead (dying reached its threshold, or massive damage).</summary>
        public void Die()
        {
            IsDead = true;
        }

        /// <summary>Applies persistent damage taken at end of turn through defenses; returns damage taken.</summary>
        private int TakePersistentDamage(int amount, string damageType)
        {
            var taken = TakeDamage(DamageRollResult.Flat(amount, damageType));
            return taken.Amount;
        }

        /// <summary>
        /// The damage roll for a weapon, plus any extra dice (precision, extra weapon dice). Melee weapons add Strength for characters (stat blocks give damage
        /// with the modifier already included); conditions such as enfeebled reach it through its tags.
        /// </summary>
        public DamageRoll WeaponDamage(WeaponProfile weapon, IEnumerable<Modifier> extraModifiers = null, IEnumerable<DamagePart> extraParts = null)
        {
            if (weapon?.DamageDice == null)
            {
                throw new ArgumentException("The weapon has no damage dice.", nameof(weapon));
            }

            var baseModifiers = WeaponDamageBaseModifiers(weapon).ToList();
            var tags = new List<string> { StatTags.Damage, weapon.IsRanged ? StatTags.RangedAttack : StatTags.MeleeAttack };
            if (baseModifiers.Any(m => m.Source == AttributeSet.Name(CoreAttribute.Strength)))
            {
                tags.Add(StatTags.StrengthBased);
            }

            var modifiers = baseModifiers
                .Concat(SituationalModifiers())
                .Concat(extraModifiers ?? Enumerable.Empty<Modifier>())
                .Where(m => m.AppliesTo(tags));
            var parts = new[] { new DamagePart(weapon.DamageDice, weapon.DamageType) }.Concat(extraParts ?? Enumerable.Empty<DamagePart>());
            return new DamageRoll(parts, modifiers);
        }

        protected virtual IEnumerable<Modifier> WeaponDamageBaseModifiers(WeaponProfile weapon)
        {
            return Enumerable.Empty<Modifier>();
        }

        /// <summary>
        /// Asked whenever this creature's dying value would go up (including first falling to dying), with the value it
        /// would reach. Returning true means it spent its hero points on Heroic Recovery: it loses dying entirely and
        /// is stable at 0 HP, still unconscious, without gaining wounded (wounded it already had stays).
        /// </summary>
        public Func<Creature, int, bool> DyingWouldIncrease { get; set; }

        private void SetDying(int value)
        {
            if (value <= 0)
            {
                LoseDying();
                return;
            }

            if (value > Conditions.ValueOf(ConditionCatalog.Dying) && DyingWouldIncrease != null && DyingWouldIncrease(this, value))
            {
                Conditions.Remove(ConditionCatalog.Dying);
                Conditions.Add(ConditionCatalog.Unconscious);
                return;
            }

            Conditions.SetValue(ConditionCatalog.Dying, value);
            if (value >= DeathThreshold)
            {
                Die();
            }
        }

        public StatisticValue GetStatistic(string id, IEnumerable<Modifier> extraModifiers = null)
        {
            return Build(DefinitionFor(id), extraModifiers);
        }

        public StatisticValue GetStatistic(StatisticDefinition definition, IEnumerable<Modifier> extraModifiers = null)
        {
            return Build(definition, extraModifiers);
        }

        /// <summary>
        /// Initiative: a Perception check that bonuses aimed at "initiative" also apply to (Incredible Initiative).
        /// </summary>
        public StatisticValue Initiative(IEnumerable<Modifier> extraModifiers = null)
        {
            var perception = DefinitionFor(StandardStatistics.Perception);
            return Combine(StandardStatistics.Perception, perception.Tags.Append(StatTags.Initiative).ToList(), BaseModifiers(perception), extraModifiers);
        }

        public StatisticValue ArmorClass(IEnumerable<Modifier> extraModifiers = null)
        {
            var tags = new[] { StandardStatistics.ArmorClass, StatTags.ArmorClass, StatTags.Dc, StatTags.DexterityBased };
            return Combine(StandardStatistics.ArmorClass, tags, ArmorClassBaseModifiers(), extraModifiers);
        }

        public StatisticValue AttackRoll(WeaponProfile weapon, IEnumerable<Modifier> extraModifiers = null)
        {
            if (weapon == null)
            {
                throw new ArgumentNullException(nameof(weapon));
            }

            var attribute = AttackAttribute(weapon);
            var tags = new[]
            {
                StatTags.Check,
                StatTags.Attack,
                weapon.IsRanged ? StatTags.RangedAttack : StatTags.MeleeAttack,
                AttributeSet.Tag(attribute),
                StatTags.AttackWith(AttributeSet.Tag(attribute)),
            };

            return Combine("attack." + weapon.Name, tags, AttackBaseModifiers(weapon, attribute), extraModifiers);
        }

        /// <summary>Attribute used for class DC (a character's class key attribute).</summary>
        public CoreAttribute KeyAttribute { get; set; } = CoreAttribute.Strength;

        /// <summary>Attribute used for spell attack and spell DC; null if the creature doesn't cast spells.</summary>
        public CoreAttribute? SpellcastingAttribute { get; set; }

        /// <summary>The definition a statistic ID resolves to.</summary>
        protected StatisticDefinition DefinitionFor(string id)
        {
            switch (id)
            {
                case StandardStatistics.ClassDc:
                    return StandardStatistics.ForAttribute(id, KeyAttribute);
                case StandardStatistics.SpellAttack:
                case StandardStatistics.SpellDc:
                    if (SpellcastingAttribute == null)
                    {
                        throw new InvalidOperationException($"{Name} has no spellcasting attribute.");
                    }

                    return StandardStatistics.ForAttribute(id, SpellcastingAttribute.Value);
            }

            return id.StartsWith("skill.lore.", StringComparison.Ordinal)
                ? StandardStatistics.Lore(id.Substring("skill.lore.".Length))
                : StandardStatistics.Get(id);
        }

        /// <summary>The non-situational parts of a statistic: attribute and proficiency, or a stat block's number.</summary>
        protected abstract IEnumerable<Modifier> BaseModifiers(StatisticDefinition definition);

        protected abstract IEnumerable<Modifier> ArmorClassBaseModifiers();

        protected abstract IEnumerable<Modifier> AttackBaseModifiers(WeaponProfile weapon, CoreAttribute attribute);

        /// <summary>The creature's modifier for an attribute (used by effects that key off the highest one, such as Jealous Hex).</summary>
        public abstract int AttributeModifier(CoreAttribute attribute);

        protected virtual CoreAttribute AttackAttribute(WeaponProfile weapon)
        {
            return weapon.IsRanged ? CoreAttribute.Dexterity : CoreAttribute.Strength;
        }

        /// <summary>Modifiers from the creature's own state (its conditions) that might apply to any statistic.</summary>
        /// <summary>
        /// Bonuses and penalties that are always on (from feats, items, ancestry): they apply to every statistic whose
        /// tags or ID they target.
        /// </summary>
        public List<Modifier> ConstantModifiers { get; } = new List<Modifier>();

        protected virtual IEnumerable<Modifier> SituationalModifiers()
        {
            return Conditions.Modifiers().Concat(ConstantModifiers);
        }

        private StatisticValue Build(StatisticDefinition definition, IEnumerable<Modifier> extraModifiers)
        {
            return Combine(definition.Id, definition.Tags, BaseModifiers(definition), extraModifiers);
        }

        private StatisticValue Combine(string id, IReadOnlyCollection<string> tags, IEnumerable<Modifier> baseModifiers, IEnumerable<Modifier> extraModifiers)
        {
            var all = baseModifiers
                .Concat(SituationalModifiers())
                .Concat(extraModifiers ?? Enumerable.Empty<Modifier>())
                .Where(m => m.AppliesTo(tags.Append(id)));

            return new StatisticValue(id, tags, ModifierBreakdown.Resolve(all)) { Owner = this };
        }
    }
}
