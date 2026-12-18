using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Checks;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Combat
{
    public enum CombatEffectKind
    {
        /// <summary>The owner is off-guard (−2 circumstance AC) to the source's attacks.</summary>
        OffGuardToSource,

        /// <summary>The owner is off-guard (−2 circumstance AC) to everyone (Snagging Strike).</summary>
        OffGuard,

        /// <summary>The owner's attack rolls against the source take a penalty (Overextending Feint).</summary>
        AttackPenaltyAgainstSource,

        /// <summary>The owner gets a bonus (or penalty) to AC against everyone (Dueling Parry).</summary>
        ArmorClass,

        /// <summary>The owner gets a bonus (or penalty) to Perception and Reflex (Distracting Feint).</summary>
        PerceptionAndReflex,

        /// <summary>A status penalty of Value feet to the owner's Speed (frost vial, glue bomb); only the largest counts.</summary>
        SpeedPenalty,

        /// <summary>Holds a condition on the owner; when the effect ends, so does the condition (ghost charge: enfeebled).</summary>
        Condition,

        /// <summary>Holds a bonus or penalty (<see cref="CombatEffect.Bonus"/>) on the owner's statistics while it lasts (a spell).</summary>
        Modifier,

        /// <summary>A status bonus of Value feet to the owner's Speed (a spell); only the largest counts.</summary>
        SpeedBonus,

        /// <summary>The owner sees invisible creatures (as concealed instead of hidden): See the Unseen.</summary>
        SeeInvisible,

        /// <summary>The owner rolls twice and takes the better result on rolls of <see cref="CombatEffect.RollKinds"/> (Sure Strike, Bit of Luck).</summary>
        Fortune,

        /// <summary>The owner rolls twice and takes the worse result on rolls of <see cref="CombatEffect.RollKinds"/> (Ill Omen).</summary>
        Misfortune,

        /// <summary>Foes must pass a Will save (against <see cref="CombatEffect.Dc"/>) to attack the owner (Sanctuary).</summary>
        Sanctuary,

        /// <summary>Resistance <see cref="CombatEffect.Value"/> to <see cref="CombatEffect.DamageType"/> (Resist Energy).</summary>
        Resistance,

        /// <summary>Weakness <see cref="CombatEffect.Value"/> to <see cref="CombatEffect.DamageType"/> (Leaden Steps).</summary>
        Weakness,

        /// <summary>The owner's Strikes deal extra <see cref="CombatEffect.Dice"/> of <see cref="CombatEffect.DamageType"/> (Infuse Vitality).</summary>
        StrikeDamage,

        /// <summary>The owner's weapons (or unarmed attacks) count as +Value striking (Runic Weapon, Runic Body).</summary>
        Striking,

        /// <summary>The owner loses Value actions at the start of its next turn (Command), then the effect ends.</summary>
        LoseActions,

        /// <summary>Keeps a summoned creature here; it's banished when this ends.</summary>
        Summoning,

        /// <summary>At the start of the source's turns, Value HP move from the source to the owner (Spirit Link).</summary>
        SpiritLink,

        /// <summary>The owner regains Value extra HP from healing vitality spells (Healer's Blessing).</summary>
        HealingBonus,

        /// <summary>Allies within 15 feet of the owner regain extra HP from heal (Angelic Halo): double the heal's rank.</summary>
        HealingHalo,

        /// <summary>Times a lingering spell area the owner cast (<see cref="Spells.SpellZone"/>); the area ends with it.</summary>
        Zone,

        /// <summary>A-3: holds a condition suppressed by a near-miss counteract (Clear Mind); gives it back when it ends.</summary>
        Suppression,

        /// <summary>A-3: ignores difficult terrain while it lasts (Agile Feet, Unimpeded Stride); see <see cref="CombatEffect.TerrainIgnore"/>.</summary>
        TerrainIgnore,

        /// <summary>HH-5: the owner was taunted by the source (a guardian): its attacks on anyone else take −1.</summary>
        Taunted,
    }

    /// <summary>
    /// A short-lived effect one combatant put on another (or itself): "off-guard to my melee attacks until the end of my
    /// next turn". It runs on someone's turns (the clock) and ends at the start or end of that creature's turn after a
    /// set number of turns, or after one attack if it's "the next attack".
    /// </summary>
    public sealed class CombatEffect
    {
        public CombatEffect(string name, CombatEffectKind kind, Combatant source, int value = 0)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Kind = kind;
            Source = source;
            Value = value;
        }

        public string Name { get; }

        public CombatEffectKind Kind { get; }

        public Combatant Source { get; }

        public int Value { get; }

        /// <summary>Only against melee attacks (Feint).</summary>
        public bool MeleeOnly { get; set; }

        /// <summary>Used up by the next attack it applies to.</summary>
        public bool NextAttackOnly { get; set; }

        /// <summary>Kinds of roll it touches ("attack", "save", "skill", "perception"): fortune, misfortune and one-roll bonuses.</summary>
        public IReadOnlyCollection<string> RollKinds { get; set; } = Array.Empty<string>();

        /// <summary>Used up by the owner's next roll of one of <see cref="RollKinds"/> (Sure Strike, Guidance, Ill Omen on a failure).</summary>
        public bool NextRollOnly { get; set; }

        /// <summary>Its attack ignores concealment and hidden flat checks (Sure Strike).</summary>
        public bool IgnoresConcealment { get; set; }

        /// <summary>A damage type it concerns (resistance, weakness, extra Strike damage).</summary>
        public string DamageType { get; set; }

        /// <summary>Extra damage dice on Strikes (Infuse Vitality).</summary>
        public Rules.Dice.DiceExpression Dice { get; set; }

        /// <summary>Striking applies only to unarmed attacks (Runic Body) instead of weapons (Runic Weapon).</summary>
        public bool UnarmedOnly { get; set; }

        /// <summary>A save the owner attempts at the start of each of the source's turns; a success ends the effect (Jealous Hex).</summary>
        public string SaveToEnd { get; set; }

        /// <summary>The rank of the spell that made it (for counteracting).</summary>
        public int SpellRank { get; set; }

        /// <summary>A DC carried by the effect (Sanctuary's Will save uses the caster's spell DC).</summary>
        public int Dc { get; set; }

        /// <summary>It ends when the owner uses a hostile action (Invisibility, Sanctuary).</summary>
        public bool EndsOnHostileAction { get; set; }

        /// <summary>Sanctuary: each foe's ruling (the round it may attack in, or barred for good with round −1, or barred this round).</summary>
        public Dictionary<Combatant, (int Round, bool Allowed)> Rulings { get; } = new Dictionary<Combatant, (int, bool)>();

        /// <summary>For <see cref="CombatEffectKind.Condition"/>: the condition it holds.</summary>
        public string ConditionId { get; set; }

        /// <summary>HH-1: the bonus type of a flat <see cref="CombatEffectKind.StrikeDamage"/> amount.</summary>
        public ModifierType ModifierType { get; set; } = ModifierType.Status;

        /// <summary>HH-1: the feat or feature state this belongs to (Rage, a stance), so other actions can ask for it or end it.</summary>
        public string StateId { get; set; }

        /// <summary>HH-1: a stance; taking another stance ends it.</summary>
        public bool IsStance { get; set; }

        /// <summary>For <see cref="CombatEffectKind.Modifier"/>: the bonus or penalty.</summary>
        public Modifier Bonus { get; set; }

        /// <summary>For a grabbed or restrained hold: the DC to Escape it, if not the holder's Athletics or spell DC.</summary>
        public int? EscapeDc { get; set; }

        /// <summary>The spell that made it (sustaining the spell keeps it going).</summary>
        public string SpellId { get; set; }

        /// <summary>Extra condition that must still hold (Snagging Strike: still within reach of the free hand).</summary>
        public Func<Combatant, bool> StillApplies { get; set; }

        /// <summary>A-3: runs when the effect ends or is removed (a suppression gives its condition back).</summary>
        public Action<Combatant> OnEnd { get; set; }

        /// <summary>A-3: what a <see cref="CombatEffectKind.TerrainIgnore"/> effect lets its owner ignore.</summary>
        public Crpg.Data.TerrainIgnoreData TerrainIgnore { get; set; }

        /// <summary>Whose turns count down this effect.</summary>
        public Combatant Clock { get; private set; }

        /// <summary>True: ends at the start of a clock turn; false: at the end of one.</summary>
        public bool EndsAtStart { get; private set; }

        /// <summary>Clock turn boundaries still to pass before it ends.</summary>
        public int TurnsLeft { get; private set; }

        /// <summary>
        /// Ends at the end of <paramref name="who"/>'s current turn (<paramref name="next"/> false) or next turn. If it's
        /// not their turn now, "current" means the end of their next one.
        /// </summary>
        public CombatEffect UntilEndOfTurn(Encounter encounter, Combatant who, bool next)
        {
            Clock = who;
            EndsAtStart = false;
            TurnsLeft = next && encounter.Active == who ? 2 : 1;
            return this;
        }

        /// <summary>Rounds in a minute (6 seconds a round).</summary>
        public const int RoundsPerMinute = 10;

        /// <summary>Lasts this many of <paramref name="who"/>'s turns, ending at the end of the last.</summary>
        public CombatEffect ForRounds(Combatant who, int rounds)
        {
            Clock = who;
            EndsAtStart = false;
            TurnsLeft = rounds;
            return this;
        }

        /// <summary>Ends when <paramref name="who"/>'s next turn starts.</summary>
        public CombatEffect UntilStartOfNextTurn(Combatant who)
        {
            Clock = who;
            EndsAtStart = true;
            TurnsLeft = 1;
            return this;
        }

        /// <summary>Sustaining a spell: the effect now lasts until the end of the clock's next turn (not stacking past that).</summary>
        public void Sustain(Encounter encounter)
        {
            EndsAtStart = false;
            TurnsLeft = Math.Max(TurnsLeft, encounter.Active == Clock ? 2 : 1);
        }

        /// <summary>Counts one turn boundary of the clock; true when the effect is over.</summary>
        internal bool Tick(Combatant turnOf, bool atStart)
        {
            if (turnOf != Clock || atStart != EndsAtStart)
            {
                return false;
            }

            TurnsLeft--;
            return TurnsLeft <= 0;
        }

        internal bool Holds(Combatant owner) => StillApplies == null || StillApplies(owner);
    }

    /// <summary>Reading the effects on combatants for attacks and checks.</summary>
    public static class CombatEffects
    {
        public const int OffGuardPenalty = -2;

        /// <summary>Effects on <paramref name="owner"/> that make it off-guard to this attacker's attack.</summary>
        public static IEnumerable<CombatEffect> OffGuardTo(Combatant owner, Combatant attacker, bool melee)
        {
            return owner.Effects.Where(e => (e.Kind == CombatEffectKind.OffGuard || (e.Kind == CombatEffectKind.OffGuardToSource && e.Source == attacker)) && (melee || !e.MeleeOnly) && e.Holds(owner));
        }

        /// <summary>AC modifiers for an attack by <paramref name="attacker"/> against <paramref name="target"/>.</summary>
        public static IEnumerable<Modifier> ArmorClassModifiers(Combatant target, Combatant attacker, bool melee)
        {
            var offGuard = OffGuardTo(target, attacker, melee).FirstOrDefault();
            if (offGuard != null)
            {
                yield return new Modifier($"off-guard ({offGuard.Name})", OffGuardPenalty, ModifierType.Circumstance);
            }

            foreach (var effect in target.Effects.Where(e => e.Kind == CombatEffectKind.ArmorClass && e.Holds(target)))
            {
                yield return new Modifier(effect.Name, effect.Value, ModifierType.Circumstance);
            }
        }

        /// <summary>Attack roll modifiers for <paramref name="attacker"/>'s attack on <paramref name="target"/>.</summary>
        public static IEnumerable<Modifier> AttackModifiers(Combatant attacker, Combatant target)
        {
            return attacker.Effects
                .Where(e => e.Kind == CombatEffectKind.AttackPenaltyAgainstSource && e.Source == target && e.Holds(attacker))
                .Select(e => new Modifier(e.Name, e.Value, ModifierType.Circumstance))
                .Concat(ClassMovesHH5.TauntPenalty(attacker, target));
        }

        /// <summary>Modifiers to a statistic (Perception, Reflex) from effects on the owner.</summary>
        public static IEnumerable<Modifier> StatisticModifiers(Combatant owner, string statistic)
        {
            if (statistic != Rules.Statistics.StandardStatistics.Perception && statistic != Rules.Statistics.StandardStatistics.Reflex)
            {
                return Enumerable.Empty<Modifier>();
            }

            return owner.Effects
                .Where(e => e.Kind == CombatEffectKind.PerceptionAndReflex && e.Holds(owner))
                .Select(e => new Modifier(e.Name, e.Value, ModifierType.Circumstance));
        }

        public const string AttackRoll = "attack";
        public const string SaveRoll = "save";
        public const string SkillRoll = "skill";
        public const string PerceptionRoll = "perception";

        /// <summary>
        /// Rolls a check for <paramref name="owner"/>, applying fortune (roll twice, keep the better) and misfortune (keep
        /// the worse) from its effects; both together cancel out. One-roll effects of this kind are used up.
        /// </summary>
        public static CheckResult Roll(Encounter encounter, Combatant owner, StatisticValue statistic, int dc, string kind)
        {
            // Assurance: offered when its fixed result would succeed (otherwise rolling is always at least as good).
            if (kind == SkillRoll && FeatRolls.AssuranceTotal(owner, statistic) is int assuredTotal)
            {
                var assured = FeatRolls.AssuranceResult(assuredTotal, dc);
                if (assured.Degree.IsSuccess() && HeroPointDice.AskAssurance(encounter, owner, statistic, assured))
                {
                    encounter.Log.Add($"{owner.Name} takes Assurance: {assuredTotal} vs DC {dc}, {CombatLog.DescribeDegree(assured.Degree)}.");
                    return assured;
                }
            }

            var first = statistic.Roll(encounter.Roller, dc);
            var fortune = owner.Effects.FirstOrDefault(e => e.Kind == CombatEffectKind.Fortune && e.RollKinds.Contains(kind));
            var misfortune = owner.Effects.FirstOrDefault(e => e.Kind == CombatEffectKind.Misfortune && e.RollKinds.Contains(kind));
            var result = first;
            if ((fortune == null) != (misfortune == null))
            {
                var second = statistic.Roll(encounter.Roller, dc);
                var secondBetter = (int)second.Degree * 1000 + second.Total > (int)first.Degree * 1000 + first.Total;
                var better = secondBetter ? second : first;
                var worse = secondBetter ? first : second;
                result = fortune != null ? better : worse;
                encounter.Log.Add($"{owner.Name} rolls twice ({(fortune ?? misfortune).Name}): {first.Total} and {second.Total}, keeping {result.Total}.");
            }

            foreach (var used in owner.Effects.Where(e => e.NextRollOnly && e.RollKinds.Contains(kind)).ToList())
            {
                Remove(owner, used);
            }

            return result;
        }

        /// <summary>Attack modifiers from the owner's effects for one weapon: Runic Weapon or Runic Body's item bonus.</summary>
        public static IEnumerable<Modifier> WeaponAttackModifiers(Combatant owner, CombatWeapon weapon)
        {
            var striking = Striking(owner, weapon);
            if (striking != null)
            {
                yield return new Modifier(striking.Name, striking.Value, ModifierType.Item);
            }
        }

        /// <summary>The Runic Weapon or Runic Body effect that covers this weapon, if any.</summary>
        public static CombatEffect Striking(Combatant owner, CombatWeapon weapon)
        {
            var unarmed = weapon.Profile.Traits.Contains(UnarmedTrait);
            return owner.Effects.Where(e => e.Kind == CombatEffectKind.Striking && e.UnarmedOnly == unarmed).OrderByDescending(e => e.Value).FirstOrDefault();
        }

        public const string UnarmedTrait = "trait.unarmed";

        /// <summary>After an attack: "next attack" effects that applied to it are used up.</summary>
        public static void UseUpAfterAttack(Combatant attacker, Combatant target, bool melee)
        {
            target.Effects.RemoveAll(e => e.NextAttackOnly && e.Kind == CombatEffectKind.OffGuardToSource && e.Source == attacker && (melee || !e.MeleeOnly));
            attacker.Effects.RemoveAll(e => e.NextAttackOnly && e.Kind == CombatEffectKind.AttackPenaltyAgainstSource && e.Source == target);
        }

        /// <summary>Counts down every combatant's effects at a turn boundary.</summary>
        public static void Tick(IEnumerable<Combatant> combatants, Combatant turnOf, bool atStart)
        {
            foreach (var combatant in combatants)
            {
                var ended = combatant.Effects.Where(e => e.Tick(turnOf, atStart)).ToList();
                foreach (var effect in ended)
                {
                    combatant.Effects.Remove(effect);
                    End(combatant, effect);
                }

                Refresh(combatant);
            }
        }

        /// <summary>
        /// A-3 Delay: good effects that would end at the end of <paramref name="actor"/>'s turn end now (an effect is
        /// good for its owner unless a foe of the owner put it there).
        /// </summary>
        public static void EndBeneficialEndingThisTurn(IEnumerable<Combatant> combatants, Combatant actor)
        {
            foreach (var owner in combatants)
            {
                foreach (var effect in owner.Effects.Where(e => e.Clock == actor && !e.EndsAtStart && e.TurnsLeft <= 1 && (e.Source == null || !e.Source.IsFoeOf(owner))).ToList())
                {
                    Remove(owner, effect);
                }
            }
        }

        /// <summary>Starts an effect's side (a condition) and updates the owner's Speed.</summary>
        public static void Begin(Combatant owner, CombatEffect effect)
        {
            if (effect.Kind == CombatEffectKind.Condition && effect.ConditionId != null && owner.Creature.Conditions.ValueOf(effect.ConditionId) < Math.Max(1, effect.Value))
            {
                owner.Creature.Conditions.SetValue(effect.ConditionId, Math.Max(1, effect.Value));
            }

            if (effect.Kind == CombatEffectKind.Modifier && effect.Bonus != null)
            {
                owner.Creature.ConstantModifiers.Add(effect.Bonus);
            }

            if (effect.Kind == CombatEffectKind.Resistance || effect.Kind == CombatEffectKind.Weakness)
            {
                owner.Creature.Defenses.AddTemporary(effect, effect.DamageType, effect.Value, effect.Kind == CombatEffectKind.Weakness);
            }

            Refresh(owner);
        }

        /// <summary>The status Speed penalty is the largest from the effects that still hold.</summary>
        public static void Refresh(Combatant owner)
        {
            owner.Creature.StatusSpeedPenalty = owner.Effects.Where(e => e.Kind == CombatEffectKind.SpeedPenalty && e.Holds(owner)).Select(e => e.Value).DefaultIfEmpty(0).Max();

            // Status bonuses to Speed don't stack: a spell's counts only if it beats an elixir's.
            var spellSpeed = owner.Effects.Where(e => e.Kind == CombatEffectKind.SpeedBonus && e.Holds(owner)).Select(e => e.Value).DefaultIfEmpty(0).Max();
            owner.Creature.StatusSpeedBonus = Math.Max(owner.Buffs?.SpeedBonus ?? 0, spellSpeed);
        }

        /// <summary>Ends one effect early (a sustained spell lapses, a spell is dismissed).</summary>
        public static void Remove(Combatant owner, CombatEffect effect)
        {
            if (owner.Effects.Remove(effect))
            {
                End(owner, effect);
                Refresh(owner);
            }
        }

        private static void End(Combatant owner, CombatEffect effect)
        {
            effect.OnEnd?.Invoke(owner);
            owner.Creature.Defenses.RemoveTemporary(effect);
            if (effect.Kind == CombatEffectKind.Modifier && effect.Bonus != null)
            {
                owner.Creature.ConstantModifiers.Remove(effect.Bonus);
            }

            // Only take the condition away if no other effect still holds it.
            if (effect.Kind == CombatEffectKind.Condition && effect.ConditionId != null && !owner.Effects.Any(e => e.ConditionId == effect.ConditionId))
            {
                owner.Creature.Conditions.Remove(effect.ConditionId);
            }
        }
    }
}
