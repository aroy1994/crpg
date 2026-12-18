using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Combat.Actions;
using Crpg.Rules.Actions;
using Crpg.Rules.Checks;
using Crpg.Rules.Creatures;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Combat
{
    /// <summary>
    /// HH-5: the level-1 moves of the newer ORC classes the data can't express: the kineticist's Channel Elements and
    /// Elemental Blast, the thaumaturge's Exploit Vulnerability and Implement's Empowerment, the guardian's armor and
    /// Taunt, the exemplar's Shift Immanence and the commander's Strike Hard! Like <see cref="ClassMoves"/>, each is
    /// keyed by its class feature's ID, so a class gets it by having the feature in its data.
    /// </summary>
    public static class ClassMovesHH5
    {
        // Kineticist
        public const string ChannelElements = "feature.kineticist.channel-elements";
        public const string ElementalBlast = "feature.kineticist.elemental-blast";
        public const string KineticAura = "kinetic-aura";

        // Thaumaturge
        public const string ExploitVulnerability = "feature.thaumaturge.exploit-vulnerability";
        public const string ImplementsEmpowerment = "feature.thaumaturge.implements-empowerment";
        public const string EsotericLore = "skill.lore.esoteric";

        // Guardian
        public const string GuardiansArmor = "feature.guardian.guardians-armor";
        public const string Taunt = "feature.guardian.taunt";

        // Exemplar
        public const string ShiftImmanence = "feature.exemplar.shift-immanence";
        public const string Immanence = "immanence";

        // Commander
        public const string CommandersBanner = "feature.commander.commanders-banner";
        public const string Tactics = "feature.commander.tactics";
        public const float BannerAuraFeet = 30f;

        // Inventor
        public const string Overdrive = "feature.inventor.overdrive";

        /// <summary>An element's blast: damage die, damage type and range (Rage of Elements, Remaster).</summary>
        public static (int Die, string Type, int RangeFeet) Element(string element)
        {
            switch (element)
            {
                case "air": return (6, DamageTypes.Electricity, 60);
                case "earth": return (8, DamageTypes.Bludgeoning, 30);
                case "metal": return (8, DamageTypes.Piercing, 30);
                case "water": return (8, DamageTypes.Cold, 30);
                case "wood": return (8, DamageTypes.Bludgeoning, 30);
                default: return (6, DamageTypes.Fire, 60);
            }
        }

        /// <summary>The elements a kineticist has, from its element subclasses (fire if none is chosen).</summary>
        public static IEnumerable<string> Elements(Combatant actor)
        {
            var found = actor.SubclassIds
                .Where(id => id.StartsWith("subclass.kineticist.", StringComparison.Ordinal))
                .Select(id => id.Substring("subclass.kineticist.".Length))
                .Where(e => e != "single-gate" && e != "dual-gate")
                .ToList();
            return found.Count > 0 ? found : new List<string> { "fire" };
        }

        /// <summary>Elemental Blast's dice: one, and one more at 5th, 9th, 13th and 17th level.</summary>
        public static int BlastDice(int level) => 1 + (level >= 17 ? 4 : level >= 13 ? 3 : level >= 9 ? 2 : level >= 5 ? 1 : 0);

        /// <summary>A personal antithesis's weakness: 2 + half the thaumaturge's level.</summary>
        public static int AntithesisWeakness(int level) => 2 + (level / 2);

        /// <summary>Guardian's Armor: physical resistance 1 + half level while in medium or heavy armor.</summary>
        public static int GuardiansArmorResistance(int level) => 1 + (level / 2);

        /// <summary>Called by the factory: the guardian's armor resistance (only in medium or heavy armor).</summary>
        public static void ApplyGuardiansArmor(Combatant combatant)
        {
            if (!combatant.Features.Contains(GuardiansArmor) || !(combatant.Creature is Character character))
            {
                return;
            }

            character.Defenses.RemoveTemporary(GuardiansArmor);
            var key = character.Armor.ProficiencyKey;
            if (key == ProficiencyKeys.MediumArmor || key == ProficiencyKeys.HeavyArmor)
            {
                character.Defenses.AddTemporary(GuardiansArmor, DamageTypes.Physical, GuardiansArmorResistance(character.Level), false);
            }
        }

        /// <summary>Flat damage a class adds to a Strike: Implement's Empowerment, the personal antithesis.</summary>
        public static IEnumerable<Modifier> StrikeDamageModifiers(Combatant actor, CombatWeapon weapon, Combatant foe)
        {
            if (ClassMovesHH5.IsBlast(weapon))
            {
                yield break;
            }

            if (actor.Features.Contains(ImplementsEmpowerment) && weapon.Hands == 1 && weapon.Profile.DamageDice != null)
            {
                yield return new Modifier("Implement's Empowerment", 2 * Math.Max(1, weapon.Profile.DamageDice.Count), ModifierType.Circumstance);
            }

            if (foe != null && actor.AntithesisTarget == foe)
            {
                yield return new Modifier("personal antithesis", AntithesisWeakness(actor.Creature.Level), ModifierType.Untyped);
            }
        }

        /// <summary>Extra damage parts on a Strike: the exemplar's spark in its weapon (2 spirit per weapon die).</summary>
        public static IEnumerable<DamagePart> StrikeExtraParts(Combatant actor, CombatWeapon weapon)
        {
            if (actor.FightUses.Contains(Immanence) && !(ClassMovesHH5.IsBlast(weapon)) && weapon.Profile.ProficiencyKey != ProficiencyKeys.UnarmedAttacks && weapon.Profile.DamageDice != null)
            {
                yield return new DamagePart(new DiceExpression(0, 0, 2 * Math.Max(1, weapon.Profile.DamageDice.Count)), DamageTypes.Spirit);
            }
        }

        /// <summary>An Elemental Blast's "weapon" (its ID starts "blast.", so class riders on weapon Strikes leave it alone).</summary>
        public static CombatWeapon Blast(string element, int level)
        {
            var (die, type, range) = Element(element);
            var name = char.ToUpperInvariant(element[0]) + element.Substring(1) + " blast";
            var profile = new WeaponProfile(name, StandardStatistics.ClassDc, isRanged: true, damageDice: new DiceExpression(BlastDice(level), die), damageType: type);
            return new CombatWeapon("blast." + element, profile, range);
        }

        public static bool IsBlast(CombatWeapon weapon) => weapon.Id.StartsWith("blast.", StringComparison.Ordinal);

        /// <summary>Taunt: the taunted foe's attacks on anyone but the guardian take −1.</summary>
        public static IEnumerable<Modifier> TauntPenalty(Combatant attacker, Combatant target)
        {
            return attacker.Effects
                .Where(e => e.Kind == CombatEffectKind.Taunted && e.Source != target && e.Holds(attacker))
                .Select(e => new Modifier(e.Name, -1, ModifierType.Circumstance));
        }
    }

    /// <summary>Channel Elements (1 action): opens the kinetic aura, which impulses need.</summary>
    public sealed class ChannelElementsAction : ICombatAction
    {
        public string Id => "action.channel-elements";

        public string Name => "Channel Elements";

        public ActionTargetKind TargetKind => ActionTargetKind.None;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target) =>
            actor.FightUses.Contains(ClassMovesHH5.KineticAura) ? "Your kinetic aura is already open." : null;

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            actor.FightUses.Add(ClassMovesHH5.KineticAura);
            var summary = $"{actor.Name} channels the elements: a kinetic aura opens around them.";
            encounter.Log.Add(summary);
            encounter.Log.Float(actor, Name);
            return new ActionOutcome(summary);
        }
    }

    /// <summary>
    /// Elemental Blast (1 or 2 actions, needs the kinetic aura): an impulse attack, Constitution plus the class DC's
    /// proficiency against AC, at range. The 2-action blast adds the Constitution modifier as a status bonus to damage.
    /// </summary>
    public sealed class ElementalBlastAction : StrikeAction
    {
        private readonly bool _twoActions;

        public ElementalBlastAction(string element, int level, bool twoActions)
            : base(ClassMovesHH5.Blast(element, level))
        {
            _twoActions = twoActions;
        }

        public override string Id => $"action.elemental-blast:{Weapon.Id.Substring(6)}:{(_twoActions ? 2 : 1)}";

        public override string Name => _twoActions ? $"{Weapon.Name} (2 actions)" : Weapon.Name;

        protected override int AttackActions => _twoActions ? 2 : 1;

        public override string WhyNot(Encounter encounter, Combatant actor, ActionTarget target) =>
            actor.FightUses.Contains(ClassMovesHH5.KineticAura) ? base.WhyNot(encounter, actor, target) : "Channel Elements first.";

        /// <summary>The attack uses Constitution in place of the ranged Strike's Dexterity.</summary>
        protected override IEnumerable<Modifier> ExtraAttackModifiers(Combatant actor, Combatant target)
        {
            var delta = actor.Creature.AttributeModifier(CoreAttribute.Constitution) - actor.Creature.AttributeModifier(CoreAttribute.Dexterity);
            if (delta != 0)
            {
                yield return new Modifier("impulse attack (Constitution)", delta, ModifierType.Untyped);
            }
        }

        protected override IEnumerable<Modifier> ExtraDamageModifiers(Combatant actor, Combatant foe)
        {
            var con = actor.Creature.AttributeModifier(CoreAttribute.Constitution);
            if (_twoActions && con > 0)
            {
                yield return new Modifier("2-action blast", con, ModifierType.Status);
            }
        }
    }

    /// <summary>
    /// Exploit Vulnerability (1 action, once a round): an Esoteric Lore check (Charisma) against the standard DC of the
    /// foe's level. Anything but a critical failure makes the foe the thaumaturge's personal antithesis: its Strikes
    /// deal it 2 + half level extra (as a weakness). A critical failure leaves the thaumaturge off-guard until its next turn.
    /// </summary>
    public sealed class ExploitVulnerabilityAction : ICombatAction
    {
        public string Id => "action.exploit-vulnerability";

        public string Name => "Exploit Vulnerability";

        public ActionTargetKind TargetKind => ActionTargetKind.Enemy;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var foe = target.Creature;
            if (foe == null || !actor.IsFoeOf(foe) || foe.IsRemoved)
            {
                return "Pick an enemy.";
            }

            if (actor.TurnUses.Contains(Id))
            {
                return "Once a round.";
            }

            return actor.AntithesisTarget == foe ? "Already exploiting it." : null;
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var foe = target.Creature;
            actor.TurnUses.Add(Id);
            var creature = actor.Creature;
            // Esoteric Lore is Charisma-based (lore is otherwise Intelligence).
            var delta = creature.AttributeModifier(CoreAttribute.Charisma) - creature.AttributeModifier(CoreAttribute.Intelligence);
            var statistic = creature.GetStatistic(ClassMovesHH5.EsotericLore, delta != 0 ? new[] { new Modifier("Esoteric Lore (Charisma)", delta, ModifierType.Untyped) } : null);
            var dc = LevelBasedDc.ForLevel(foe.Creature.Level);
            var result = CombatEffects.Roll(encounter, actor, statistic, dc, CombatEffects.SkillRoll);
            string summary;
            if (result.Degree == DegreeOfSuccess.CriticalFailure)
            {
                encounter.AddEffect(actor, new CombatEffect(Name, CombatEffectKind.OffGuard, actor).UntilStartOfNextTurn(actor));
                summary = $"{actor.Name} misreads {foe.Name} badly and is left off-guard ({result.Total} vs DC {dc}).";
            }
            else
            {
                actor.AntithesisTarget = foe;
                summary = $"{actor.Name} finds {foe.Name}'s weak point: their Strikes deal it {ClassMovesHH5.AntithesisWeakness(creature.Level)} extra ({result.Total} vs DC {dc}).";
            }

            encounter.Log.Add(summary);
            encounter.Log.Float(actor, Name);
            return new ActionOutcome(summary);
        }
    }

    /// <summary>Taunt (1 action): until the guardian's next turn, the foe's attacks on anyone else take −1.</summary>
    public sealed class TauntAction : ICombatAction
    {
        public const float RangeFeet = 30f;

        public string Id => "action.taunt";

        public string Name => "Taunt";

        public ActionTargetKind TargetKind => ActionTargetKind.Enemy;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var foe = target.Creature;
            if (foe == null || !actor.IsFoeOf(foe) || foe.IsRemoved)
            {
                return "Pick an enemy.";
            }

            if (CombatGeometry.Distance(actor, foe) > RangeFeet)
            {
                return "Out of range (30 feet).";
            }

            return foe.Effects.Any(e => e.Kind == CombatEffectKind.Taunted && e.Source == actor) ? "Already taunted." : null;
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var foe = target.Creature;
            // One taunted foe at a time.
            foreach (var other in encounter.Combatants.Where(c => c != foe))
            {
                foreach (var old in other.Effects.Where(e => e.Kind == CombatEffectKind.Taunted && e.Source == actor).ToList())
                {
                    CombatEffects.Remove(other, old);
                }
            }

            encounter.AddEffect(foe, new CombatEffect(Name, CombatEffectKind.Taunted, actor).UntilStartOfNextTurn(actor));
            var summary = $"{actor.Name} taunts {foe.Name}: it takes −1 to attack anyone else.";
            encounter.Log.Add(summary);
            encounter.Log.Float(actor, Name);
            return new ActionOutcome(summary);
        }
    }

    /// <summary>Shift Immanence (1 action): the spark goes into the held weapon's keepsake: 2 spirit damage per weapon die.</summary>
    public sealed class ShiftImmanenceAction : ICombatAction
    {
        public string Id => "action.shift-immanence";

        public string Name => "Shift Immanence";

        public ActionTargetKind TargetKind => ActionTargetKind.None;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target) =>
            actor.FightUses.Contains(ClassMovesHH5.Immanence) ? "Your spark is already in your weapon." : null;

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            actor.FightUses.Add(ClassMovesHH5.Immanence);
            var summary = $"{actor.Name}'s spark moves into their weapon, which glows: 2 spirit damage per weapon die.";
            encounter.Log.Add(summary);
            encounter.Log.Float(actor, Name);
            return new ActionOutcome(summary);
        }
    }

    /// <summary>
    /// Strike Hard! (2 actions, a tactic): an ally in the banner's 30-foot aura Strikes a foe it can reach, as a reaction.
    /// </summary>
    public sealed class StrikeHardAction : ICombatAction
    {
        public string Id => "action.strike-hard";

        public string Name => "Strike Hard!";

        public ActionTargetKind TargetKind => ActionTargetKind.Ally;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 2;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var ally = target.Creature;
            if (ally == null || ally == actor || ally.IsFoeOf(actor) || ally.IsRemoved)
            {
                return "Pick an ally.";
            }

            if (CombatGeometry.Distance(actor, ally) > ClassMovesHH5.BannerAuraFeet)
            {
                return "Out of your banner's aura (30 feet).";
            }

            if (ally.Creature.Turn.ReactionsRemaining <= 0)
            {
                return $"{ally.Name} has no reaction left.";
            }

            return StrikeFor(encounter, ally) == null ? $"{ally.Name} can't reach a foe." : null;
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            var ally = target.Creature;
            var strike = StrikeFor(encounter, ally);
            encounter.Log.Add($"{actor.Name} calls \"Strike hard!\"");
            encounter.Log.Float(actor, Name);
            if (strike == null)
            {
                return new ActionOutcome($"{ally.Name} can't reach a foe.");
            }

            ally.Creature.Turn.Use(ActionCost.Reaction);
            return strike.Value.Strike.Execute(encounter, ally, ActionTarget.For(strike.Value.Foe));
        }

        private static (StrikeAction Strike, Combatant Foe)? StrikeFor(Encounter encounter, Combatant ally)
        {
            foreach (var foe in encounter.Combatants.Where(c => c.IsFoeOf(ally) && !c.IsRemoved).OrderBy(c => CombatGeometry.Distance(ally, c)))
            {
                foreach (var weapon in ally.HeldWeapons)
                {
                    var strike = new StrikeAction(weapon);
                    if (strike.WhyNot(encounter, ally, ActionTarget.For(foe)) == null)
                    {
                        return (strike, foe);
                    }
                }
            }

            return null;
        }
    }
    /// <summary>
    /// Overdrive (inventor, 1 action, once a round): a Crafting check against the standard DC of the inventor's level.
    /// Critical success: Strikes deal extra damage equal to Intelligence for a minute; success: half Intelligence;
    /// critical failure: the inventor takes fire damage equal to half its level (rounded up). No Overdrive again while one holds.
    /// </summary>
    public sealed class OverdriveAction : ICombatAction
    {
        public const string Crafting = "skill.crafting";

        public string Id => "action.overdrive";

        public string Name => "Overdrive";

        public ActionTargetKind TargetKind => ActionTargetKind.None;

        public int Cost(Encounter encounter, Combatant actor, ActionTarget target) => 1;

        public string WhyNot(Encounter encounter, Combatant actor, ActionTarget target)
        {
            if (actor.TurnUses.Contains(Id))
            {
                return "Once a round.";
            }

            return actor.Effects.Any(e => e.Name == Name && e.Holds(actor)) ? "Already in overdrive." : null;
        }

        public ActionOutcome Execute(Encounter encounter, Combatant actor, ActionTarget target)
        {
            actor.TurnUses.Add(Id);
            var creature = actor.Creature;
            var dc = LevelBasedDc.ForLevel(creature.Level);
            var result = CombatEffects.Roll(encounter, actor, creature.GetStatistic(Crafting), dc, CombatEffects.SkillRoll);
            var intelligence = Math.Max(0, creature.AttributeModifier(CoreAttribute.Intelligence));
            var bonus = result.Degree == DegreeOfSuccess.CriticalSuccess ? intelligence : result.Degree == DegreeOfSuccess.Success ? intelligence / 2 : 0;
            string summary;
            if (bonus > 0)
            {
                encounter.AddEffect(actor, new CombatEffect(Name, CombatEffectKind.StrikeDamage, actor, bonus) { ModifierType = ModifierType.Untyped }.ForRounds(actor, CombatEffect.RoundsPerMinute));
                summary = $"{actor.Name} overdrives their gear: +{bonus} damage on Strikes ({result.Total} vs DC {dc}).";
            }
            else if (result.Degree == DegreeOfSuccess.CriticalFailure)
            {
                var burn = (creature.Level + 1) / 2;
                creature.TakeDamage(burn, false);
                summary = $"{actor.Name}'s gear backfires: {burn} fire damage ({result.Total} vs DC {dc}).";
            }
            else
            {
                summary = $"{actor.Name}'s overdrive sputters ({result.Total} vs DC {dc}).";
            }

            encounter.Log.Add(summary);
            encounter.Log.Float(actor, Name);
            return new ActionOutcome(summary);
        }
    }
}
